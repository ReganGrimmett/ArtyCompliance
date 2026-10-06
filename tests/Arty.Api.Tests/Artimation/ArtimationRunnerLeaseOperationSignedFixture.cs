using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.Secrets;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Arty.Api.Tests.Artimation;

// These fixtures boot the complete application and its large EF models. Keep the
// signed HTTP collection exclusive so unrelated model-heavy tests cannot starve
// TestHost response completion; request timeouts and security assertions remain.
[CollectionDefinition(ArtimationRunnerSignedProgramCollection.Name, DisableParallelization = true)]
public sealed class ArtimationRunnerSignedProgramCollection
{
    public const string Name = "Artimation signed Program HTTP";
}

/// <summary>Real Program/JWT/policy/middleware/identity/source/dispatcher/journal/workflow.
/// Local adapters are static signed OIDC, fresh central/tenant InMemory scopes and trusted sealed historical binding setup.
/// Job creation and original workload claim are production; no fake human current-security context or fake source liveness.</summary>
internal sealed partial class ArtimationRunnerLeaseOperationSignedFixture : IAsyncDisposable
{
    internal ArtimationRunnerSignedAuthenticationFactory Authentication { get; } = new();
    internal WebApplicationFactory<Program> App { get; }
    internal HttpClient Client { get; }
    internal TrackingTenants Tenants { get; }
    internal TrackingControlPlanes ControlPlanes { get; } = new();
    internal SyntheticSecrets Secrets { get; } = new();
    internal ArtimationRecipeTestOutputStorage TestOutputStorage {get;private set;}=null!;
    internal ArtimationScriptPublishedVersionState? Script { get; private set; }
    internal const string ScriptText = "param([string]$TenantId)\n'Governed synthetic workload export'\n";
    internal Guid Target => Authentication.OrganizationId;
    internal Guid RunnerId { get; private set; }
    internal Guid? GrantId { get; private set; }
    internal Guid? RelationshipId { get; private set; }
    internal Guid JobId { get; private set; }
    internal Guid AttemptId { get; private set; }
    internal Guid SourceId { get; private set; }
    internal Guid WorkloadBindingId { get; private set; }
    internal string WorkloadFingerprint { get; private set; } = string.Empty;
    internal string HumanToken { get; private set; } = string.Empty;
    internal ArtimationActorContext Actor { get; private set; } = null!;
    internal ArtimationRunnerLeaseOperationEndpoints.LeaseRequest Body { get; private set; } = null!;
    private readonly DbContextOptions<TenantDbContext> _tenantOptions = new DbContextOptionsBuilder<TenantDbContext>()
        .UseInMemoryDatabase("runner-lease-program-" + Guid.NewGuid()).Options;

