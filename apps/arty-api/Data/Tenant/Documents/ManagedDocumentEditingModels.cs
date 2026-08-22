namespace Arty.Api.Data.Tenant.Documents;

public static class ManagedDocumentContentFormats
{
    public const string StructuredJson =
        "application/vnd.arty.document+json";
}

public static class ManagedDocumentContentSchemaVersions
{
    public const string V1 = "1";
}

public static class ManagedDocumentEditLeaseReleaseReasons
{
    public const string ClientReleased =
        "ClientReleased";

    public const string Expired =
        "Expired";
}

public sealed class ManagedDocumentEditLease
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ManagedDocumentId { get; set; }

    public Guid LeaseToken { get; set; } =
        Guid.NewGuid();

    public Guid ClientInstanceId { get; set; }

    public Guid HolderUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public Guid? AccessGrantId { get; set; }

    public DateTime AcquiredAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastHeartbeatAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? ReleasedAtUtc { get; set; }

    public string? ReleaseReason { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class ManagedDocumentContentRevision
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ManagedDocumentId { get; set; }

    public int RevisionNumber { get; set; }

    public Guid? ParentRevisionId { get; set; }

    public Guid? EditLeaseId { get; set; }

    public Guid ClientSaveId { get; set; }

    public string ContentFormat { get; set; } =
        ManagedDocumentContentFormats.StructuredJson;

    public string ContentSchemaVersion { get; set; } =
        ManagedDocumentContentSchemaVersions.V1;

    public string ContentJson { get; set; } =
        "{}";

    public long ContentLengthBytes { get; set; }

    public string ContentSha256Hash { get; set; } =
        string.Empty;

    public string? ChangeSummary { get; set; }

    public Guid ResultingDocumentConcurrencyToken
    {
        get;
        set;
    }

    public Guid CreatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}