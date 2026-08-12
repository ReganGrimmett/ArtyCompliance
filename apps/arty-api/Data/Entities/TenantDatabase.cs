namespace Arty.Api.Data.Entities;

public class TenantDatabase
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OrganizationId { get; set; }

    public string DatabaseName { get; set; } = string.Empty;

    public string ServerHost { get; set; } = string.Empty;

    public string ProvisioningStatus { get; set; } = TenantProvisioningStatuses.Pending;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Organization Organization { get; set; } = null!;
}