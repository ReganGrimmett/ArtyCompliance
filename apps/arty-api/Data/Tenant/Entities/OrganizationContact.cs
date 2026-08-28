namespace Arty.Api.Data.Tenant.Entities;

public sealed class OrganizationContact
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    /*
     * Defense-in-depth ownership marker.
     * The dedicated tenant database remains authoritative,
     * but every contact also records its owning Organization.
     */
    public Guid OrganizationId { get; set; }

    public string DisplayName { get; set; } =
        string.Empty;

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? Title { get; set; }

    public bool IsActive { get; set; } =
        true;

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? UpdatedByUserId { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}