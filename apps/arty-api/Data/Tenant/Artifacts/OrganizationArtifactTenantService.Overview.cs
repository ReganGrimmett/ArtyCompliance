using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class OrganizationArtifactTenantService
{
    private const int MaximumOverviewActivityItems =
        5;

    private sealed record AssessmentOverviewMetadata(
        Guid AssessmentId,
        string Name,
        string AssessmentType,
        string Status,
        DateTime? ArtifactDueDate,
        DateTime CreatedAtUtc,
        DateTime? UpdatedAtUtc);

    private async Task<
        IReadOnlyDictionary<
            Guid,
            AssessmentOverviewMetadata>>
        LoadAssessmentOverviewMetadataAsync(
            IReadOnlyCollection<Guid> assessmentIds,
            CancellationToken cancellationToken)
    {
        if (assessmentIds.Count == 0)
        {
            return new Dictionary<
                Guid,
                AssessmentOverviewMetadata>();
        }

        var ids =
            assessmentIds
                .Where(
                    assessmentId =>
                        assessmentId !=
                        Guid.Empty)
                .Distinct()
                .ToArray();

        if (ids.Length == 0)
        {
            return new Dictionary<
                Guid,
                AssessmentOverviewMetadata>();
        }

        var rows =
            await _db.Assessments
                .AsNoTracking()
                .Where(
                    assessment =>
                        ids.Contains(
                            assessment.Id))
                .Select(
                    assessment =>
                        new AssessmentOverviewMetadata(
                            assessment.Id,
                            assessment.Name,
                            assessment.AssessmentType,
                            assessment.Status,
                            assessment.ArtifactDueDate,
                            assessment.CreatedAtUtc,
                            assessment.UpdatedAtUtc))
                .ToArrayAsync(
                    cancellationToken);

        return rows.ToDictionary(
            assessment =>
                assessment.AssessmentId);
    }

    private async Task<
        IReadOnlyList<
            OrganizationArtifactRecentActivityResult>>
        LoadArtifactRecentActivityAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            CancellationToken cancellationToken)
    {
        return await _db
            .Set<
                ArtifactEvidenceGovernanceAuditEvent>()
            .AsNoTracking()
            .Where(
                audit =>
                    audit.TargetOrganizationId ==
                        targetOrganizationId &&
                    audit.ArtifactId ==
                        artifactId)
            .OrderByDescending(
                audit =>
                    audit.OccurredAtUtc)
            .ThenByDescending(
                audit =>
                    audit.Id)
            .Take(
                MaximumOverviewActivityItems)
            .Select(
                audit =>
                    new OrganizationArtifactRecentActivityResult(
                        audit.Id,
                        audit.EventType,
                        audit.AssessmentId,
                        audit.ArtifactVersionId,
                        audit.UserId,
                        audit.ActorOrganizationId,
                        audit.AccessPath,
                        audit.Designation,
                        audit.OccurredAtUtc))
            .ToArrayAsync(
                cancellationToken);
    }
}
