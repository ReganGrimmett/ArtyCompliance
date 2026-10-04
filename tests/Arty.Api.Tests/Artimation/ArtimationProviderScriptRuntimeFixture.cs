using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data;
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
using Microsoft.EntityFrameworkCore.Infrastructure;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

internal sealed class ArtimationProviderScriptRuntimeFixture : IAsyncDisposable
{
    internal ArtimationManualAdmissionFixture Manual { get; }
    internal TenantDbContext Db => Manual.Db;
    internal TenantDbContext OwnerDb => Manual.RecipeDb;
    internal Guid Target => Manual.Target;
    internal Guid Owner => Manual.Owner;
    internal TenantScopes Tenants { get; }
    internal ContentProtector Protector { get; } = new();
    internal Secrets SecretResolver { get; } = new();
    internal Guard Authority { get; }
    internal ArtimationPublishedScriptRuntimeSourceResolver Resolver { get; }
    internal ArtimationPowerShellRuntimeBinder Binder { get; }
    internal FixedClock Clock { get; } = new();
    internal ArtimationInvocationJournalTenantService Journal { get; }
    internal ArtimationWorkflowExecutionTenantService Workflow { get; }
    internal ArtimationInvocationLease Lease { get; private set; } = null!;
    internal ArtimationNativeActionRequest Request { get; private set; } = null!;
    internal ArtimationScriptPublishedVersionState Script { get; private set; } = null!;
    internal ArtimationScriptPublishedVersionState? SecondScript { get; private set; }
    internal ArtimationConnectionVersionDescriptor Connection { get; private set; } = null!;
    internal PublishedArtimationRecipeDescriptor Recipe { get; private set; } = null!;
    internal const string SourceText = "param([string]$TenantId)\n'Governed synthetic export'\n";
    internal const string SyntheticSecret = "synthetic-runtime-credential-sentinel";

    private ArtimationProviderScriptRuntimeFixture(ArtimationManualAdmissionFixture manual)
    {
        Manual = manual;
        Tenants = new(new Dictionary<Guid, DbContextOptions<TenantDbContext>>
        {
            [manual.Target] = (DbContextOptions<TenantDbContext>)manual.Db.GetService<IDbContextOptions>(),
            [manual.Owner] = (DbContextOptions<TenantDbContext>)manual.RecipeDb.GetService<IDbContextOptions>()
        });
        Authority = new(manual.Source.Authority);
        Resolver = new(manual.Source.Control, Tenants, Protector, Authority, Clock);
        Binder = new(Resolver, SecretResolver, Authority);
        Journal = new(Authority, Clock);
        Workflow = new(Journal, Clock, null, Binder, Authority);
    }

