using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Evidence;

public sealed record PurgeArtifactEvidenceCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid ArtifactId,
    Guid ArtifactVersionId,
    DateTime NowUtc,
    DefinitionActorContext Actor);

public sealed record ArtifactEvidencePurgeResult(
    Guid AssessmentId,
    Guid ArtifactId,
    Guid ArtifactVersionId,
    string StorageState,
    bool PhysicalObjectDeleteRequired,
    bool StorageProviderReportedDeleted,
    bool WasAlreadyPurged);

public sealed class ArtifactEvidencePurgeDeniedException
    : Exception
{
    public ArtifactEvidencePurgeDeniedException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed class ArtifactEvidencePurgeExecutionException
    : Exception
{
    public ArtifactEvidencePurgeExecutionException(
        string message,
        Exception? innerException = null)
        : base(
            message,
            innerException)
    {
    }
}
