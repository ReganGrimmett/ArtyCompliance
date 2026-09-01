using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services;
using Arty.Application.Evidence;
using Arty.Application.Evidence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Evidence;

public sealed class EvidenceWorkspaceProjectionReader :
    IEvidenceWorkspaceProjectionReader
{
    private readonly TenantDbContextResolver _resolver;

    public EvidenceWorkspaceProjectionReader(
        TenantDbContextResolver resolver)
    {
        _resolver =
            resolver ??
            throw new ArgumentNullException(
                nameof(resolver));
    }

    public async Task<EvidenceWorkspaceReadModel> ReadAsync(
        Guid targetOrganizationId,
        CancellationToken cancellationToken)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentException(
                "Target Organization identifier is required.",
                nameof(targetOrganizationId));
        }

        await using var db =
            await _resolver.CreateAsync(
                targetOrganizationId,
                cancellationToken);

        /*
         * AssessmentArtifactAssociation is the canonical
         * Assessment-to-Artifact relationship. Evidence
         * Request associations provide request lineage but
         * are not a second source of truth for inventory.
         */
        var associationRows =
            await (
                from association
                    in db.Set<
                            AssessmentArtifactAssociation>()
                        .AsNoTracking()
                join artifact
                    in db.Artifacts
                        .AsNoTracking()
                    on association.ArtifactId
                    equals artifact.Id
                where
                    association.IsActive &&
                    !artifact.IsDeleted
                select
                    new AssessmentEvidenceAssociationSnapshot(
                        association.Id,
                        association.AssessmentId,
                        association.ArtifactId,
                        association.ArtifactVersionId,
                        association.LinkedAtUtc)
            )
            .ToArrayAsync(
                cancellationToken);

        /*
         * A single canonical evidence item is represented
         * per Assessment and Artifact. If historical rows
         * exist, the newest active association wins without
         * rewriting historical persistence.
         */
        var evidenceItems =
            associationRows
                .GroupBy(
                    item =>
                        new
                        {
                            item.AssessmentId,
                            item.ArtifactId
                        })
                .Select(
                    group =>
                        group
                            .OrderByDescending(
                                item =>
                                    item.LinkedAtUtc)
                            .ThenByDescending(
                                item =>
                                    item.AssociationId)
                            .First())
                .ToArray();

        var assessmentIds =
            evidenceItems
                .Select(
                    item =>
                        item.AssessmentId)
                .Distinct()
                .ToArray();

        var artifactIds =
            evidenceItems
                .Select(
                    item =>
                        item.ArtifactId)
                .Distinct()
                .ToArray();

        ArtifactEvidenceReviewSnapshot[] reviews;

        if (
            assessmentIds.Length == 0 ||
            artifactIds.Length == 0
        )
        {
            reviews =
                Array.Empty<
                    ArtifactEvidenceReviewSnapshot>();
        }
        else
        {
            reviews =
                await db
                    .Set<ArtifactEvidenceReview>()
                    .AsNoTracking()
                    .Where(
                        review =>
                            review.TargetOrganizationId ==
                                targetOrganizationId &&
                            assessmentIds.Contains(
                                review.AssessmentId) &&
                            artifactIds.Contains(
                                review.ArtifactId))
                    .Select(
                        review =>
                            new ArtifactEvidenceReviewSnapshot(
                                review.AssessmentId,
                                review.ArtifactId,
                                review.ArtifactVersionId,
                                review.ReviewState,
                                review.CreatedAtUtc,
                                review.Id))
                    .ToArrayAsync(
                        cancellationToken);
        }

        var latestReviews =
            reviews
                .GroupBy(
                    review =>
                        new
                        {
                            review.AssessmentId,
                            review.ArtifactId,
                            review.ArtifactVersionId
                        })
                .ToDictionary(
                    group =>
                        (
                            group.Key.AssessmentId,
                            group.Key.ArtifactId,
                            group.Key.ArtifactVersionId
                        ),
                    group =>
                        group
                            .OrderByDescending(
                                review =>
                                    review.CreatedAtUtc)
                            .ThenByDescending(
                                review =>
                                    review.ReviewId)
                            .First());

        var approvedEvidenceItems =
            0;

        foreach (var item in evidenceItems)
        {
            if (!item.ArtifactVersionId.HasValue)
            {
                continue;
            }

            if (
                latestReviews.TryGetValue(
                    (
                        item.AssessmentId,
                        item.ArtifactId,
                        item.ArtifactVersionId.Value
                    ),
                    out var review) &&
                IsApproved(
                    review.ReviewState)
            )
            {
                approvedEvidenceItems++;
            }
        }

        var pendingReviewItems =
            evidenceItems.Length -
            approvedEvidenceItems;

        /*
         * Missing evidence is an active Evidence Request
         * obligation that has no governed Artifact linked
         * to the request. Cancelled, Not Applicable, and
         * Accepted requests are terminal and do not
         * contribute missing obligations.
         */
        var activeRequestIds =
            await db
                .Set<ArtifactEvidenceRequest>()
                .AsNoTracking()
                .Where(
                    request =>
                        request.TargetOrganizationId ==
                            targetOrganizationId &&
                        !string.Equals(
                            request.Status,
                            "Accepted",
                            StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(
                            request.Status,
                            "Cancelled",
                            StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(
                            request.Status,
                            "Not Applicable",
                            StringComparison.OrdinalIgnoreCase))
                .Select(
                    request =>
                        request.Id)
                .ToArrayAsync(
                    cancellationToken);

        Guid[] linkedActiveRequestIds;

        if (activeRequestIds.Length == 0)
        {
            linkedActiveRequestIds =
                Array.Empty<Guid>();
        }
        else
        {
            linkedActiveRequestIds =
                await db
                    .Set<
                        ArtifactEvidenceRequestAssociation>()
                    .AsNoTracking()
                    .Where(
                        association =>
                            activeRequestIds.Contains(
                                association
                                    .EvidenceRequestId))
                    .Select(
                        association =>
                            association.EvidenceRequestId)
                    .Distinct()
                    .ToArrayAsync(
                        cancellationToken);
        }

        var linkedActiveRequestSet =
            linkedActiveRequestIds
                .ToHashSet();

        var missingEvidenceItems =
            activeRequestIds.Count(
                requestId =>
                    !linkedActiveRequestSet.Contains(
                        requestId));

        /*
         * The workspace denominator is the complete set of
         * current evidence obligations:
         *
         *   governed evidence already associated
         *   plus unresolved requests with no evidence.
         *
         * Every associated evidence item is classified as
         * either approved or pending review.
         */
        var totalEvidenceItems =
            evidenceItems.Length +
            missingEvidenceItems;

        var evidenceHealthPercent =
            totalEvidenceItems == 0
                ? 0
                : (int)Math.Round(
                    approvedEvidenceItems *
                    100m /
                    totalEvidenceItems,
                    MidpointRounding.AwayFromZero);

        return new EvidenceWorkspaceReadModel
        {
            OrganizationId =
                targetOrganizationId,

            TotalEvidenceItems =
                totalEvidenceItems,

            ApprovedEvidenceItems =
                approvedEvidenceItems,

            PendingReviewItems =
                pendingReviewItems,

            MissingEvidenceItems =
                missingEvidenceItems,

            EvidenceHealthPercent =
                evidenceHealthPercent,

            GeneratedAtUtc =
                DateTime.UtcNow
        };
    }

    private static bool IsApproved(
        string? reviewState)
    {
        return
            string.Equals(
                reviewState,
                "Approved",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                reviewState,
                "Accepted",
                StringComparison.OrdinalIgnoreCase);
    }

    private sealed record
        AssessmentEvidenceAssociationSnapshot(
            Guid AssociationId,
            Guid AssessmentId,
            Guid ArtifactId,
            Guid? ArtifactVersionId,
            DateTime LinkedAtUtc);

    private sealed record
        ArtifactEvidenceReviewSnapshot(
            Guid AssessmentId,
            Guid ArtifactId,
            Guid ArtifactVersionId,
            string ReviewState,
            DateTime CreatedAtUtc,
            Guid ReviewId);
}