    internal static async Task<ArtimationProviderScriptRuntimeFixture> CreateAsync(bool provider = true,
        bool delegatedActor = false, bool pendingRequest = true, bool parallel = false)
    {
        var f = new ArtimationProviderScriptRuntimeFixture(await ArtimationManualAdmissionFixture.CreateAsync(provider));
        try
        {
            // Publish a real new approved anchor/source so the Target Connection has governed network-only policy.
            var connections = f.Manual.Source.Connections();
            var anchor = await connections.GetAsync(f.Target, f.Manual.Source.Anchor.Id, f.Manual.Source.Actor);
            var anchorVersion = await connections.PublishVersionAsync(new(anchor.Id, anchor.ConcurrencyToken,
                f.Manual.Source.AnchorDraft with { ApprovedFileRoots = [], ApprovedRegistryRoots = [] }, f.Manual.Source.Actor));
            var sourceVersionId = Guid.NewGuid();
            await using (var central = f.Manual.Source.OpenControl())
            {
                var source = await central.ApplicationUserSyncSources.SingleAsync(value => value.Id == f.Manual.Source.SourceId);
                var version = f.Manual.Source.NewSourceVersion(source.Id, sourceVersionId, 2);
                version.ConnectionVersionId = anchorVersion.ConnectionVersionId;
                version.ConnectionFingerprint = anchorVersion.Fingerprint;
                central.ApplicationUserSyncSourceVersions.Add(version);
                source.CurrentVersionNumber = 2;
                source.ConcurrencyToken = Guid.NewGuid();
                await central.SaveChangesAsync();
            }
            var destination = await connections.GetAsync(f.Target, f.Manual.Source.Destination.Id, f.Manual.Source.Actor);
            f.Connection = await f.Manual.Source.Admissions.PublishFromSourceAsync(f.Db, new(f.Target, destination.Id,
                destination.ConcurrencyToken, f.Manual.Source.SourceId, sourceVersionId, f.Manual.Source.Actor));
            f.Script = await f.PublishScriptAsync("runtime-first", provider);
            if (parallel) f.SecondScript = await f.PublishScriptAsync("runtime-second", provider);
            var recipes = new ArtimationRecipeTenantService(f.OwnerDb, f.Protector);
            var definition = await recipes.CreateAsync(new("runtime.script", provider ? ArtimationRecipeSourceTypes.Provider :
                ArtimationRecipeSourceTypes.Organization, f.Owner, f.Owner, f.Manual.RecipeActor));
            var nodes = new List<object>();
            if (parallel) nodes.Add(new { id = "root", type = "parallel", branches = new[] { "first", "second" }, maxDegreeOfParallelism = 2, joinNode = "join" });
            nodes.Add(f.ScriptNode("first", f.Script));
            if (parallel) nodes.Add(f.ScriptNode("second", f.SecondScript!));
            if (parallel) nodes.Add(new { id = "join", type = "join", sourceNodes = new[] { "first", "second" }, mode = "All" });
            var graph = JsonSerializer.Serialize(new { graphVersion = ArtimationWorkflowSchemaVersions.Graph,
                entryNodeId = parallel ? "root" : "first", variables = new[] { new { name = "tenant", type = "string", required = true } },
                outputs = Array.Empty<object>(), nodes });
            var draft = new ArtimationRecipeDraft("Published runtime Script evidence", null, ArtimationWorkflowSchemaVersions.Graph,
                ArtimationRunnerTypes.Windows, "microsoft.graph", graph, ["Commercial"], ["graph.microsoft.com"]);
            var saved = await recipes.SaveDraftAsync(new(definition.Id, definition.ConcurrencyToken, draft, f.Manual.RecipeActor));
            f.Recipe = await recipes.PublishAsync(new(definition.Id, saved.ConcurrencyToken, f.Manual.RecipeActor));
            var artifacts = new ArtifactDefinitionTenantService(f.Db);
            var artifactActor = new DefinitionActorContext(f.Manual.Current.UserId, f.Owner, provider ? "ProviderDelegated" : "DirectMember",
                provider ? "Consultant" : null, provider ? Guid.NewGuid() : null);
            var artifact = await artifacts.CreateAsync(new(f.Target, "runtime.script", provider ? ArtifactDefinitionSourceTypes.Provider :
                ArtifactDefinitionSourceTypes.Customer, f.Owner, artifactActor));
            var baseline = await f.Db.Set<ArtifactDefinitionVersion>().AsNoTracking().Include(value => value.FrameworkMappings)
                .Include(value => value.Relationships).SingleAsync(value => value.Id == f.Manual.Artifact.VersionId);
            var rule = await f.Db.Set<ArtifactDefinitionApplicabilityRule>().AsNoTracking()
                .SingleAsync(value => value.ArtifactDefinitionVersionId == baseline.Id);
            var artifactDraft = new ArtifactDefinitionDraft("Script evidence", baseline.Description, baseline.ArtifactType,
                baseline.RequirementLevel, ArtifactCollectionMethods.Automatic, baseline.CollectionInstructions,
                baseline.ExpectedEvidenceMetadataJson, baseline.CustomFieldSchemaRegistryId, baseline.CustomFieldSchemaVersionNumber,
                f.Recipe.ArtimationDefinitionId, f.Recipe.ArtimationVersionId, baseline.EffectiveFromUtc, baseline.EffectiveToUtc,
                baseline.FrameworkMappings.Select(value => new ArtifactDefinitionFrameworkMappingInput(value.FrameworkId,
                    value.FrameworkVersionId, value.LogicalNodeId, value.MappingScope)).ToArray(),
                baseline.Relationships.Select(value => new ArtifactDefinitionRelationshipInput(value.RelationshipType,
                    value.TargetId, value.ReferenceMode, value.TargetVersionId, value.LogicalNodeId)).ToArray(),
                new ArtifactApplicabilityDraft(rule.TechnologyMode, [], rule.ServiceAgreementMode, []));
            var artifactSaved = await artifacts.SaveDraftAsync(new(artifact.Id, artifact.ConcurrencyToken, artifactDraft, artifactActor));
            var publishedArtifact = await artifacts.PublishAsync(new(artifact.Id, artifactSaved.ConcurrencyToken, artifactActor, f.Target));
            f.Db.ChangeTracker.Clear(); f.OwnerDb.ChangeTracker.Clear();
            var permissions = new HashSet<string>(f.Manual.Current.Permissions, StringComparer.Ordinal) { P.Script.Execute, P.Script.View };
            var current = f.Manual.Current with { Permissions = permissions };
            if (delegatedActor) current = current with { ActorOrganizationId = f.Owner, AccessPath = AccessPath.ProviderDelegated,
                Designation = AccessDesignation.Consultant, AccessGrantId = Guid.NewGuid() };
            var admitted = await f.Manual.Service.AdmitManualAsync(f.Db, f.Target, new(publishedArtifact.ArtifactDefinitionId,
                publishedArtifact.VersionId, f.Connection.ConnectionId, f.Connection.ConnectionVersionId, null,
                "provider-script-runtime", TimeoutSeconds: 120, InitialVariablesJson: JsonSerializer.Serialize(new { tenant = f.Target })), current);
            await using (var central = f.Manual.Source.OpenControl())
            {
                var registry = new ArtimationRunnerRegistryService(central);
                var runner = await registry.RegisterOrUpdateAsync(new(Guid.NewGuid(), ArtimationRunnerTypes.Windows,
                    ArtimationRunnerScopes.Hosted, null, ["Commercial"], "1.0.0", Hash("runtime-runner"), 1, 4));
                var dispatcher = new ArtimationDispatcherTenantService(registry, new ArtimationRunnerCapacityLeaseService(central), connectionAuthority: f.Manual.Source.Authority);
                var claim = await dispatcher.ClaimNextAsync(f.Db, f.Target, runner.RunnerInstanceId)
                    ?? throw new InvalidOperationException("The genuine runtime job was not claimed.");
                await dispatcher.StartAsync(f.Db, claim.JobId, claim.AttemptId, claim.RunnerInstanceId, claim.LeaseToken);
                f.Lease = new(claim.JobId, claim.AttemptId, claim.RunnerInstanceId, claim.LeaseToken);
            }
            f.Clock.Now = DateTimeOffset.UtcNow.AddMilliseconds(50);
            Assert.Equal(admitted.Job.Id, f.Lease.JobId);
            if (pendingRequest) f.Request = await f.StartPendingAsync();
            f.Tenants.Opened.Clear(); f.Protector.UnprotectCalls = 0; f.SecretResolver.Calls = 0; f.Authority.Calls = 0;
            return f;
        }
        catch { await f.DisposeAsync(); throw; }
    }

