using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks.Reconciliation;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Frameworks;

public sealed record
    CmmcCorrectedFrameworkActivationActor(
        Guid UserId,
        Guid? ActorOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId);

public sealed record
    CmmcCorrectedFrameworkActivationResult(
        Guid FrameworkId,
        Guid PreviousFrameworkVersionId,
        Guid CurrentFrameworkVersionId,
        string CurrentVersionLabel,
        string CurrentVersionStatus,
        string SemanticFingerprint,
        bool Activated,
        int ExistingPinnedAssessmentCount,
        int ExistingFinalizedAssessmentCount,
        int ExistingMutableAssessmentCount);

public static class
    CmmcCorrectedFrameworkActivationService
{
    public static Guid ActivatedFrameworkToken =>
        BuiltInCmmcFrameworkCatalog
            .DeterministicGuid(
                $"framework-token:{CmmcCorrectedFrameworkCandidateStager.CanonicalFrameworkKey}:activated:{CmmcCorrectedFrameworkCandidateStager.CandidateReleaseKey}");

    public static Guid ActivatedCandidateVersionToken =>
        BuiltInCmmcFrameworkCatalog
            .DeterministicGuid(
                $"version-token:{CmmcCorrectedFrameworkCandidateStager.CanonicalFrameworkKey}:activated:{CmmcCorrectedFrameworkCandidateStager.CandidateReleaseKey}");

    public static async Task<
        CmmcCorrectedFrameworkActivationResult>
        ActivateAsync(
            TenantDbContext db,
            Guid organizationId,
            CmmcCorrectedFrameworkActivationActor actor,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            actor);

        ValidateActor(
            organizationId,
            actor);

        IDbContextTransaction? transaction =
            null;

        if (db.Database.IsRelational())
        {
            transaction =
                await db.Database
                    .BeginTransactionAsync(
                        cancellationToken);
        }

        try
        {
            var framework =
                await db.Frameworks
                    .Include(
                        value =>
                            value.Versions)
                        .ThenInclude(
                            value =>
                                value.Nodes)
                    .Include(
                        value =>
                            value.Versions)
                        .ThenInclude(
                            value =>
                                value.ScoringProfile)
                            .ThenInclude(
                                value =>
                                    value!.Rules)
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                                CmmcCorrectedFrameworkCandidateStager
                                    .CanonicalFrameworkId &&
                            value.Code ==
                                CmmcCorrectedFrameworkCandidateStager
                                    .FrameworkCode,
                        cancellationToken)
                ??
                throw new InvalidOperationException(
                    "The canonical CMMC Level 2 Rev 2 Framework does not exist.");

            ValidateFrameworkBoundary(
                framework,
                organizationId);

            if (
                !framework
                    .CurrentPublishedVersionId
                    .HasValue)
            {
                throw new InvalidOperationException(
                    "The canonical CMMC Framework does not have a current published Framework Version.");
            }

            var candidate =
                framework.Versions
                    .SingleOrDefault(
                        value =>
                            value.Id ==
                            CmmcCorrectedFrameworkCandidateStager
                                .CandidateVersionId)
                ??
                throw new InvalidOperationException(
                    "The corrected CMMC Framework Version has not been staged.");

            /*
             * Idempotent post-activation path.
             * Do not attempt to rerun source->target reconciliation
             * after the target has already become current.
             */
            if (
                framework.CurrentPublishedVersionId.Value ==
                    candidate.Id)
            {
                if (
                    !string.Equals(
                        candidate.Status,
                        FrameworkVersionStatuses.Published,
                        StringComparison.Ordinal) ||
                    framework.ConcurrencyToken !=
                        ActivatedFrameworkToken ||
                    candidate.ConcurrencyToken !=
                        ActivatedCandidateVersionToken)
                {
                    throw new InvalidOperationException(
                        "The corrected CMMC Framework is current but its activation lifecycle state has drifted.");
                }

                var bridges =
                    await db.Set<
                            FrameworkVersionSemanticBridge>()
                        .AsNoTracking()
                        .Where(
                            bridge =>
                                bridge.FrameworkId ==
                                    framework.Id &&
                                bridge.TargetFrameworkVersionId ==
                                    candidate.Id &&
                                bridge.RelationshipType ==
                                    FrameworkVersionSemanticRelationshipTypes
                                        .SemanticEquivalent)
                        .ToArrayAsync(
                            cancellationToken);

                if (bridges.Length != 1)
                {
                    throw new InvalidOperationException(
                        "The activated corrected CMMC Framework must have exactly one validated source semantic bridge.");
                }

                var bridge =
                    bridges[0];

                var activatedSource =
                    framework.Versions
                        .SingleOrDefault(
                            value =>
                                value.Id ==
                                bridge.SourceFrameworkVersionId)
                    ??
                    throw new InvalidOperationException(
                        "The activated corrected CMMC Framework source version is missing.");

                CmmcCorrectedFrameworkCandidateStager
                    .ValidateCandidateContentForLifecycle(
                        activatedSource,
                        candidate);

                var counts =
                    await LoadPinnedAssessmentCountsAsync(
                        db,
                        framework.Id,
                        bridge.SourceFrameworkVersionId,
                        cancellationToken);

                if (transaction is not null)
                {
                    await transaction.CommitAsync(
                        cancellationToken);
                }

                return BuildResult(
                    framework,
                    activatedSource.Id,
                    candidate,
                    bridge.SemanticFingerprint,
                    activated: false,
                    counts);
            }

            var previousVersionId =
                framework
                    .CurrentPublishedVersionId
                    .Value;

            var source =
                framework.Versions
                    .SingleOrDefault(
                        value =>
                            value.Id ==
                            previousVersionId)
                ??
                throw new InvalidOperationException(
                    "The canonical CMMC current published Framework Version could not be resolved.");

            if (
                !string.Equals(
                    source.Status,
                    FrameworkVersionStatuses.Published,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "The corrected CMMC activation source Framework Version is not Published.");
            }

            if (
                !string.Equals(
                    candidate.Status,
                    FrameworkVersionStatuses.Draft,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "The corrected CMMC candidate must be Draft before first activation.");
            }

            /*
             * Reconciliation is an activation prerequisite and executes
             * inside the same relational transaction.
             *
             * It validates semantic equivalence, downstream boundaries,
             * zero candidate Assessment references and the source->target
             * bridge before the current pointer can move.
             */
            var reconciliation =
                await CmmcDownstreamRelationshipReconciliationService
                    .ReconcileAsync(
                        db,
                        organizationId,
                        cancellationToken);

            if (
                reconciliation.FrameworkId !=
                    framework.Id ||
                reconciliation.SourceFrameworkVersionId !=
                    source.Id ||
                reconciliation.TargetFrameworkVersionId !=
                    candidate.Id ||
                reconciliation.CandidateAssessmentCount !=
                    0 ||
                reconciliation.SourceNodeCount !=
                    444 ||
                reconciliation.TargetNodeCount !=
                    444 ||
                reconciliation.MatchedLogicalNodeCount !=
                    444)
            {
                throw new InvalidOperationException(
                    "Corrected CMMC downstream reconciliation did not satisfy the activation contract.");
            }

            CmmcCorrectedFrameworkCandidateStager
                .ValidateCandidateContentForLifecycle(
                    source,
                    candidate);

            var now =
                DateTime.UtcNow;

            candidate.Status =
                FrameworkVersionStatuses.Published;

            candidate.PublishedByUserId =
                actor.UserId;

            candidate.PublishedAtUtc =
                now;

            candidate.UpdatedByUserId =
                actor.UserId;

            candidate.UpdatedAtUtc =
                now;

            candidate.ConcurrencyToken =
                ActivatedCandidateVersionToken;

            framework.CurrentPublishedVersionId =
                candidate.Id;

            framework.UpdatedByUserId =
                actor.UserId;

            framework.UpdatedAtUtc =
                now;

            framework.ConcurrencyToken =
                ActivatedFrameworkToken;

            /*
             * Historical truth:
             * the previous Framework Version intentionally remains
             * Published. Existing Assessments remain pinned to it.
             */
            db.FrameworkAuditEvents.Add(
                new FrameworkAuditEvent
                {
                    Id =
                        BuiltInCmmcFrameworkCatalog
                            .DeterministicGuid(
                                $"audit:{organizationId}:{CmmcCorrectedFrameworkCandidateStager.FrameworkCode}:{CmmcCorrectedFrameworkCandidateStager.CandidateReleaseKey}:activated"),

                    FrameworkId =
                        framework.Id,

                    FrameworkVersionId =
                        candidate.Id,

                    EventType =
                        "framework.authoritative.corrected_candidate_activated",

                    UserId =
                        actor.UserId,

                    TargetOrganizationId =
                        organizationId,

                    ActorOrganizationId =
                        actor.ActorOrganizationId,

                    AccessPath =
                        actor.AccessPath,

                    Designation =
                        actor.Designation,

                    AccessGrantId =
                        actor.AccessGrantId,

                    DetailsJson =
                        JsonSerializer.Serialize(
                            new
                            {
                                PreviousFrameworkVersionId =
                                    source.Id,

                                CurrentFrameworkVersionId =
                                    candidate.Id,

                                candidate.VersionLabel,

                                CandidateReleaseKey =
                                    CmmcCorrectedFrameworkCandidateStager
                                        .CandidateReleaseKey,

                                reconciliation.SemanticFingerprint,

                                reconciliation
                                    .SourceAssessmentCount,

                                reconciliation
                                    .FinalizedSourceAssessmentCount,

                                reconciliation
                                    .MutableSourceAssessmentCount,

                                AssessmentMigrationPerformed =
                                    false
                            }),

                    OccurredAtUtc =
                        now
                });

            await db.SaveChangesAsync(
                cancellationToken);

            /*
             * Re-read the critical lifecycle pointer before commit.
             */
            var persistedCurrentVersionId =
                await db.Frameworks
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.Id ==
                                framework.Id)
                    .Select(
                        value =>
                            value.CurrentPublishedVersionId)
                    .SingleAsync(
                        cancellationToken);

            if (
                persistedCurrentVersionId !=
                    candidate.Id)
            {
                throw new InvalidOperationException(
                    "Corrected CMMC activation did not persist the expected current Framework Version pointer.");
            }

            if (transaction is not null)
            {
                await transaction.CommitAsync(
                    cancellationToken);
            }

            return new(
                framework.Id,
                source.Id,
                candidate.Id,
                candidate.VersionLabel,
                candidate.Status,
                reconciliation.SemanticFingerprint,
                Activated: true,
                reconciliation.SourceAssessmentCount,
                reconciliation.FinalizedSourceAssessmentCount,
                reconciliation.MutableSourceAssessmentCount);
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(
                    cancellationToken);
            }

            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    private static void ValidateActor(
        Guid organizationId,
        CmmcCorrectedFrameworkActivationActor actor)
    {
        if (organizationId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "A valid Target Organization is required for corrected CMMC activation.");
        }

        if (actor.UserId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "An attributed user is required for corrected CMMC activation.");
        }

        if (
            string.IsNullOrWhiteSpace(
                actor.AccessPath) ||
            actor.AccessPath.Length > 50)
        {
            throw new InvalidOperationException(
                "A valid activation access path is required.");
        }

        if (
            actor.Designation is not null &&
            actor.Designation.Length > 50)
        {
            throw new InvalidOperationException(
                "Activation designation exceeds the supported length.");
        }
    }

    private static void ValidateFrameworkBoundary(
        FrameworkDefinition framework,
        Guid organizationId)
    {
        if (
            framework.Id !=
                CmmcCorrectedFrameworkCandidateStager
                    .CanonicalFrameworkId ||
            !string.Equals(
                framework.Code,
                CmmcCorrectedFrameworkCandidateStager
                    .FrameworkCode,
                StringComparison.Ordinal) ||
            !string.Equals(
                framework.Layer,
                FrameworkLayers.Authoritative,
                StringComparison.Ordinal) ||
            framework.OriginOrganizationId !=
                organizationId ||
            framework.IsArchived)
        {
            throw new InvalidOperationException(
                "Corrected CMMC activation failed the authoritative Framework boundary.");
        }
    }

    private static async Task<
        PinnedAssessmentCounts>
        LoadPinnedAssessmentCountsAsync(
            TenantDbContext db,
            Guid frameworkId,
            Guid sourceFrameworkVersionId,
            CancellationToken cancellationToken)
    {
        var source =
            db.Assessments
                .AsNoTracking()
                .Where(
                    assessment =>
                        assessment.FrameworkId ==
                            frameworkId &&
                        assessment.FrameworkVersionId ==
                            sourceFrameworkVersionId);

        var total =
            await source.CountAsync(
                cancellationToken);

        var finalized =
            await source.CountAsync(
                assessment =>
                    assessment.IsFinalized,
                cancellationToken);

        return new(
            total,
            finalized,
            total - finalized);
    }

    private static
        CmmcCorrectedFrameworkActivationResult
        BuildResult(
            FrameworkDefinition framework,
            Guid sourceFrameworkVersionId,
            FrameworkVersion candidate,
            string semanticFingerprint,
            bool activated,
            PinnedAssessmentCounts counts) =>
        new(
            framework.Id,
            sourceFrameworkVersionId,
            candidate.Id,
            candidate.VersionLabel,
            candidate.Status,
            semanticFingerprint,
            activated,
            counts.Total,
            counts.Finalized,
            counts.Mutable);

    private sealed record PinnedAssessmentCounts(
        int Total,
        int Finalized,
        int Mutable);
}