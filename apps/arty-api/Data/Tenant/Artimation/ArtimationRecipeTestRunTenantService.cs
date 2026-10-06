using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using P = Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationRecipeTestRunTenantService(TenantDbContext db, IArtimationConnectionExecutionAuthority connections,
    IArtimationScriptContentProtector? protector = null, TimeProvider? clock = null)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private DateTime Now { get { var instant=(clock ?? TimeProvider.System).GetUtcNow().UtcDateTime;return new(instant.Ticks-instant.Ticks%10,DateTimeKind.Utc); } }
    public Task<ArtimationRecipeTestRunState> QueueAsync(Guid owner, Guid recipe, QueueArtimationRecipeTestRequest request,
        ActiveSecurityContext current, CancellationToken ct = default) => QueueCoreAsync(owner,recipe,request,current,null,ct);
    private sealed record ArtifactTestAdmission(Guid ArtifactId, Guid ConfigurationToken);
    private async Task<ArtimationRecipeTestRunState> QueueCoreAsync(Guid owner, Guid recipe, QueueArtimationRecipeTestRequest request,
        ActiveSecurityContext current, ArtifactTestAdmission? artifact, CancellationToken ct)
    {
        var actor=ArtimationRecipeWorkspaceAuthority.RequireOwner(current,owner,P.Validation.Test);
        if(request.RequestId==Guid.Empty||request.ConnectionId==Guid.Empty||request.ConnectionVersionId==Guid.Empty||request.TimeoutSeconds is <1 or >600)throw Invalid();
        var variables=ArtimationGovernanceRules.NormalizeGovernedJsonObject(request.InitialVariablesJson,"artimation.recipe.test_variables.invalid");
        var requestFingerprint=ArtimationFingerprint.ComputeObject(new{owner,recipe,actor.UserId,request.RequestId,request.ExpectedConcurrencyToken,request.Mode,request.NodeId,request.ConnectionId,request.ConnectionVersionId,variables,request.TimeoutSeconds});
        var existing=await db.Set<ArtimationRecipeTestRun>().AsNoTracking().SingleOrDefaultAsync(x=>x.TargetOrganizationId==owner&&x.RequestId==request.RequestId,ct);
        if(existing is not null) {
            if(existing.RecipeDefinitionId!=recipe||existing.RequestedByUserId!=current.UserId||existing.RequestFingerprint!=requestFingerprint)throw new ArtimationConcurrencyException("Recipe test request changed.");
            return await StateAsync(existing,ct);
        }
        var recipes=new ArtimationRecipeTenantService(db,protector);
        var detail=await recipes.GetWorkspaceAsync(owner,recipe,actor,ct);
        if(detail.Recipe.State.ConcurrencyToken!=request.ExpectedConcurrencyToken)throw new ArtimationConcurrencyException("Saved Recipe draft changed.");
        var sourceRoot=await db.ArtimationDefinitions.AsNoTracking().SingleAsync(x=>x.Id==recipe&&x.OwnerOrganizationId==owner,ct);
        var draft=await ArtimationRecipeTenantService.ReadTestSourceAsync(db,sourceRoot,ct);
        _=await recipes.PrepareWorkspaceTestPlanAsync(owner,recipe,request.ExpectedConcurrencyToken,request.Mode,request.NodeId,actor,ct);
        var scoped=ArtimationRecipeTestScopeRules.Build(draft,request.Mode,request.NodeId);
        foreach(var node in scoped.Compiled.Plan.Nodes.Where(x=>x.Type==ArtimationWorkflowNodeTypes.Action)) {
            using var config=JsonDocument.Parse(node.ConfigurationJson);
            if(!ArtimationWorkflowActionCatalog.TryGet(config.RootElement.GetProperty("actionType").GetString()!,config.RootElement.GetProperty("actionVersion").GetInt32(),out var descriptor)||descriptor is null||
                descriptor.RequiredPermission is { } required&&!current.HasPermission(required))throw new UnauthorizedAccessException();
        }
        var runtime=ArtimationRuntimeContextRules.Pin(scoped.Compiled.Plan,variables,new(MaximumExecutionSeconds:request.TimeoutSeconds));
        await using var authority=await connections.AcquireAsync(db,owner,request.ConnectionId,request.ConnectionVersionId,null,ct);
        IDbContextTransaction? transaction=null;
        try {
            if(db.Database.IsRelational()&&db.Database.CurrentTransaction is null)transaction=await db.Database.BeginTransactionAsync(ct);
            if(db.Database.IsNpgsql())await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_definitions WHERE \"Id\" = {recipe} FOR UPDATE",ct);
            if(db.Database.IsNpgsql())await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_connections WHERE \"Id\" = {request.ConnectionId} FOR UPDATE",ct);
            var verifiedConnection=await connections.RequireAsync(db,owner,request.ConnectionId,request.ConnectionVersionId,authority.State.Descriptor.Fingerprint,ct);
            var repeated=await db.Set<ArtimationRecipeTestRun>().AsNoTracking().SingleOrDefaultAsync(x=>x.TargetOrganizationId==owner&&x.RequestId==request.RequestId,ct);
            if(repeated is not null) {
                if(repeated.RecipeDefinitionId!=recipe||repeated.RequestedByUserId!=current.UserId||repeated.RequestFingerprint!=requestFingerprint)throw new ArtimationConcurrencyException("Recipe test request changed.");
                return await StateAsync(repeated,ct);
            }
            var root=await db.ArtimationDefinitions.SingleOrDefaultAsync(x=>x.Id==recipe&&x.OwnerOrganizationId==owner,ct)??throw new ArtimationNotFoundException("Recipe test source unavailable.");
            if(root.ConcurrencyToken!=request.ExpectedConcurrencyToken||root.Status=="Retired")throw new ArtimationConcurrencyException("Saved Recipe draft changed.");
            var normalized=ArtimationGovernanceRules.NormalizeRecipeDraft(draft);var connection=verifiedConnection.Descriptor;
            if(connection.TargetOrganizationId!=owner||connection.ServiceType!=normalized.ServiceType||!normalized.SupportedCloudEnvironments.Contains(connection.CloudEnvironment,StringComparer.Ordinal)||
                !Arty.Application.Artimation.Web.WebRunnerRules.NormalizeAllowedHosts(normalized.DestinationHosts).SetEquals(Arty.Application.Artimation.Web.WebRunnerRules.NormalizeAllowedHosts(connection.ApprovedHosts)))throw Invalid();
            if(artifact is not null) await VerifyArtifactTestAdmissionAsync(owner,recipe,artifact,request,normalized,current,ct);
            var snapshotId=Guid.NewGuid();var now=Now;var deadline=now.AddMinutes(15);
            var payload=new ArtimationRecipeTestSnapshotPayload(snapshotId,owner,recipe,current.UserId,request.ExpectedConcurrencyToken,normalized,ArtimationFingerprint.ComputeRecipe(normalized),scoped.Scope,scoped.Compiled.Plan,connection,runtime,request.TimeoutSeconds,now,deadline);
            var json=ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(payload,Json));if(Encoding.UTF8.GetByteCount(json)>1024*1024)throw Invalid();
            var snapshot=new ArtimationRecipeTestSnapshot{Id=snapshotId,TargetOrganizationId=owner,RecipeDefinitionId=recipe,CreatedByUserId=current.UserId,CreatedAtUtc=now,PayloadJson=json,Fingerprint=ArtimationInvocationRules.Hash(json)};
            var run=new ArtimationRecipeTestRun{RequestId=request.RequestId,RequestFingerprint=requestFingerprint,SnapshotId=snapshotId,TargetOrganizationId=owner,RecipeDefinitionId=recipe,RequestedByUserId=current.UserId,RequestedActorOrganizationId=owner,CreatedAtUtc=now,AdmittedNotAfterUtc=deadline};
            db.Add(snapshot);db.Add(run);db.Entry(root).Property<Guid>("RecordingFenceToken").CurrentValue=Guid.NewGuid();
            Audit(run,actor,"artimation.recipe.test_queued",new{run.Id,snapshotId,mode=request.Mode,scopeFingerprint=scoped.Scope.Fingerprint});
            await db.SaveChangesAsync(ct);if(transaction is not null)await transaction.CommitAsync(ct);else if(authority.OwnsTenantTransaction)await authority.CommitAsync(ct);
            return await StateAsync(run,ct);
        } catch(DbUpdateConcurrencyException){throw new ArtimationConcurrencyException("Recipe test authority changed.");}
        catch(DbUpdateException error) when(error.InnerException is Npgsql.PostgresException {SqlState: Npgsql.PostgresErrorCodes.UniqueViolation}) {throw new ArtimationConcurrencyException("Recipe test request already exists or changed.");}
        finally { if(transaction is not null)await transaction.DisposeAsync(); }
    }
    public async Task<IReadOnlyList<ArtimationRecipeTestRunState>> ListAsync(Guid owner,Guid recipe,ActiveSecurityContext current,int take=25,CancellationToken ct=default)
    {
        var actor=ArtimationRecipeWorkspaceAuthority.RequireOwner(current,owner,P.Automation.View);
        _=await new ArtimationRecipeTenantService(db,protector).GetWorkspaceAsync(owner,recipe,actor,ct);
        if(take is <1 or >100)throw Invalid();
        var rows=await db.Set<ArtimationRecipeTestRun>().AsNoTracking().Where(x=>x.TargetOrganizationId==owner&&x.RecipeDefinitionId==recipe).OrderByDescending(x=>x.CreatedAtUtc).ThenBy(x=>x.Id).Take(take).ToArrayAsync(ct);
        var result=new List<ArtimationRecipeTestRunState>();foreach(var row in rows)result.Add(await StateAsync(row,ct));return result;
    }
    public async Task<ArtimationRecipeTestRunState> GetAsync(Guid owner,Guid recipe,Guid id,ActiveSecurityContext current,CancellationToken ct=default)
    {
        var actor=ArtimationRecipeWorkspaceAuthority.RequireOwner(current,owner,P.Automation.View);
        _=await new ArtimationRecipeTenantService(db,protector).GetWorkspaceAsync(owner,recipe,actor,ct);
        var run=await OwnedAsync(owner,recipe,id,ct);return await StateAsync(run,ct);
    }
    public async Task<ArtimationRecipeTestRunState> CancelAsync(Guid owner,Guid recipe,Guid id,Guid token,ActiveSecurityContext current,CancellationToken ct=default)
    {
        var actor=ArtimationRecipeWorkspaceAuthority.RequireOwner(current,owner,P.Validation.Test);
        _=await new ArtimationRecipeTenantService(db,protector).GetWorkspaceAsync(owner,recipe,actor,ct);
        var run=await OwnedAsync(owner,recipe,id,ct);
        if(run.ConcurrencyToken!=token||run.State is not ("Queued" or "Running"))throw new ArtimationConcurrencyException("Recipe test changed or is terminal.");
        run.CancellationRequested=true;if(run.State=="Queued"){run.State="Cancelled";run.CompletedAtUtc=Now;}
        run.ConcurrencyToken=Guid.NewGuid();Audit(run,actor,"artimation.recipe.test_cancel_requested",new{run.Id,run.State});
        try{await db.SaveChangesAsync(ct);}catch(DbUpdateConcurrencyException){throw new ArtimationConcurrencyException("Recipe test changed.");}
        return await StateAsync(run,ct);
    }
    private async Task<ArtimationRecipeTestRun> OwnedAsync(Guid owner,Guid recipe,Guid id,CancellationToken ct)=>
        await db.Set<ArtimationRecipeTestRun>().SingleOrDefaultAsync(x=>x.Id==id&&x.TargetOrganizationId==owner&&x.RecipeDefinitionId==recipe,ct)??throw new ArtimationNotFoundException("Recipe test unavailable.");
    private async Task<ArtimationRecipeTestRunState> StateAsync(ArtimationRecipeTestRun run,CancellationToken ct)
    {
        var snapshot=await db.Set<ArtimationRecipeTestSnapshot>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==run.SnapshotId&&x.TargetOrganizationId==run.TargetOrganizationId&&x.RecipeDefinitionId==run.RecipeDefinitionId,ct)??throw Invalid();
        var canonical=ArtimationFingerprint.CanonicalizeJson(snapshot.PayloadJson);if(ArtimationInvocationRules.Hash(canonical)!=snapshot.Fingerprint)throw Invalid();
        var payload=JsonSerializer.Deserialize<ArtimationRecipeTestSnapshotPayload>(canonical,Json)??throw Invalid();
        if(payload.SnapshotId!=run.SnapshotId||payload.TargetOrganizationId!=run.TargetOrganizationId||payload.RecipeId!=run.RecipeDefinitionId||payload.RequestedByUserId!=run.RequestedByUserId)throw Invalid();
        var failure=await db.Set<ArtimationRecipeTestInvocation>().AsNoTracking()
            .Where(x=>x.TestRunId==run.Id&&(x.State=="Failed"||x.State=="InDoubt"))
            .OrderByDescending(x=>x.CompletedAtUtc).ThenByDescending(x=>x.StartedAtUtc)
            .Select(x=>new ArtimationRecipeTestFailure(x.NodeId,x.ActionType,x.ActionVersion,x.FailureCode))
            .FirstOrDefaultAsync(ct);
        var invocations=db.Set<ArtimationRecipeTestInvocation>().AsNoTracking().Where(x=>x.TestRunId==run.Id&&x.AttemptId==run.AttemptId);
        var admitted=await invocations.CountAsync(ct);
        var completed=await invocations.CountAsync(x=>x.State=="Succeeded"||x.State=="Failed"||x.State=="InDoubt",ct);
        var active=await invocations.Where(x=>x.State=="Running").OrderBy(x=>x.StartedAtUtc).ThenBy(x=>x.Id)
            .Take(128).Select(x=>new ArtimationRecipeTestActiveStep(x.NodeId,x.ActionType,x.ActionVersion,x.StartedAtUtc)).ToArrayAsync(ct);
        return Summary(run,payload,failure) with {Outputs=await TestOutputsAsync(run,ct),Progress=new(admitted,completed,active)};
    }
    private sealed record ArtimationRecipeTestFailure(string NodeId,string ActionType,int ActionVersion,string? FailureCode);
    private static ArtimationRecipeTestRunState Summary(ArtimationRecipeTestRun run,ArtimationRecipeTestSnapshotPayload payload,ArtimationRecipeTestFailure? failure)=>
        new(run.Id,run.RecipeDefinitionId,run.TargetOrganizationId,run.SnapshotId,run.ExecutionId,payload.Scope.Mode,payload.Scope.NodeId,
            payload.DraftFingerprint,payload.Scope.Fingerprint,run.State,run.CreatedAtUtc,run.AdmittedNotAfterUtc,run.StartedAtUtc,
            run.CompletedAtUtc,run.CancellationRequested,run.FailureCode,failure?.NodeId,failure?.ActionType,failure?.ActionVersion,
            failure?.FailureCode,run.CompletionFingerprint,run.ConcurrencyToken,Array.Empty<ArtimationRecipeTestOutputState>());
    private void Audit(ArtimationRecipeTestRun run,ArtimationActorContext actor,string type,object metadata)=>db.ArtimationAuditEvents.Add(new(){EventType=type,ArtimationDefinitionId=run.RecipeDefinitionId,UserId=actor.UserId,ActorOrganizationId=actor.ActorOrganizationId,TargetOrganizationId=actor.TargetOrganizationId,AccessPath=actor.AccessPath,MetadataJson=JsonSerializer.Serialize(metadata,Json),OccurredAtUtc=Now});
    private static ArtimationPolicyException Invalid()=>new("artimation.recipe.test.invalid","Recipe test context, scope or stored snapshot is invalid.");
}