    private ArtimationRunnerLeaseOperationSignedFixture()
    {
        Tenants = new(Target, _tenantOptions);
        TestOutputStorage=new(Target);
        App = Authentication.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Artimation:Scripts:ContentProtection:CurrentKeyId"] = "local-operation-key",
                ["Artimation:Scripts:ContentProtection:Keys:local-operation-key"] = SyntheticSecrets.KeyReference }))
            .ConfigureServices(services =>
        {
            services.RemoveAll<Arty.Api.Services.Storage.IArtifactObjectStorageBindingSessionFactory>();
            services.AddSingleton<Arty.Api.Services.Storage.IArtifactObjectStorageBindingSessionFactory>(TestOutputStorage);
            services.RemoveAll<ISecretReferenceResolver>();
            services.AddSingleton<ISecretReferenceResolver>(Secrets);
            services.RemoveAll<IArtimationConnectionRuntimeTenantScopeFactory>();
            services.AddSingleton<IArtimationConnectionRuntimeTenantScopeFactory>(Tenants);
            services.RemoveAll<IArtimationConnectionControlPlaneScopeFactory>();
            services.AddSingleton<IArtimationConnectionControlPlaneScopeFactory>(sp => ControlPlanes.Initialize(
                new ArtimationConnectionControlPlaneScopeFactory(sp.GetRequiredService<IServiceScopeFactory>())));
        }));
        Client = App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }
    internal static async Task<ArtimationRunnerLeaseOperationSignedFixture> CreateAsync(bool legacy = false, bool legacyClaim = false, bool provider = false, bool review = false, bool script = false, bool unclaimed = false, int timeoutSeconds = 600)
    {
        var f = new ArtimationRunnerLeaseOperationSignedFixture();
        try { await f.SeedAsync(legacy, legacyClaim, provider, review, script, unclaimed, timeoutSeconds); return f; }
        catch { await f.DisposeAsync(); throw; }
    }
    internal TenantDbContext OpenTenant() => new(_tenantOptions);
    internal string Route(string suffix, Guid? target = null, Guid? job = null, Guid? attempt = null) =>
        $"/api/artimation/runner/targets/{target ?? Target:D}/jobs/{job ?? JobId:D}/attempts/{attempt ?? AttemptId:D}/{suffix}";
    internal async Task<HttpResponseMessage> PostAsync(string suffix, object? body = null, string? token = null,
        Guid? target = null, Guid? job = null, Guid? attempt = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Route(suffix, target, job, attempt))
        { Content = JsonContent.Create(body ?? Body) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token ?? Authentication.Token());
        return await Client.SendAsync(request);
    }
    internal async Task<ArtimationAdmittedAction> StartAndAdmitAsync()
    {
        using var start = await PostAsync("start"); Assert.Equal(System.Net.HttpStatusCode.OK, start.StatusCode);
        using var next = await PostAsync("invocations/next"); Assert.Equal(System.Net.HttpStatusCode.OK, next.StatusCode);
        return Assert.Single((await next.Content.ReadFromJsonAsync<ArtimationWorkflowAdmissionResult>())!.Actions);
    }
    internal object Outcome(ArtimationAdmittedAction action, bool succeeded = true, string? outputs = null,
        Guid? token = null) => new ArtimationRunnerLeaseOperationEndpoints.InvocationOutcomeRequest(Body.LeaseToken,
            Body.ProtocolVersion, Body.ApplicationVersion, Body.BuildSha256, token ?? action.Request.InvocationConcurrencyToken,
            succeeded, outputs ?? (succeeded ? "{\"result\":{\"os\":\"synthetic\"}}" : "{}"),
            succeeded ? null : "collection.failed", succeeded ? null : "Synthetic observed failure.");

    private async Task SeedAsync(bool legacy, bool legacyClaim, bool provider, bool review, bool script, bool unclaimed, int timeoutSeconds)
    {
        await Authentication.SeedAsync(); HumanToken = await Authentication.HumanTokenAsync();
        await using var scope = App.Services.CreateAsyncScope(); var services = scope.ServiceProvider;
        var central = services.GetRequiredService<ArtyDbContext>();
        var user = await central.Users.AsNoTracking().SingleAsync();
        var memberRole = (await central.OrganizationMemberships.AsNoTracking().SingleAsync()).RoleId;
        foreach (var name in new[] { ArtyPermissions.Artimation.Collection.Collect, ArtyPermissions.Artimation.Automation.View,
            ArtyPermissions.Artimation.Connection.View, ArtyPermissions.Artifact.View })
        {
            var permission = new Permission { Name = name, Module = "Artimation", Description = "Synthetic operation authority." };
            central.AddRange(permission, new RolePermission { RoleId = memberRole, PermissionId = permission.Id });
        }
        await central.SaveChangesAsync();
        Actor = new(Guid.Parse(user.Id), Target, Target, "DirectMember", null, null);
        var runner = await services.GetRequiredService<ArtimationRunnerRegistryService>().GetAsync(Authentication.RunnerId);
        Assert.NotNull(runner);
        RunnerId = Authentication.RunnerId;
        if (provider)
        {
            var actorOrganization = new Organization { Name = "Synthetic Provider Actor", Slug = "provider-" + Guid.NewGuid().ToString("N") };
            var idp = new OrganizationIdentityProvider { Organization = actorOrganization, OrganizationId = actorOrganization.Id,
                ProviderType = IdentityProviderType.MicrosoftEntra, Issuer = Authentication.Issuer, ExternalTenantId = Authentication.Tenant.ToString("D") };
            var relationship = new OrganizationRelationship { SourceOrganizationId = actorOrganization.Id, TargetOrganizationId = Target,
                RelationshipType = OrganizationRelationshipType.ProviderClient };
            var member = await central.OrganizationMemberships.AsNoTracking().SingleAsync();
            var grant = new ThirdPartyAccessGrant { UserId = user.Id, TargetOrganizationId = Target, ActorOrganizationId = actorOrganization.Id,
                OrganizationRelationshipId = relationship.Id, RoleId = member.RoleId, AccessPath = AccessPath.ProviderDelegated,
                Designation = AccessDesignation.Consultant };
            var original = await central.ArtimationRunnerWorkloadBindings.SingleAsync();
            original.IsEnabled = false; original.DisabledAtUtc = DateTime.UtcNow; original.ConcurrencyToken = Guid.NewGuid();
            central.AddRange(actorOrganization, idp, relationship, grant, new OrganizationMembership
                { UserId = user.Id, OrganizationId = actorOrganization.Id, RoleId = member.RoleId });
            await central.SaveChangesAsync();
            RunnerId = Guid.NewGuid();
            runner = await services.GetRequiredService<ArtimationRunnerRegistryService>().RegisterOrUpdateAsync(new(RunnerId,
                ArtimationRunnerTypes.Windows, ArtimationRunnerScopes.Provider, actorOrganization.Id, ["Commercial"], runner!.ApplicationVersion,
                runner.BuildSha256, runner.ProtocolVersion, runner.MaxConcurrentJobs));
            central.ArtimationRunnerWorkloadBindings.Add(new ArtimationRunnerWorkloadBinding
                { RunnerRegistrationId = runner.Id, OrganizationIdentityProviderId = idp.Id,
                    AuthorityProfileKey = ArtimationRunnerSignedAuthenticationFactory.Profile, Issuer = Authentication.Issuer,
                    TenantId = Authentication.Tenant, ServicePrincipalObjectId = Authentication.ObjectId, ApplicationId = Authentication.ApplicationId });
            await central.SaveChangesAsync();
            Actor = new(Guid.Parse(user.Id), actorOrganization.Id, Target, "ProviderDelegated", "Consultant", grant.Id);
            GrantId = grant.Id; RelationshipId = relationship.Id;
        }
        var workload = await central.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync(value => value.IsEnabled);
        WorkloadBindingId = workload.Id;
        var connections = services.GetRequiredService<IArtimationConnectionExecutionAuthority>();
        await using var tenant = OpenTenant();
        var manager = new ArtimationConnectionTenantService(tenant, connections);
        var anchor = await manager.CreateAsync(new(Target, "operation-anchor", "microsoft.graph", Actor));
        var anchorDraft = legacy
            ? new ArtimationConnectionVersionDraft("Commercial", ArtimationAuthenticationModes.None, null,
                ["graph.microsoft.com"], [], [], [], "{}")
            : new ArtimationConnectionVersionDraft("Commercial", ArtimationAuthenticationModes.ApplicationOAuth,
                "secretref:env:SYNTHETIC_RUNNER_OPERATION", ["graph.microsoft.com", Authentication.Host], [], [], [],
                JsonSerializer.Serialize(new { directoryTenantId = Authentication.Tenant, clientId = Authentication.ApplicationId }));
        var anchorVersion = await manager.PublishVersionAsync(new(anchor.Id, anchor.ConcurrencyToken, anchorDraft, Actor));
        ArtimationConnectionVersionDescriptor version = anchorVersion;
        if (!legacy)
        {
            var sourceProvider = await central.OrganizationIdentityProviders.AsNoTracking().SingleAsync(value => value.OrganizationId == Target);
            var sync = new ApplicationUserSyncSource { Id = Guid.NewGuid(), TargetOrganizationId = Target, IdentityProviderId = sourceProvider.Id,
                EnterpriseApplicationId = Authentication.ApplicationId, CurrentVersionNumber = 1 };
            SourceId = sync.Id;
            var approved = new ApplicationUserSyncSourceVersion
            {
                SourceId = sync.Id, TargetOrganizationId = Target, VersionNumber = 1, IdempotencyKey = Guid.NewGuid(),
                RequestFingerprint = ArtimationFingerprint.ComputeObject(new { Target, SourceId }), IsEnabled = true,
                ConnectionId = anchor.Id, ConnectionVersionId = anchorVersion.ConnectionVersionId, ConnectionFingerprint = anchorVersion.Fingerprint,
                DirectoryTenantId = Authentication.Tenant, AuthorityIssuer = Authentication.Issuer, ServicePrincipalId = Guid.NewGuid(),
                ApplicationName = "Approved synthetic runner source", AssignmentRequired = true, InitialRoleId = Guid.NewGuid(), InitialRoleName = "Synthetic",
                RolePermissionsFingerprint = ArtimationFingerprint.ComputeObject(Array.Empty<string>()),
                AssignmentPreviewCompletedAtUtc = DateTime.UtcNow, ApprovedByUserId = Actor.UserId!.Value,
                ActorOrganizationId = Target, AccessPath = "DirectMember", Reason = "Trusted local approval fixture."
            };
            central.AddRange(sync, approved); await central.SaveChangesAsync();
            var destination = await manager.CreateAsync(new(Target, "operation-runtime", "microsoft.graph", Actor));
            version = await services.GetRequiredService<ArtimationConnectionSourceAdmissionService>().PublishFromSourceAsync(tenant,
                new(Target, destination.Id, destination.ConcurrencyToken, sync.Id, approved.Id, Actor));
        }
        var graph = review
            ? "{\"graphVersion\":2,\"entryNodeId\":\"root\",\"nodes\":[{\"id\":\"root\",\"type\":\"attempt-group\",\"attempts\":[\"a\"],\"accept\":{\"validator\":\"expression.boolean\",\"validatorVersion\":1,\"expression\":\"outputs.last.result != null\"},\"onExhausted\":\"ManualReview\"},{\"id\":\"a\",\"type\":\"action\",\"actionType\":\"windows.system-info\",\"actionVersion\":1}]}"
            : "{\"graphVersion\":2,\"entryNodeId\":\"root\",\"nodes\":[{\"id\":\"root\",\"type\":\"action\",\"actionType\":\"windows.system-info\",\"actionVersion\":1}]}";
        if (script)
        {
            foreach (var name in new[] { ArtyPermissions.Artimation.Script.View, ArtyPermissions.Artimation.Script.Execute })
            {
                var permission = new Permission { Name = name, Module = "Artimation", Description = "Synthetic governed execution capability." };
                central.AddRange(permission, new RolePermission { RoleId = memberRole, PermissionId = permission.Id });
            }
            await central.SaveChangesAsync();
            var scriptActor = Actor with { ActorOrganizationId = Target, AccessPath = "DirectMember", Designation = null, AccessGrantId = null };
            var scripts = new ArtimationScriptTenantService(tenant, services.GetRequiredService<IArtimationScriptContentProtector>());
            var created = await scripts.CreateAsync(new("signed.governed.script", ArtimationRecipeSourceTypes.Organization, Target, scriptActor));
            var saved = await scripts.SaveDraftAsync(new(created.Id, created.ConcurrencyToken,
                new ArtimationScriptDraft("Synthetic governed workload", null, ArtimationScriptRuntimeEngines.PowerShell7, ScriptText,
                    [new("TenantId", ArtimationScriptParameterValueTypes.String, true)],
                    [new("users", ArtimationScriptOutputKinds.File, true, "Users.csv", "text/csv")], [], ["powershell.core"]), scriptActor));
            var validation = await scripts.ValidateDraftAsync(new(saved.Id, saved.ConcurrencyToken, scriptActor)); Assert.True(validation.Succeeded);
            // This test-owned successful output observation seals a real publication; no deployed PowerShell execution/storage acceptance is claimed.
            var bytes = System.Text.Encoding.UTF8.GetBytes("TenantId\nsynthetic\n");
            var manifest = JsonSerializer.Serialize(new { outputs = new[] { new { key = "users", kind = "file", fileName = "Users.csv",
                contentType = "text/csv", bytes = bytes.Length, sha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant() } } });
            var tested = await scripts.RecordTestSnapshotAsync(new(saved.Id, saved.ConcurrencyToken, validation.Id, Guid.NewGuid(), Target,
                version.ConnectionId, version.ConnectionVersionId, version.Fingerprint, RunnerId, ArtimationRunnerTypes.Windows,
                runner!.ApplicationVersion, runner.BuildSha256, ArtimationScriptRuntimeEngines.PowerShell7, true, manifest, null, scriptActor));
            Script = await scripts.PublishAsync(new(saved.Id, saved.ConcurrencyToken, validation.Id, tested.Id, scriptActor));
            graph = JsonSerializer.Serialize(new { graphVersion = 2, entryNodeId = "root", nodes = new[] { new { id = "root", type = "action",
                actionType = "script.powershell", actionVersion = 1, scriptOwnerOrganizationId = Target, scriptDefinitionId = Script.ScriptDefinitionId,
                scriptVersionId = Script.ScriptVersionId, parameters = new { TenantId = Target.ToString("D") } } } });
        }
        var compiled = ArtimationWorkflowCompiler.CompileForPublication(2, graph, ArtimationRunnerTypes.Windows, "microsoft.graph");
        var plan = ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(compiled.Plan, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        var binding = new ArtimationExecutionBinding
        {
            ExecutionId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(), RequestedByUserId = Actor.UserId,
            ActorOrganizationId = Actor.ActorOrganizationId, TargetOrganizationId = Target, AccessPath = Actor.AccessPath,
            Designation = Actor.Designation, AccessGrantId = Actor.AccessGrantId,
            ArtifactDefinitionId = Guid.NewGuid(), ArtifactDefinitionVersionId = Guid.NewGuid(),
            ArtifactDefinitionFingerprint = ArtimationFingerprint.ComputeObject(new { Artifact = "trusted-history" }),
            ArtifactMappingFingerprint = ArtimationFingerprint.ComputeObject(new { Mapping = "trusted-history" }),
            ArtimationDefinitionId = Guid.NewGuid(), ArtimationVersionId = Guid.NewGuid(),
            RecipeSourceType = ArtimationRecipeSourceTypes.Organization, RecipeOwnerOrganizationId = Target,
            RecipeFingerprint = ArtimationFingerprint.ComputeObject(new { Recipe = "trusted-history" }),
            ExecutablePlanSchemaVersion = compiled.Plan.PlanSchemaVersion, ExecutablePlanJson = plan,
            ExecutablePlanFingerprint = compiled.Plan.Fingerprint, WorkflowCompatibilityMode = compiled.Plan.CompatibilityMode,
            RunnerType = ArtimationRunnerTypes.Windows, ServiceType = "microsoft.graph", ConnectionId = version.ConnectionId,
            ConnectionVersionId = version.ConnectionVersionId, ConnectionFingerprint = version.Fingerprint, CloudEnvironment = "Commercial",
            DestinationProfileFingerprint = ArtimationFingerprint.ComputeObject(new { Destination = "trusted-history" })
        };
        binding.BindingFingerprint = ArtimationExecutionBindingFingerprint.Compute(binding);
        tenant.ArtimationExecutionBindings.Add(binding); await tenant.SaveChangesAsync(); tenant.ChangeTracker.Clear();
        var job = await services.GetRequiredService<ArtimationJobTenantService>().CreateAsync(tenant, Target,
            new(binding.Id, "signed-runner-operation", 2, 5, timeoutSeconds, Actor));
        JobId = job.Id; tenant.ChangeTracker.Clear(); central.ChangeTracker.Clear();
        var request = new DefaultHttpContext(); ArtimationRunnerPrincipalValidator.BindRequest(request,
            new(ArtimationRunnerSignedAuthenticationFactory.Profile, Authentication.Issuer, Authentication.Tenant,
                Authentication.ObjectId, Authentication.ApplicationId));
        var pin = await ArtimationRunnerWorkloadClaimPin.CreateAsync(request,
            services.GetRequiredService<ArtimationRunnerWorkloadIdentityResolver>(),
            services.GetRequiredService<IArtimationConnectionControlPlaneScopeFactory>());
        WorkloadFingerprint = pin.IdentityFingerprint;
        if (unclaimed)
        {
            Body = new(Guid.Empty, ArtimationProtocol.CurrentVersion, runner!.ApplicationVersion, runner.BuildSha256);
            Tenants.RequestedTargets.Clear();
            return;
        }
        var dispatcher = services.GetRequiredService<ArtimationDispatcherTenantService>();
        var lease = legacyClaim ? await dispatcher.ClaimNextAsync(tenant, Target, Authentication.RunnerId)
            : await dispatcher.ClaimNextForWorkloadAsync(tenant, Target, pin);
        Assert.NotNull(lease); AttemptId = lease!.AttemptId;
        Body = new(lease.LeaseToken, ArtimationProtocol.CurrentVersion, runner!.ApplicationVersion, runner.BuildSha256);
        Tenants.RequestedTargets.Clear();
    }

    internal async Task<ArtimationInvocationReceipt> PersistFailedObservationWithoutReviewAsync(ArtimationAdmittedAction action)
    {
        await using var services = App.Services.CreateAsyncScope(); await using var db = OpenTenant();
        return await services.ServiceProvider.GetRequiredService<ArtimationInvocationJournalTenantService>().CompleteAsync(db, Target,
            new(JobId, AttemptId, RunnerId, Body.LeaseToken),
            new(action.Request.InvocationId, action.Request.InvocationConcurrencyToken, false, "{}", "collection.failed", "Synthetic observed failure."));
    }
    internal async Task DisableWorkloadAsync()
    {
        await using var scope = App.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
        var row = await db.ArtimationRunnerWorkloadBindings.SingleAsync(value => value.Id == WorkloadBindingId);
        row.IsEnabled = false; row.DisabledAtUtc = DateTime.UtcNow; row.ConcurrencyToken = Guid.NewGuid(); await db.SaveChangesAsync();
    }
    internal async Task RetireScriptAsync()
    {
        Assert.NotNull(Script); await using var services = App.Services.CreateAsyncScope(); await using var tenant = OpenTenant();
        var definition = await tenant.ArtimationScriptDefinitions.AsNoTracking().SingleAsync(value => value.Id == Script.ScriptDefinitionId);
        await new ArtimationScriptTenantService(tenant, services.ServiceProvider.GetRequiredService<IArtimationScriptContentProtector>()).RetireAsync(
            new(definition.Id, definition.ConcurrencyToken, Actor with { ActorOrganizationId = Target, AccessPath = "DirectMember", Designation = null, AccessGrantId = null }));
    }
    internal async Task RevokeSourceAsync()
    {
        await using var scope = App.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
        var row = await db.ApplicationUserSyncSources.SingleAsync(value => value.Id == SourceId);
        row.ConcurrencyToken = Guid.NewGuid(); await db.SaveChangesAsync();
    }
    internal async Task<string> SnapshotAsync()
    {
        await using var tenant = OpenTenant();
        return ArtimationFingerprint.ComputeObject(new
        {
            Jobs = await tenant.ArtimationJobs.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(),
            Attempts = await tenant.ArtimationJobAttempts.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(),
            Invocations = await tenant.ArtimationActionInvocations.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(),
            Events = await tenant.ArtimationInvocationEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(),
            Transitions = await tenant.ArtimationJobTransitions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(),
            Reviews = await tenant.ArtimationHumanReviewRequests.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(),
            ReviewDecisions = await tenant.ArtimationHumanReviewDecisions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync()
        });
    }
    public async ValueTask DisposeAsync()
    { Client.Dispose(); await App.DisposeAsync(); await Authentication.DisposeAsync(); }
    internal sealed class SyntheticSecrets : ISecretReferenceResolver
    {
        internal const string KeyReference = "secretref:env:SYNTHETIC_RUNNER_OPERATION_AES";
        internal const string Credential = "synthetic-private-runner-operation-credential";
        internal int CredentialCalls { get; private set; }
        internal Func<Task>? CredentialHook { get; set; }
        private int _hookConsumed;
        public async Task<string> ResolveAsync(string reference, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            if (reference == KeyReference) return Convert.ToBase64String(Enumerable.Range(1, 32).Select(value => (byte)value).ToArray());
            Assert.Equal("secretref:env:SYNTHETIC_RUNNER_OPERATION", reference); CredentialCalls++;
            if (CredentialHook is not null && Interlocked.Exchange(ref _hookConsumed, 1) == 0) await CredentialHook();
            return Credential;
        }
    }
    internal sealed class TrackingControlPlanes : IArtimationConnectionControlPlaneScopeFactory
    {
        private IArtimationConnectionControlPlaneScopeFactory _inner = null!;
        private Func<bool>? _ready;
        private Func<Task>? _beforeOpen;
        private int _consumed;
        internal int HookCalls { get; private set; }
        internal TrackingControlPlanes Initialize(IArtimationConnectionControlPlaneScopeFactory inner) { _inner = inner; return this; }
        internal void Arm(Func<bool> ready, Func<Task> beforeOpen)
        { _ready = ready; _beforeOpen = beforeOpen; _consumed = 0; HookCalls = 0; }
        public async Task<ArtimationConnectionControlPlaneScope> OpenAsync(CancellationToken ct = default)
        {
            var opened = await _inner.OpenAsync(ct);
            try
            {
                if (_ready?.Invoke() == true && Interlocked.Exchange(ref _consumed, 1) == 0)
                { HookCalls++; await _beforeOpen!(); }
                return opened;
            }
            catch { await opened.DisposeAsync(); throw; }
        }
    }
    internal sealed class TrackingTenants(Guid target, DbContextOptions<TenantDbContext> options) : IArtimationConnectionRuntimeTenantScopeFactory
    {
        internal List<Guid> RequestedTargets { get; } = [];
        internal List<TenantDbContext> Created { get; } = [];
        internal bool HasStagedReview => Created.Any(db =>
        {
            try { return db.ChangeTracker.Entries<Arty.Api.Data.Tenant.Entities.ArtimationHumanReviewRequest>().Any(value => value.State == EntityState.Added); }
            catch (ObjectDisposedException) { return false; }
        });
        internal Func<Task>? BeforeOpen { get; set; }
        private int _hookConsumed;
        public async Task<ArtimationConnectionRuntimeTenantScope> OpenAsync(Guid targetOrganizationId, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested(); RequestedTargets.Add(targetOrganizationId);
            if (targetOrganizationId != target) throw new InvalidOperationException("Canonical test Target authority mismatch.");
            if (BeforeOpen is not null && Interlocked.Exchange(ref _hookConsumed, 1) == 0) await BeforeOpen();
            var db = new TenantDbContext(options); Created.Add(db); return new ArtimationConnectionRuntimeTenantScope(db, db);
        }
    }
}