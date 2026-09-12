using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Frameworks;
using Arty.Contracts.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Frameworks;

public static class
    FrameworkDeletionReferenceInspector
{
    public static async Task<
        FrameworkDeletionReferenceSummaryResponse>
        InspectAsync(
            TenantDbContext db,
            Guid frameworkId,
            IReadOnlyCollection<Guid> versionIds,
            CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(versionIds);

        var versions =
            versionIds.ToArray();

        var assessmentCount =
            await db.Assessments
                .AsNoTracking()
                .CountAsync(
                    assessment =>
                        assessment.FrameworkId ==
                            frameworkId ||
                        (
                            assessment.FrameworkVersionId
                                .HasValue &&
                            versions.Contains(
                                assessment.FrameworkVersionId
                                    .Value)
                        ),
                    cancellationToken);

        var assessmentLineageCount =
            await db.AssessmentLineageEntries
                .AsNoTracking()
                .CountAsync(
                    lineage =>
                        lineage.SourceFrameworkId ==
                            frameworkId ||
                        (
                            lineage.SourceFrameworkVersionId
                                .HasValue &&
                            versions.Contains(
                                lineage.SourceFrameworkVersionId
                                    .Value)
                        ),
                    cancellationToken);

        var assessmentNodeCount =
            await db.AssessmentFrameworkNodes
                .AsNoTracking()
                .CountAsync(
                    node =>
                        versions.Contains(
                            node.FrameworkVersionId),
                    cancellationToken);

        var artifactDefinitionMappingCount =
            await db.Set<
                    ArtifactDefinitionFrameworkMapping>()
                .AsNoTracking()
                .CountAsync(
                    mapping =>
                        mapping.FrameworkId ==
                            frameworkId ||
                        versions.Contains(
                            mapping.FrameworkVersionId),
                    cancellationToken);

        var organizationArtifactMappingCount =
            await db.Set<
                    OrganizationArtifactObjectiveMapping>()
                .AsNoTracking()
                .CountAsync(
                    mapping =>
                        mapping.FrameworkId ==
                            frameworkId ||
                        versions.Contains(
                            mapping.FrameworkVersionId),
                    cancellationToken);

        var evidenceBindingCount =
            await db.Set<
                    AssessmentArtifactRequirementControlBinding>()
                .AsNoTracking()
                .CountAsync(
                    binding =>
                        versions.Contains(
                            binding
                                .FrameworkVersionIdSnapshot),
                    cancellationToken);

        var sourceDocumentLinkCount =
            await db.FrameworkSourceDocumentLinks
                .AsNoTracking()
                .CountAsync(
                    link =>
                        versions.Contains(
                            link.FrameworkVersionId),
                    cancellationToken);

        var semanticBridgeCount =
            await db.Set<
                    FrameworkVersionSemanticBridge>()
                .AsNoTracking()
                .CountAsync(
                    bridge =>
                        bridge.FrameworkId ==
                            frameworkId ||
                        versions.Contains(
                            bridge.SourceFrameworkVersionId) ||
                        versions.Contains(
                            bridge.TargetFrameworkVersionId),
                    cancellationToken);

        return new(
            assessmentCount,
            assessmentLineageCount,
            assessmentNodeCount,
            artifactDefinitionMappingCount,
            organizationArtifactMappingCount,
            evidenceBindingCount,
            sourceDocumentLinkCount,
            semanticBridgeCount);
    }
}

public sealed class
    FrameworkDeletionEligibilityTenantService
{
    private readonly TenantDbContext _db;

    public FrameworkDeletionEligibilityTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<
        FrameworkDeletionEligibilityResponse?>
        GetAsync(
            Guid frameworkId,
            Guid authoringOrganizationId,
            CancellationToken cancellationToken)
    {
        var framework =
            await _db.Frameworks
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                        frameworkId,
                    cancellationToken);

        if (framework is null)
        {
            return null;
        }

        var versions =
            await _db.FrameworkVersions
                .AsNoTracking()
                .Where(
                    version =>
                        version.FrameworkId ==
                        frameworkId)
                .ToArrayAsync(
                    cancellationToken);

        /*
         * Eligibility is observational, so supply the record's
         * current token to the established policy. The DELETE
         * command still independently validates the caller's
         * expected concurrency token.
         */
        var policyError =
            FrameworkDeletionPolicy.Validate(
                framework,
                versions,
                authoringOrganizationId,
                framework.ConcurrencyToken);

        if (policyError is not null)
        {
            return new(
                framework.Id,
                false,
                "framework.delete.policy_blocked",
                policyError,
                versions.Length,
                framework.ConcurrencyToken,
                EmptyReferences());
        }

        var references =
            await FrameworkDeletionReferenceInspector
                .InspectAsync(
                    _db,
                    framework.Id,
                    versions
                        .Select(
                            version =>
                                version.Id)
                        .ToArray(),
                    cancellationToken);

        if (references.TotalReferenceCount != 0)
        {
            return new(
                framework.Id,
                false,
                "framework.delete.referenced",
                "This framework is referenced by assessment, artifact, evidence, document, semantic-version, or historical records and cannot be permanently deleted. Archive it instead.",
                versions.Length,
                framework.ConcurrencyToken,
                references);
        }

        return new(
            framework.Id,
            true,
            "framework.delete.allowed",
            "This organization-authored framework has never been published and has no downstream references. It can be permanently deleted.",
            versions.Length,
            framework.ConcurrencyToken,
            references);
    }

    private static
        FrameworkDeletionReferenceSummaryResponse
        EmptyReferences() =>
            new(
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                0);
}