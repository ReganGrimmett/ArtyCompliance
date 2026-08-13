namespace Arty.Api.Data.Tenant.Entities;

public class DefinitionSchemaVersion
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid DefinitionSchemaRegistryId
    {
        get;
        set;
    }

    public int VersionNumber { get; set; }

    /*
     * TargetType is snapshotted with every published
     * version so historical meaning does not depend
     * on mutable registry metadata.
     */
    public string TargetType { get; set; } =
        string.Empty;

    public string SchemaJson { get; set; } =
        string.Empty;

    public string Fingerprint { get; set; } =
        string.Empty;

    public Guid? PublishedByUserId { get; set; }

    public DateTime PublishedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DefinitionSchemaRegistry Registry
    {
        get;
        set;
    } = null!;

    public ICollection<CustomFieldValueRevision>
        ValueRevisions { get; set; } =
            new List<CustomFieldValueRevision>();
}