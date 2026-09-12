using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks.Reconciliation;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Frameworks;

public static class BuiltInCmmcFrameworkSynchronizer
{
    private const string LegacyRevision =
        "CMMC-32CFR170-V1";

    private const string LegacyVersionLabel =
        "32 CFR Part 170";

    private const string LegacyCatalogFingerprint =
        "6a9aeaa6ea4c749e5bb6ccbd54237adc2c0a3032f232cfe453958221f480d3ec";

    public static async Task<int>
        SynchronizeAsync(
            TenantDbContext db,
            Guid organizationId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (organizationId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "A valid target organization is required to synchronize CMMC baselines.");
        }

        var catalog =
            BuiltInCmmcFrameworkCatalog
                .Current;

        var specifications =
            catalog.Frameworks
                .ToArray();

        var frameworkIds =
            specifications
                .Select(
                    x =>
                        FrameworkId(
                            x))
                .ToArray();

        var frameworkCodes =
            specifications
                .Select(x => x.Code)
                .ToArray();

        var existing =
            await db.Frameworks
                .Where(
                    x =>
                        frameworkIds.Contains(
                            x.Id) ||
                        frameworkCodes.Contains(
                            x.Code))
                .Include(x => x.Versions)
                    .ThenInclude(x => x.Nodes)
                .Include(x => x.Versions)
                    .ThenInclude(
                        x => x.ScoringProfile)
                    .ThenInclude(
                        x => x!.Rules)
                .ToListAsync(
                    cancellationToken);

        var changed =
            0;

