namespace Arty.Api.Data.Tenant.Tags;

public sealed class TenantTagAssignment
{
    public Guid Id { get; set; }

    public Guid TagId { get; set; }

    public string EntityType { get; set; } = string.Empty;

    public Guid EntityId { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
