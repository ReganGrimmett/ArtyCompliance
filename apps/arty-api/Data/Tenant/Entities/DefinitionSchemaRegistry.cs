namespace Arty.Api.Data.Tenant.Entities;

public class DefinitionSchemaRegistry
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string Key { get; set; } =
        string.Empty;

    public string Name { get; set; } =
        string.Empty;

    public string TargetType { get; set; } =
        string.Empty;

    public string Status { get; set; } =
        "Draft";

    public string? Description { get; set; }

    /*
     * Draft content is mutable and deliberately
     * separated from immutable published versions.
     */
    public string? DraftSchemaJson { get; set; }

    public int? DraftBaseVersionNumber { get; set; }

    /*
     * The published version number is stored instead
     * of a cross-row current-version pointer so a
     * registry can never accidentally point at a
     * version owned by another registry.
     */
    public int? CurrentPublishedVersionNumber
    {
        get;
        set;
    }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid? CreatedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<DefinitionSchemaVersion>
        Versions { get; set; } =
            new List<DefinitionSchemaVersion>();

    public ICollection<CustomFieldValueSet>
        ValueSets { get; set; } =
            new List<CustomFieldValueSet>();
}