        foreach (var specification in specifications)
        {
            var expectedFrameworkId =
                FrameworkId(
                    specification);

            var matches =
                existing
                    .Where(
                        x =>
                            x.Id ==
                                expectedFrameworkId ||
                            string.Equals(
                                x.Code,
                                specification.Code,
                                StringComparison.Ordinal))
                    .ToArray();

            if (matches.Length == 0)
            {
                var framework =
                    BuildCurrentFramework(
                        specification,
                        organizationId,
                        catalog.CatalogFingerprint);

                db.Frameworks.Add(
                    framework);

                db.FrameworkAuditEvents.Add(
                    CreateAuditEvent(
                        framework,
                        specification,
                        organizationId,
                        catalog));

                changed++;

                continue;
            }

            if (matches.Length != 1)
            {
                throw Drift(
                    specification.Code,
                    "multiple records resolve to the authoritative framework identity");
            }

            var actual =
                matches[0];

            ValidateStableFramework(
                actual,
                specification,
                organizationId);

            var legacyVersionId =
                LegacyVersionId(
                    specification);

            var currentVersionId =
                CurrentVersionId(
                    specification);

            var recognizedVersionIds =
                new HashSet<Guid>
                {
                    legacyVersionId,
                    currentVersionId
                };

            /*
             * STEP238GB_R7_GOVERNED_CORRECTED_VERSION_RECOGNITION
             *
             * The corrected CMMC version is a deterministic,
             * system-governed authoritative version created by the
             * controlled reconciliation lifecycle. Recognize only
             * that exact candidate ID and only for canonical
             * CMMC-L2-R2. Every other unexpected authoritative
             * Framework Version continues to fail closed.
             */
            if (
                string.Equals(
                    specification.Code,
                    CmmcCorrectedFrameworkCandidateStager
                        .FrameworkCode,
                    StringComparison.Ordinal))
            {
                recognizedVersionIds.Add(
                    CmmcCorrectedFrameworkCandidateStager
                        .CandidateVersionId);
            }

            var unexpectedVersions =
                actual.Versions
                    .Where(
                        x =>
                            !recognizedVersionIds.Contains(
                                x.Id))
                    .ToArray();

            if (unexpectedVersions.Length > 0)
            {
                throw Drift(
                    specification.Code,
                    "an unknown authoritative framework version exists");
            }

            var legacyVersion =
                actual.Versions
                    .SingleOrDefault(
                        x =>
                            x.Id ==
                                legacyVersionId);

            var currentVersion =
                actual.Versions
                    .SingleOrDefault(
                        x =>
                            x.Id ==
                                currentVersionId);

            if (legacyVersion is not null)
            {
                ValidateVersion(
                    legacyVersion,
                    BuildLegacyVersion(
                        specification,
                        actual.Id),
                    specification.Code,
                    validateGuidance: false);
            }

            if (currentVersion is not null)
            {
                ValidateVersion(
                    currentVersion,
                    BuildCurrentVersion(
                        specification,
                        actual.Id,
                        catalog.CatalogFingerprint),
                    specification.Code,
                    validateGuidance: true);
            }

            /*
             * STEP238GB_R7_CORRECTED_VERSION_LIFECYCLE_VALIDATION
             *
             * Recognition does not imply trust. If the deterministic
             * corrected candidate exists, validate its lifecycle state
             * and full governed content against the embedded
             * authoritative source before synchronization continues.
             */
            FrameworkVersion? correctedCandidateVersion =
                null;

            if (
                string.Equals(
                    specification.Code,
                    CmmcCorrectedFrameworkCandidateStager
                        .FrameworkCode,
                    StringComparison.Ordinal))
            {
                correctedCandidateVersion =
                    actual.Versions
                        .SingleOrDefault(
                            value =>
                                value.Id ==
                                CmmcCorrectedFrameworkCandidateStager
                                    .CandidateVersionId);

                if (correctedCandidateVersion is not null)
                {
                    Require(
                        currentVersion is not null,
                        specification.Code,
                        "corrected candidate source current version");

                    var correctedCandidateIsCurrent =
                        actual.CurrentPublishedVersionId ==
                        correctedCandidateVersion.Id;

                    Require(
                        string.Equals(
                            correctedCandidateVersion.Status,
                            correctedCandidateIsCurrent
                                ? FrameworkVersionStatuses.Published
                                : FrameworkVersionStatuses.Draft,
                            StringComparison.Ordinal),
                        specification.Code,
                        correctedCandidateIsCurrent
                            ? "activated corrected candidate publication state"
                            : "staged corrected candidate draft state");

                    CmmcCorrectedFrameworkCandidateStager
                        .ValidateCandidateContentForLifecycle(
                            currentVersion!,
                            correctedCandidateVersion);
                }
            }

            if (
                legacyVersion is null &&
                currentVersion is null
            ) {
                throw Drift(
                    specification.Code,
                    "no recognized authoritative framework version exists");
            }

            if (currentVersion is null)
            {
                Require(
                    legacyVersion is not null,
                    specification.Code,
                    "legacy version required for upgrade");

                Require(
                    actual.CurrentPublishedVersionId ==
                        legacyVersionId,
                    specification.Code,
                    "legacy published version pointer");

                Require(
                    actual.ConcurrencyToken ==
                        LegacyFrameworkToken(
                            specification),
                    specification.Code,
                    "legacy framework concurrency token");

                var newVersion =
                    BuildCurrentVersion(
                        specification,
                        actual.Id,
                        catalog.CatalogFingerprint);

                db.FrameworkVersions.Add(
                    newVersion);

                actual.CurrentPublishedVersionId =
                    newVersion.Id;

                actual.ConcurrencyToken =
                    CurrentFrameworkToken(
                        specification,
                        catalog.CatalogFingerprint);

                actual.UpdatedByUserId =
                    BuiltInCmmcFrameworkCatalog
                        .SystemUserId;

                actual.UpdatedAtUtc =
                    DateTime.UtcNow;

                db.FrameworkAuditEvents.Add(
                    CreateAuditEvent(
                        actual,
                        specification,
                        organizationId,
                        catalog));

                changed++;

                continue;
            }

            /*
             * STEP238GA_ACTIVATED_CORRECTED_CANDIDATE
             *
             * The original embedded baseline remains immutable and
             * available for historical Assessments. Once the corrected
             * CMMC candidate has completed governed activation, startup
             * synchronization must recognize that explicit lifecycle
             * state rather than attempting to restore the prior pointer.
             */
            if (
                string.Equals(
                    specification.Code,
                    CmmcCorrectedFrameworkCandidateStager
                        .FrameworkCode,
                    StringComparison.Ordinal) &&
                actual.CurrentPublishedVersionId ==
                    CmmcCorrectedFrameworkCandidateStager
                        .CandidateVersionId)
            {
                var activatedCandidate =
                    actual.Versions
                        .SingleOrDefault(
                            value =>
                                value.Id ==
                                CmmcCorrectedFrameworkCandidateStager
                                    .CandidateVersionId);

                Require(
                    activatedCandidate is not null,
                    specification.Code,
                    "activated corrected candidate version");

                Require(
                    string.Equals(
                        activatedCandidate!.Status,
                        FrameworkVersionStatuses.Published,
                        StringComparison.Ordinal),
                    specification.Code,
                    "activated corrected candidate publication state");

                Require(
                    string.Equals(
                        activatedCandidate.VersionLabel,
                        CmmcCorrectedFrameworkCandidateStager
                            .CandidateVersionLabel,
                        StringComparison.Ordinal),
                    specification.Code,
                    "activated corrected candidate version label");

                Require(
                    actual.ConcurrencyToken ==
                        CmmcCorrectedFrameworkActivationService
                            .ActivatedFrameworkToken,
                    specification.Code,
                    "activated corrected Framework concurrency token");

                Require(
                    activatedCandidate.ConcurrencyToken ==
                        CmmcCorrectedFrameworkActivationService
                            .ActivatedCandidateVersionToken,
                    specification.Code,
                    "activated corrected Framework Version concurrency token");

                var semanticBridgeCount =
                    await db.Set<
                            FrameworkVersionSemanticBridge>()
                        .AsNoTracking()
                        .CountAsync(
                            bridge =>
                                bridge.FrameworkId ==
                                    actual.Id &&
                                bridge.SourceFrameworkVersionId ==
                                    currentVersionId &&
                                bridge.TargetFrameworkVersionId ==
                                    activatedCandidate.Id &&
                                bridge.RelationshipType ==
                                    FrameworkVersionSemanticRelationshipTypes
                                        .SemanticEquivalent,
                            cancellationToken);

                Require(
                    semanticBridgeCount == 1,
                    specification.Code,
                    "activated corrected candidate semantic bridge");

                CmmcCorrectedFrameworkCandidateStager
                    .ValidateCandidateContentForLifecycle(
                        currentVersion,
                        activatedCandidate);

                continue;
            }
            Require(
                actual.CurrentPublishedVersionId ==
                    currentVersionId,
                specification.Code,
                "current published version pointer");

            Require(
                actual.ConcurrencyToken ==
                    CurrentFrameworkToken(
                        specification,
                        catalog.CatalogFingerprint),
                specification.Code,
                "current framework concurrency token");
        }

