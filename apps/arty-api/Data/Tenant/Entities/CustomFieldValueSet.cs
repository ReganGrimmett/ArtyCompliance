namespace Arty.Api.Data.Tenant.Entities;

public class CustomFieldValueSet
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid DefinitionSchemaRegistryId
    {
        get;
        set;
    }

    public string TargetType { get; set; } =
        string.Empty;

    public Guid TargetId { get; set; }

    /*
     * Every successful mutation creates a new
     * immutable revision. This value identifies
     * the current logical revision without creating
     * a circular foreign-key relationship.
     */
    public int CurrentRevisionNumber { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid? CreatedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public DefinitionSchemaRegistry Registry
    {
        get;
        set;
    } = null!;

    public ICollection<CustomFieldValueRevision>
        Revisions { get; set; } =
            new List<CustomFieldValueRevision>();
}