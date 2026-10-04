using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed partial class ArtimationRunScheduleService
{
    internal static async Task<(ArtimationRunScheduleVersion Version, bool RequiresScript)> RequireRuntimeAuthorizerAsync(
        TenantDbContext db, Guid target, Guid scheduleId, Guid versionId, string expectedFingerprint,
        ArtimationConnectionAuthorityLease connection, ArtimationPublishedRecipeAdmissionLease publication,
        CancellationToken cancellationToken)
    {
        if (target == Guid.Empty || scheduleId == Guid.Empty || versionId == Guid.Empty ||
            !ArtimationGovernanceRules.IsSha256(expectedFingerprint) ||
            connection.IsDisposed || connection.IsCommitted || publication.IsDisposed || !publication.UsesConnectionProof(connection) ||
            connection.State.Descriptor.TargetOrganizationId != target ||
            (db.Database.IsRelational() && db.Database.CurrentTransaction is null))
            throw ActorAuthorityUnavailable();
        ArtimationRunAdmissionFences.RequireProvider(db);
        // The admission coordinator locks the same root before publication. Reacquiring on its own backend is safe;
        // this also prevents an accidental standalone reader from returning unfenced lifecycle authority.
        if (db.Database.IsRelational())
            await db.Database.ExecuteSqlRawAsync(
                "SELECT 1 FROM artimation_run_schedules WHERE \"TargetOrganizationId\" = {0} AND \"Id\" = {1} FOR UPDATE",
                new object[] { target, scheduleId }, cancellationToken);
        // A final authority read must not overwrite a worker's already staged cursor or root values.
        var root = await ReadRootAsync(db, target, scheduleId, cancellationToken);
        var version = await db.ArtimationRunScheduleVersions.AsNoTracking().SingleOrDefaultAsync(value =>
            value.TargetOrganizationId == target && value.ScheduleId == scheduleId && value.Id == versionId,
            cancellationToken) ?? throw ActorDenied();
        RequireVersion(version, root);
        var artifact = publication.State.Artifact;
        var recipe = publication.State.Recipe;
        var selectedConnection = connection.State.Descriptor;
        if (root.Status != "Active" || root.CurrentVersionNumber != version.VersionNumber || version.Fingerprint != expectedFingerprint ||
            version.ConnectionId != selectedConnection.ConnectionId || version.ConnectionVersionId != selectedConnection.ConnectionVersionId ||
            version.ConnectionFingerprint != selectedConnection.Fingerprint ||
            version.ArtifactDefinitionId != artifact.ArtifactDefinitionId || version.ArtifactDefinitionVersionId != artifact.Id ||
            version.ArtifactFingerprint != artifact.Fingerprint || version.ArtimationDefinitionId != recipe.ArtimationDefinitionId ||
            version.ArtimationVersionId != recipe.ArtimationVersionId || version.RecipeSourceType != recipe.SourceType ||
            version.RecipeOwnerOrganizationId != recipe.OwnerOrganizationId || version.RecipeFingerprint != recipe.Fingerprint ||
            version.RunnerType != recipe.RunnerType || version.ServiceType != recipe.ServiceType ||
            version.ExecutablePlanFingerprint != recipe.ExecutablePlanFingerprint ||
            recipe.ServiceType != selectedConnection.ServiceType ||
            !recipe.SupportedCloudEnvironments.Contains(connection.State.Draft.CloudEnvironment, StringComparer.Ordinal) ||
            recipe.DestinationHosts.Any(host => !connection.State.Draft.ApprovedHosts.Contains(host, StringComparer.OrdinalIgnoreCase)))
            throw ActorDenied();
        var plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(recipe.ExecutablePlanJson!,
            recipe.ExecutablePlanFingerprint!, recipe.RunnerType, recipe.ServiceType);
        return (version, ArtimationRunAdmissionService.PlanRequiresGovernedScript(plan));
    }

    internal static ArtimationStoredActorAuthorityException ActorDenied() => new(409, "artimation.schedule.actor.denied");
    internal static ArtimationStoredActorAuthorityException ActorAuthorityUnavailable() => new(503, "artimation.schedule.actor.authority_unavailable");
}