    private object ScriptNode(string id, ArtimationScriptPublishedVersionState script) => new
    {
        id, type = "action", actionType = "script.powershell", actionVersion = 1,
        scriptOwnerOrganizationId = Owner, scriptDefinitionId = script.ScriptDefinitionId,
        scriptVersionId = script.ScriptVersionId, parameters = new { TenantId = "{{variables.tenant}}" }, timeoutSeconds = 120
    };

    internal async Task<ArtimationNativeActionRequest> StartPendingAsync(int index = 0)
    {
        var decision = await Workflow.PlanAsync(Db, Target, Lease);
        var scheduled = decision.Actions[index];
        var receipt = await Journal.StartScheduledAsync(Db, Target, Lease, scheduled, decision.ExecutionContractFingerprint);
        Assert.Equal(ArtimationInvocationDispositions.Execute, receipt.Disposition);
        var executionId = await Db.ArtimationJobs.AsNoTracking().Where(job => job.Id == Lease.JobId).Select(job => job.ExecutionId).SingleAsync();
        var binding = await Db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(value => value.ExecutionId == executionId);
        var state = await Manual.Source.Authority.RequireAsync(Db, Target, binding.ConnectionId, binding.ConnectionVersionId, binding.ConnectionFingerprint);
        return new(receipt.InvocationId, receipt.ConcurrencyToken, binding.ExecutionId, Lease.AttemptId, Lease.RunnerInstanceId,
            binding.ActorOrganizationId, Target, binding.AssessmentId, binding.ArtimationDefinitionId, binding.ArtimationVersionId,
            scheduled.ActionType, scheduled.ActionVersion, receipt.InputsJson, scheduled.TimeoutSeconds, scheduled.NotAfterUtc,
            state.Draft.ApprovedHosts, state.Draft.ApprovedFileRoots, state.Draft.ApprovedRegistryRoots);
    }

