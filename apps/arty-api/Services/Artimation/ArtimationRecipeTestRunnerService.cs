using System.Data;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using P=Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Services.Artimation;

public sealed partial class ArtimationRecipeTestRunnerService(
    ArtimationRunnerWorkloadIdentityResolver identities,IArtimationConnectionControlPlaneScopeFactory controlPlanes,
    IArtimationConnectionRuntimeTenantScopeFactory runtimeTenants,ArtimationRunnerLeaseOperationAuthority runnerAuthority,
    IArtimationConnectionExecutionAuthority connections,ArtimationStoredActorAuthority owners,
    ArtimationRunnerRegistryService registry,ArtimationRunnerCapacityLeaseService capacity,
    IArtimationScriptContentProtector protector,Arty.Api.Services.Secrets.ISecretReferenceResolver secrets,
    Arty.Api.Services.Storage.IArtifactObjectStorageBindingSessionFactory storage)
{
    private IArtimationConnectionExecutionAuthority Connections=>connections;
    private ArtimationRunnerCapacityLeaseService Capacity=>capacity;
    private ArtimationRunnerLeaseOperationAuthority RunnerAuthority=>runnerAuthority;
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
    private static DateTime Now {get {var utc=DateTime.UtcNow;return new(utc.Ticks-utc.Ticks%10,DateTimeKind.Utc);}}
    private static ArtimationDispatchException Denied()=>new(403,"artimation.recipe.test.runner.authority_invalid","Recipe test runner authority is unavailable for this exact context.");
    private static ArtimationDispatchException Conflict()=>new(409,"artimation.recipe.test.runner.changed","Recipe test, lease or original saved context changed.");
    private static void RequireEnvelope(ArtimationRunnerWorkloadClaimPin pin,ArtimationRunnerLeaseRequest envelope)
    {
        var runner=pin.Registration;
        if(envelope.ProtocolVersion!=ArtimationProtocol.CurrentVersion||runner.ProtocolVersion!=envelope.ProtocolVersion||
            runner.ApplicationVersion!=envelope.ApplicationVersion||runner.BuildSha256!=envelope.BuildSha256)throw Denied();
    }
    private static async Task<ArtimationRecipeTestSnapshotPayload> SnapshotAsync(TenantDbContext db,ArtimationRecipeTestRun run,CancellationToken ct)
    {
        var row=await db.Set<ArtimationRecipeTestSnapshot>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==run.SnapshotId&&x.TargetOrganizationId==run.TargetOrganizationId&&x.RecipeDefinitionId==run.RecipeDefinitionId,ct)??throw Denied();
        var canonical=ArtimationFingerprint.CanonicalizeJson(row.PayloadJson);
        if(ArtimationInvocationRules.Hash(canonical)!=row.Fingerprint)throw Denied();
        var payload=JsonSerializer.Deserialize<ArtimationRecipeTestSnapshotPayload>(canonical,Json)??throw Denied();
        if(payload.SnapshotId!=run.SnapshotId||payload.TargetOrganizationId!=run.TargetOrganizationId||payload.RecipeId!=run.RecipeDefinitionId||
            payload.RequestedByUserId!=run.RequestedByUserId||payload.CreatedAtUtc!=run.CreatedAtUtc||payload.AdmittedNotAfterUtc!=run.AdmittedNotAfterUtc||
            payload.DraftFingerprint!=ArtimationFingerprint.ComputeRecipe(payload.Draft)||payload.Connection.TargetOrganizationId!=run.TargetOrganizationId)throw Denied();
        var rebuilt=ArtimationRecipeTestScopeRules.Build(payload.Draft,payload.Scope.Mode,payload.Scope.NodeId);
        if(rebuilt.Scope.Fingerprint!=payload.Scope.Fingerprint||rebuilt.Compiled.Plan.Fingerprint!=payload.Plan.Fingerprint)throw Denied();
        var runtime=payload.Runtime;
        _=ArtimationRuntimeContextRules.Restore(payload.Plan,runtime.SchedulingContractVersion,runtime.SchedulingLimitsJson,
            runtime.InitialVariablesJson,runtime.ExecutionContractFingerprint,runtime.RuntimeContextFingerprint);
        return payload;
    }
    private static IReadOnlySet<string> RequiredPermissions(ArtimationRecipeTestSnapshotPayload payload)
    {
        var permissions=new HashSet<string>([P.Validation.Test,P.Automation.View],StringComparer.Ordinal);
        foreach(var node in payload.Plan.Nodes.Where(x=>x.Type==ArtimationWorkflowNodeTypes.Action)) {
            using var config=JsonDocument.Parse(node.ConfigurationJson);
            if(!ArtimationWorkflowActionCatalog.TryGet(config.RootElement.GetProperty("actionType").GetString()!,config.RootElement.GetProperty("actionVersion").GetInt32(),out var descriptor)||descriptor is null)throw Denied();
            if(descriptor.RequiredPermission is { } required)permissions.Add(required);
            if(descriptor.ActionType=="script.powershell") {permissions.Add(P.Script.View);permissions.Add(P.Script.Execute);}
        }
        return permissions;
    }
    private static async Task RequireDraftAsync(TenantDbContext db,ArtimationRecipeTestRun run,ArtimationRecipeTestSnapshotPayload payload,CancellationToken ct)
    {
        if(db.Database.IsNpgsql())await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_definitions WHERE \"Id\"={run.RecipeDefinitionId} FOR SHARE",ct);
        var root=await db.ArtimationDefinitions.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==run.RecipeDefinitionId&&x.OwnerOrganizationId==run.TargetOrganizationId,ct)??throw Denied();
        if(root.SourceType is not ("Organization" or "Provider")||root.Status=="Retired"||root.ConcurrencyToken!=payload.RecipeConcurrencyToken)throw Conflict();
        var draft=await ArtimationRecipeTenantService.ReadTestSourceAsync(db,root,ct);
        if(ArtimationFingerprint.ComputeRecipe(draft)!=payload.DraftFingerprint)throw Conflict();
    }
    private async Task<Operation> OpenAsync(HttpContext request,Guid target,Guid testRunId,Guid attempt,
        ArtimationRunnerLeaseRequest envelope,CancellationToken ct)
    {
        if(target==Guid.Empty||testRunId==Guid.Empty||attempt==Guid.Empty||envelope.LeaseToken==Guid.Empty)throw Denied();
        var pin=await ArtimationRunnerWorkloadClaimPin.CreateAsync(request,identities,controlPlanes,ct);RequireEnvelope(pin,envelope);
        await runnerAuthority.RequireTargetScopeAsync(pin.Registration,target,ct);
        var bindingFence=await pin.AcquireAsync(ct);ArtimationConnectionRuntimeTenantScope? tenant=null;
        ArtimationConnectionAuthorityLease? connection=null;ArtimationStoredActorAuthorityLease? owner=null;IDbContextTransaction? transaction=null;
        try {
            tenant=await runtimeTenants.OpenAsync(target,ct);var db=tenant.Db;
            var selected=await db.Set<ArtimationRecipeTestRun>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==testRunId&&x.TargetOrganizationId==target,ct)??throw Denied();
            var payload=await SnapshotAsync(db,selected,ct);
            connection=await connections.AcquireAsync(db,target,payload.Connection.ConnectionId,payload.Connection.ConnectionVersionId,payload.Connection.Fingerprint,ct);
            if(db.Database.IsRelational()&&db.Database.CurrentTransaction is null)transaction=await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,ct);
            if(db.Database.IsNpgsql()) {
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_recipe_test_runs WHERE \"Id\"={testRunId} FOR UPDATE",ct);
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_connections WHERE \"Id\"={payload.Connection.ConnectionId} FOR SHARE",ct);
            }
            var run=await db.Set<ArtimationRecipeTestRun>().SingleAsync(x=>x.Id==testRunId&&x.TargetOrganizationId==target,ct);
            var claim=await db.Set<ArtimationRecipeTestClaim>().AsNoTracking().SingleOrDefaultAsync(x=>x.TestRunId==testRunId&&x.TargetOrganizationId==target,ct)??throw Denied();
            if(run.State!="Running"||run.AttemptId!=attempt||run.LeaseToken!=envelope.LeaseToken||run.RunnerInstanceId!=pin.Registration.RunnerInstanceId||
                run.LeaseExpiresAtUtc<=Now||run.AdmittedNotAfterUtc<=Now||claim.AttemptId!=attempt||claim.LeaseToken!=envelope.LeaseToken||run.TargetMachineId!=claim.TargetMachineId||
                claim.RunnerInstanceId!=pin.Registration.RunnerInstanceId||claim.WorkloadBindingId!=pin.BindingId||claim.WorkloadIdentityFingerprint!=pin.IdentityFingerprint||
                claim.Fingerprint!=ArtimationRecipeTestClaimRules.Compute(claim)||claim.ProtocolVersion!=envelope.ProtocolVersion||claim.ApplicationVersion!=envelope.ApplicationVersion||claim.BuildSha256!=envelope.BuildSha256)throw Denied();
            await RequireDraftAsync(db,run,payload,ct);
            owner=await owners.AcquireRecipeTestOwnerAsync(target,run.RequestedByUserId,RequiredPermissions(payload),connection,ct);
            var operation=new Operation(this,pin,bindingFence,tenant,connection,owner,transaction,run,claim,payload,envelope);
            await operation.RequireCurrentAsync(ct);return operation;
        }
        catch {
            if(owner is not null)await owner.DisposeAsync();if(transaction is not null)await transaction.DisposeAsync();
            if(connection is not null)await connection.DisposeAsync();if(tenant is not null)await tenant.DisposeAsync();await bindingFence.DisposeAsync();throw;
        }
    }
    private sealed class Operation(ArtimationRecipeTestRunnerService service,ArtimationRunnerWorkloadClaimPin pin,
        ArtimationRunnerWorkloadBindingFence bindingFence,ArtimationConnectionRuntimeTenantScope tenant,
        ArtimationConnectionAuthorityLease connection,ArtimationStoredActorAuthorityLease owner,IDbContextTransaction? transaction,
        ArtimationRecipeTestRun run,ArtimationRecipeTestClaim claim,ArtimationRecipeTestSnapshotPayload payload,ArtimationRunnerLeaseRequest envelope):IAsyncDisposable
    {
        internal TenantDbContext Db=>tenant.Db;
        internal ArtimationRecipeTestRun Run=>run;
        internal ArtimationConnectionRuntimeState Connection=>connection.State;
        internal ArtimationRecipeTestSnapshotPayload Payload=>payload;
        internal ArtimationRecipeTestClaim Claim=>claim;
        internal async Task RequireCurrentAsync(CancellationToken ct,bool completing=false) {
            if((!completing&&run.State!="Running")||run.LeaseExpiresAtUtc<=Now||run.AdmittedNotAfterUtc<=Now)throw Denied();
            RequireEnvelope(pin,envelope);
            if(claim.Fingerprint!=ArtimationRecipeTestClaimRules.Compute(claim)||claim.WorkloadBindingId!=pin.BindingId||claim.WorkloadIdentityFingerprint!=pin.IdentityFingerprint||
                claim.AttemptId!=run.AttemptId||claim.LeaseToken!=run.LeaseToken||claim.TargetMachineId!=run.TargetMachineId||claim.RunnerInstanceId!=run.RunnerInstanceId||
                envelope.LeaseToken!=run.LeaseToken)throw Denied();
            await service.Connections.RequireAsync(Db,run.TargetOrganizationId,payload.Connection.ConnectionId,payload.Connection.ConnectionVersionId,payload.Connection.Fingerprint,ct);
            await RequireDraftAsync(Db,run,payload,ct);
            if(!await service.Capacity.HasActiveLeaseAsync(run.RunnerInstanceId!.Value,run.TargetOrganizationId,run.Id,run.AttemptId!.Value,run.LeaseToken!.Value,ct))throw Denied();
            if(!ArtimationOrchestrationRules.IsRunnerEligible(pin.Registration,run.TargetOrganizationId,run.TargetOrganizationId,"DirectMember",payload.Plan.RunnerType,payload.Connection.CloudEnvironment,Now))throw Denied();
            await owner.RequireForCommitAsync(ct);await service.RunnerAuthority.RequireTargetScopeAsync(pin.Registration,run.TargetOrganizationId,ct);
            await pin.RequireCurrentAsync(pin.Registration,ct);
        }
        internal async Task CommitAsync(CancellationToken ct,bool completing=false) {
            await Db.SaveChangesAsync(ct);await RequireCurrentAsync(ct,completing);
            if(transaction is not null)await transaction.CommitAsync(ct);else if(connection.OwnsTenantTransaction)await connection.CommitAsync(ct);
        }
        public async ValueTask DisposeAsync() {
            try {await owner.DisposeAsync();}finally {
                try {if(transaction is not null)await transaction.DisposeAsync();}finally {
                    try {await connection.DisposeAsync();}finally {try {await tenant.DisposeAsync();}finally {await bindingFence.DisposeAsync();}}
                }
            }
        }
    }
}