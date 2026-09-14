namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed class ComplianceOperationsSettingsSection
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public string SectionKey { get; set; } = string.Empty;

    public int SchemaVersion { get; set; } = 1;

    public string ConfigurationJson { get; set; } = "{}";

    public int Version { get; set; } = 1;

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid UpdatedByUserId { get; set; }

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}

public sealed class ComplianceOperationsSettingsAuditEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public string SectionKey { get; set; } = string.Empty;

    public string EventType { get; set; } = string.Empty;

    public int Version { get; set; }

    public Guid UserId { get; set; }

    public Guid ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } = string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string BeforeJson { get; set; } = "{}";

    public string AfterJson { get; set; } = "{}";

    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}

public static class ComplianceOperationsSettingsEventNames
{
    public const string SettingsChanged =
        "ComplianceSettingsChanged";
}

public static class ComplianceOperationsSettingsChangeKinds
{
    public const string Created = "Created";
    public const string Updated = "Updated";
}

/// <summary>
/// Durable target-owned settings mutation event.
///
/// Written atomically with the authoritative settings row and the
/// immutable settings audit event. It contains no credentials or
/// connector secrets.
/// </summary>
public sealed class ComplianceOperationsSettingsChangedEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string EventName { get; set; } =
        ComplianceOperationsSettingsEventNames.SettingsChanged;

    public int EventSchemaVersion { get; set; } =
        1;

    public Guid TargetOrganizationId { get; set; }

    public string SectionKey { get; set; } =
        string.Empty;

    public int SettingsVersion { get; set; }

    public string ChangeKind { get; set; } =
        string.Empty;

    public Guid UserId { get; set; }

    public Guid ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string BeforeJson { get; set; } =
        "{}";

    public string AfterJson { get; set; } =
        "{}";

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed record ComplianceOperationsSettingsActor(
    Guid UserId,
    Guid ActorOrganizationId,
    string AccessPath,
    string? Designation,
    Guid? AccessGrantId);