using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Artifacts;

public static class OrganizationArtifactPublicationStates
{
    public const string Draft =
        "Draft";

    public const string PendingApproval =
        "Pending Approval";

    public const string ChangesRequested =
        "Changes Requested";

    public const string Approved =
        "Approved";

    public const string Declined =
        "Declined";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Draft,
                PendingApproval,
                ChangesRequested,
                Approved,
                Declined
            },
            StringComparer.Ordinal);
}

public sealed record
    PublishOrganizationArtifactCommand(
        Guid TargetOrganizationId,
        Guid ArtifactId,
        Guid ExpectedConcurrencyToken,
        string? Comment,
        DefinitionActorContext Actor);

public sealed record
    ReviewOrganizationArtifactPublicationCommand(
        Guid TargetOrganizationId,
        Guid ArtifactId,
        Guid RevisionId,
        Guid ExpectedConcurrencyToken,
        string TargetState,
        string Reason,
        DefinitionActorContext Actor);

public sealed record
    OrganizationArtifactPublicationMutationResult(
        Guid ArtifactId,
        Guid RevisionId,
        int VersionNumber,
        string PublicationState,
        Guid ConcurrencyToken);

public sealed record
    OrganizationArtifactPublicationStateResult(
        Guid ArtifactId,
        string State,
        bool HasUnpublishedChanges,
        Guid? CurrentApprovedRevisionId,
        int? CurrentApprovedVersionNumber,
        Guid? PendingRevisionId,
        int? PendingVersionNumber);

public sealed record
    OrganizationArtifactPublicationRevisionResult(
        Guid RevisionId,
        Guid ArtifactId,
        int VersionNumber,
        string ReviewState,
        string ContentFingerprint,
        string ChangeSummary,
        Guid? BaseApprovedRevisionId,
        Guid PublishedByUserId,
        string? PublishedByDisplayName,
        DateTime PublishedAtUtc,
        Guid? ReviewedByUserId,
        string? ReviewedByDisplayName,
        DateTime? ReviewedAtUtc,
        string? ReviewComment,
        bool IsCurrentApproved,
        bool IsPendingReview,
        Guid ConcurrencyToken);

public sealed record
    OrganizationArtifactHistoryResult(
        Guid EventId,
        string ActivityType,
        string Action,
        string Details,
        Guid UserId,
        string? ActorDisplayName,
        Guid ActorOrganizationId,
        string AccessPath,
        string? Designation,
        DateTime OccurredAtUtc,
        Guid? ArtifactVersionId,
        int? PublicationVersionNumber,
        string Source,
        string TechnicalDetailsJson);
