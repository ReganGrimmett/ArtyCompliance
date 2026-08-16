namespace Arty.Api.Data.Tenant.Evidence;

public sealed record ArtifactEvidenceReuseCandidateResult(
    Guid TargetAssessmentArtifactRequirementId,
    string TargetDefinitionKey,
    string TargetName,
    Guid ArtifactDefinitionVersionId,
    Guid SourceAssessmentId,
    string SourceAssessmentName,
    Guid SourceArtifactId,
    string SourceArtifactName,
    Guid SourceArtifactVersionId,
    int SourceVersionNumber,
    string SourceFileName,
    string SourceContentType,
    long SourceFileSizeBytes,
    string SourceSha256Hash);

public sealed class
    ArtifactEvidenceReuseCandidateValidationException
    : Exception
{
    public ArtifactEvidenceReuseCandidateValidationException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}
