using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed record StartArtifactUploadCommand(
    Guid OrganizationId,
    Guid? AssessmentId,
    Guid ArtifactId,
    Guid OperationId,
    Guid? BatchId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string ExpectedSha256,
    DefinitionActorContext Actor);

public sealed record AuthorizeArtifactUploadPartCommand(
    Guid OrganizationId,
    Guid? AssessmentId,
    Guid ArtifactId,
    Guid UploadSessionId,
    int PartNumber,
    DefinitionActorContext Actor);

public sealed record RecordArtifactUploadPartCommand(
    Guid OrganizationId,
    Guid? AssessmentId,
    Guid ArtifactId,
    Guid UploadSessionId,
    int PartNumber,
    long Bytes,
    string Sha256,
    string ProviderETag,
    DefinitionActorContext Actor);

public sealed record CompleteArtifactUploadCommand(
    Guid OrganizationId,
    Guid? AssessmentId,
    Guid ArtifactId,
    Guid UploadSessionId,
    Guid ExpectedConcurrencyToken,
    DefinitionActorContext Actor);

public sealed record AbortArtifactUploadCommand(
    Guid OrganizationId,
    Guid? AssessmentId,
    Guid ArtifactId,
    Guid UploadSessionId,
    Guid ExpectedConcurrencyToken,
    DefinitionActorContext Actor);

public sealed record ArtifactUploadSessionResult(
    Guid UploadSessionId,
    string Status,
    Guid OrganizationId,
    Guid? AssessmentId,
    Guid ArtifactId,
    Guid OperationId,
    Guid? BatchId,
    string FileName,
    string ContentType,
    long ExpectedBytes,
    int PartSizeBytes,
    int PartCount,
    int CompletedPartCount,
    long CompletedBytes,
    DateTime ExpiresAtUtc,
    Guid? ArtifactVersionId,
    Guid ConcurrencyToken);

public sealed record ArtifactUploadCompletionResult(
    Guid UploadSessionId,
    Guid ArtifactId,
    Guid ArtifactVersionId,
    int VersionNumber,
    string StorageState,
    Guid ArtifactConcurrencyToken);

public sealed class ArtifactUploadValidationException
    : Exception
{
    public ArtifactUploadValidationException(
        string code,
        string message)
        : base(message)
    {
        Code =
            code;
    }

    public string Code { get; }
}

public sealed class ArtifactUploadConcurrencyException
    : Exception
{
    public ArtifactUploadConcurrencyException(
        string message)
        : base(message)
    {
    }
}