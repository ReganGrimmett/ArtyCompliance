using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Frameworks.Reconciliation;

public sealed record
    CmmcDownstreamRelationshipDisposition(
        string RelationshipArea,
        string Disposition,
        int ReferenceCount);

public sealed record
    CmmcDownstreamRelationshipReconciliationResult(
        Guid FrameworkId,
        Guid SourceFrameworkVersionId,
        Guid TargetFrameworkVersionId,
        string SemanticFingerprint,
        bool BridgeCreated,
        int SourceNodeCount,
        int TargetNodeCount,
        int MatchedLogicalNodeCount,
        int SourceAssessmentCount,
        int FinalizedSourceAssessmentCount,
        int MutableSourceAssessmentCount,
        int CandidateAssessmentCount,
        int SourceAssessmentNodeCount,
        int ArtifactDefinitionFrameworkMappingCount,
        int OrganizationArtifactObjectiveMappingCount,
        int FrameworkSourceDocumentLinkCount,
        int AssessmentArtifactRequirementBindingCount,
        IReadOnlyList<
            CmmcDownstreamRelationshipDisposition>
            Dispositions);

public static class
    CmmcDownstreamRelationshipReconciliationService
{
    private const int ExpectedDomainCount =
        14;

    private const int ExpectedControlCount =
        110;

    private const int ExpectedObjectiveCount =
        320;

    private const int ExpectedNodeCount =
        ExpectedDomainCount +
        ExpectedControlCount +
        ExpectedObjectiveCount;

    public static async Task<
        CmmcDownstreamRelationshipReconciliationResult>
        ReconcileAsync(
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
                "A valid Target Organization is required for CMMC downstream reconciliation.");
        }

        var framework =
            await db.Frameworks
                .AsNoTracking()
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
                "The canonical CMMC Level 2 Rev 2 Framework was not found.");

        if (
            framework.OriginOrganizationId !=
                organizationId ||
            !string.Equals(
                framework.Layer,
                FrameworkLayers.Authoritative,
                StringComparison.Ordinal) ||
            framework.IsArchived)
        {
            throw Drift(
                "canonical Framework authority boundary");
        }

        if (!framework.CurrentPublishedVersionId.HasValue)
        {
            throw Drift(
                "current published Framework Version pointer");
        }

        var sourceVersionId =
            framework.CurrentPublishedVersionId.Value;

        var targetVersionId =
            CmmcCorrectedFrameworkCandidateStager
                .CandidateVersionId;

        if (sourceVersionId == targetVersionId)
        {
            throw new InvalidOperationException(
                "The corrected CMMC candidate is already current. Batch F reconciliation must complete before activation.");
        }

        var versions =
            await db.FrameworkVersions
                .AsNoTracking()
                .Where(
                    version =>
                        version.Id ==
                            sourceVersionId ||
                        version.Id ==
                            targetVersionId)
                .ToArrayAsync(
                    cancellationToken);

        var sourceVersion =
            versions.SingleOrDefault(
                version =>
                    version.Id ==
                    sourceVersionId)
            ??
            throw Drift(
                "current published Framework Version");

        var targetVersion =
            versions.SingleOrDefault(
                version =>
                    version.Id ==
                    targetVersionId)
            ??
            throw Drift(
                "corrected Draft Framework Version");

        if (
            sourceVersion.FrameworkId !=
                framework.Id ||
            targetVersion.FrameworkId !=
                framework.Id)
        {
            throw Drift(
                "Framework Version ownership");
        }

        if (
            !string.Equals(
                sourceVersion.Status,
                FrameworkVersionStatuses.Published,
                StringComparison.Ordinal))
        {
            throw Drift(
                "source Framework Version publication state");
        }

        if (
            !string.Equals(
                targetVersion.Status,
                FrameworkVersionStatuses.Draft,
                StringComparison.Ordinal))
        {
            throw Drift(
                "target Framework Version Draft state");
        }

        var sourceNodes =
            await db.FrameworkNodes
                .AsNoTracking()
                .Where(
                    node =>
                        node.FrameworkVersionId ==
                            sourceVersionId)
                .ToArrayAsync(
                    cancellationToken);

        var targetNodes =
            await db.FrameworkNodes
                .AsNoTracking()
                .Where(
                    node =>
                        node.FrameworkVersionId ==
                            targetVersionId)
                .ToArrayAsync(
                    cancellationToken);

        ValidateExpectedHierarchy(
            sourceNodes,
            "source");

        ValidateExpectedHierarchy(
            targetNodes,
            "target");

        var sourceSemantic =
            BuildSemanticNodes(
                sourceNodes,
                "source");

        var targetSemantic =
            BuildSemanticNodes(
                targetNodes,
                "target");

        ValidateSemanticEquivalence(
            sourceSemantic,
            targetSemantic);

        var fingerprint =
            ComputeSemanticFingerprint(
                sourceVersionId,
                targetVersionId,
                sourceSemantic.Values);

        var candidateAssessmentCount =
            await db.Assessments
                .AsNoTracking()
                .CountAsync(
                    assessment =>
                        assessment.FrameworkId ==
                            framework.Id &&
                        assessment.FrameworkVersionId ==
                            targetVersionId,
                    cancellationToken);

        if (candidateAssessmentCount != 0)
        {
            throw new InvalidOperationException(
                "Corrected CMMC candidate already has Assessment references. Downstream reconciliation fails closed before activation.");
        }

        var sourceAssessmentQuery =
            db.Assessments
                .AsNoTracking()
                .Where(
                    assessment =>
                        assessment.FrameworkId ==
                            framework.Id &&
                        assessment.FrameworkVersionId ==
                            sourceVersionId);

        var sourceAssessmentCount =
            await sourceAssessmentQuery
                .CountAsync(
                    cancellationToken);

        var finalizedSourceAssessmentCount =
            await sourceAssessmentQuery
                .CountAsync(
                    assessment =>
                        assessment.IsFinalized,
                    cancellationToken);

        var mutableSourceAssessmentCount =
            sourceAssessmentCount -
            finalizedSourceAssessmentCount;

        var sourceAssessmentNodeCount =
            await db.AssessmentFrameworkNodes
                .AsNoTracking()
                .CountAsync(
                    node =>
                        node.FrameworkVersionId ==
                            sourceVersionId,
                    cancellationToken);

        var artifactDefinitionFrameworkMappingCount =
            await db
                .ArtifactDefinitionFrameworkMappings
                .AsNoTracking()
                .CountAsync(
                    mapping =>
                        mapping.FrameworkId ==
                            framework.Id &&
                        mapping.FrameworkVersionId ==
                            sourceVersionId,
                    cancellationToken);

        var organizationArtifactObjectiveMappingCount =
            await db
                .OrganizationArtifactObjectiveMappings
                .AsNoTracking()
                .CountAsync(
                    mapping =>
                        mapping.FrameworkId ==
                            framework.Id &&
                        mapping.FrameworkVersionId ==
                            sourceVersionId,
                    cancellationToken);

        var frameworkSourceDocumentLinkCount =
            await db.FrameworkSourceDocumentLinks
                .AsNoTracking()
                .CountAsync(
                    link =>
                        link.FrameworkVersionId ==
                            sourceVersionId,
                    cancellationToken);

        var assessmentArtifactRequirementBindingCount =
            await db.Set<
                    AssessmentArtifactRequirementControlBinding>()
                .AsNoTracking()
                .CountAsync(
                    binding =>
                        binding.FrameworkVersionIdSnapshot ==
                            sourceVersionId,
                    cancellationToken);

        var dispositions =
            BuildDispositions(
                sourceAssessmentCount,
                sourceAssessmentNodeCount,
                artifactDefinitionFrameworkMappingCount,
                organizationArtifactObjectiveMappingCount,
                frameworkSourceDocumentLinkCount,
                assessmentArtifactRequirementBindingCount);

        var existingBridge =
            await db.Set<
                    FrameworkVersionSemanticBridge>()
                .SingleOrDefaultAsync(
                    bridge =>
                        bridge.SourceFrameworkVersionId ==
                            sourceVersionId &&
                        bridge.TargetFrameworkVersionId ==
                            targetVersionId &&
                        bridge.RelationshipType ==
                            FrameworkVersionSemanticRelationshipTypes
                                .SemanticEquivalent,
                    cancellationToken);

        var created =
            false;

        if (existingBridge is null)
        {
            var now =
                DateTime.UtcNow;

            existingBridge =
                new FrameworkVersionSemanticBridge
                {
                    Id =
                        BuiltInCmmcFrameworkCatalog
                            .DeterministicGuid(
                                $"framework-semantic-bridge:{framework.Id:D}:{sourceVersionId:D}:{targetVersionId:D}"),

                    FrameworkId =
                        framework.Id,

                    SourceFrameworkVersionId =
                        sourceVersionId,

                    TargetFrameworkVersionId =
                        targetVersionId,

                    RelationshipType =
                        FrameworkVersionSemanticRelationshipTypes
                            .SemanticEquivalent,

                    SemanticFingerprint =
                        fingerprint,

                    SourceNodeCount =
                        sourceNodes.Length,

                    TargetNodeCount =
                        targetNodes.Length,

                    MatchedLogicalNodeCount =
                        sourceSemantic.Count,

                    CreatedByUserId =
                        BuiltInCmmcFrameworkCatalog
                            .SystemUserId,

                    CreatedAtUtc =
                        now
                };

            db.Set<
                    FrameworkVersionSemanticBridge>()
                .Add(
                    existingBridge);

            db.FrameworkAuditEvents.Add(
                new FrameworkAuditEvent
                {
                    Id =
                        BuiltInCmmcFrameworkCatalog
                            .DeterministicGuid(
                                $"framework-audit:downstream-reconciliation:{framework.Id:D}:{sourceVersionId:D}:{targetVersionId:D}:{fingerprint}"),

                    FrameworkId =
                        framework.Id,

                    FrameworkVersionId =
                        targetVersionId,

                    EventType =
                        "framework.version.downstream_reconciliation_validated",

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
                                SourceFrameworkVersionId =
                                    sourceVersionId,

                                TargetFrameworkVersionId =
                                    targetVersionId,

                                SemanticFingerprint =
                                    fingerprint,

                                SourceNodeCount =
                                    sourceNodes.Length,

                                TargetNodeCount =
                                    targetNodes.Length,

                                MatchedLogicalNodeCount =
                                    sourceSemantic.Count,

                                SourceAssessmentCount =
                                    sourceAssessmentCount,

                                FinalizedSourceAssessmentCount =
                                    finalizedSourceAssessmentCount,

                                MutableSourceAssessmentCount =
                                    mutableSourceAssessmentCount,

                                ArtifactDefinitionFrameworkMappingCount =
                                    artifactDefinitionFrameworkMappingCount,

                                OrganizationArtifactObjectiveMappingCount =
                                    organizationArtifactObjectiveMappingCount,

                                FrameworkSourceDocumentLinkCount =
                                    frameworkSourceDocumentLinkCount,

                                AssessmentArtifactRequirementBindingCount =
                                    assessmentArtifactRequirementBindingCount,

                                Dispositions =
                                    dispositions
                            }),

                    OccurredAtUtc =
                        now
                });

            await db.SaveChangesAsync(
                cancellationToken);

            created =
                true;
        }
        else
        {
            ValidateExistingBridge(
                existingBridge,
                framework.Id,
                sourceVersionId,
                targetVersionId,
                fingerprint,
                sourceNodes.Length,
                targetNodes.Length,
                sourceSemantic.Count);
        }

        var currentPointerAfter =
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
            currentPointerAfter !=
            sourceVersionId)
        {
            throw new InvalidOperationException(
                "Downstream reconciliation unexpectedly changed the canonical CMMC current published Framework Version.");
        }

        return new(
            framework.Id,
            sourceVersionId,
            targetVersionId,
            fingerprint,
            created,
            sourceNodes.Length,
            targetNodes.Length,
            sourceSemantic.Count,
            sourceAssessmentCount,
            finalizedSourceAssessmentCount,
            mutableSourceAssessmentCount,
            candidateAssessmentCount,
            sourceAssessmentNodeCount,
            artifactDefinitionFrameworkMappingCount,
            organizationArtifactObjectiveMappingCount,
            frameworkSourceDocumentLinkCount,
            assessmentArtifactRequirementBindingCount,
            dispositions);
    }

    private static void ValidateExpectedHierarchy(
        IReadOnlyCollection<FrameworkNode> nodes,
        string label)
    {
        var domains =
            nodes.Count(
                node =>
                    string.Equals(
                        node.CanonicalType,
                        FrameworkNodeTypes.Family,
                        StringComparison.Ordinal));

        var controls =
            nodes.Count(
                node =>
                    string.Equals(
                        node.CanonicalType,
                        FrameworkNodeTypes.Requirement,
                        StringComparison.Ordinal));

        var objectives =
            nodes.Count(
                node =>
                    string.Equals(
                        node.CanonicalType,
                        FrameworkNodeTypes.Objective,
                        StringComparison.Ordinal));

        if (
            nodes.Count != ExpectedNodeCount ||
            domains != ExpectedDomainCount ||
            controls != ExpectedControlCount ||
            objectives != ExpectedObjectiveCount)
        {
            throw Drift(
                $"{label} hierarchy counts are " +
                $"{domains}/{ExpectedDomainCount} Domains, " +
                $"{controls}/{ExpectedControlCount} Controls, " +
                $"{objectives}/{ExpectedObjectiveCount} Objectives, " +
                $"{nodes.Count}/{ExpectedNodeCount} total nodes");
        }
    }

    private static IReadOnlyDictionary<
        Guid,
        SemanticNode>
        BuildSemanticNodes(
            IReadOnlyCollection<FrameworkNode> nodes,
            string label)
    {
        var byId =
            nodes.ToDictionary(
                node => node.Id);

        var result =
            new Dictionary<Guid, SemanticNode>();

        foreach (var node in nodes)
        {
            Guid? parentLogicalNodeId =
                null;

            if (node.ParentNodeId.HasValue)
            {
                if (
                    !byId.TryGetValue(
                        node.ParentNodeId.Value,
                        out var parent)
                )
                {
                    throw Drift(
                        $"{label} parent identity for '{node.Code}'");
                }

                parentLogicalNodeId =
                    parent.LogicalNodeId;
            }

            var semantic =
                new SemanticNode(
                    node.LogicalNodeId,
                    parentLogicalNodeId,
                    node.Key,
                    node.CanonicalType,
                    node.DisplayType,
                    node.Code,
                    node.SortOrder,
                    node.IsAssessable,
                    node.IsScoreBearing,
                    node.AllowNotApplicable,
                    node.RollupFromChildren,
                    node.InheritanceAllowed,
                    node.IsSupplemental);

            if (
                !result.TryAdd(
                    node.LogicalNodeId,
                    semantic)
            )
            {
                throw Drift(
                    $"{label} duplicate LogicalNodeId '{node.LogicalNodeId:D}'");
            }
        }

        return result;
    }

    private static void ValidateSemanticEquivalence(
        IReadOnlyDictionary<Guid, SemanticNode>
            source,
        IReadOnlyDictionary<Guid, SemanticNode>
            target)
    {
        if (source.Count != target.Count)
        {
            throw Drift(
                "source/target semantic node count");
        }

        foreach (
            var (
                logicalNodeId,
                sourceNode
            )
            in source)
        {
            if (
                !target.TryGetValue(
                    logicalNodeId,
                    out var targetNode)
            )
            {
                throw Drift(
                    $"target LogicalNodeId '{logicalNodeId:D}' is missing");
            }

            if (sourceNode != targetNode)
            {
                throw Drift(
                    $"semantic structure for '{sourceNode.Code}'");
            }
        }
    }

    private static string ComputeSemanticFingerprint(
        Guid sourceVersionId,
        Guid targetVersionId,
        IEnumerable<SemanticNode> nodes)
    {
        var payload =
            JsonSerializer.Serialize(
                new
                {
                    SourceFrameworkVersionId =
                        sourceVersionId,

                    TargetFrameworkVersionId =
                        targetVersionId,

                    Nodes =
                        nodes
                            .OrderBy(
                                node =>
                                    node.LogicalNodeId)
                            .ToArray()
                });

        return Convert
            .ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        payload)))
            .ToLowerInvariant();
    }

    private static IReadOnlyList<
        CmmcDownstreamRelationshipDisposition>
        BuildDispositions(
            int assessmentCount,
            int assessmentNodeCount,
            int definitionMappingCount,
            int organizationArtifactMappingCount,
            int sourceDocumentLinkCount,
            int artifactRequirementBindingCount) =>
        new[]
        {
            new CmmcDownstreamRelationshipDisposition(
                "Assessments",
                "PreserveExactPinnedFrameworkVersion",
                assessmentCount),

            new CmmcDownstreamRelationshipDisposition(
                "AssessmentFrameworkNodes",
                "PreserveAssessmentBoundOperationalState",
                assessmentNodeCount),

            new CmmcDownstreamRelationshipDisposition(
                "ArtifactDefinitionFrameworkMappings",
                "ResolveFutureCandidateUsageThroughValidatedSemanticBridge",
                definitionMappingCount),

            new CmmcDownstreamRelationshipDisposition(
                "OrganizationArtifactObjectiveMappings",
                "PreserveAuthoredExactVersionAndResolveSemanticIdentityThroughBridge",
                organizationArtifactMappingCount),

            new CmmcDownstreamRelationshipDisposition(
                "FrameworkSourceDocumentLinks",
                "ReconcileCandidateSourceResolutionWithoutRewritingHistoricalLinks",
                sourceDocumentLinkCount),

            new CmmcDownstreamRelationshipDisposition(
                "AssessmentArtifactRequirementBindings",
                "PreserveImmutableFrameworkAndLogicalNodeSnapshots",
                artifactRequirementBindingCount),

            new CmmcDownstreamRelationshipDisposition(
                "EvidenceFindingsPoamTasksAndHistory",
                "PreserveAssessmentBoundReferencesAndHistoricalSnapshots",
                assessmentCount),

            new CmmcDownstreamRelationshipDisposition(
                "ReportsAndHistoricalPackages",
                "PreserveImmutableAssessmentVersionSnapshots",
                assessmentCount)
        };

    private static void ValidateExistingBridge(
        FrameworkVersionSemanticBridge bridge,
        Guid frameworkId,
        Guid sourceVersionId,
        Guid targetVersionId,
        string fingerprint,
        int sourceNodeCount,
        int targetNodeCount,
        int matchedLogicalNodeCount)
    {
        if (
            bridge.FrameworkId !=
                frameworkId ||
            bridge.SourceFrameworkVersionId !=
                sourceVersionId ||
            bridge.TargetFrameworkVersionId !=
                targetVersionId ||
            !string.Equals(
                bridge.RelationshipType,
                FrameworkVersionSemanticRelationshipTypes
                    .SemanticEquivalent,
                StringComparison.Ordinal) ||
            !string.Equals(
                bridge.SemanticFingerprint,
                fingerprint,
                StringComparison.Ordinal) ||
            bridge.SourceNodeCount !=
                sourceNodeCount ||
            bridge.TargetNodeCount !=
                targetNodeCount ||
            bridge.MatchedLogicalNodeCount !=
                matchedLogicalNodeCount)
        {
            throw Drift(
                "persisted semantic bridge");
        }
    }

    private static InvalidOperationException Drift(
        string component) =>
        new(
            $"CMMC downstream relationship reconciliation detected semantic drift at {component}. No activation or Assessment migration is permitted.");

    private sealed record SemanticNode(
        Guid LogicalNodeId,
        Guid? ParentLogicalNodeId,
        string Key,
        string CanonicalType,
        string DisplayType,
        string Code,
        int SortOrder,
        bool IsAssessable,
        bool IsScoreBearing,
        bool AllowNotApplicable,
        bool RollupFromChildren,
        bool InheritanceAllowed,
        bool IsSupplemental);
}