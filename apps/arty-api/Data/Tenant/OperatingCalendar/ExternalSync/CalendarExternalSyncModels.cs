namespace Arty.Api.Data.Tenant.OperatingCalendar.ExternalSync;

public sealed class CalendarExternalSynchronization
{
    public Guid Id { get; set; }

    public Guid ComplianceCalendarItemId { get; set; }

    public int ProviderType { get; set; }

    public string ExternalCalendarItemId { get; set; } = string.Empty;

    public string SyncFingerprint { get; set; } = string.Empty;

    public int Status { get; set; }

    public string? ConflictReason { get; set; }

    public DateTime CreatedUtc { get; set; }

    public DateTime ModifiedUtc { get; set; }
}

public sealed class CalendarSynchronizationHistory
{
    public Guid Id { get; set; }

    public Guid CalendarExternalSynchronizationId { get; set; }

    public int PreviousStatus { get; set; }

    public int NewStatus { get; set; }

    public Guid ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } = string.Empty;

    public DateTime CreatedUtc { get; set; }
}