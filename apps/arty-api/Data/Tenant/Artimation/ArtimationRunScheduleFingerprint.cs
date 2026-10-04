using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;

internal static class ArtimationRunScheduleFingerprint
{
    internal static string Compute(ArtimationRunScheduleVersion version) => ArtimationFingerprint.ComputeObject(new
    {
        version.SchemaVersion, version.TargetOrganizationId, version.ScheduleId, version.VersionNumber, version.Name,
        version.ArtifactDefinitionId, version.ArtifactDefinitionVersionId, version.ArtifactFingerprint,
        version.ArtimationDefinitionId, version.ArtimationVersionId, version.RecipeSourceType, version.RecipeOwnerOrganizationId,
        version.RecipeFingerprint, version.RunnerType, version.ServiceType, version.ExecutablePlanFingerprint, version.ConnectionId, version.ConnectionVersionId,
        version.ConnectionFingerprint, version.AssessmentId, version.AuthorizerAssessmentId, version.MaxAttempts, version.RetryBaseDelaySeconds, version.TimeoutSeconds,
        InitialVariablesJson = ArtimationFingerprint.CanonicalizeJson(version.InitialVariablesJson),
        SchedulingLimitsJson = version.SchedulingLimitsJson is null ? null : ArtimationFingerprint.CanonicalizeJson(version.SchedulingLimitsJson),
        version.RuntimeContextFingerprint, version.AnchorUtc, version.TimeZoneId, version.RecurrenceRule, version.EndsAtUtc,
        version.MisfirePolicy, version.MaximumCatchUpOccurrences, version.MisfireGraceSeconds, version.OverlapPolicy, version.MaximumConcurrentRuns,
        version.RequestedByUserId, version.ActorOrganizationId, version.AccessPath, version.Designation, version.AccessGrantId,
        version.CreatedAtUtc
    });
}