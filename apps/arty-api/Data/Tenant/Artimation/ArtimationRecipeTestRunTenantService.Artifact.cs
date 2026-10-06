using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Workflow;
using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Data.Tenant.Artimation;

public sealed record QueueConfiguredArtifactTestRequest(Guid RequestId, Guid? ExpectedConcurrencyToken = null,
    string Mode = "Run", string? NodeId = null, string InitialVariablesJson = "{}", int TimeoutSeconds = 600);
public sealed partial class ArtimationRecipeTestRunTenantService
{
    public async Task<ArtimationRecipeTestRunState> QueueConfiguredArtifactAsync(Guid target, Guid artifactId,
        QueueConfiguredArtifactTestRequest request, ActiveSecurityContext current, CancellationToken ct = default)
    {
        var actor = ArtimationRecipeWorkspaceAuthority.RequireOwner(current, target, P.Validation.Test);
        if (!current.HasPermission(P.Automation.View) || !current.HasPermission(ArtyPermissions.Artifact.View)) throw new UnauthorizedAccessException();
        if (request.RequestId == Guid.Empty) throw Invalid();
        // Namespace the durable request to its exact Artifact and owner; another Artifact cannot replay this receipt.
        var requestId = new Guid(Convert.FromHexString(ArtimationFingerprint.ComputeObject(new {
            operation = "ArtifactRecipeTest", target, artifactId, current.UserId, request.RequestId }))[..16]);
        var experience = await new ArtifactAutomationExperienceTenantService(db).ReadAsync(target, artifactId, current, ct);
        var artifact = await db.Artifacts.AsNoTracking().SingleAsync(x => x.Id == artifactId, ct);
        if (artifact.IsArchived || artifact.PublicationState == "PendingApproval") throw Invalid();
        var config = await db.OrganizationArtifactConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.ArtifactId == artifactId && x.TargetOrganizationId == target, ct) ?? throw Invalid();
        var recipeId = experience.Draft.RecipeId ?? config.ArtimationDefinitionId ?? throw Invalid();
        var recipes = new ArtimationRecipeTenantService(db, protector);
        var detail = await recipes.GetWorkspaceAsync(target, recipeId, actor, ct);
        var token = request.ExpectedConcurrencyToken ?? detail.Recipe.State.ConcurrencyToken;
        var existing = await db.Set<ArtimationRecipeTestRun>().AsNoTracking().SingleOrDefaultAsync(x => x.TargetOrganizationId == target && x.RequestId == requestId, ct);
        Guid connectionId, versionId;
        if (existing is not null) {
            if (existing.RecipeDefinitionId != recipeId || existing.RequestedByUserId != current.UserId) throw new ArtimationConcurrencyException("Artifact test context changed.");
            var snapshot = await db.Set<ArtimationRecipeTestSnapshot>().AsNoTracking().SingleAsync(x => x.Id == existing.SnapshotId, ct);
            if (ArtimationInvocationRules.Hash(ArtimationFingerprint.CanonicalizeJson(snapshot.PayloadJson)) != snapshot.Fingerprint) throw Invalid();
            var payload = JsonSerializer.Deserialize<ArtimationRecipeTestSnapshotPayload>(snapshot.PayloadJson, Json) ?? throw Invalid();
            connectionId = payload.Connection.ConnectionId; versionId = payload.Connection.ConnectionVersionId;
            token = request.ExpectedConcurrencyToken ?? payload.RecipeConcurrencyToken;
        } else {
            var root = await db.ArtimationDefinitions.AsNoTracking().SingleAsync(x => x.Id == recipeId && x.OwnerOrganizationId == target, ct);
            var draft = await ArtimationRecipeTenantService.ReadTestSourceAsync(db, root, ct);
            (connectionId, versionId) = await ArtifactExecutionConnectionResolver.ResolveAsync(db, target, config.IntegrationConnectionId,
                draft.ServiceType, draft.SupportedCloudEnvironments, draft.DestinationHosts, ct);
        }
        var result = await QueueCoreAsync(target, recipeId, new(requestId, token, request.Mode, request.NodeId, connectionId,
            versionId, request.InitialVariablesJson, request.TimeoutSeconds), current, new(artifactId,config.ConcurrencyToken), ct);
        return result;
    }
    private async Task VerifyArtifactTestAdmissionAsync(Guid target, Guid recipe, ArtifactTestAdmission expected,
        QueueArtimationRecipeTestRequest request, ArtimationRecipeDraft draft, ActiveSecurityContext current, CancellationToken ct)
    {
        if(db.Database.IsNpgsql()) {
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artifacts WHERE \"Id\"={expected.ArtifactId} FOR SHARE",ct);
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM organization_artifact_configurations WHERE \"ArtifactId\"={expected.ArtifactId} FOR SHARE",ct);
        }
        var owned=await db.Artifacts.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==expected.ArtifactId && x.OwnerOrganizationId==target &&
            x.OwnershipKind=="Organization" && !x.IsArchived && !x.IsDeleted && x.CollectionMethod=="Automatic" && x.PublicationState!="PendingApproval",ct);
        if(owned is null) throw Invalid();
        var config=await db.OrganizationArtifactConfigurations.AsNoTracking().SingleOrDefaultAsync(x=>x.ArtifactId==expected.ArtifactId && x.TargetOrganizationId==target,ct);
        if(config is null || config.ConcurrencyToken!=expected.ConfigurationToken) throw new ArtimationConcurrencyException("Artifact test configuration changed.");
        var experience=await new ArtifactAutomationExperienceTenantService(db).ReadAsync(target,expected.ArtifactId,current,ct);
        if((experience.Draft.RecipeId??config.ArtimationDefinitionId)!=recipe) throw new ArtimationConcurrencyException("Artifact test Recipe changed.");
        var selected=await ArtifactExecutionConnectionResolver.ResolveAsync(db,target,config.IntegrationConnectionId,
            draft.ServiceType,draft.SupportedCloudEnvironments,draft.DestinationHosts,ct);
        if(selected.ConnectionId!=request.ConnectionId || selected.VersionId!=request.ConnectionVersionId) throw new ArtimationConcurrencyException("Artifact test Connection changed.");
    }}