        if (changed > 0)
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }

        return changed;
    }

    private static Guid FrameworkId(
        CmmcBaselineFramework specification) =>
        BuiltInCmmcFrameworkCatalog
            .DeterministicGuid(
                $"framework:{specification.Key}");

    private static Guid LegacyVersionId(
        CmmcBaselineFramework specification) =>
        BuiltInCmmcFrameworkCatalog
            .DeterministicGuid(
                $"version:{specification.Key}:{LegacyRevision}");

    private static Guid CurrentVersionId(
        CmmcBaselineFramework specification) =>
        BuiltInCmmcFrameworkCatalog
            .DeterministicGuid(
                $"version:{specification.Key}:release:{specification.ReleaseKey}");

    private static Guid LegacyFrameworkToken(
        CmmcBaselineFramework specification) =>
        BuiltInCmmcFrameworkCatalog
            .DeterministicGuid(
                $"framework-token:{specification.Key}:{LegacyCatalogFingerprint}");

    private static Guid CurrentFrameworkToken(
        CmmcBaselineFramework specification,
        string catalogFingerprint) =>
        BuiltInCmmcFrameworkCatalog
            .DeterministicGuid(
                $"framework-token:{specification.Key}:{catalogFingerprint}");

    private static FrameworkDefinition
        BuildCurrentFramework(
            CmmcBaselineFramework specification,
            Guid organizationId,
            string catalogFingerprint)
    {
        var now =
            DateTime.UtcNow;

        var framework =
            new FrameworkDefinition
            {
                Id =
                    FrameworkId(
                        specification),

                Code =
                    specification.Code,

                Name =
                    specification.Name,

                Description =
                    specification.Description,

                Layer =
                    FrameworkLayers
                        .Authoritative,

                OriginOrganizationId =
                    organizationId,

                CurrentPublishedVersionId =
                    CurrentVersionId(
                        specification),

                IsArchived =
                    false,

                ConcurrencyToken =
                    CurrentFrameworkToken(
                        specification,
                        catalogFingerprint),

                CreatedByUserId =
                    BuiltInCmmcFrameworkCatalog
                        .SystemUserId,

                UpdatedByUserId =
                    null,

                CreatedAtUtc =
                    now,

                UpdatedAtUtc =
                    null
            };

        framework.Versions.Add(
            BuildCurrentVersion(
                specification,
                framework.Id,
                catalogFingerprint));

        return framework;
    }

    private static FrameworkDefinition
        BuildLegacyFramework(
            CmmcBaselineFramework specification,
            Guid organizationId)
    {
        var now =
            DateTime.UtcNow;

        var framework =
            new FrameworkDefinition
            {
                Id =
                    FrameworkId(
                        specification),

                Code =
                    specification.Code,

                Name =
                    specification.Name,

                Description =
                    specification.Description,

                Layer =
                    FrameworkLayers
                        .Authoritative,

                OriginOrganizationId =
                    organizationId,

                CurrentPublishedVersionId =
                    LegacyVersionId(
                        specification),

                IsArchived =
                    false,

                ConcurrencyToken =
                    LegacyFrameworkToken(
                        specification),

                CreatedByUserId =
                    BuiltInCmmcFrameworkCatalog
                        .SystemUserId,

                UpdatedByUserId =
                    null,

                CreatedAtUtc =
                    now,

                UpdatedAtUtc =
                    null
            };

        framework.Versions.Add(
            BuildLegacyVersion(
                specification,
                framework.Id));

        return framework;
    }

    private static FrameworkVersion
        BuildCurrentVersion(
            CmmcBaselineFramework specification,
            Guid frameworkId,
            string catalogFingerprint)
    {
        var versionId =
            CurrentVersionId(
                specification);

        var scoringProfileId =
            BuiltInCmmcFrameworkCatalog
                .DeterministicGuid(
                    $"scoring:{specification.Key}:release:{specification.ReleaseKey}");

        var now =
            DateTime.UtcNow;

        var version =
            CreateVersion(
                specification,
                frameworkId,
                versionId,
                scoringProfileId,
                specification.VersionLabel,
                BuiltInCmmcFrameworkCatalog
                    .DeterministicGuid(
                        $"version-token:{specification.Key}:release:{specification.ReleaseKey}:{catalogFingerprint}"),
                now);

        var scoringProfile =
            CreateScoringProfile(
                specification,
                versionId,
                scoringProfileId);

        version.ScoringProfile =
            scoringProfile;

        var familyNodes =
            new Dictionary<
                string,
                FrameworkNode>(
                    StringComparer.Ordinal);

        var familyOrder =
            0;

        foreach (
            var family
            in specification.Requirements
                .GroupBy(
                    x => x.FamilyCode,
                    StringComparer.Ordinal)
                .Select(x => x.First()))
        {
            familyOrder++;

            var familyNode =
                new FrameworkNode
                {
                    Id =
                        BuiltInCmmcFrameworkCatalog
                            .DeterministicGuid(
                                $"node:{specification.Key}:release:{specification.ReleaseKey}:family:{family.FamilyCode}"),

                    LogicalNodeId =
                        BuiltInCmmcFrameworkCatalog
                            .DeterministicGuid(
                                $"logical:family:{family.FamilyCode}"),

                    FrameworkVersionId =
                        versionId,

                    ParentNodeId =
                        null,

                    Key =
                        $"family:{family.FamilyCode}",

                    CanonicalType =
                        FrameworkNodeTypes
                            .Family,

                    DisplayType =
                        "Domain",

                    Code =
                        family.FamilyCode,

                    Title =
                        family.FamilyName,

                    Description =
                        null,

                    Guidance =
                        null,

                    SortOrder =
                        familyOrder *
                        100000,

                    IsAssessable =
                        false,

                    IsScoreBearing =
                        false,

                    AllowNotApplicable =
                        false,

                    RollupFromChildren =
                        true,

                    InheritanceAllowed =
                        false,

                    IsSupplemental =
                        false
                };

            familyNodes[
                family.FamilyCode
            ] =
                familyNode;

            version.Nodes.Add(
                familyNode);
        }

        var childOrders =
            new Dictionary<
                string,
                int>(
                    StringComparer.Ordinal);

        foreach (
            var requirement
            in specification.Requirements)
        {
            childOrders.TryGetValue(
                requirement.FamilyCode,
                out var childOrder);

            childOrder++;

            childOrders[
                requirement.FamilyCode
            ] =
                childOrder;

            var requirementNodeId =
                BuiltInCmmcFrameworkCatalog
                    .DeterministicGuid(
                        $"node:{specification.Key}:release:{specification.ReleaseKey}:requirement:{requirement.Code}");

            var requirementSortOrder =
                familyNodes[
                    requirement.FamilyCode
                ].SortOrder +
                childOrder *
                100;

            var requirementNode =
                new FrameworkNode
                {
                    Id =
                        requirementNodeId,

                    LogicalNodeId =
                        BuiltInCmmcFrameworkCatalog
                            .DeterministicGuid(
                                $"logical:requirement:{requirement.LogicalKey}"),

                    FrameworkVersionId =
                        versionId,

                    ParentNodeId =
                        familyNodes[
                            requirement.FamilyCode
                        ].Id,

                    Key =
                        requirement.Code,

                    CanonicalType =
                        FrameworkNodeTypes
                            .Requirement,

                    DisplayType =
                        "Security Requirement",

                    Code =
                        requirement.Code,

                    Title =
                        requirement.Title,

                    Description =
                        requirement.Description,

                    Guidance =
                        requirement.Guidance,

                    SortOrder =
                        requirementSortOrder,

                    IsAssessable =
                        false,

                    IsScoreBearing =
                        requirement.ScoreBearing,

                    AllowNotApplicable =
                        false,

                    RollupFromChildren =
                        true,

                    InheritanceAllowed =
                        false,

                    IsSupplemental =
                        false
                };

            version.Nodes.Add(
                requirementNode);

            var objectiveOrder =
                0;

            foreach (
                var objective
                in requirement.Objectives)
            {
                objectiveOrder++;

                var objectiveNode =
                    new FrameworkNode
                    {
                        Id =
                            BuiltInCmmcFrameworkCatalog
                                .DeterministicGuid(
                                    $"node:{specification.Key}:release:{specification.ReleaseKey}:objective:{objective.LogicalKey}"),

                        LogicalNodeId =
                            BuiltInCmmcFrameworkCatalog
                                .DeterministicGuid(
                                    $"logical:objective:{objective.LogicalKey}"),

                        FrameworkVersionId =
                            versionId,

                        ParentNodeId =
                            requirementNodeId,

                        Key =
                            objective.Code,

                        CanonicalType =
                            FrameworkNodeTypes
                                .Objective,

                        DisplayType =
                            string.Equals(
                                objective.ObjectiveType,
                                "ODP",
                                StringComparison.Ordinal)
                                ? "Organization-Defined Parameter"
                                : "Assessment Objective",

                        Code =
                            objective.Code,

                        Title =
                            objective.Title,

                        Description =
                            objective.Description,

                        Guidance =
                            null,

                        SortOrder =
                            requirementSortOrder +
                            objectiveOrder,

                        IsAssessable =
                            true,

                        IsScoreBearing =
                            false,

                        AllowNotApplicable =
                            true,

                        RollupFromChildren =
                            false,

                        InheritanceAllowed =
                            true,

                        IsSupplemental =
                            false
                    };

                version.Nodes.Add(
                    objectiveNode);
            }

            if (!requirement.ScoreBearing)
            {
                continue;
            }

            scoringProfile.Rules.Add(
                new FrameworkScoringRule
                {
                    Id =
                        BuiltInCmmcFrameworkCatalog
                            .DeterministicGuid(
                                $"score-rule:{specification.Key}:release:{specification.ReleaseKey}:{requirement.Code}"),

                    FrameworkScoringProfileId =
                        scoringProfileId,

                    FrameworkNodeId =
                        requirementNodeId,

                    MetDelta =
                        0m,

                    NeedsEvidenceDelta =
                        0m,

                    NotMetDelta =
                        -requirement
                            .NotMetDeduction,

                    NotApplicableDelta =
                        0m,

                    IsRequiredForCompletion =
                        true
                });
        }

        return version;
    }

    private static FrameworkVersion
        BuildLegacyVersion(
            CmmcBaselineFramework specification,
            Guid frameworkId)
    {
        var versionId =
            LegacyVersionId(
                specification);

        var scoringProfileId =
            BuiltInCmmcFrameworkCatalog
                .DeterministicGuid(
                    $"scoring:{specification.Key}:{LegacyRevision}");

        var now =
            DateTime.UtcNow;

        var version =
            CreateVersion(
                specification,
                frameworkId,
                versionId,
                scoringProfileId,
                LegacyVersionLabel,
                BuiltInCmmcFrameworkCatalog
                    .DeterministicGuid(
                        $"version-token:{specification.Key}:{LegacyCatalogFingerprint}"),
                now);

        var scoringProfile =
            CreateScoringProfile(
                specification,
                versionId,
                scoringProfileId);

        version.ScoringProfile =
            scoringProfile;

        var familyNodes =
            new Dictionary<
                string,
                FrameworkNode>(
                    StringComparer.Ordinal);

        var familyOrder =
            0;

        foreach (
            var family
            in specification.Requirements
                .GroupBy(
                    x => x.FamilyCode,
                    StringComparer.Ordinal)
                .Select(x => x.First()))
        {
            familyOrder++;

            var familyNode =
                new FrameworkNode
                {
                    Id =
                        BuiltInCmmcFrameworkCatalog
                            .DeterministicGuid(
                                $"node:{specification.Key}:{LegacyRevision}:family:{family.FamilyCode}"),

                    LogicalNodeId =
                        BuiltInCmmcFrameworkCatalog
                            .DeterministicGuid(
                                $"logical:family:{family.FamilyCode}"),

                    FrameworkVersionId =
                        versionId,

                    ParentNodeId =
                        null,

                    Key =
                        $"family:{family.FamilyCode}",

                    CanonicalType =
                        FrameworkNodeTypes
                            .Family,

                    DisplayType =
                        "Domain",

                    Code =
                        family.FamilyCode,

                    Title =
                        family.FamilyName,

                    Description =
                        null,

                    Guidance =
                        null,

                    SortOrder =
                        familyOrder *
                        10000,

                    IsAssessable =
                        false,

                    IsScoreBearing =
                        false,

                    AllowNotApplicable =
                        false,

                    RollupFromChildren =
                        true,

                    InheritanceAllowed =
                        false,

                    IsSupplemental =
                        false
                };

            familyNodes[
                family.FamilyCode
            ] =
                familyNode;

            version.Nodes.Add(
                familyNode);
        }

        var childOrders =
            new Dictionary<
                string,
                int>(
                    StringComparer.Ordinal);

        foreach (
            var requirement
            in specification.Requirements)
        {
            childOrders.TryGetValue(
                requirement.FamilyCode,
                out var childOrder);

            childOrder++;

            childOrders[
                requirement.FamilyCode
            ] =
                childOrder;

            var nodeId =
                BuiltInCmmcFrameworkCatalog
                    .DeterministicGuid(
                        $"node:{specification.Key}:{LegacyRevision}:requirement:{requirement.Code}");

            var node =
                new FrameworkNode
                {
                    Id =
                        nodeId,

                    LogicalNodeId =
                        BuiltInCmmcFrameworkCatalog
                            .DeterministicGuid(
                                $"logical:requirement:{requirement.LogicalKey}"),

                    FrameworkVersionId =
                        versionId,

                    ParentNodeId =
                        familyNodes[
                            requirement.FamilyCode
                        ].Id,

                    Key =
                        requirement.Code,

                    CanonicalType =
                        FrameworkNodeTypes
                            .Requirement,

                    DisplayType =
                        "Security Requirement",

                    Code =
                        requirement.Code,

                    Title =
                        requirement.Title,

                    Description =
                        requirement.Description,

                    Guidance =
                        requirement.Guidance,

                    SortOrder =
                        familyNodes[
                            requirement.FamilyCode
                        ].SortOrder +
                        childOrder,

                    IsAssessable =
                        true,

                    IsScoreBearing =
                        requirement.ScoreBearing,

                    AllowNotApplicable =
                        true,

                    RollupFromChildren =
                        false,

                    InheritanceAllowed =
                        true,

                    IsSupplemental =
                        false
                };

            version.Nodes.Add(
                node);

            if (!requirement.ScoreBearing)
            {
                continue;
            }

            scoringProfile.Rules.Add(
                new FrameworkScoringRule
                {
                    Id =
                        BuiltInCmmcFrameworkCatalog
                            .DeterministicGuid(
                                $"score-rule:{specification.Key}:{LegacyRevision}:{requirement.Code}"),

                    FrameworkScoringProfileId =
                        scoringProfileId,

                    FrameworkNodeId =
                        nodeId,

                    MetDelta =
                        0m,

                    NeedsEvidenceDelta =
                        0m,

                    NotMetDelta =
                        -requirement
                            .NotMetDeduction,

                    NotApplicableDelta =
                        0m,

                    IsRequiredForCompletion =
                        true
                });
        }

        return version;
    }

    private static FrameworkVersion
        CreateVersion(
            CmmcBaselineFramework specification,
            Guid frameworkId,
            Guid versionId,
            Guid scoringProfileId,
            string versionLabel,
            Guid concurrencyToken,
            DateTime now)
    {
        _ =
            scoringProfileId;

        return new FrameworkVersion
        {
            Id =
                versionId,

            FrameworkId =
                frameworkId,

            VersionLabel =
                versionLabel,

            Revision =
                specification.Revision,

            Level =
                specification.Level,

            Profile =
                specification.Profile,

            Status =
                FrameworkVersionStatuses
                    .Published,

            TerminologyJson =
                null,

            ConcurrencyToken =
                concurrencyToken,

            CreatedByUserId =
                BuiltInCmmcFrameworkCatalog
                    .SystemUserId,

            UpdatedByUserId =
                null,

            PublishedByUserId =
                BuiltInCmmcFrameworkCatalog
                    .SystemUserId,

            CreatedAtUtc =
                now,

            UpdatedAtUtc =
                null,

            PublishedAtUtc =
                now
        };
    }

    private static FrameworkScoringProfile
        CreateScoringProfile(
            CmmcBaselineFramework specification,
            Guid versionId,
            Guid scoringProfileId) =>
        new()
        {
            Id =
                scoringProfileId,

            FrameworkVersionId =
                versionId,

            Name =
                specification
                    .Scoring
                    .Name,

            Method =
                specification
                    .Scoring
                    .Method,

            PresetKey =
                specification
                    .Scoring
                    .PresetKey,

            InitialScore =
                specification
                    .Scoring
                    .InitialScore,

            AllowNegativeScores =
                specification
                    .Scoring
                    .AllowNegativeScores,

            MinimumScore =
                specification
                    .Scoring
                    .MinimumScore,

            MaximumScore =
                specification
                    .Scoring
                    .MaximumScore
        };

    private static FrameworkAuditEvent
        CreateAuditEvent(
            FrameworkDefinition framework,
            CmmcBaselineFramework specification,
            Guid organizationId,
            CmmcBaselineCatalog catalog) =>
        new()
        {
            Id =
                BuiltInCmmcFrameworkCatalog
                    .DeterministicGuid(
                        $"audit:{organizationId}:{specification.Code}:{specification.ReleaseKey}:{catalog.CatalogFingerprint}"),

            FrameworkId =
                framework.Id,

            FrameworkVersionId =
                CurrentVersionId(
                    specification),

            EventType =
                "framework.authoritative.synchronized",

            UserId =
                BuiltInCmmcFrameworkCatalog
                    .SystemUserId,

            TargetOrganizationId =
                organizationId,

            ActorOrganizationId =
                null,

            AccessPath =
                "SystemProvisioning",

            Designation =
                null,

            AccessGrantId =
                null,

            DetailsJson =
                JsonSerializer.Serialize(
                    new
                    {
                        catalog.PolicyProfile,
                        catalog.SnapshotDate,
                        catalog.CatalogFingerprint,
                        specification.Code,
                        specification.ReleaseKey,
                        specification.VersionLabel,
                        specification.Revision
                    }),

            OccurredAtUtc =
                DateTime.UtcNow
        };

    private static void ValidateStableFramework(
        FrameworkDefinition actual,
        CmmcBaselineFramework expected,
        Guid organizationId)
    {
        Require(
            actual.Id ==
                FrameworkId(
                    expected),
            expected.Code,
            "framework ID");

        Require(
            Equal(
                actual.Code,
                expected.Code),
            expected.Code,
            "framework code");

        Require(
            Equal(
                actual.Name,
                expected.Name),
            expected.Code,
            "framework name");

        Require(
            Equal(
                actual.Description,
                expected.Description),
            expected.Code,
            "framework description");

        Require(
            Equal(
                actual.Layer,
                FrameworkLayers
                    .Authoritative),
            expected.Code,
            "framework layer");

        Require(
            actual.OriginOrganizationId ==
                organizationId,
            expected.Code,
            "origin organization");

        Require(
            !actual.IsArchived,
            expected.Code,
            "framework archived state");

        Require(
            actual.CreatedByUserId ==
                BuiltInCmmcFrameworkCatalog
                    .SystemUserId,
            expected.Code,
            "framework creation identity");
    }

    private static void ValidateVersion(
        FrameworkVersion actual,
        FrameworkVersion expected,
        string frameworkCode,
        bool validateGuidance)
    {
        Require(
            actual.Id ==
                expected.Id,
            frameworkCode,
            "version ID");

        Require(
            actual.FrameworkId ==
                expected.FrameworkId,
            frameworkCode,
            "version framework ID");

        Require(
            Equal(
                actual.VersionLabel,
                expected.VersionLabel),
            frameworkCode,
            "version label");

        Require(
            Equal(
                actual.Revision,
                expected.Revision),
            frameworkCode,
            "version revision");

        Require(
            Equal(
                actual.Level,
                expected.Level),
            frameworkCode,
            "version level");

        Require(
            Equal(
                actual.Profile,
                expected.Profile),
            frameworkCode,
            "version profile");

        Require(
            Equal(
                actual.Status,
                FrameworkVersionStatuses
                    .Published),
            frameworkCode,
            "version status");

        Require(
            Equal(
                actual.TerminologyJson,
                expected.TerminologyJson),
            frameworkCode,
            "version terminology");

        Require(
            actual.ConcurrencyToken ==
                expected.ConcurrencyToken,
            frameworkCode,
            "version concurrency token");

        Require(
            actual.Nodes.Count ==
                expected.Nodes.Count,
            frameworkCode,
            "version node count");

        var actualNodes =
            actual.Nodes.ToDictionary(
                x => x.Id);

        foreach (var expectedNode in expected.Nodes)
        {
            if (!actualNodes.TryGetValue(
                    expectedNode.Id,
                    out var actualNode))
            {
                throw Drift(
                    frameworkCode,
                    $"node '{expectedNode.Code}' is missing");
            }

            ValidateNode(
                actualNode,
                expectedNode,
                frameworkCode,
                validateGuidance);
        }

        Require(
            actual.ScoringProfile is not null,
            frameworkCode,
            "scoring profile");

        Require(
            expected.ScoringProfile is not null,
            frameworkCode,
            "expected scoring profile");

        ValidateScoringProfile(
            actual.ScoringProfile!,
            expected.ScoringProfile!,
            frameworkCode);
    }

    private static void ValidateNode(
        FrameworkNode actual,
        FrameworkNode expected,
        string frameworkCode,
        bool validateGuidance)
    {
        var differences =
            new List<string>();

        if (actual.Id != expected.Id)
        {
            differences.Add(
                nameof(FrameworkNode.Id));
        }

        if (
            actual.LogicalNodeId !=
            expected.LogicalNodeId)
        {
            differences.Add(
                nameof(FrameworkNode.LogicalNodeId));
        }

        if (
            actual.FrameworkVersionId !=
            expected.FrameworkVersionId)
        {
            differences.Add(
                nameof(FrameworkNode.FrameworkVersionId));
        }

        if (
            actual.ParentNodeId !=
            expected.ParentNodeId)
        {
            differences.Add(
                nameof(FrameworkNode.ParentNodeId));
        }

        if (!Equal(
                actual.Key,
                expected.Key))
        {
            differences.Add(
                nameof(FrameworkNode.Key));
        }

        if (!Equal(
                actual.CanonicalType,
                expected.CanonicalType))
        {
            differences.Add(
                nameof(FrameworkNode.CanonicalType));
        }

        if (!Equal(
                actual.DisplayType,
                expected.DisplayType))
        {
            differences.Add(
                nameof(FrameworkNode.DisplayType));
        }

        if (!Equal(
                actual.Code,
                expected.Code))
        {
            differences.Add(
                nameof(FrameworkNode.Code));
        }

        if (!Equal(
                actual.Title,
                expected.Title))
        {
            differences.Add(
                nameof(FrameworkNode.Title));
        }

        if (!Equal(
                actual.Description,
                expected.Description))
        {
            differences.Add(
                nameof(FrameworkNode.Description));
        }

        if (
            validateGuidance &&
            !Equal(
                actual.Guidance,
                expected.Guidance))
        {
            differences.Add(
                nameof(FrameworkNode.Guidance));
        }

        if (
            actual.SortOrder !=
            expected.SortOrder)
        {
            differences.Add(
                nameof(FrameworkNode.SortOrder));
        }

        if (
            actual.IsAssessable !=
            expected.IsAssessable)
        {
            differences.Add(
                nameof(FrameworkNode.IsAssessable));
        }

        if (
            actual.IsScoreBearing !=
            expected.IsScoreBearing)
        {
            differences.Add(
                nameof(FrameworkNode.IsScoreBearing));
        }

        if (
            actual.AllowNotApplicable !=
            expected.AllowNotApplicable)
        {
            differences.Add(
                nameof(FrameworkNode.AllowNotApplicable));
        }

        if (
            actual.RollupFromChildren !=
            expected.RollupFromChildren)
        {
            differences.Add(
                nameof(FrameworkNode.RollupFromChildren));
        }

        if (
            actual.InheritanceAllowed !=
            expected.InheritanceAllowed)
        {
            differences.Add(
                nameof(FrameworkNode.InheritanceAllowed));
        }

        if (
            actual.IsSupplemental !=
            expected.IsSupplemental)
        {
            differences.Add(
                nameof(FrameworkNode.IsSupplemental));
        }

        Require(
            differences.Count == 0,
            frameworkCode,
            differences.Count == 0
                ? $"node '{expected.Code}'"
                : $"node '{expected.Code}' differs in field(s): {string.Join(", ", differences)}");
    }
    private static void ValidateScoringProfile(
        FrameworkScoringProfile actual,
        FrameworkScoringProfile expected,
        string frameworkCode)
    {
        Require(
            actual.Id ==
                expected.Id &&
            actual.FrameworkVersionId ==
                expected.FrameworkVersionId &&
            Equal(
                actual.Name,
                expected.Name) &&
            Equal(
                actual.Method,
                expected.Method) &&
            Equal(
                actual.PresetKey,
                expected.PresetKey) &&
            actual.InitialScore ==
                expected.InitialScore &&
            actual.AllowNegativeScores ==
                expected.AllowNegativeScores &&
            actual.MinimumScore ==
                expected.MinimumScore &&
            actual.MaximumScore ==
                expected.MaximumScore,
            frameworkCode,
            "scoring profile");

        Require(
            actual.Rules.Count ==
                expected.Rules.Count,
            frameworkCode,
            "scoring rule count");

        var actualRules =
            actual.Rules.ToDictionary(
                x => x.Id);

        foreach (var expectedRule in expected.Rules)
        {
            if (!actualRules.TryGetValue(
                    expectedRule.Id,
                    out var actualRule))
            {
                throw Drift(
                    frameworkCode,
                    $"scoring rule '{expectedRule.Id}' is missing");
            }

            Require(
                actualRule.FrameworkScoringProfileId ==
                    expectedRule.FrameworkScoringProfileId &&
                actualRule.FrameworkNodeId ==
                    expectedRule.FrameworkNodeId &&
                actualRule.MetDelta ==
                    expectedRule.MetDelta &&
                actualRule.NeedsEvidenceDelta ==
                    expectedRule.NeedsEvidenceDelta &&
                actualRule.NotMetDelta ==
                    expectedRule.NotMetDelta &&
                actualRule.NotApplicableDelta ==
                    expectedRule.NotApplicableDelta &&
                actualRule.IsRequiredForCompletion ==
                    expectedRule.IsRequiredForCompletion,
                frameworkCode,
                $"scoring rule '{expectedRule.Id}'");
        }
    }

    private static bool Equal(
        string? actual,
        string? expected) =>
        string.Equals(
            actual,
            expected,
            StringComparison.Ordinal);

    private static void Require(
        bool condition,
        string frameworkCode,
        string component)
    {
        if (!condition)
        {
            throw Drift(
                frameworkCode,
                component);
        }
    }

    private static InvalidOperationException Drift(
        string frameworkCode,
        string component) =>
        new(
            $"Authoritative CMMC baseline drift detected for '{frameworkCode}': {component}.");
}
