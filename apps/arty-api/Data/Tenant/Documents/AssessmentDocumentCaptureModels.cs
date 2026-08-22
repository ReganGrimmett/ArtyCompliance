namespace Arty.Api.Data.Tenant.Documents;

public static class AssessmentDocumentCapturePurposes
{
    public const string PreparationPackage =
        "PreparationPackage";

    public const string ClosureSnapshot =
        "ClosureSnapshot";

    public static IReadOnlyList<string> All { get; } =
        new[]
        {
            PreparationPackage,
            ClosureSnapshot
        };
}

public sealed class AssessmentDocumentCapture
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public string Purpose { get; set; } =
        string.Empty;

    public int CaptureNumber { get; set; }

    public int AssessmentVersionNumber { get; set; }

    public Guid SourceAssessmentConcurrencyToken
    {
        get;
        set;
    }

    public Guid ResultingAssessmentConcurrencyToken
    {
        get;
        set;
    }

    public int ItemCount { get; set; }

    public string SnapshotSha256Hash { get; set; } =
        string.Empty;

    public string? Notes { get; set; }

    public Guid CreatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class AssessmentDocumentCaptureItem
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentDocumentCaptureId
    {
        get;
        set;
    }

    public Guid ManagedDocumentId { get; set; }

    public Guid ManagedDocumentDefinitionVersionId
    {
        get;
        set;
    }

    public Guid? CategoryId { get; set; }

    public string Title { get; set; } =
        string.Empty;

    public int SortOrder { get; set; }

    public string BindingMode { get; set; } =
        string.Empty;

    public Guid? SourceManagedDocumentId { get; set; }

    public Guid? PinnedSourceDocumentVersionId
    {
        get;
        set;
    }

    public Guid? CarryForwardFromDocumentId
    {
        get;
        set;
    }

    public string WorkflowState { get; set; } =
        string.Empty;

    public bool IsFinalized { get; set; }

    public Guid DocumentConcurrencyToken
    {
        get;
        set;
    }

    public Guid? ManagedDocumentVersionId
    {
        get;
        set;
    }

    public int? ManagedDocumentVersionNumber
    {
        get;
        set;
    }

    public string? FileName { get; set; }

    public string? ContentType { get; set; }

    public long? FileSizeBytes { get; set; }

    public string? FileSha256Hash { get; set; }

    public Guid? ManagedDocumentContentRevisionId
    {
        get;
        set;
    }

    public int? ContentRevisionNumber { get; set; }

    public string? ContentSchemaVersion { get; set; }

    public long? ContentLengthBytes { get; set; }

    public string? ContentSha256Hash { get; set; }
}