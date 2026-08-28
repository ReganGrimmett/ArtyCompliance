namespace Arty.Api.Data.Tenant.Entities;

public sealed class AssessmentPointOfContactAssignment
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    /*
     * Canonical control-plane Arty User identifier.
     * There is deliberately no tenant FK to AspNetUsers.
     */
    public Guid? ArtyUserId { get; set; }

    /*
     * Tenant-owned Organization contact.
     */
    public Guid? OrganizationContactId { get; set; }

    /*
     * Immutable-at-assignment presentation snapshot.
     * This permits historical reconstruction if a user or
     * stored contact is later renamed or deactivated.
     */
    public string DisplayNameSnapshot { get; set; } =
        string.Empty;

    public string? EmailSnapshot { get; set; }

    public string? PhoneSnapshot { get; set; }

    public string? TitleSnapshot { get; set; }

    public bool IsPrimary { get; set; }

    public bool IsActive { get; set; } =
        true;

    public Guid AssignedByUserId { get; set; }

    public DateTime AssignedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? RemovedByUserId { get; set; }

    public DateTime? RemovedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Assessment Assessment { get; set; } =
        null!;

    public OrganizationContact? OrganizationContact
    {
        get;
        set;
    }
}