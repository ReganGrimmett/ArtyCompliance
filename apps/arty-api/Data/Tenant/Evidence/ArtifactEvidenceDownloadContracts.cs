using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Evidence;

public sealed record AuthorizeArtifactEvidenceDownloadCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid ArtifactId,
    Guid ArtifactVersionId,
    bool RequireExternalVisibility,
    DateTime NowUtc,
    DefinitionActorContext Actor);

public sealed record ArtifactEvidenceDownloadAuthorizationResult(
    string DownloadUri,
    DateTime ExpiresAtUtc,
    IReadOnlyDictionary<string, string> RequiredHeaders,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string Sha256Hash);

public sealed class ArtifactEvidenceDownloadDeniedException
    : Exception
{
    public ArtifactEvidenceDownloadDeniedException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed class
    ArtifactEvidenceDownloadAuthorizationException
    : Exception
{
    public ArtifactEvidenceDownloadAuthorizationException(
        string message,
        Exception? innerException = null)
        : base(
            message,
            innerException)
    {
    }
}