using System.Collections.Concurrent;
using System.Data.Common;
using System.Text;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Secrets;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RuntimePrimitives = Arty.Api.Tests.Artimation.ArtimationProviderScriptRuntimeFixture;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationConnectionSourceAdmissionPostgreSqlTests
{
    private static async Task RunProviderScriptAsync(Func<ProviderScriptRuntimeSetup, CancellationToken, Task> test,
        bool parallel = false)
    {
        if (!Required) return;
        using var setupDeadline = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        await using var source = await Fixture.CreateAsync(setupDeadline.Token);
        await using var setup = await ProviderScriptRuntimeSetup.CreateAsync(source, parallel, setupDeadline.Token);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        await test(setup, deadline.Token);
    }

    private sealed partial class Fixture
    {
        public DbContextOptions<TenantDbContext> ProviderScriptTargetOptions => _tenant.Options<TenantDbContext>();
    }

    private sealed class ProviderScriptRuntimeSetup : IAsyncDisposable
    {
        private readonly TemporaryDatabase _provider;
        public Fixture Source { get; }
        public Guid Owner { get; } = Guid.NewGuid();
        public Guid User { get; } = Guid.NewGuid();
        public Guid Target => Source.Target;
        public RuntimePrimitives.ContentProtector Protector { get; } = new();
        public RuntimePrimitives.FixedClock Clock { get; } = new();
        public ProviderRuntimeSecrets Secrets { get; } = new();
        public ProviderMetadataGateInterceptor MetadataGate { get; } = new();
        public CanonicalProviderRuntimeScopes Tenants { get; }
        public RuntimePrimitives.Guard RuntimeAuthority { get; }
        public ArtimationPublishedScriptRuntimeSourceResolver Resolver { get; }
        public ArtimationPowerShellRuntimeBinder Binder { get; }
        public ArtimationInvocationJournalTenantService Journal { get; }
        public ArtimationWorkflowExecutionTenantService Workflow { get; }
        public ArtimationInvocationLease Lease { get; private set; } = null!;
        public IReadOnlyList<ArtimationNativeActionRequest> Requests { get; private set; } = [];
        public ArtimationNativeActionRequest Request => Requests[0];
        public ArtimationScriptPublishedVersionState Script { get; private set; } = null!;
        public ArtimationScriptPublishedVersionState? SecondScript { get; private set; }
        public ArtimationActorContext OwnerActor => new(User, Owner, Owner, "DirectMember", null, null);

        private ProviderScriptRuntimeSetup(Fixture source, TemporaryDatabase provider)
        {
            Source = source; _provider = provider;
            var ownerOptions = new DbContextOptionsBuilder<TenantDbContext>()
                .UseNpgsql(provider.ConnectionString).AddInterceptors(MetadataGate).Options;
            Tenants = new(new Dictionary<Guid, DbContextOptions<TenantDbContext>>
            { [source.Target] = source.ProviderScriptTargetOptions, [Owner] = ownerOptions });
            RuntimeAuthority = new(source.Authority);
            Resolver = new(source.ControlPlanes, Tenants, Protector, RuntimeAuthority, Clock);
            Binder = new(Resolver, Secrets, RuntimeAuthority);
            Journal = new(source.Authority, Clock);
            Workflow = new(Journal, Clock, null, Binder, source.Authority);
        }
        public static async Task<ProviderScriptRuntimeSetup> CreateAsync(Fixture source, bool parallel, CancellationToken ct)
        {
            var provider = await TemporaryDatabase.CreateAsync("arty_241g_script_p_", ct);
            var setup = new ProviderScriptRuntimeSetup(source, provider);
            try { await setup.InitializeAsync(parallel, ct); return setup; }
            catch { await setup.DisposeAsync(); throw; }
        }
        public TenantDbContext OpenTarget() => Source.OpenTenant();
        public TenantDbContext OpenOwner() => new(_provider.Options<TenantDbContext>());
        private async Task InitializeAsync(bool parallel, CancellationToken ct)
        {
            // Both owner and Target use the full tenant migration chain. The inherited central fixture
            // has only the mapped six source/IdP/Organization/runner tables; no central-chain or deployed-runner claim.
            await using (var owner = OpenOwner()) await owner.Database.MigrateAsync(ct);
            await using (var control = Source.OpenControl())
            {
                control.Organizations.Add(new Organization { Id = Owner, Name = "Synthetic runtime Provider",
                    Slug = "runtime-provider-" + Owner.ToString("N"), IsActive = true });
                await control.SaveChangesAsync(ct);
            }
            Script = await PublishScriptAsync("provider-script-first", ct);
            if (parallel) SecondScript = await PublishScriptAsync("provider-script-second", ct);
            PublishedArtimationRecipeDescriptor recipe;
            await using (var owner = OpenOwner())
            {
                var recipes = new ArtimationRecipeTenantService(owner, Protector);
                var created = await recipes.CreateAsync(new("provider-script-runtime", ArtimationRecipeSourceTypes.Provider,
                    Owner, Owner, OwnerActor), ct);
                var nodes = new List<object>();
                if (parallel) nodes.Add(new { id = "root", type = "parallel", branches = new[] { "first", "second" }, maxDegreeOfParallelism = 2, joinNode = "join" });
                nodes.Add(ScriptNode("first", Script));
                if (parallel) nodes.Add(ScriptNode("second", SecondScript!));
                if (parallel) nodes.Add(new { id = "join", type = "join", sourceNodes = new[] { "first", "second" }, mode = "All" });
                var graph = JsonSerializer.Serialize(new { graphVersion = ArtimationWorkflowSchemaVersions.Graph,
                    entryNodeId = parallel ? "root" : "first", variables = new[] { new { name = "tenant", type = "string", required = true } },
                    outputs = Array.Empty<object>(), nodes });
                var draft = new ArtimationRecipeDraft("Provider Script runtime", null, ArtimationWorkflowSchemaVersions.Graph,
                    ArtimationRunnerTypes.Windows, "microsoft.graph", graph, ["Commercial"], ["graph.microsoft.com"]);
                var saved = await recipes.SaveDraftAsync(new(created.Id, created.ConcurrencyToken, draft, OwnerActor), ct);
                recipe = await recipes.PublishAsync(new(created.Id, saved.ConcurrencyToken, OwnerActor), ct);
            }
            var artifact = await PublishArtifactAsync(recipe, ct);
            ArtimationRunAdmissionResult admitted;
            await using (var target = OpenTarget())
            {
                var current = new ActiveSecurityContext(User, Target, Owner, null, AccessPath.ProviderDelegated,
                    AccessDesignation.Consultant, Guid.NewGuid(), new HashSet<string>
                    { ArtyPermissions.Artimation.Collection.Collect, ArtyPermissions.Artimation.Automation.View,
                      ArtyPermissions.Artimation.Connection.View, ArtyPermissions.Artifact.View,
                      ArtyPermissions.Artimation.Script.Execute, ArtyPermissions.Artimation.Script.View });
                var admissions = new ArtimationRunAdmissionService(Source.Authority,
                    new ArtimationPublishedRecipeAdmissionResolver(Source.ControlPlanes, Tenants), new ArtimationJobTenantService(Source.Authority));
                admitted = await admissions.AdmitManualAsync(target, Target, new(artifact.ArtifactDefinitionId, artifact.VersionId,
                    Source.RuntimeId, Source.RuntimeVersionId, null, "provider-script-postgres", TimeoutSeconds: 120,
                    InitialVariablesJson: JsonSerializer.Serialize(new { tenant = Target })), current, ct);
            }
            await using (var control = Source.OpenControl())
            await using (var target = OpenTarget())
            {
                var registry = new ArtimationRunnerRegistryService(control);
                var runner = await registry.RegisterOrUpdateAsync(new(Guid.NewGuid(), ArtimationRunnerTypes.Windows,
                    ArtimationRunnerScopes.Hosted, null, ["Commercial"], "runtime.acceptance",
                    ArtimationFingerprint.ComputeObject(new { Runtime = "synthetic-provider-script" }), ArtimationProtocol.CurrentVersion, 4),
                    cancellationToken: ct);
                var dispatcher = new ArtimationDispatcherTenantService(registry, new ArtimationRunnerCapacityLeaseService(control),
                    connectionAuthority: Source.Authority);
                var claimed = await dispatcher.ClaimNextAsync(target, Target, runner.RunnerInstanceId, ct)
                    ?? throw new InvalidOperationException("The published Provider Script job was not claimed.");
                await dispatcher.StartAsync(target, claimed.JobId, claimed.AttemptId, claimed.RunnerInstanceId, claimed.LeaseToken, ct);
                Lease = new(claimed.JobId, claimed.AttemptId, claimed.RunnerInstanceId, claimed.LeaseToken);
                Assert.Equal(admitted.Job.Id, Lease.JobId);
            }
            var fixedUtc = DateTimeOffset.UtcNow.AddMilliseconds(50).UtcDateTime;
            // A frozen test clock must use PostgreSQL microseconds so a valid deadline and its persisted admission instant agree exactly.
            Clock.Now = new DateTimeOffset(new DateTime(fixedUtc.Ticks - fixedUtc.Ticks % 10, DateTimeKind.Utc));
            await using (var target = OpenTarget())
            {
                var decision = await Workflow.PlanAsync(target, Target, Lease, ct);
                Assert.Equal(parallel ? 2 : 1, decision.Actions.Count);
                var requests = new List<ArtimationNativeActionRequest>();
                foreach (var action in decision.Actions)
                {
                    var receipt = await Journal.StartScheduledAsync(target, Target, Lease, action, decision.ExecutionContractFingerprint, ct);
                    Assert.Equal(ArtimationInvocationDispositions.Execute, receipt.Disposition);
                    var binding = await target.ArtimationExecutionBindings.AsNoTracking()
                        .SingleAsync(value => value.Id == admitted.Job.ExecutionBindingId, ct);
                    var state = await Source.Authority.RequireAsync(target, Target, binding.ConnectionId,
                        binding.ConnectionVersionId, binding.ConnectionFingerprint, ct);
                    requests.Add(new(receipt.InvocationId, receipt.ConcurrencyToken, binding.ExecutionId, Lease.AttemptId, Lease.RunnerInstanceId,
                        binding.ActorOrganizationId, Target, binding.AssessmentId, binding.ArtimationDefinitionId, binding.ArtimationVersionId,
                        action.ActionType, action.ActionVersion, receipt.InputsJson, action.TimeoutSeconds, action.NotAfterUtc,
                        state.Draft.ApprovedHosts, state.Draft.ApprovedFileRoots, state.Draft.ApprovedRegistryRoots));
                }
                Requests = requests;
            }
            Tenants.Opened.Clear(); Protector.UnprotectCalls = 0; Secrets.Calls = 0; RuntimeAuthority.Calls = 0;
        }
        private object ScriptNode(string id, ArtimationScriptPublishedVersionState script) => new
        {
            id, type = "action", actionType = "script.powershell", actionVersion = 1,
            scriptOwnerOrganizationId = Owner, scriptDefinitionId = script.ScriptDefinitionId,
            scriptVersionId = script.ScriptVersionId, parameters = new { TenantId = "{{variables.tenant}}" }, timeoutSeconds = 120
        };
        private async Task<ArtimationScriptPublishedVersionState> PublishScriptAsync(string key, CancellationToken ct)
        {
            await using var owner = OpenOwner();
            var scripts = new ArtimationScriptTenantService(owner, Protector);
            var created = await scripts.CreateAsync(new(key, ArtimationRecipeSourceTypes.Provider, Owner, OwnerActor), ct);
            var draft = new ArtimationScriptDraft("Governed Provider export", null, ArtimationScriptRuntimeEngines.PowerShell7,
                RuntimePrimitives.SourceText, [new("TenantId", ArtimationScriptParameterValueTypes.String, true)],
                [new("users", ArtimationScriptOutputKinds.File, true, "Users.csv", "text/csv")], [], ["powershell.core"]);
            var saved = await scripts.SaveDraftAsync(new(created.Id, created.ConcurrencyToken, draft, OwnerActor), ct);
            var validation = await scripts.ValidateDraftAsync(new(saved.Id, saved.ConcurrencyToken, OwnerActor), ct);
            Assert.True(validation.Succeeded);
            var manifest = JsonSerializer.Serialize(new { outputs = new[] { new { key = "users", kind = "file", fileName = "Users.csv",
                contentType = "text/csv", bytes = 20, sha256 = ArtimationFingerprint.ComputeObject(new { Output = "synthetic-users" }) } } });
            var test = await scripts.RecordTestSnapshotAsync(new(saved.Id, saved.ConcurrencyToken, validation.Id, Guid.NewGuid(), Target,
                Source.RuntimeId, Source.RuntimeVersionId, Source.RuntimeFingerprint, Guid.NewGuid(), ArtimationRunnerTypes.Windows,
                "runtime.acceptance", ArtimationFingerprint.ComputeObject(new { Build = "synthetic-script-test" }),
                ArtimationScriptRuntimeEngines.PowerShell7, true, manifest, null, OwnerActor), ct);
            return await scripts.PublishAsync(new(saved.Id, saved.ConcurrencyToken, validation.Id, test.Id, OwnerActor), ct);
        }
        private async Task<ArtifactDefinitionPublicationResult> PublishArtifactAsync(PublishedArtimationRecipeDescriptor recipe, CancellationToken ct)
        {
            await using var target = OpenTarget();
            var frameworkId = Guid.NewGuid(); var versionId = Guid.NewGuid(); var objectiveId = Guid.NewGuid();
            var framework = new FrameworkDefinition { Id = frameworkId, Code = "PROVIDER-RUNTIME", Name = "Runtime acceptance framework",
                Layer = Arty.Application.Frameworks.FrameworkLayers.OrganizationConfiguration, OriginOrganizationId = Target,
                CurrentPublishedVersionId = versionId, CreatedByUserId = User, CreatedAtUtc = DateTime.UtcNow };
            var version = new FrameworkVersion { Id = versionId, FrameworkId = frameworkId, VersionLabel = "1.0", Revision = "1",
                Status = Arty.Application.Frameworks.FrameworkVersionStatuses.Published, CreatedByUserId = User, PublishedByUserId = User,
                CreatedAtUtc = DateTime.UtcNow, PublishedAtUtc = DateTime.UtcNow };
            version.Nodes.Add(new FrameworkNode { LogicalNodeId = objectiveId, FrameworkVersionId = versionId, Key = "runtime-objective",
                CanonicalType = Arty.Application.Frameworks.FrameworkNodeTypes.Objective, DisplayType = "Objective", Code = "RUNTIME.1",
                Title = "Governed Script runtime evidence", IsAssessable = true, AllowNotApplicable = true });
            framework.Versions.Add(version); target.Frameworks.Add(framework); await target.SaveChangesAsync(ct);
            var actor = new DefinitionActorContext(User, Owner, "ProviderDelegated", "Consultant", Guid.NewGuid());
            var artifacts = new ArtifactDefinitionTenantService(target);
            var created = await artifacts.CreateAsync(new(Target, "provider-script-runtime", ArtifactDefinitionSourceTypes.Provider, Owner, actor), ct);
            var draft = new ArtifactDefinitionDraft("Provider Script evidence", "Synthetic runtime acceptance", "evidence",
                ArtifactRequirementLevels.Required, ArtifactCollectionMethods.Automatic, "Collect governed evidence", "{}", null, null,
                recipe.ArtimationDefinitionId, recipe.ArtimationVersionId, null, null,
                [new(frameworkId, versionId, objectiveId, ArtifactDefinitionMappingScopes.Node)], []);
            var saved = await artifacts.SaveDraftAsync(new(created.Id, created.ConcurrencyToken, draft, actor), ct);
            return await artifacts.PublishAsync(new(created.Id, saved.ConcurrencyToken, actor, Target), ct);
        }
        public async Task RetireAsync(Guid definitionId, CancellationToken ct)
        {
            await using var owner = OpenOwner();
            var definition = await owner.ArtimationScriptDefinitions.AsNoTracking().SingleAsync(value => value.Id == definitionId, ct);
            await new ArtimationScriptTenantService(owner, Protector).RetireAsync(new(definition.Id, definition.ConcurrencyToken, OwnerActor), ct);
        }
        public async Task DisableOwnerAsync(CancellationToken ct)
        {
            await using var control = Source.OpenControl();
            (await control.Organizations.SingleAsync(value => value.Id == Owner, ct)).IsActive = false;
            await control.SaveChangesAsync(ct);
        }
        public Task<Npgsql.NpgsqlConnection> OpenOwnerConnectionAsync(CancellationToken ct) => _provider.OpenAsync(ct);
        public ValueTask DisposeAsync() => _provider.DisposeAsync();
    }
    private sealed class ProviderRuntimeSecrets : ISecretReferenceResolver
    {
        public RuntimePrimitives.Gate? Gate { get; set; }
        public int Calls { get; set; }
        public async Task<string> ResolveAsync(string reference, CancellationToken cancellationToken = default)
        {
            Calls++;
            Assert.Equal("secretref:keyvault:synthetic-approval", reference);
            var gate = Gate; Gate = null;
            if (gate is not null) await gate.WaitAsync(cancellationToken);
            return RuntimePrimitives.SyntheticSecret;
        }
    }
    private sealed class CanonicalProviderRuntimeScopes(IReadOnlyDictionary<Guid, DbContextOptions<TenantDbContext>> options)
        : IArtimationConnectionRuntimeTenantScopeFactory
    {
        private int _active;
        public int ActiveScopes => Volatile.Read(ref _active);
        public bool Unavailable { get; set; }
        public ConcurrentQueue<Guid> Opened { get; } = new();
        public Task<ArtimationConnectionRuntimeTenantScope> OpenAsync(Guid targetOrganizationId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Unavailable || !options.TryGetValue(targetOrganizationId, out var selected))
                throw new ArtimationConnectionAuthorityUnavailableException();
            // No HttpContext, caller connection string or ambient organization switch is admitted.
            Opened.Enqueue(targetOrganizationId);
            var db = new TenantDbContext(selected);
            Interlocked.Increment(ref _active);
            return Task.FromResult(new ArtimationConnectionRuntimeTenantScope(db, new OwnerScope(db, () => Interlocked.Decrement(ref _active))));
        }
        private sealed class OwnerScope(TenantDbContext db, Action disposed) : IAsyncDisposable
        {
            public async ValueTask DisposeAsync()
            {
                try { await db.DisposeAsync(); }
                finally { disposed(); }
            }
        }
    }
    private sealed class ProviderMetadataGateInterceptor : DbCommandInterceptor
    {
        private RuntimePrimitives.Gate? _gate;
        private Guid _validationId;
        public void Arm(Guid validationId, RuntimePrimitives.Gate gate)
        { _validationId = validationId; _gate = gate; }
        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("artimation_script_validation_snapshots", StringComparison.Ordinal) &&
                command.Parameters.Cast<DbParameter>().Any(value => value.Value is Guid id && id == _validationId))
            {
                var gate = Interlocked.Exchange(ref _gate, null);
                if (gate is not null) await gate.WaitAsync(cancellationToken);
            }
            return result;
        }
    }
    private static async Task<string> ProviderTargetHistoryAsync(ProviderScriptRuntimeSetup f, CancellationToken ct)
    {
        await using var db = f.OpenTarget();
        var jobs = await db.ArtimationJobs.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct);
        var bindings = await db.ArtimationExecutionBindings.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct);
        var attempts = await db.ArtimationJobAttempts.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct);
        var invocations = await db.ArtimationActionInvocations.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct);
        var events = await db.ArtimationInvocationEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct);
        var nodes = await db.ArtimationJobNodeStates.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct);
        var audits = await db.ArtimationAuditEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct);
        return ArtimationFingerprint.ComputeObject(new { jobs, bindings, attempts, invocations, events, nodes, audits });
    }
    private static async Task AssertProviderPrivatePayloadNotPersistedAsync(ProviderScriptRuntimeSetup f, CancellationToken ct)
    {
        await using var target = f.OpenTarget();
        Assert.Empty(await target.ArtimationScriptDefinitions.AsNoTracking().ToArrayAsync(ct));
        Assert.Empty(await target.ArtimationEvidenceMaterializations.AsNoTracking().ToArrayAsync(ct));
        Assert.Empty(await target.ArtimationEvidenceOutputs.AsNoTracking().ToArrayAsync(ct));
        var journal = await target.ArtimationActionInvocations.AsNoTracking().ToArrayAsync(ct);
        Assert.All(journal, value => { Assert.Equal(ArtimationInvocationStates.Running, value.State); Assert.Null(value.CompletedAtUtc); Assert.Null(value.OutputsJson); });
        var audits = await target.ArtimationAuditEvents.AsNoTracking().Select(value => value.MetadataJson).ToArrayAsync(ct);
        foreach (var metadata in audits.Concat(journal.Select(value => value.InputsJson!)))
        {
            Assert.DoesNotContain(RuntimePrimitives.SourceText, metadata, StringComparison.Ordinal);
            Assert.DoesNotContain(RuntimePrimitives.SyntheticSecret, metadata, StringComparison.Ordinal);
            Assert.DoesNotContain("secretref:keyvault:synthetic-approval", metadata, StringComparison.Ordinal);
        }
        Assert.Equal(0, f.Tenants.ActiveScopes);
    }
    private static void AssertProviderDenied(ArtimationJobTenantException error, int status = 409)
    {
        Assert.Equal(status, error.StatusCode);
        Assert.Equal(status == 503 ? "artimation.script.runtime.source_authority_unavailable" :
            "artimation.script.runtime.source_authority_invalid", error.Code);
        Assert.DoesNotContain(RuntimePrimitives.SourceText, error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(RuntimePrimitives.SyntheticSecret, error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("secretref:keyvault:synthetic-approval", error.Message, StringComparison.Ordinal);
    }
}