    internal async Task<ArtimationScriptPublishedVersionState> PublishScriptAsync(string key, bool provider = true)
    {
        var scripts = new ArtimationScriptTenantService(OwnerDb, Protector);
        var definition = await scripts.CreateAsync(new(key, provider ? ArtimationRecipeSourceTypes.Provider :
            ArtimationRecipeSourceTypes.Organization, Owner, Manual.RecipeActor));
        var draft = new ArtimationScriptDraft("Governed export " + key, null, ArtimationScriptRuntimeEngines.PowerShell7, SourceText,
            [new("TenantId", ArtimationScriptParameterValueTypes.String, true)],
            [new("users", ArtimationScriptOutputKinds.File, true, "Users.csv", "text/csv")], [], ["powershell.core"]);
        var saved = await scripts.SaveDraftAsync(new(definition.Id, definition.ConcurrencyToken, draft, Manual.RecipeActor));
        var validation = await scripts.ValidateDraftAsync(new(saved.Id, saved.ConcurrencyToken, Manual.RecipeActor));
        Assert.True(validation.Succeeded);
        var bytes = Encoding.UTF8.GetBytes("TenantId\nsynthetic\n");
        var manifest = JsonSerializer.Serialize(new { outputs = new[] { new { key = "users", kind = "file", fileName = "Users.csv",
            contentType = "text/csv", bytes = bytes.Length, sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant() } } });
        var test = await scripts.RecordTestSnapshotAsync(new(saved.Id, saved.ConcurrencyToken, validation.Id, Guid.NewGuid(), Target,
            Connection.ConnectionId, Connection.ConnectionVersionId, Connection.Fingerprint, Guid.NewGuid(), ArtimationRunnerTypes.Windows,
            "1.0.0", Hash("script-test-runner"), ArtimationScriptRuntimeEngines.PowerShell7, true, manifest, null, Manual.RecipeActor));
        return await scripts.PublishAsync(new(saved.Id, saved.ConcurrencyToken, validation.Id, test.Id, Manual.RecipeActor));
    }

    internal async Task RetireScriptAsync(Guid? definition = null)
    {
        OwnerDb.ChangeTracker.Clear();
        var row = await OwnerDb.ArtimationScriptDefinitions.AsNoTracking().SingleAsync(value => value.Id == (definition ?? Script.ScriptDefinitionId));
        await new ArtimationScriptTenantService(OwnerDb, Protector).RetireAsync(new(row.Id, row.ConcurrencyToken, Manual.RecipeActor));
    }
    internal async Task DisableOwnerAsync()
    {
        await using var db = Manual.Source.OpenControl();
        (await db.Organizations.SingleAsync(value => value.Id == Owner)).IsActive = false;
        await db.SaveChangesAsync();
    }
    internal TenantDbContext OpenOwner() => Tenants.New(Owner);
    internal static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    public ValueTask DisposeAsync() => Manual.DisposeAsync();

