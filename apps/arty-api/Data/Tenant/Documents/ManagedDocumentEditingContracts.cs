namespace Arty.Api.Data.Tenant.Documents;

public sealed record
    AcquireManagedDocumentEditLeaseRequest(
        Guid ExpectedConcurrencyToken,
        Guid ClientInstanceId);

public sealed record
    ManagedDocumentEditHeartbeatRequest(
        Guid LeaseToken);

public sealed record
    ManagedDocumentAutosaveRequest(
        Guid LeaseToken,
        Guid ExpectedConcurrencyToken,
        Guid? ExpectedCurrentRevisionId,
        Guid ClientSaveId,
        string ContentJson,
        string? ContentSchemaVersion = null,
        string? ChangeSummary = null);

public sealed record
    ReleaseManagedDocumentEditLeaseRequest(
        Guid LeaseToken);

public sealed record
    ManagedDocumentEditLeaseResult(
        Guid LeaseId,
        Guid LeaseToken,
        Guid ClientInstanceId,
        Guid HolderUserId,
        Guid? ActorOrganizationId,
        Guid TargetOrganizationId,
        string AccessPath,
        Guid? AccessGrantId,
        DateTime AcquiredAtUtc,
        DateTime LastHeartbeatAtUtc,
        DateTime ExpiresAtUtc,
        DateTime? ReleasedAtUtc,
        string? ReleaseReason,
        Guid DocumentConcurrencyToken,
        bool Resumed);

public sealed record
    ManagedDocumentEditLeaseViewResult(
        Guid LeaseId,
        Guid ClientInstanceId,
        Guid HolderUserId,
        Guid? ActorOrganizationId,
        string AccessPath,
        DateTime AcquiredAtUtc,
        DateTime LastHeartbeatAtUtc,
        DateTime ExpiresAtUtc,
        bool IsCurrentUser);

public sealed record
    ManagedDocumentContentRevisionDescriptor(
        Guid RevisionId,
        int RevisionNumber,
        Guid? ParentRevisionId,
        Guid ClientSaveId,
        string ContentFormat,
        string ContentSchemaVersion,
        long ContentLengthBytes,
        string ContentSha256Hash,
        string? ChangeSummary,
        Guid CreatedByUserId,
        Guid? ActorOrganizationId,
        Guid TargetOrganizationId,
        string AccessPath,
        Guid? AccessGrantId,
        DateTime CreatedAtUtc);

public sealed record
    ManagedDocumentContentRevisionResult(
        Guid RevisionId,
        Guid ManagedDocumentId,
        int RevisionNumber,
        Guid? ParentRevisionId,
        Guid ClientSaveId,
        string ContentFormat,
        string ContentSchemaVersion,
        string ContentJson,
        long ContentLengthBytes,
        string ContentSha256Hash,
        string? ChangeSummary,
        Guid CreatedByUserId,
        Guid? ActorOrganizationId,
        Guid TargetOrganizationId,
        string AccessPath,
        Guid? AccessGrantId,
        DateTime CreatedAtUtc,
        Guid ResultingDocumentConcurrencyToken);

public sealed record
    ManagedDocumentEditingStateResult(
        Guid DocumentId,
        string WorkflowState,
        bool IsFinalized,
        bool IsArchived,
        Guid DocumentConcurrencyToken,
        Guid? CurrentDocumentVersionId,
        Guid? CurrentContentRevisionId,
        int NextContentRevisionNumber,
        Guid? ReviewDocumentVersionId,
        Guid? ReviewContentRevisionId,
        Guid? FinalizedDocumentVersionId,
        Guid? FinalizedContentRevisionId,
        ManagedDocumentContentRevisionResult?
            CurrentContentRevision,
        ManagedDocumentEditLeaseViewResult?
            ActiveLease,
        bool CanEdit);