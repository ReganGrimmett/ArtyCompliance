namespace Arty.Contracts.Frameworks;

public sealed record
    FrameworkDeletionReferenceSummaryResponse(
        int AssessmentCount,
        int AssessmentLineageCount,
        int AssessmentNodeCount,
        int ArtifactDefinitionMappingCount,
        int OrganizationArtifactMappingCount,
        int EvidenceBindingCount,
        int SourceDocumentLinkCount,
        int SemanticBridgeCount)
{
    public int TotalReferenceCount =>
        AssessmentCount +
        AssessmentLineageCount +
        AssessmentNodeCount +
        ArtifactDefinitionMappingCount +
        OrganizationArtifactMappingCount +
        EvidenceBindingCount +
        SourceDocumentLinkCount +
        SemanticBridgeCount;
}

public sealed record
    FrameworkDeletionEligibilityResponse(
        Guid FrameworkId,
        bool CanDeletePermanently,
        string Code,
        string Message,
        int VersionCount,
        Guid ConcurrencyToken,
        FrameworkDeletionReferenceSummaryResponse
            References);