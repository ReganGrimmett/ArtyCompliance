using Arty.Application.Artifacts;
using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed record CreateArtifactDefinitionCommand(
    Guid TargetOrganizationId,
    string Key,
    string SourceType,
    Guid? SourceOrganizationId,
    DefinitionActorContext Actor);

public sealed record SaveArtifactDefinitionDraftCommand(
    Guid ArtifactDefinitionId,
    Guid ExpectedConcurrencyToken,
    ArtifactDefinitionDraft Draft,
    DefinitionActorContext Actor);

public sealed record PublishArtifactDefinitionCommand(
    Guid ArtifactDefinitionId,
    Guid ExpectedConcurrencyToken,
    DefinitionActorContext Actor,
    Guid TargetOrganizationId = default);

public sealed record RetireArtifactDefinitionCommand(
    Guid ArtifactDefinitionId,
    Guid ExpectedConcurrencyToken,
    DefinitionActorContext Actor);

public sealed record DeleteArtifactDefinitionCommand(
    Guid ArtifactDefinitionId,
    Guid ExpectedConcurrencyToken,
    DefinitionActorContext Actor);

public static class ArtifactDefinitionRemovalActions
{
    public const string Delete =
        "Delete";

    public const string Retire =
        "Retire";

    public const string None =
        "None";
}

public sealed record ArtifactDefinitionRemovalPlan(
    Guid ArtifactDefinitionId,
    string Action,
    string Reason);

public sealed record ArtifactDefinitionDeletionResult(
    Guid ArtifactDefinitionId,
    string Key,
    DateTime DeletedAtUtc);
public sealed record MaterializeArtifactRequirementsCommand(
    Guid AssessmentId,
    Guid FrameworkVersionId,
    DateTime EffectiveAtUtc,
    DefinitionActorContext Actor,
    Guid TargetOrganizationId = default);

public sealed record ArtifactDefinitionRegistryState(
    Guid Id,
    string Key,
    string SourceType,
    Guid? SourceOrganizationId,
    string Status,
    int? CurrentPublishedVersionNumber,
    int? DraftBaseVersionNumber,
    Guid ConcurrencyToken);

public sealed record ArtifactDefinitionPublicationResult(
    Guid ArtifactDefinitionId,
    Guid VersionId,
    int VersionNumber,
    string Fingerprint,
    Guid ConcurrencyToken);

public sealed record ArtifactRequirementMaterializationResult(
    Guid AssessmentId,
    Guid FrameworkVersionId,
    int CreatedCount,
    int ExistingCount,
    IReadOnlyList<Guid> RequirementIds);

public sealed class ArtifactDefinitionNotFoundException
    : Exception
{
    public ArtifactDefinitionNotFoundException(
        Guid id)
        : base(
            $"Artifact Definition '{id}' was not found.")
    {
    }
}

public sealed class ArtifactDefinitionConcurrencyException
    : Exception
{
    public ArtifactDefinitionConcurrencyException(
        string message)
        : base(message)
    {
    }
}

public sealed class ArtifactDefinitionOperationValidationException
    : Exception
{
    public ArtifactDefinitionOperationValidationException(
        IEnumerable<ArtifactDefinitionValidationError> errors)
        : base(
            "Artifact Definition validation failed.")
    {
        Errors =
            errors.ToArray();
    }

    public IReadOnlyList<ArtifactDefinitionValidationError>
        Errors { get; }
}