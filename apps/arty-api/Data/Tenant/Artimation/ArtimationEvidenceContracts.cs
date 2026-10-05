using Arty.Api.Data.Tenant.Definitions;
using Arty.Application.Artimation.Evidence;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record PrepareArtimationEvidenceCommand(
    Guid TargetOrganizationId,
    Guid JobId,
    Guid AttemptId,
    IReadOnlyList<
        ArtimationEvidenceOutputDescriptor> Outputs,
    DefinitionActorContext Actor);

public sealed record AuthorizeArtimationEvidencePartCommand(
    Guid TargetOrganizationId,
    Guid MaterializationId,
    Guid OutputId,
    int PartNumber,
    DefinitionActorContext Actor);

public sealed record RecordArtimationEvidencePartCommand(
    Guid TargetOrganizationId,
    Guid MaterializationId,
    Guid OutputId,
    int PartNumber,
    long Bytes,
    string Sha256,
    string ProviderETag,
    DefinitionActorContext Actor);

public sealed record CompleteArtimationEvidenceOutputCommand(
    Guid TargetOrganizationId,
    Guid MaterializationId,
    Guid OutputId,
    Guid ExpectedUploadConcurrencyToken,
    DefinitionActorContext Actor);

public sealed record ArtimationEvidenceOutputState(
    Guid OutputId,
    string OutputKey,
    string Kind,
    bool IsPrimary,
    Guid ArtifactId,
    Guid? ArtifactVersionId,
    Guid? UploadSessionId,
    string FileName,
    string ContentType,
    long ExpectedBytes,
    string ExpectedSha256,
    DateTime ObservedAtUtc,
    int? PartCount,
    int? CompletedPartCount,
    DateTime? UploadExpiresAtUtc,
    Guid? UploadConcurrencyToken,
    DateTime? CompletedAtUtc);

public sealed record ArtimationEvidenceMappingState(
    Guid AssessmentFrameworkNodeId,
    Guid FrameworkVersionId,
    Guid LogicalNodeId,
    string NodeKey,
    string Code,
    string Title);

public sealed record ArtimationEvidenceMaterializationState(
    Guid MaterializationId,
    Guid JobId,
    Guid AttemptId,
    Guid ExecutionId,
    Guid CorrelationId,
    Guid TargetOrganizationId,
    Guid? AssessmentId,
    Guid? AssessmentArtifactRequirementId,
    Guid ArtifactDefinitionId,
    Guid ArtifactDefinitionVersionId,
    Guid ArtimationDefinitionId,
    Guid ArtimationVersionId,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    Guid RunnerInstanceId,
    string RunnerType,
    string RunnerApplicationVersion,
    string RunnerBuildSha256,
    int CollectionVersionNumber,
    string OutputManifestFingerprint,
    string ArtifactMappingFingerprint,
    string State,
    int OutputCount,
    int CompletedOutputCount,
    DateTime AuthorizedAtUtc,
    DateTime? ExecutionStartedAtUtc,
    DateTime ExecutionCompletedAtUtc,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc,
    Guid ConcurrencyToken,
    IReadOnlyList<
        ArtimationEvidenceOutputState> Outputs,
    IReadOnlyList<
        ArtimationEvidenceMappingState> Mappings)
{
    public Guid? OriginArtifactId { get; init; }
}

public sealed class ArtimationEvidenceTenantException
    : Exception
{
    public ArtimationEvidenceTenantException(
        int statusCode,
        string code,
        string message,
        Exception? innerException = null)
        : base(
            message,
            innerException)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}