using Arty.Application.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record CreateArtimationDefinitionCommand(
    string Key,
    string SourceType,
    Guid? OwnerOrganizationId,
    Guid TargetOrganizationId,
    ArtimationActorContext Actor);

public sealed record SaveArtimationRecipeDraftCommand(
    Guid ArtimationDefinitionId,
    Guid ExpectedConcurrencyToken,
    ArtimationRecipeDraft Draft,
    ArtimationActorContext Actor);

public sealed record PublishArtimationRecipeCommand(
    Guid ArtimationDefinitionId,
    Guid ExpectedConcurrencyToken,
    ArtimationActorContext Actor);

public sealed record RetireArtimationDefinitionCommand(
    Guid ArtimationDefinitionId,
    Guid ExpectedConcurrencyToken,
    ArtimationActorContext Actor);

public sealed record ArtimationDefinitionState(
    Guid Id,
    string Key,
    string SourceType,
    Guid? OwnerOrganizationId,
    string Status,
    int? CurrentPublishedVersionNumber,
    int? DraftBaseVersionNumber,
    Guid ConcurrencyToken);

public sealed record CreateArtimationConnectionCommand(
    Guid TargetOrganizationId,
    string Key,
    string ServiceType,
    ArtimationActorContext Actor);

public sealed record PublishArtimationConnectionVersionCommand(
    Guid ConnectionId,
    Guid ExpectedConcurrencyToken,
    ArtimationConnectionVersionDraft Draft,
    ArtimationActorContext Actor);

public sealed record ChangeArtimationConnectionStatusCommand(
    Guid ConnectionId,
    Guid ExpectedConcurrencyToken,
    string Status,
    ArtimationActorContext Actor);

public sealed record ArtimationConnectionState(
    Guid Id,
    Guid TargetOrganizationId,
    string Key,
    string ServiceType,
    string Status,
    int? CurrentPublishedVersionNumber,
    Guid ConcurrencyToken);

public sealed record CreateArtimationExecutionBindingCommand(
    Guid ExecutionId,
    Guid CorrelationId,
    Guid TargetOrganizationId,
    Guid? AssessmentId,
    Guid ArtifactDefinitionId,
    Guid ArtifactDefinitionVersionId,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    PublishedArtimationRecipeDescriptor Recipe,
    ArtimationActorContext Actor);

public sealed record ArtimationExecutionBindingState(
    Guid Id,
    Guid ExecutionId,
    Guid CorrelationId,
    Guid ActorOrganizationId,
    Guid TargetOrganizationId,
    Guid? AssessmentId,
    Guid? FrameworkId,
    Guid? FrameworkVersionId,
    Guid ArtifactDefinitionId,
    Guid ArtifactDefinitionVersionId,
    Guid ArtimationDefinitionId,
    Guid ArtimationVersionId,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string RunnerType,
    string ServiceType,
    string CloudEnvironment,
    string BindingFingerprint,
    DateTime AuthorizedAtUtc);

public sealed class ArtimationConcurrencyException
    : Exception
{
    public ArtimationConcurrencyException(
        string message)
        : base(message)
    {
    }
}

public sealed class ArtimationPolicyException
    : Exception
{
    public ArtimationPolicyException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed class ArtimationNotFoundException
    : Exception
{
    public ArtimationNotFoundException(
        string message)
        : base(message)
    {
    }
}