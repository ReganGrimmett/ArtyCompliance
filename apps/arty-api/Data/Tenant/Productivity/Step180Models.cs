namespace Arty.Api.Data.Tenant.Productivity;

public sealed class TenantSavedView
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid UserId { get; set; }

    public Guid? AssessmentId { get; set; }

    public string ScopeKey { get; set; } =
        string.Empty;

    public string ModuleKey { get; set; } =
        string.Empty;

    public string Name { get; set; } =
        string.Empty;

    public string FilterJson { get; set; } =
        "{}";

    public string? SortJson { get; set; }

    public bool IsDefault { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class TenantPinnedItem
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid UserId { get; set; }

    public Guid? AssessmentId { get; set; }

    public string ScopeKey { get; set; } =
        string.Empty;

    public string ReferenceKey { get; set; } =
        string.Empty;

    public string ItemType { get; set; } =
        string.Empty;

    public Guid ItemId { get; set; }

    public Guid? ItemVersionId { get; set; }

    public string? DisplayLabelSnapshot
    {
        get;
        set;
    }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class TenantRecentItem
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid UserId { get; set; }

    public Guid? AssessmentId { get; set; }

    public string ScopeKey { get; set; } =
        string.Empty;

    public string ReferenceKey { get; set; } =
        string.Empty;

    public string ItemType { get; set; } =
        string.Empty;

    public Guid ItemId { get; set; }

    public Guid? ItemVersionId { get; set; }

    public string? DisplayLabelSnapshot
    {
        get;
        set;
    }

    public DateTime LastAccessedAtUtc
    {
        get;
        set;
    } =
        DateTime.UtcNow;

    public long AccessCount { get; set; } =
        1;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class TenantNotification
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid RecipientUserId { get; set; }

    public Guid? AssessmentId { get; set; }

    public string ScopeKey { get; set; } =
        string.Empty;

    public string KindKey { get; set; } =
        string.Empty;

    public string SeverityKey { get; set; } =
        string.Empty;

    public string Title { get; set; } =
        string.Empty;

    public string Body { get; set; } =
        string.Empty;

    public string SourceType { get; set; } =
        string.Empty;

    public Guid? SourceId { get; set; }

    public Guid? SourceVersionId { get; set; }

    public string? SourceStableKey { get; set; }

    public string DedupeKey { get; set; } =
        string.Empty;

    public DateTime AvailableAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? ExpiresAtUtc { get; set; }

    public DateTime? ReadAtUtc { get; set; }

    /*
     * User-controlled suppression.
     * Reconciliation never automatically clears this.
     */
    public DateTime? DismissedAtUtc { get; set; }

    /*
     * System withdrawal when the authoritative
     * deadline is no longer currently actionable.
     * A later reconciliation may clear this if
     * the authoritative source becomes actionable
     * again.
     */
    public DateTime? WithdrawnAtUtc { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class TenantReportExport
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid? AssessmentId { get; set; }

    public string ReportKey { get; set; } =
        string.Empty;

    public string Format { get; set; } =
        string.Empty;

    public string ParametersJson { get; set; } =
        "{}";

    public int RowCount { get; set; }

    public string ContentSha256 { get; set; } =
        string.Empty;

    public string FileName { get; set; } =
        string.Empty;

    public string MediaType { get; set; } =
        string.Empty;

    public Guid GeneratedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime GeneratedAtUtc { get; set; } =
        DateTime.UtcNow;
}