    internal sealed class FixedClock : TimeProvider
    {
        internal DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }
    internal sealed class Gate
    {
        internal TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal async Task WaitAsync(CancellationToken cancellationToken)
        {
            Entered.TrySetResult(true);
            await Release.Task.WaitAsync(cancellationToken);
        }
    }
    internal sealed class ContentProtector : IArtimationScriptContentProtector
    {
        internal Gate? Gate { get; set; }
        internal int UnprotectCalls { get; set; }
        public Task<ArtimationProtectedScriptContent> ProtectAsync(Guid ownerOrganizationId, Guid scriptDefinitionId, string purpose,
            string plaintext, CancellationToken cancellationToken = default) => Task.FromResult(new ArtimationProtectedScriptContent(
                Convert.ToBase64String(Encoding.UTF8.GetBytes(plaintext)), "runtime-test-key", ArtimationScriptContentProtectionAlgorithms.Aes256Gcm));
        public async Task<string> UnprotectAsync(Guid ownerOrganizationId, Guid scriptDefinitionId, string purpose, string ciphertext,
            string keyId, string algorithm, CancellationToken cancellationToken = default)
        {
            UnprotectCalls++;
            var gate = Gate; Gate = null;
            if (gate is not null) await gate.WaitAsync(cancellationToken);
            return Encoding.UTF8.GetString(Convert.FromBase64String(ciphertext));
        }
    }
    internal sealed class Secrets : ISecretReferenceResolver
    {
        internal Gate? Gate { get; set; }
        internal int Calls { get; set; }
        public async Task<string> ResolveAsync(string reference, CancellationToken cancellationToken = default)
        {
            Calls++;
            Assert.Equal(ArtimationApprovedSourceFixture.Credential, reference);
            var gate = Gate; Gate = null;
            if (gate is not null) await gate.WaitAsync(cancellationToken);
            return SyntheticSecret;
        }
    }
    internal sealed class TenantScopes(IReadOnlyDictionary<Guid, DbContextOptions<TenantDbContext>> options)
        : IArtimationConnectionRuntimeTenantScopeFactory
    {
        internal ConcurrentQueue<Guid> Opened { get; } = new();
        internal bool Unavailable { get; set; }
        internal TenantDbContext New(Guid owner) => new(options[owner]);
        public Task<ArtimationConnectionRuntimeTenantScope> OpenAsync(Guid targetOrganizationId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Unavailable || !options.ContainsKey(targetOrganizationId)) throw new ArtimationConnectionAuthorityUnavailableException();
            Opened.Enqueue(targetOrganizationId);
            var db = New(targetOrganizationId);
            return Task.FromResult(new ArtimationConnectionRuntimeTenantScope(db, db));
        }
    }
    internal sealed class Guard(IArtimationConnectionExecutionAuthority inner) : IArtimationConnectionExecutionAuthority
    {
        internal int Calls { get; set; }
        internal int GateOnCall { get; set; }
        internal Gate? Gate { get; set; }
        public async Task<ArtimationConnectionRuntimeState> RequireAsync(TenantDbContext db, Guid targetOrganizationId, Guid connectionId,
            Guid connectionVersionId, string? expectedFingerprint = null, CancellationToken cancellationToken = default)
        {
            var state = await inner.RequireAsync(db, targetOrganizationId, connectionId, connectionVersionId, expectedFingerprint, cancellationToken);
            Calls++;
            if (Gate is not null && Calls == GateOnCall) { var gate = Gate; Gate = null; await gate.WaitAsync(cancellationToken); }
            return state;
        }
        public Task<ArtimationConnectionAuthorityLease> AcquireAsync(TenantDbContext db, Guid targetOrganizationId, Guid connectionId,
            Guid connectionVersionId, string? expectedFingerprint = null, CancellationToken cancellationToken = default) =>
            inner.AcquireAsync(db, targetOrganizationId, connectionId, connectionVersionId, expectedFingerprint, cancellationToken);
        public Task<ArtimationConnectionRuntimeState> ReloadAsync(Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
            string? expectedFingerprint = null, CancellationToken cancellationToken = default) =>
            inner.ReloadAsync(targetOrganizationId, connectionId, connectionVersionId, expectedFingerprint, cancellationToken);
    }
}