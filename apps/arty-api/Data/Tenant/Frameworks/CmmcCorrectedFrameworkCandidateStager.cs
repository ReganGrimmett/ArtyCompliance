using System.Reflection;
using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Frameworks;

public sealed record
    CmmcCorrectedFrameworkCandidateStageResult(
        Guid FrameworkId,
        Guid CurrentPublishedVersionId,
        Guid CandidateVersionId,
        string CandidateVersionLabel,
        string CandidateStatus,
        bool Created,
        int DomainCount,
        int ControlCount,
        int ObjectiveCount,
        string SourceSha256);

public static class
    CmmcCorrectedFrameworkCandidateStager
{
    public const string FrameworkCode =
        "CMMC-L2-R2";

    public const string CanonicalFrameworkKey =
        "arty:cmmc:l2-r2";

    public const string CandidateReleaseKey =
        "ARTY-CMMC-L2-R2-2026.09-OFFICIAL-SOURCE-V1";

    public const string CandidateVersionLabel =
        "CMMC Level 2 Rev 2 - Assessment Guide 2.13";

    public const string AuthoritativeSourceResourceName =
        "Arty.Cmmc.L2Rev2.AuthoritativeSource.json";

    public const string AuthoritativeSourceSha256 =
        "0dcaba1626a0d23893981d74dd3f0f2338fff54cece67d81bc811ce76392d867";

    public const string CorrectedWorkbookSha256 =
        "cfbac87abc012d6ac2cb58f19b521ce0da59c9bd6ccfc2e583d9924471913ec3";

    public static Guid CanonicalFrameworkId =>
        BuiltInCmmcFrameworkCatalog
            .DeterministicGuid(
                $"framework:{CanonicalFrameworkKey}");

    public static Guid CandidateVersionId =>
        BuiltInCmmcFrameworkCatalog
            .DeterministicGuid(
                $"version:{CanonicalFrameworkKey}:release:{CandidateReleaseKey}");

    public static async Task<
        CmmcCorrectedFrameworkCandidateStageResult>
        StageAsync(
            TenantDbContext db,
            Guid organizationId,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (organizationId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "A valid Target Organization is required to stage the corrected CMMC candidate.");
        }

        var manifest =
            LoadManifest();

        ValidateManifest(
            manifest);

        var framework =
            await db.Frameworks
                .Include(x => x.Versions)
                    .ThenInclude(x => x.Nodes)
                .Include(x => x.Versions)
                    .ThenInclude(x => x.ScoringProfile)
                        .ThenInclude(x => x!.Rules)
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            CanonicalFrameworkId &&
                        x.Code ==
                            FrameworkCode,
                    cancellationToken)
            ??
            throw new InvalidOperationException(
                "The canonical CMMC Level 2 Rev 2 Framework must exist before a corrected candidate can be staged.");

        ValidateFrameworkBoundary(
            framework,
            organizationId);

        if (!framework
                .CurrentPublishedVersionId
                .HasValue)
        {
            throw new InvalidOperationException(
                "The canonical CMMC Framework does not have a current published version.");
        }

        var currentPublishedVersionId =
            framework.CurrentPublishedVersionId.Value;

        var current =
            framework.Versions
                .SingleOrDefault(
                    x =>
                        x.Id ==
                        currentPublishedVersionId)
            ??
            throw new InvalidOperationException(
                "The canonical CMMC current published Framework Version could not be resolved.");

        if (!string.Equals(
                current.Status,
                FrameworkVersionStatuses.Published,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The canonical CMMC current Framework Version is not Published.");
        }

        ValidateCurrentStructure(
            current,
            manifest);

        var existing =
            framework.Versions
                .SingleOrDefault(
                    x =>
                        x.Id ==
                        CandidateVersionId);

        if (existing is not null)
        {
            ValidateCandidate(
                current,
                existing,
                manifest);

            return Result(
                framework,
                existing,
                currentPublishedVersionId,
                created: false);
        }

        var now =
            DateTime.UtcNow;

        var candidate =
            BuildCandidate(
                current,
                framework.Id,
                manifest,
                now);

        /*
         * Candidate IDs are deterministic and therefore non-default.
         * Register the new aggregate explicitly so EF treats the
         * Framework Version, Nodes, Scoring Profile and Scoring Rules
         * as inserts rather than inferring state through the existing
         * Framework navigation graph.
         */
        db.FrameworkVersions.Add(
            candidate);

        var candidateGraphIsAdded =
            db.Entry(candidate).State ==
                EntityState.Added &&
            candidate.Nodes.All(
                node =>
                    db.Entry(node).State ==
                    EntityState.Added) &&
            (
                candidate.ScoringProfile is null ||
                (
                    db.Entry(
                            candidate.ScoringProfile)
                        .State ==
                        EntityState.Added &&
                    candidate.ScoringProfile
                        .Rules
                        .All(
                            rule =>
                                db.Entry(rule)
                                    .State ==
                                EntityState.Added)
                )
            );

        if (!candidateGraphIsAdded)
        {
            throw new InvalidOperationException(
                "Corrected CMMC candidate aggregate was not tracked entirely as Added. Staging fails closed.");
        }

        db.FrameworkAuditEvents.Add(
            BuildStageAudit(
                framework,
                candidate,
                organizationId,
                manifest,
                now));

        await db.SaveChangesAsync(
            cancellationToken);

        /*
         * Staging is deliberately non-activating.
         * Batch G owns activation after downstream reconciliation.
         */
        if (
            framework.CurrentPublishedVersionId !=
            currentPublishedVersionId
        )
        {
            throw new InvalidOperationException(
                "Corrected CMMC candidate staging unexpectedly changed the current published version pointer.");
        }

        return Result(
            framework,
            candidate,
            currentPublishedVersionId,
            created: true);
    }

    private static FrameworkVersion
        BuildCandidate(
            FrameworkVersion current,
            Guid frameworkId,
            CmmcAuthoritativeSourceManifest manifest,
            DateTime now)
    {
        var candidate =
            new FrameworkVersion
            {
                Id =
                    CandidateVersionId,

                FrameworkId =
                    frameworkId,

                VersionLabel =
                    CandidateVersionLabel,

                Revision =
                    current.Revision,

                Level =
                    current.Level,

                Profile =
                    current.Profile,

                Status =
                    FrameworkVersionStatuses.Draft,

                TerminologyJson =
                    JsonSerializer.Serialize(
                        new
                        {
                            CandidateReleaseKey,
                            CorrectedWorkbookSha256,
                            manifest.SourceDocument,
                            SourceVersion =
                                manifest.Version,
                            manifest.Publication,
                            manifest.OfficialSourceUrl,
                            manifest.SourceSha256
                        }),

                ConcurrencyToken =
                    BuiltInCmmcFrameworkCatalog
                        .DeterministicGuid(
                            $"version-token:{CanonicalFrameworkKey}:release:{CandidateReleaseKey}:{manifest.SourceSha256}"),

                CreatedByUserId =
                    BuiltInCmmcFrameworkCatalog
                        .SystemUserId,

                CreatedAtUtc =
                    now
            };

        var controls =
            manifest.Controls
                .ToDictionary(
                    x => x.FullControlId,
                    StringComparer.Ordinal);

        var objectives =
            manifest.Controls
                .SelectMany(x => x.Objectives)
                .ToDictionary(
                    x => x.FullObjectiveId,
                    StringComparer.Ordinal);

        var candidateByCurrentNodeId =
            new Dictionary<Guid, FrameworkNode>();

        foreach (
            var currentNode
            in current.Nodes
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Code))
        {
            var candidateNode =
                new FrameworkNode
                {
                    Id =
                        CandidateNodeId(
                            currentNode.LogicalNodeId),

                    LogicalNodeId =
                        currentNode.LogicalNodeId,

                    FrameworkVersionId =
                        candidate.Id,

                    ParentNodeId =
                        null,

                    Key =
                        currentNode.Key,

                    CanonicalType =
                        currentNode.CanonicalType,

                    DisplayType =
                        currentNode.DisplayType,

                    Code =
                        currentNode.Code,

                    Title =
                        currentNode.Title,

                    Description =
                        currentNode.Description,

                    Guidance =
                        currentNode.Guidance,

                    SortOrder =
                        currentNode.SortOrder,

                    IsAssessable =
                        currentNode.IsAssessable,

                    IsScoreBearing =
                        currentNode.IsScoreBearing,

                    AllowNotApplicable =
                        currentNode.AllowNotApplicable,

                    RollupFromChildren =
                        currentNode.RollupFromChildren,

                    InheritanceAllowed =
                        currentNode.InheritanceAllowed,

                    IsSupplemental =
                        currentNode.IsSupplemental
                };

            if (
                string.Equals(
                    currentNode.CanonicalType,
                    FrameworkNodeTypes.Requirement,
                    StringComparison.Ordinal))
            {
                if (!controls.TryGetValue(
                        currentNode.Code,
                        out var source))
                {
                    throw Drift(
                        $"authoritative Control '{currentNode.Code}' is missing");
                }

                candidateNode.Title =
                    Required(
                        source.ControlTitle,
                        $"Control title for {currentNode.Code}");

                candidateNode.Description =
                    Required(
                        source.RequirementStatement,
                        $"Requirement statement for {currentNode.Code}");

                candidateNode.Discussion =
                    Required(
                        source.Discussion,
                        $"Discussion for {currentNode.Code}");

                candidateNode.FurtherDiscussion =
                    Required(
                        source.FurtherDiscussion,
                        $"Further Discussion for {currentNode.Code}");

                ApplySource(
                    candidateNode,
                    manifest,
                    currentNode.Code,
                    source.StartGuidePage,
                    source.EndGuidePage,
                    source.ObjectiveGuidePage,
                    source.DiscussionGuidePage,
                    source.FurtherDiscussionStartGuidePage,
                    source.FurtherDiscussionEndGuidePage);
            }
            else if (
                string.Equals(
                    currentNode.CanonicalType,
                    FrameworkNodeTypes.Objective,
                    StringComparison.Ordinal))
            {
                if (!objectives.TryGetValue(
                        currentNode.Code,
                        out var source))
                {
                    throw Drift(
                        $"authoritative Objective '{currentNode.Code}' is missing");
                }

                var statement =
                    Required(
                        source.ObjectiveText,
                        $"Objective statement for {currentNode.Code}");

                candidateNode.Title =
                    statement;

                candidateNode.Description =
                    statement;

                ApplySource(
                    candidateNode,
                    manifest,
                    currentNode.Code,
                    source.GuidePage,
                    source.GuidePage,
                    source.GuidePage,
                    discussionPage: null,
                    furtherDiscussionStartPage: null,
                    furtherDiscussionEndPage: null);
            }

            candidateByCurrentNodeId[
                currentNode.Id
            ] =
                candidateNode;

            candidate.Nodes.Add(
                candidateNode);
        }

        foreach (var currentNode in current.Nodes)
        {
            if (!currentNode.ParentNodeId.HasValue)
            {
                continue;
            }

            if (
                !candidateByCurrentNodeId
                    .TryGetValue(
                        currentNode.ParentNodeId.Value,
                        out var candidateParent)
            )
            {
                throw Drift(
                    $"parent node for '{currentNode.Code}' is missing");
            }

            candidateByCurrentNodeId[
                    currentNode.Id
                ]
                .ParentNodeId =
                    candidateParent.Id;
        }

        if (current.ScoringProfile is not null)
        {
            var profile =
                new FrameworkScoringProfile
                {
                    Id =
                        BuiltInCmmcFrameworkCatalog
                            .DeterministicGuid(
                                $"scoring:{CanonicalFrameworkKey}:release:{CandidateReleaseKey}"),

                    FrameworkVersionId =
                        candidate.Id,

                    Name =
                        current.ScoringProfile.Name,

                    Method =
                        current.ScoringProfile.Method,

                    PresetKey =
                        current.ScoringProfile.PresetKey,

                    InitialScore =
                        current.ScoringProfile.InitialScore,

                    AllowNegativeScores =
                        current.ScoringProfile
                            .AllowNegativeScores,

                    MinimumScore =
                        current.ScoringProfile.MinimumScore,

                    MaximumScore =
                        current.ScoringProfile.MaximumScore
                };

            foreach (
                var sourceRule
                in current.ScoringProfile.Rules)
            {
                if (
                    !candidateByCurrentNodeId
                        .TryGetValue(
                            sourceRule.FrameworkNodeId,
                            out var candidateNode)
                )
                {
                    throw Drift(
                        $"scoring rule node '{sourceRule.FrameworkNodeId}' is missing from the candidate");
                }

                profile.Rules.Add(
                    new FrameworkScoringRule
                    {
                        Id =
                            BuiltInCmmcFrameworkCatalog
                                .DeterministicGuid(
                                    $"score-rule:{CanonicalFrameworkKey}:release:{CandidateReleaseKey}:{candidateNode.LogicalNodeId:D}"),

                        FrameworkScoringProfileId =
                            profile.Id,

                        FrameworkNodeId =
                            candidateNode.Id,

                        MetDelta =
                            sourceRule.MetDelta,

                        NeedsEvidenceDelta =
                            sourceRule.NeedsEvidenceDelta,

                        NotMetDelta =
                            sourceRule.NotMetDelta,

                        NotApplicableDelta =
                            sourceRule.NotApplicableDelta,

                        IsRequiredForCompletion =
                            sourceRule
                                .IsRequiredForCompletion
                    });
            }

            candidate.ScoringProfile =
                profile;
        }

        return candidate;
    }

    private static void ApplySource(
        FrameworkNode node,
        CmmcAuthoritativeSourceManifest manifest,
        string semanticId,
        int? pageStart,
        int? pageEnd,
        int? objectivePage,
        int? discussionPage,
        int? furtherDiscussionStartPage,
        int? furtherDiscussionEndPage)
    {
        node.SourceDocument =
            manifest.SourceDocument;

        node.SourceVersion =
            manifest.Version;

        node.SourcePublication =
            manifest.Publication;

        node.SourceUrl =
            manifest.OfficialSourceUrl;

        node.SourceSha256 =
            manifest.SourceSha256;

        node.SourceReference =
            BuildSourceReference(
                manifest,
                semanticId,
                pageStart,
                pageEnd);

        node.SourcePageStart =
            pageStart;

        node.SourcePageEnd =
            pageEnd;

        node.ObjectiveSourcePage =
            objectivePage;

        node.DiscussionSourcePage =
            discussionPage;

        node.FurtherDiscussionSourcePageStart =
            furtherDiscussionStartPage;

        node.FurtherDiscussionSourcePageEnd =
            furtherDiscussionEndPage;
    }

    private static string BuildSourceReference(
        CmmcAuthoritativeSourceManifest manifest,
        string semanticId,
        int? pageStart,
        int? pageEnd)
    {
        var page =
            pageStart.HasValue
                ? pageEnd.HasValue &&
                    pageEnd.Value !=
                    pageStart.Value
                    ? $"pp. {pageStart.Value}-{pageEnd.Value}"
                    : $"p. {pageStart.Value}"
                : "page not specified";

        return
            $"{manifest.SourceDocument} v{manifest.Version}, {page}, {semanticId}";
    }

    private static void ValidateFrameworkBoundary(
        FrameworkDefinition framework,
        Guid organizationId)
    {
        if (
            framework.Id !=
            CanonicalFrameworkId)
        {
            throw Drift(
                "canonical Framework identity");
        }

        if (
            !string.Equals(
                framework.Layer,
                FrameworkLayers.Authoritative,
                StringComparison.Ordinal))
        {
            throw Drift(
                "authoritative Framework layer");
        }

        if (
            framework.OriginOrganizationId !=
            organizationId)
        {
            throw Drift(
                "Target Organization ownership");
        }

        if (framework.IsArchived)
        {
            throw Drift(
                "Framework archived state");
        }
    }

    private static void ValidateCurrentStructure(
        FrameworkVersion current,
        CmmcAuthoritativeSourceManifest manifest)
    {
        var domains =
            current.Nodes.Count(
                x =>
                    string.Equals(
                        x.CanonicalType,
                        FrameworkNodeTypes.Family,
                        StringComparison.Ordinal));

        var controls =
            current.Nodes.Count(
                x =>
                    string.Equals(
                        x.CanonicalType,
                        FrameworkNodeTypes.Requirement,
                        StringComparison.Ordinal));

        var objectives =
            current.Nodes.Count(
                x =>
                    string.Equals(
                        x.CanonicalType,
                        FrameworkNodeTypes.Objective,
                        StringComparison.Ordinal));

        if (
            domains != 14 ||
            controls != 110 ||
            objectives != 320)
        {
            throw Drift(
                $"current hierarchy count {domains}/14 Domains, {controls}/110 Controls, {objectives}/320 Objectives");
        }

        var sourceControls =
            manifest.Controls
                .Select(x => x.FullControlId)
                .ToHashSet(
                    StringComparer.Ordinal);

        var sourceObjectives =
            manifest.Controls
                .SelectMany(x => x.Objectives)
                .Select(x => x.FullObjectiveId)
                .ToHashSet(
                    StringComparer.Ordinal);

        if (
            current.Nodes
                .Where(
                    x =>
                        string.Equals(
                            x.CanonicalType,
                            FrameworkNodeTypes.Requirement,
                            StringComparison.Ordinal))
                .Any(
                    x =>
                        !sourceControls.Contains(
                            x.Code))
        )
        {
            throw Drift(
                "current Control identity is not represented in the authoritative source");
        }

        if (
            current.Nodes
                .Where(
                    x =>
                        string.Equals(
                            x.CanonicalType,
                            FrameworkNodeTypes.Objective,
                            StringComparison.Ordinal))
                .Any(
                    x =>
                        !sourceObjectives.Contains(
                            x.Code))
        )
        {
            throw Drift(
                "current Objective identity is not represented in the authoritative source");
        }
    }

    private static void ValidateCandidate(
        FrameworkVersion current,
        FrameworkVersion candidate,
        CmmcAuthoritativeSourceManifest manifest)
    {
        var expected =
            BuildCandidate(
                current,
                candidate.FrameworkId,
                manifest,
                candidate.CreatedAtUtc);

        if (
            candidate.Id != expected.Id ||
            candidate.FrameworkId !=
                expected.FrameworkId ||
            !Equal(
                candidate.VersionLabel,
                expected.VersionLabel) ||
            !Equal(
                candidate.Revision,
                expected.Revision) ||
            !Equal(
                candidate.Level,
                expected.Level) ||
            !Equal(
                candidate.Profile,
                expected.Profile) ||
            !Equal(
                candidate.Status,
                FrameworkVersionStatuses.Draft) ||
            !Equal(
                candidate.TerminologyJson,
                expected.TerminologyJson) ||
            candidate.ConcurrencyToken !=
                expected.ConcurrencyToken)
        {
            throw Drift(
                "candidate Framework Version metadata");
        }

        if (
            candidate.Nodes.Count !=
            expected.Nodes.Count)
        {
            throw Drift(
                "candidate hierarchy node count");
        }

        var actualNodes =
            candidate.Nodes
                .ToDictionary(
                    x => x.Id);

        foreach (var expectedNode in expected.Nodes)
        {
            if (
                !actualNodes.TryGetValue(
                    expectedNode.Id,
                    out var actualNode)
            )
            {
                throw Drift(
                    $"candidate node '{expectedNode.Code}' is missing");
            }

            ValidateNode(
                actualNode,
                expectedNode);
        }

        ValidateScoring(
            candidate.ScoringProfile,
            expected.ScoringProfile);
    }

    /*
     * STEP238GA_LIFECYCLE_CONTENT_VALIDATION
     *
     * Activation changes lifecycle metadata only. This method
     * revalidates the governed candidate content against the embedded
     * authoritative manifest without requiring the candidate to remain
     * Draft or retain its staging concurrency token.
     */
    internal static void
        ValidateCandidateContentForLifecycle(
            FrameworkVersion source,
            FrameworkVersion candidate)
    {
        ArgumentNullException.ThrowIfNull(
            source);

        ArgumentNullException.ThrowIfNull(
            candidate);

        var manifest =
            LoadManifest();

        ValidateManifest(
            manifest);

        ValidateCurrentStructure(
            source,
            manifest);

        var expected =
            BuildCandidate(
                source,
                candidate.FrameworkId,
                manifest,
                candidate.CreatedAtUtc);

        if (
            candidate.Id !=
                expected.Id ||
            candidate.FrameworkId !=
                expected.FrameworkId ||
            !Equal(
                candidate.VersionLabel,
                expected.VersionLabel) ||
            !Equal(
                candidate.Revision,
                expected.Revision) ||
            !Equal(
                candidate.Level,
                expected.Level) ||
            !Equal(
                candidate.Profile,
                expected.Profile) ||
            !Equal(
                candidate.TerminologyJson,
                expected.TerminologyJson))
        {
            throw Drift(
                "candidate lifecycle-stable metadata");
        }

        if (
            candidate.Nodes.Count !=
            expected.Nodes.Count)
        {
            throw Drift(
                "candidate lifecycle hierarchy node count");
        }

        var actualNodes =
            candidate.Nodes
                .ToDictionary(
                    node =>
                        node.Id);

        foreach (
            var expectedNode
            in expected.Nodes)
        {
            if (
                !actualNodes.TryGetValue(
                    expectedNode.Id,
                    out var actualNode)
            )
            {
                throw Drift(
                    $"candidate lifecycle node '{expectedNode.Code}' is missing");
            }

            ValidateNode(
                actualNode,
                expectedNode);
        }

        ValidateScoring(
            candidate.ScoringProfile,
            expected.ScoringProfile);
    }
    private static void ValidateNode(
        FrameworkNode actual,
        FrameworkNode expected)
    {
        if (
            actual.LogicalNodeId !=
                expected.LogicalNodeId ||
            actual.FrameworkVersionId !=
                expected.FrameworkVersionId ||
            actual.ParentNodeId !=
                expected.ParentNodeId ||
            !Equal(actual.Key, expected.Key) ||
            !Equal(
                actual.CanonicalType,
                expected.CanonicalType) ||
            !Equal(
                actual.DisplayType,
                expected.DisplayType) ||
            !Equal(actual.Code, expected.Code) ||
            !Equal(actual.Title, expected.Title) ||
            !Equal(
                actual.Description,
                expected.Description) ||
            !Equal(
                actual.Guidance,
                expected.Guidance) ||
            actual.SortOrder !=
                expected.SortOrder ||
            actual.IsAssessable !=
                expected.IsAssessable ||
            actual.IsScoreBearing !=
                expected.IsScoreBearing ||
            actual.AllowNotApplicable !=
                expected.AllowNotApplicable ||
            actual.RollupFromChildren !=
                expected.RollupFromChildren ||
            actual.InheritanceAllowed !=
                expected.InheritanceAllowed ||
            actual.IsSupplemental !=
                expected.IsSupplemental ||
            !Equal(
                actual.Discussion,
                expected.Discussion) ||
            !Equal(
                actual.FurtherDiscussion,
                expected.FurtherDiscussion) ||
            !Equal(
                actual.SourceDocument,
                expected.SourceDocument) ||
            !Equal(
                actual.SourceVersion,
                expected.SourceVersion) ||
            !Equal(
                actual.SourcePublication,
                expected.SourcePublication) ||
            !Equal(
                actual.SourceUrl,
                expected.SourceUrl) ||
            !Equal(
                actual.SourceSha256,
                expected.SourceSha256) ||
            !Equal(
                actual.SourceReference,
                expected.SourceReference) ||
            actual.SourcePageStart !=
                expected.SourcePageStart ||
            actual.SourcePageEnd !=
                expected.SourcePageEnd ||
            actual.ObjectiveSourcePage !=
                expected.ObjectiveSourcePage ||
            actual.DiscussionSourcePage !=
                expected.DiscussionSourcePage ||
            actual.FurtherDiscussionSourcePageStart !=
                expected.FurtherDiscussionSourcePageStart ||
            actual.FurtherDiscussionSourcePageEnd !=
                expected.FurtherDiscussionSourcePageEnd)
        {
            throw Drift(
                $"candidate node '{expected.Code}'");
        }
    }

    private static void ValidateScoring(
        FrameworkScoringProfile? actual,
        FrameworkScoringProfile? expected)
    {
        if (
            actual is null ||
            expected is null
        )
        {
            if (
                actual is null &&
                expected is null
            )
            {
                return;
            }

            throw Drift(
                "candidate scoring profile");
        }

        if (
            actual.Id != expected.Id ||
            actual.FrameworkVersionId !=
                expected.FrameworkVersionId ||
            !Equal(actual.Name, expected.Name) ||
            !Equal(actual.Method, expected.Method) ||
            !Equal(
                actual.PresetKey,
                expected.PresetKey) ||
            actual.InitialScore !=
                expected.InitialScore ||
            actual.AllowNegativeScores !=
                expected.AllowNegativeScores ||
            actual.MinimumScore !=
                expected.MinimumScore ||
            actual.MaximumScore !=
                expected.MaximumScore ||
            actual.Rules.Count !=
                expected.Rules.Count)
        {
            throw Drift(
                "candidate scoring profile");
        }

        var actualRules =
            actual.Rules.ToDictionary(
                x => x.Id);

        foreach (var expectedRule in expected.Rules)
        {
            if (
                !actualRules.TryGetValue(
                    expectedRule.Id,
                    out var actualRule)
            )
            {
                throw Drift(
                    $"candidate scoring rule '{expectedRule.Id}' is missing");
            }

            if (
                actualRule.FrameworkScoringProfileId !=
                    expectedRule
                        .FrameworkScoringProfileId ||
                actualRule.FrameworkNodeId !=
                    expectedRule.FrameworkNodeId ||
                actualRule.MetDelta !=
                    expectedRule.MetDelta ||
                actualRule.NeedsEvidenceDelta !=
                    expectedRule.NeedsEvidenceDelta ||
                actualRule.NotMetDelta !=
                    expectedRule.NotMetDelta ||
                actualRule.NotApplicableDelta !=
                    expectedRule.NotApplicableDelta ||
                actualRule.IsRequiredForCompletion !=
                    expectedRule
                        .IsRequiredForCompletion)
            {
                throw Drift(
                    $"candidate scoring rule '{expectedRule.Id}'");
            }
        }
    }

    private static FrameworkAuditEvent
        BuildStageAudit(
            FrameworkDefinition framework,
            FrameworkVersion candidate,
            Guid organizationId,
            CmmcAuthoritativeSourceManifest manifest,
            DateTime now) =>
        new()
        {
            Id =
                BuiltInCmmcFrameworkCatalog
                    .DeterministicGuid(
                        $"audit:{organizationId}:{FrameworkCode}:{CandidateReleaseKey}:{manifest.SourceSha256}:staged"),

            FrameworkId =
                framework.Id,

            FrameworkVersionId =
                candidate.Id,

            EventType =
                "framework.authoritative.candidate_staged",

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
                        CandidateReleaseKey,
                        CandidateVersionLabel,
                        CorrectedWorkbookSha256,
                        manifest.SourceDocument,
                        SourceVersion =
                            manifest.Version,
                        manifest.Publication,
                        manifest.OfficialSourceUrl,
                        manifest.SourceSha256,
                        PreviousCurrentPublishedVersionId =
                            framework
                                .CurrentPublishedVersionId
                    }),

            OccurredAtUtc =
                now
        };

    private static
        CmmcCorrectedFrameworkCandidateStageResult
        Result(
            FrameworkDefinition framework,
            FrameworkVersion candidate,
            Guid currentPublishedVersionId,
            bool created) =>
        new(
            framework.Id,
            currentPublishedVersionId,
            candidate.Id,
            candidate.VersionLabel,
            candidate.Status,
            created,
            candidate.Nodes.Count(
                x =>
                    string.Equals(
                        x.CanonicalType,
                        FrameworkNodeTypes.Family,
                        StringComparison.Ordinal)),
            candidate.Nodes.Count(
                x =>
                    string.Equals(
                        x.CanonicalType,
                        FrameworkNodeTypes.Requirement,
                        StringComparison.Ordinal)),
            candidate.Nodes.Count(
                x =>
                    string.Equals(
                        x.CanonicalType,
                        FrameworkNodeTypes.Objective,
                        StringComparison.Ordinal)),
            AuthoritativeSourceSha256);

    private static Guid CandidateNodeId(
        Guid logicalNodeId) =>
        BuiltInCmmcFrameworkCatalog
            .DeterministicGuid(
                $"node:{CandidateReleaseKey}:{logicalNodeId:D}");

    private static void ValidateManifest(
        CmmcAuthoritativeSourceManifest manifest)
    {
        if (
            !string.Equals(
                manifest.SourceSha256,
                AuthoritativeSourceSha256,
                StringComparison.OrdinalIgnoreCase))
        {
            throw Drift(
                "authoritative Assessment Guide fingerprint");
        }

        if (manifest.Controls.Count != 110)
        {
            throw Drift(
                $"authoritative Control count {manifest.Controls.Count}/110");
        }

        var objectiveCount =
            manifest.Controls
                .Sum(x => x.Objectives.Count);

        if (objectiveCount != 320)
        {
            throw Drift(
                $"authoritative Objective count {objectiveCount}/320");
        }

        if (
            manifest.Controls
                .Select(x => x.FullControlId)
                .Distinct(
                    StringComparer.Ordinal)
                .Count() != 110)
        {
            throw Drift(
                "duplicate authoritative Control identifiers");
        }

        if (
            manifest.Controls
                .SelectMany(x => x.Objectives)
                .Select(x => x.FullObjectiveId)
                .Distinct(
                    StringComparer.Ordinal)
                .Count() != 320)
        {
            throw Drift(
                "duplicate authoritative Objective identifiers");
        }
    }

    private static
        CmmcAuthoritativeSourceManifest
        LoadManifest()
    {
        var assembly =
            typeof(
                CmmcCorrectedFrameworkCandidateStager)
                .Assembly;

        using var stream =
            assembly.GetManifestResourceStream(
                AuthoritativeSourceResourceName)
            ??
            throw new InvalidOperationException(
                $"Embedded resource '{AuthoritativeSourceResourceName}' was not found.");

        return
            JsonSerializer.Deserialize<
                CmmcAuthoritativeSourceManifest>(
                    stream,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive =
                            true
                    })
            ??
            throw new InvalidOperationException(
                "The embedded authoritative CMMC source manifest could not be deserialized.");
    }

    private static string Required(
        string? value,
        string label)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Drift(
                $"{label} is empty");
        }

        return value.Trim();
    }

    private static bool Equal(
        string? left,
        string? right) =>
        string.Equals(
            left,
            right,
            StringComparison.Ordinal);

    private static InvalidOperationException
        Drift(
            string component) =>
        new(
            $"Corrected CMMC candidate drift detected at {component}. Staging fails closed and does not activate the candidate.");
}

internal sealed record
    CmmcAuthoritativeSourceManifest(
        string SourceDocument,
        string Version,
        string Publication,
        string OfficialSourceUrl,
        string SourceSha256,
        int PdfToGuidePageOffset,
        IReadOnlyList<
            CmmcAuthoritativeSourceControl>
            Controls);

internal sealed record
    CmmcAuthoritativeSourceControl(
        string FullControlId,
        string ControlTitle,
        string RequirementStatement,
        string Discussion,
        string FurtherDiscussion,
        int StartGuidePage,
        int EndGuidePage,
        int ObjectiveGuidePage,
        int DiscussionGuidePage,
        int FurtherDiscussionStartGuidePage,
        int FurtherDiscussionEndGuidePage,
        IReadOnlyList<
            CmmcAuthoritativeSourceObjective>
            Objectives);

internal sealed record
    CmmcAuthoritativeSourceObjective(
        string FullObjectiveId,
        string ObjectiveSuffix,
        string ObjectiveText,
        int GuidePage);