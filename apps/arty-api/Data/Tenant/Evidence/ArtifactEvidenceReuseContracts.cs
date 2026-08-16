using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Evidence;

public sealed record ReuseArtifactEvidenceCommand(
    Guid TargetOrganizationId,
    Guid SourceAssessmentId,
    Guid SourceArtifactId,
    Guid SourceArtifactVersionId,
    Guid TargetAssessmentId,
    Guid TargetAssessmentArtifactRequirementId,
    DefinitionActorContext Actor);

public sealed record ArtifactEvidenceReuseResult(
    Guid ReuseLineageId,
    Guid SourceAssessmentId,
    Guid SourceArtifactId,
    Guid SourceArtifactVersionId,
    Guid TargetAssessmentId,
    Guid TargetAssessmentArtifactRequirementId,
    Guid TargetArtifactId,
    Guid TargetArtifactVersionId,
    string Sha256Hash,
    bool WasCreated);

public sealed class ArtifactEvidenceReuseValidationException
    : Exception
{
    public ArtifactEvidenceReuseValidationException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}