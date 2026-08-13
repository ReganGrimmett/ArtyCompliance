namespace Arty.Api.Data.Tenant.Entities;

public class FrameworkDefinition
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string Code { get; set; } =
        string.Empty;

    public string Name { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    public string Layer { get; set; } =
        string.Empty;

    /*
     * The target tenant database owns the
     * record. OriginOrganizationId preserves
     * whether the definition was authored
     * directly by the customer or through a
     * provider-delegated workspace.
     */
    public Guid OriginOrganizationId { get; set; }

    public Guid? CurrentPublishedVersionId { get; set; }

    public bool IsArchived { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid CreatedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<FrameworkVersion>
        Versions { get; set; } =
            new List<FrameworkVersion>();
}