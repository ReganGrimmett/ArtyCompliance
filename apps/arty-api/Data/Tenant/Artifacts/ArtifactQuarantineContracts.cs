using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed record StartArtifactMalwareScanCommand(
    Guid OrganizationId,
    Guid? AssessmentId,
    Guid ArtifactId,
    Guid ArtifactVersionId,
    DefinitionActorContext Actor);

public sealed record RefreshArtifactMalwareScanCommand(
    Guid OrganizationId,
    Guid? AssessmentId,
    Guid ArtifactId,
    Guid ArtifactVersionId,
    DefinitionActorContext Actor);

public sealed record ArtifactQuarantineResult(
    Guid ArtifactId,
    Guid ArtifactVersionId,
    string StorageState,
    Guid? MalwareScanId,
    int? AttemptNumber,
    string? ScanStatus,
    string? EngineName,
    string? EngineVersion,
    string? SignatureVersion,
    string? DetectionName,
    string? ErrorCode,
    string? ErrorMessage,
    DateTime? ScanStartedAtUtc,
    DateTime? ScanCompletedAtUtc);

public sealed class ArtifactQuarantineValidationException
    : Exception
{
    public ArtifactQuarantineValidationException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}