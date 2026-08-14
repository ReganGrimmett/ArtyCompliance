namespace Arty.Api.Data.Tenant.Entities;

public class AssessmentTechnology
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid TechnologyDefinitionId { get; set; }

    /*
     * Exact immutable version selected for the Assessment.
     */
    public Guid TechnologyDefinitionVersionId { get; set; }

    public Guid? TechnologyServiceOfferingId { get; set; }

    public bool IsInScope { get; set; } =
        true;

    public string DisplayNameSnapshot { get; set; } =
        string.Empty;

    public string VendorSnapshot { get; set; } =
        string.Empty;

    public string CategoryKeySnapshot { get; set; } =
        string.Empty;

    public string TypeKeySnapshot { get; set; } =
        string.Empty;

    public string? CloudEnvironmentSnapshot { get; set; }

    public string? ScopeReason { get; set; }

    public string? Notes { get; set; }

    public bool IsArchived { get; set; }

    public DateTime AddedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? AddedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}