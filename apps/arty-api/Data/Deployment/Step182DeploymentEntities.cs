namespace Arty.Api.Data.Deployment;

public sealed class OrganizationStorageBinding
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid OrganizationId { get; set; }

    public Guid RegistrationIdempotencyKey
    {
        get;
        set;
    }

    public Guid? ValidationIdempotencyKey
    {
        get;
        set;
    }

    public Guid? DisableIdempotencyKey
    {
        get;
        set;
    }

    public string BindingKey { get; set; } =
        string.Empty;

    public string BindingKind { get; set; } =
        string.Empty;

    public string ProviderKind { get; set; } =
        string.Empty;

    public string AdapterBaseUri { get; set; } =
        string.Empty;

    /*
     * Secret reference only. Never the credential value.
     */
    public string? CredentialReference
    {
        get;
        set;
    }

    public string AllowedObjectHostsJson
    {
        get;
        set;
    } = "[]";

    public string RootPrefix { get; set; } =
        string.Empty;

    public string State { get; set; } =
        string.Empty;

    public Guid CreatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? ValidatedAtUtc { get; set; }

    public DateTime? DisabledAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class OrganizationStorageBindingEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid OrganizationStorageBindingId
    {
        get;
        set;
    }

    public Guid OrganizationId { get; set; }

    public string EventType { get; set; } =
        string.Empty;

    public string BindingKey { get; set; } =
        string.Empty;

    public string State { get; set; } =
        string.Empty;

    public Guid ActorUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public Guid? AccessGrantId { get; set; }

    public string? Reason { get; set; }

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}