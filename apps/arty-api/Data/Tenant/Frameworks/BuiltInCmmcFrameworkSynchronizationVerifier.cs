using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Frameworks;

public static class
    BuiltInCmmcFrameworkSynchronizationVerifier
{
    public static async Task VerifyAsync(
        TenantDbContext db,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (organizationId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "A valid target organization is required to verify synchronized CMMC baselines.");
        }

        var specification =
            BuiltInCmmcFrameworkCatalog
                .Current
                .Frameworks
                .Single(
                    x =>
                        x.Code ==
                        "CMMC-L2-R2");

        var framework =
            await db.Frameworks
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Code ==
                        specification.Code,
                    cancellationToken)
            ?? throw new InvalidOperationException(
                "CMMC-L2-R2 synchronization verification failed because the authoritative framework does not exist.");

        if (
            framework.OriginOrganizationId !=
            organizationId
        )
        {
            throw new InvalidOperationException(
                "CMMC-L2-R2 synchronization verification failed the organization boundary check.");
        }

        if (
            !framework
                .CurrentPublishedVersionId
                .HasValue
        )
        {
            throw new InvalidOperationException(
                "CMMC-L2-R2 synchronization verification failed because there is no current published version.");
        }

        var currentVersionId =
            framework
                .CurrentPublishedVersionId
                .Value;

        var currentVersion =
            await db.FrameworkVersions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            currentVersionId &&
                        x.FrameworkId ==
                            framework.Id,
                    cancellationToken)
            ?? throw new InvalidOperationException(
                "CMMC-L2-R2 synchronization verification failed because the current published version record does not exist.");

        var expectedRequirementCount =
            specification
                .Requirements
                .Count;

        var expectedObjectiveCount =
            specification
                .Requirements
                .Sum(
                    requirement =>
                        requirement
                            .Objectives
                            .Count);

        var actualRequirementCount =
            await db.FrameworkNodes
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.FrameworkVersionId ==
                            currentVersionId &&
                        x.CanonicalType ==
                            FrameworkNodeTypes.Requirement,
                    cancellationToken);

        var actualObjectiveCount =
            await db.FrameworkNodes
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.FrameworkVersionId ==
                            currentVersionId &&
                        x.CanonicalType ==
                            FrameworkNodeTypes.Objective,
                    cancellationToken);

        // STEP238GA_CORRECTED_CURRENT_VERSION_VERIFICATION
        var correctedCandidateIsCurrent =
            currentVersionId ==
            CmmcCorrectedFrameworkCandidateStager
                .CandidateVersionId;

        var correctVersionLabel =
            correctedCandidateIsCurrent
                ? string.Equals(
                    currentVersion.VersionLabel,
                    CmmcCorrectedFrameworkCandidateStager
                        .CandidateVersionLabel,
                    StringComparison.Ordinal)
                : string.Equals(
                    currentVersion.VersionLabel,
                    BuiltInCmmcFrameworkCatalog
                        .ObjectiveBaselineVersionLabel,
                    StringComparison.Ordinal);

        var published =
            string.Equals(
                currentVersion.Status,
                FrameworkVersionStatuses.Published,
                StringComparison.Ordinal);

        if (
            !correctVersionLabel ||
            !published ||
            actualRequirementCount !=
                expectedRequirementCount ||
            actualObjectiveCount !=
                expectedObjectiveCount
        )
        {
            throw new InvalidOperationException(
                $"CMMC-L2-R2 synchronization verification failed for organization {organizationId}. Current version '{currentVersion.VersionLabel}' contains {actualRequirementCount}/{expectedRequirementCount} requirements and {actualObjectiveCount}/{expectedObjectiveCount} objectives with status '{currentVersion.Status}'.");
        }
    }
}
