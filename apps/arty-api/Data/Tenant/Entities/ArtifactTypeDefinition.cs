namespace Arty.Api.Data.Tenant.Entities;


public sealed class ArtifactTypeDefinition
{
    public Guid Id { get; set; } =
        Guid.NewGuid();


    /*
     * The Organization whose authoritative tenant data
     * boundary contains and consumes this Artifact Type.
     *
     * Provider-delegated mutations still write through the
     * Target Organization boundary. The route and active
     * security context determine the tenant database.
     */
    public Guid TargetOrganizationId { get; set; }


    /*
     * Canonical owner of the definition.
     *
     * Organization scope:
     *   OwnerOrganizationId == TargetOrganizationId
     *
     * Provider scope:
     *   OwnerOrganizationId == delegated ActorOrganizationId
     *
     * This is a control-plane Organization identity and
     * intentionally has no tenant-database foreign key.
     */
    public Guid OwnerOrganizationId { get; set; }


    /*
     * Organization or Provider.
     *
     * Scope never grants access by itself. Provider scope is
     * valid only when created or mutated under Arty's
     * canonical ProviderDelegated security context.
     */
    public string Scope { get; set; } =
        "Organization";


    /*
     * Stable machine identifier persisted into
     * ArtifactDefinitionDraft.ArtifactType.
     *
     * Display name changes must not change this identity.
     */
    public string StableKey { get; set; } =
        string.Empty;


    public string Name { get; set; } =
        string.Empty;


    public string? Description { get; set; }


    /*
     * Artifact Types are deactivated rather than physically
     * deleted once they may participate in historical
     * Artifact Definition versions.
     */
    public bool IsActive { get; set; } =
        true;


    public Guid CreatedByUserId { get; set; }


    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;


    public Guid UpdatedByUserId { get; set; }


    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;


    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}
