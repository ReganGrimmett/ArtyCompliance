namespace Arty.Api.Data.Tenant.Entities;

public class CustomFieldValueRevision
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid CustomFieldValueSetId
    {
        get;
        set;
    }

    /*
     * Registry ID is repeated intentionally so the
     * database can enforce that both the value set
     * and schema version belong to the same registry.
     */
    public Guid DefinitionSchemaRegistryId
    {
        get;
        set;
    }

    public Guid DefinitionSchemaVersionId
    {
        get;
        set;
    }

    public int RevisionNumber { get; set; }

    public string ValuesJson { get; set; } =
        string.Empty;

    public string ValuesHash { get; set; } =
        string.Empty;

    public bool ContainsSensitiveValues
    {
        get;
        set;
    }

    public string? ChangeReason { get; set; }

    /*
     * Actor attribution is snapshotted with each
     * revision. The tenant database itself represents
     * the target organization boundary.
     */
    public Guid? ChangedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public CustomFieldValueSet ValueSet
    {
        get;
        set;
    } = null!;

    public DefinitionSchemaVersion SchemaVersion
    {
        get;
        set;
    } = null!;
}