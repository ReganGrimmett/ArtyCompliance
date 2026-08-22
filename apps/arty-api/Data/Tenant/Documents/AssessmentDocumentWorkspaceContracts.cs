namespace Arty.Api.Data.Tenant.Documents;

public sealed record
    CreateAssessmentDocumentCaptureRequest(
        Guid ExpectedAssessmentConcurrencyToken,
        string Purpose,
        string? Notes = null);

public sealed record
    AssessmentDocumentWorkspaceLeaseResult(
        Guid LeaseId,
        Guid HolderUserId,
        Guid? ActorOrganizationId,
        string AccessPath,
        DateTime AcquiredAtUtc,
        DateTime LastHeartbeatAtUtc,
        DateTime ExpiresAtUtc,
        bool IsCurrentUser);

public sealed record
    AssessmentDocumentWorkspaceItem(
        Guid ManagedDocumentId,
        Guid ManagedDocumentDefinitionVersionId,
        Guid? CategoryId,
        string Title,
        int SortOrder,
        string BindingMode,
        Guid? SourceManagedDocumentId,
        Guid? PinnedSourceDocumentVersionId,
        Guid? CarryForwardFromDocumentId,
        string WorkflowState,
        bool IsFinalized,
        Guid DocumentConcurrencyToken,
        Guid? ManagedDocumentVersionId,
        int? ManagedDocumentVersionNumber,
        string? FileName,
        string? ContentType,
        long? FileSizeBytes,
        string? FileSha256Hash,
        string? FileSecurityState,
        Guid? ManagedDocumentContentRevisionId,
        int? ContentRevisionNumber,
        string? ContentSchemaVersion,
        long? ContentLengthBytes,
        string? ContentSha256Hash,
        AssessmentDocumentWorkspaceLeaseResult?
            ActiveEditLease);

public sealed record
    AssessmentDocumentWorkspaceResult(
        Guid AssessmentId,
        Guid AssessmentConcurrencyToken,
        int AssessmentVersionNumber,
        IReadOnlyList<AssessmentDocumentWorkspaceItem>
            Documents);

public sealed record
    AssessmentDocumentCaptureDescriptor(
        Guid CaptureId,
        Guid AssessmentId,
        string Purpose,
        int CaptureNumber,
        int AssessmentVersionNumber,
        int ItemCount,
        string SnapshotSha256Hash,
        string? Notes,
        Guid CreatedByUserId,
        Guid? ActorOrganizationId,
        Guid TargetOrganizationId,
        string AccessPath,
        Guid? AccessGrantId,
        DateTime CreatedAtUtc);

public sealed record
    AssessmentDocumentCaptureItemResult(
        Guid ManagedDocumentId,
        Guid ManagedDocumentDefinitionVersionId,
        Guid? CategoryId,
        string Title,
        int SortOrder,
        string BindingMode,
        Guid? SourceManagedDocumentId,
        Guid? PinnedSourceDocumentVersionId,
        Guid? CarryForwardFromDocumentId,
        string WorkflowState,
        bool IsFinalized,
        Guid DocumentConcurrencyToken,
        Guid? ManagedDocumentVersionId,
        int? ManagedDocumentVersionNumber,
        string? FileName,
        string? ContentType,
        long? FileSizeBytes,
        string? FileSha256Hash,
        Guid? ManagedDocumentContentRevisionId,
        int? ContentRevisionNumber,
        string? ContentSchemaVersion,
        long? ContentLengthBytes,
        string? ContentSha256Hash);

public sealed record
    AssessmentDocumentCaptureResult(
        Guid CaptureId,
        Guid AssessmentId,
        string Purpose,
        int CaptureNumber,
        int AssessmentVersionNumber,
        int ItemCount,
        string SnapshotSha256Hash,
        string? Notes,
        Guid CreatedByUserId,
        Guid? ActorOrganizationId,
        Guid TargetOrganizationId,
        string AccessPath,
        Guid? AccessGrantId,
        DateTime CreatedAtUtc,
        Guid SourceAssessmentConcurrencyToken,
        Guid ResultingAssessmentConcurrencyToken,
        IReadOnlyList<
            AssessmentDocumentCaptureItemResult>
            Items);