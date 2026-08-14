namespace Arty.Api.Data.Tenant.Entities;

public class TechnologyDefinition
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string StableKey { get; set; } =
        string.Empty;

    public string Scope { get; set; } =
        "Organization";

    public Guid TargetOrganizationId { get; set; }

    public Guid? OwnerOrganizationId { get; set; }

    public Guid? CurrentPublishedVersionId { get; set; }

    public int NextVersionNumber { get; set; } =
        1;

    public bool IsSystemBaseline { get; set; }

    public bool IsArchived { get; set; }

    public DateTime? ArchivedAtUtc { get; set; }

    public Guid? ArchivedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? CreatedByUserId { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}