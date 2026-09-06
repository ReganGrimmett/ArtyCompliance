using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class OrganizationArtifactTenantService
{
    private sealed record AssessmentUsageDerivedMetadata(
        IReadOnlyList<
            OrganizationArtifactAssessmentPrimaryResourceResult>
            PrimaryResources,
        string? SubmissionStatus,
        DateTime? EvidenceRequestDueAtUtc,
        DateTime? EvidenceRequestActivityAtUtc,
        int EvidenceRequestCount);

    private sealed record AssessmentUsageResourceRow(
        Guid AssessmentId,
        Guid AssignmentId,
        string RoleKey,
        string RoleName,
        Guid AssignedUserId,
        DateTime AssignedAtUtc);

    private sealed record AssessmentUsageRequestRow(
        Guid AssessmentId,
        string Status,
        DateTime? DueAtUtc,
        DateTime ActivityAtUtc);

    private async Task<
        IReadOnlyDictionary<
            Guid,
            AssessmentUsageDerivedMetadata>>
        LoadAssessmentUsageDerivedMetadataAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            IReadOnlyCollection<Guid> assessmentIds,
            CancellationToken cancellationToken)
    {
        if (
            targetOrganizationId == Guid.Empty ||
            artifactId == Guid.Empty ||
            assessmentIds.Count == 0
        )
        {
            return new Dictionary<
                Guid,
                AssessmentUsageDerivedMetadata>();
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
                AssessmentUsageDerivedMetadata>();
        }

        var resourceRows =
            await (
                from assignment in
                    _db.Set<
                            AssessmentResourceAssignment>()
                        .AsNoTracking()
                join role in
                    _db.Set<
                            ResourceRoleDefinition>()
                        .AsNoTracking()
                    on assignment
                        .ResourceRoleDefinitionId
                    equals role.Id
                where
                    ids.Contains(
                        assignment.AssessmentId) &&
                    assignment.IsActive &&
                    assignment.IsPrimary &&
                    !role.IsArchived
                select
                    new AssessmentUsageResourceRow(
                        assignment.AssessmentId,
                        assignment.Id,
                        role.RoleKey,
                        role.Name,
                        assignment.AssignedUserId,
                        assignment.AssignedAtUtc)
            )
            .ToArrayAsync(
                cancellationToken);

        var requestRows =
            await (
                from association in
                    _db
                        .ArtifactEvidenceRequestAssociations
                        .AsNoTracking()
                join request in
                    _db
                        .ArtifactEvidenceRequests
                        .AsNoTracking()
                    on association.EvidenceRequestId
                    equals request.Id
                where
                    association.ArtifactId ==
                        artifactId &&
                    association
                        .ArtifactOwnerOrganizationId ==
                        targetOrganizationId &&
                    ids.Contains(
                        association.AssessmentId) &&
                    request.AssessmentId ==
                        association.AssessmentId &&
                    request.TargetOrganizationId ==
                        targetOrganizationId
                select
                    new AssessmentUsageRequestRow(
                        association.AssessmentId,
                        request.Status,
                        request.DueAtUtc,
                        request.UpdatedAtUtc ??
                        request.ResolvedAtUtc ??
                        request.RequestedAtUtc)
            )
            .ToArrayAsync(
                cancellationToken);

        var resourcesByAssessment =
            resourceRows
                .GroupBy(
                    resource =>
                        resource.AssessmentId)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group
                            .OrderBy(
                                resource =>
                                    resource.RoleName)
                            .ThenBy(
                                resource =>
                                    resource.AssignedAtUtc)
                            .Select(
                                resource =>
                                    new OrganizationArtifactAssessmentPrimaryResourceResult(
                                        resource.AssignmentId,
                                        resource.RoleKey,
                                        resource.RoleName,
                                        resource.AssignedUserId))
                            .ToArray());

        var requestsByAssessment =
            requestRows
                .GroupBy(
                    request =>
                        request.AssessmentId)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group.ToArray());

        var result =
            new Dictionary<
                Guid,
                AssessmentUsageDerivedMetadata>();

        foreach (
            var assessmentId
            in ids)
        {
            var resources =
                resourcesByAssessment
                    .TryGetValue(
                        assessmentId,
                        out var resolvedResources)
                    ? resolvedResources
                    : Array.Empty<
                        OrganizationArtifactAssessmentPrimaryResourceResult>();

            var requests =
                requestsByAssessment
                    .TryGetValue(
                        assessmentId,
                        out var resolvedRequests)
                    ? resolvedRequests
                    : Array.Empty<
                        AssessmentUsageRequestRow>();

            var submissionStatus =
                ResolveAssessmentUsageSubmissionStatus(
                    requests
                        .Select(
                            request =>
                                request.Status)
                        .ToArray());

            var dueAtUtc =
                ResolveAssessmentUsageDueAtUtc(
                    requests);

            DateTime? requestActivityAtUtc =
                requests.Length == 0
                    ? null
                    : requests.Max(
                        request =>
                            request.ActivityAtUtc);

            result[assessmentId] =
                new AssessmentUsageDerivedMetadata(
                    resources,
                    submissionStatus,
                    dueAtUtc,
                    requestActivityAtUtc,
                    requests.Length);
        }

        return result;
    }

    private static string?
        ResolveAssessmentUsageSubmissionStatus(
            IReadOnlyCollection<string> statuses)
    {
        if (statuses.Count == 0)
        {
            return null;
        }

        /*
         * A relationship can satisfy multiple Evidence Requests.
         * Report the state requiring the greatest operational
         * attention rather than persisting another mutable status.
         */
        var activePriority =
            new[]
            {
                ArtifactEvidenceRequestStatuses
                    .UpdateRequested,
                ArtifactEvidenceRequestStatuses
                    .UnderReview,
                ArtifactEvidenceRequestStatuses
                    .EvidenceSubmitted,
                ArtifactEvidenceRequestStatuses
                    .InProgress,
                ArtifactEvidenceRequestStatuses
                    .Assigned,
                ArtifactEvidenceRequestStatuses
                    .Open
            };

        foreach (
            var candidate
            in activePriority)
        {
            if (
                statuses.Any(
                    status =>
                        string.Equals(
                            status,
                            candidate,
                            StringComparison.Ordinal))
            )
            {
                return candidate;
            }
        }

        if (
            statuses.Any(
                status =>
                    string.Equals(
                        status,
                        ArtifactEvidenceRequestStatuses
                            .Accepted,
                        StringComparison.Ordinal))
        )
        {
            return ArtifactEvidenceRequestStatuses
                .Accepted;
        }

        if (
            statuses.Any(
                status =>
                    string.Equals(
                        status,
                        ArtifactEvidenceRequestStatuses
                            .NotApplicable,
                        StringComparison.Ordinal))
        )
        {
            return ArtifactEvidenceRequestStatuses
                .NotApplicable;
        }

        if (
            statuses.Any(
                status =>
                    string.Equals(
                        status,
                        ArtifactEvidenceRequestStatuses
                            .Cancelled,
                        StringComparison.Ordinal))
        )
        {
            return ArtifactEvidenceRequestStatuses
                .Cancelled;
        }

        return null;
    }

    private static DateTime?
        ResolveAssessmentUsageDueAtUtc(
            IReadOnlyCollection<
                AssessmentUsageRequestRow> requests)
    {
        var activeDueDates =
            requests
                .Where(
                    request =>
                        !IsTerminalAssessmentUsageRequestStatus(
                            request.Status) &&
                        request.DueAtUtc.HasValue)
                .Select(
                    request =>
                        request.DueAtUtc!.Value)
                .ToArray();

        if (activeDueDates.Length > 0)
        {
            return activeDueDates.Min();
        }

        var allDueDates =
            requests
                .Where(
                    request =>
                        request.DueAtUtc.HasValue)
                .Select(
                    request =>
                        request.DueAtUtc!.Value)
                .ToArray();

        return allDueDates.Length == 0
            ? null
            : allDueDates.Min();
    }

    private static bool
        IsTerminalAssessmentUsageRequestStatus(
            string status)
    {
        return
            string.Equals(
                status,
                ArtifactEvidenceRequestStatuses
                    .Accepted,
                StringComparison.Ordinal) ||
            string.Equals(
                status,
                ArtifactEvidenceRequestStatuses
                    .Cancelled,
                StringComparison.Ordinal) ||
            string.Equals(
                status,
                ArtifactEvidenceRequestStatuses
                    .NotApplicable,
                StringComparison.Ordinal);
    }
}