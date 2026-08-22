using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.Ssp;
using Arty.Application.Poam;
using Arty.Application.Readiness;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Readiness;

internal sealed record ResolvedAssessmentReadinessInputV2(
    AssessmentReadinessInputV2 Input,
    string InputFingerprint,
    string ProvenanceJson);

internal static class ReadinessInputResolver
{
    public static async Task<
        ResolvedAssessmentReadinessInputV2>
        ResolveAsync(
            TenantDbContext db,
            Assessment assessment,
            DateTime asOfUtc,
            CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(assessment);

        if (asOfUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Readiness calculation time must be UTC.",
                nameof(asOfUtc));
        }

        var nodes =
            await db
                .Set<AssessmentFrameworkNode>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessment.Id &&
                        x.IsAssessable)
                .OrderBy(x => x.Id)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.Determination,
                            x.WorkflowState
                        })
                .ToListAsync(
                    cancellationToken);

        var totalNodes =
            nodes.Count;

        var determined =
            nodes.Count(
                x =>
                    !string.IsNullOrWhiteSpace(
                        x.Determination));

        var met =
            nodes.Count(
                x =>
                    string.Equals(
                        x.Determination,
                        "MET",
                        StringComparison.OrdinalIgnoreCase));

        var notMet =
            nodes.Count(
                x =>
                    string.Equals(
                        x.Determination,
                        "NOT MET",
                        StringComparison.OrdinalIgnoreCase));

        var na =
            nodes.Count(
                x =>
                    string.Equals(
                        x.Determination,
                        "N/A",
                        StringComparison.OrdinalIgnoreCase));

        /*
         * Materialized AssessmentArtifactRequirement is the
         * already-resolved Assessment requirement. Readiness
         * deliberately does not dereference reusable Provider
         * Artifact Definition or mapping content.
         */
        var requirements =
            await db
                .Set<AssessmentArtifactRequirement>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessment.Id)
                .OrderBy(x => x.Id)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.ArtifactId,
                            x.ConcurrencyToken
                        })
                .ToListAsync(
                    cancellationToken);

        var artifactIds =
            requirements
                .Where(x => x.ArtifactId.HasValue)
                .Select(x => x.ArtifactId!.Value)
                .Distinct()
                .ToArray();

        var artifacts =
            artifactIds.Length == 0
                ? new List<Artifact>()
                : await db
                    .Set<Artifact>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            artifactIds.Contains(x.Id) &&
                            x.AssessmentId ==
                                assessment.Id)
                    .OrderBy(x => x.Id)
                    .ToListAsync(
                        cancellationToken);

        var finalizedVersionIds =
            artifacts
                .Where(
                    x =>
                        x.CurrentFinalizedVersionId
                            .HasValue)
                .Select(
                    x =>
                        x.CurrentFinalizedVersionId!
                            .Value)
                .Distinct()
                .ToArray();

        var versions =
            finalizedVersionIds.Length == 0
                ? new List<ArtifactVersion>()
                : await db
                    .Set<ArtifactVersion>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            finalizedVersionIds
                                .Contains(x.Id))
                    .OrderBy(x => x.Id)
                    .ToListAsync(
                        cancellationToken);

        var artifactById =
            artifacts.ToDictionary(x => x.Id);

        var versionById =
            versions.ToDictionary(x => x.Id);

        var evidenceState =
            requirements
                .Select(
                    requirement =>
                    {
                        Artifact? artifact =
                            null;

                        ArtifactVersion? version =
                            null;

                        if (
                            requirement.ArtifactId.HasValue &&
                            artifactById.TryGetValue(
                                requirement.ArtifactId.Value,
                                out var resolvedArtifact))
                        {
                            artifact =
                                resolvedArtifact;

                            if (
                                artifact
                                    .CurrentFinalizedVersionId
                                    .HasValue &&
                                versionById.TryGetValue(
                                    artifact
                                        .CurrentFinalizedVersionId
                                        .Value,
                                    out var resolvedVersion))
                            {
                                version =
                                    resolvedVersion;
                            }
                        }

                        var finalizedAndReleased =
                            artifact is not null &&
                            !artifact.IsDeleted &&
                            version is not null &&
                            string.Equals(
                                version.LifecycleState,
                                "Finalized",
                                StringComparison.Ordinal) &&
                            string.Equals(
                                version.StorageState,
                                "Released",
                                StringComparison.Ordinal);

                        var expired =
                            finalizedAndReleased &&
                            version!.ExpiresAtUtc.HasValue &&
                            version.ExpiresAtUtc.Value <=
                                asOfUtc;

                        var stale =
                            finalizedAndReleased &&
                            !expired &&
                            version!.FreshUntilUtc.HasValue &&
                            version.FreshUntilUtc.Value <=
                                asOfUtc;

                        var satisfied =
                            finalizedAndReleased &&
                            !expired;

                        return new
                        {
                            RequirementId =
                                requirement.Id,

                            requirement.ArtifactId,

                            ArtifactConcurrencyToken =
                                artifact?
                                    .ConcurrencyToken,

                            FinalizedArtifactVersionId =
                                artifact?
                                    .CurrentFinalizedVersionId,

                            ArtifactVersionNumber =
                                version?
                                    .VersionNumber,

                            ArtifactLifecycleState =
                                version?
                                    .LifecycleState,

                            ArtifactStorageState =
                                version?
                                    .StorageState,

                            FreshUntilUtc =
                                version?
                                    .FreshUntilUtc,

                            ExpiresAtUtc =
                                version?
                                    .ExpiresAtUtc,

                            Satisfied =
                                satisfied,

                            Stale =
                                stale,

                            Expired =
                                expired
                        };
                    })
                .OrderBy(x => x.RequirementId)
                .ToArray();

        var managedDocuments =
            await db
                .Set<ManagedDocument>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessment.Id &&
                        !x.IsArchived)
                .OrderBy(x => x.Id)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.WorkflowState,
                            x.IsFinalized,
                            x.CurrentVersionId,
                            x.CurrentContentRevisionId,
                            x.FinalizedDocumentVersionId,
                            x.FinalizedContentRevisionId,
                            x.ConcurrencyToken
                        })
                .ToListAsync(
                    cancellationToken);

        var ssp =
            await db
                .Set<AssessmentSystemSecurityPlan>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.AssessmentId ==
                            assessment.Id,
                    cancellationToken);

        var sspDocument =
            ssp is null
                ? null
                : managedDocuments
                    .SingleOrDefault(
                        x =>
                            x.Id ==
                                ssp.ManagedDocumentId);

        var findings =
            await db
                .Set<AssessmentFinding>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessment.Id &&
                        !x.IsArchived)
                .OrderBy(x => x.Id)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.LifecycleState,
                            x.ConcurrencyToken
                        })
                .ToListAsync(
                    cancellationToken);

        int FindingCount(
            string status) =>
            findings.Count(
                x =>
                    string.Equals(
                        x.LifecycleState,
                        status,
                        StringComparison.Ordinal));

        var plans =
            await db
                .Set<AssessmentPoamPlan>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessment.Id &&
                        !x.IsArchived &&
                        x.Status !=
                            PoamPlanStates.Closed &&
                        x.Status !=
                            PoamPlanStates.Cancelled)
                .OrderBy(x => x.Id)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.Status,
                            x.ConcurrencyToken
                        })
                .ToListAsync(
                    cancellationToken);

        var planIds =
            plans
                .Select(x => x.Id)
                .ToArray();

        var poamItems =
            planIds.Length == 0
                ? new List<AssessmentPoamItem>()
                : await db
                    .Set<AssessmentPoamItem>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            planIds.Contains(x.PlanId) &&
                            !x.IsArchived &&
                            x.Status !=
                                PoamItemStates.Closed)
                    .OrderBy(x => x.Id)
                    .ToListAsync(
                        cancellationToken);

        var normalizedPoamItems =
            poamItems
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.PlanId,
                            x.Status,
                            x.TargetCompletionDateUtc,
                            IsOverdue =
                                x.TargetCompletionDateUtc
                                    .HasValue &&
                                x.TargetCompletionDateUtc
                                    .Value <
                                    asOfUtc,
                            x.ConcurrencyToken
                        })
                .ToArray();

        var input =
            new AssessmentReadinessInputV2(
                TotalAssessableNodes:
                    totalNodes,

                DeterminedAssessmentNodes:
                    determined,

                MetAssessmentNodes:
                    met,

                NotMetAssessmentNodes:
                    notMet,

                NaAssessmentNodes:
                    na,

                RequiredArtifactRequirements:
                    requirements.Count,

                SatisfiedArtifactRequirements:
                    evidenceState.Count(
                        x => x.Satisfied),

                StaleArtifactRequirements:
                    evidenceState.Count(
                        x => x.Stale),

                ExpiredArtifactRequirements:
                    evidenceState.Count(
                        x => x.Expired),

                ManagedDocumentCount:
                    managedDocuments.Count,

                FinalizedManagedDocumentCount:
                    managedDocuments.Count(
                        x => x.IsFinalized),

                SystemSecurityPlanCount:
                    ssp is null
                        ? 0
                        : 1,

                FinalizedSystemSecurityPlanCount:
                    ssp is not null &&
                    sspDocument?.IsFinalized == true
                        ? 1
                        : 0,

                OpenFindings:
                    FindingCount("Open"),

                UnderReviewFindings:
                    FindingCount("UnderReview"),

                ResolvedFindings:
                    FindingCount("Resolved"),

                ClosedFindings:
                    FindingCount("Closed"),

                ActivePoamItems:
                    normalizedPoamItems.Length,

                OverduePoamItems:
                    normalizedPoamItems.Count(
                        x => x.IsOverdue));

        /*
         * This source object contains only Target Organization
         * Assessment state and resolved evidence state.
         *
         * It intentionally excludes Artifact Definition
         * content, reusable mappings, Artimation recipes,
         * selectors, queries, connection secrets, and other
         * Provider methodology.
         */
        var fingerprintSource =
            new
            {
                PolicyProfile =
                    ReadinessPolicyProfiles.Current,

                Assessment =
                    new
                    {
                        assessment.Id,
                        assessment.FrameworkVersionId,
                        assessment.VersionNumber,
                        assessment.ConcurrencyToken,
                        assessment.IsFinalized
                    },

                Nodes =
                    nodes,

                Evidence =
                    evidenceState,

                Documents =
                    managedDocuments,

                Ssp =
                    ssp is null
                        ? null
                        : new
                        {
                            ssp.Id,
                            ssp.ManagedDocumentId,
                            ssp.ConcurrencyToken,

                            ManagedDocumentIsFinalized =
                                sspDocument?
                                    .IsFinalized,

                            ManagedDocumentConcurrencyToken =
                                sspDocument?
                                    .ConcurrencyToken
                        },

                Findings =
                    findings,

                PoamPlans =
                    plans,

                PoamItems =
                    normalizedPoamItems,

                Input =
                    input
            };

        var normalizedJson =
            JsonSerializer.Serialize(
                fingerprintSource);

        var fingerprint =
            Convert.ToHexString(
                    SHA256.HashData(
                        Encoding.UTF8.GetBytes(
                            normalizedJson)))
                .ToLowerInvariant();

        var provenanceJson =
            JsonSerializer.Serialize(
                new
                {
                    AsOfUtc =
                        asOfUtc,

                    FingerprintSource =
                        fingerprintSource
                });

        return new(
            input,
            fingerprint,
            provenanceJson);
    }
}