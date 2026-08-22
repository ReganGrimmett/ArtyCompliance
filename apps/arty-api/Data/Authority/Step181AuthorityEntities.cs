namespace Arty.Api.Data.Authority;

public sealed class OrganizationDataInstance
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid OrganizationId { get; set; }

    public Guid RegistrationIdempotencyKey
    {
        get;
        set;
    }

    public Guid? LegacyTenantDatabaseId
    {
        get;
        set;
    }

    public Guid? ProviderOrganizationId
    {
        get;
        set;
    }

    public string HostingModel { get; set; } =
        string.Empty;

    public string Purpose { get; set; } =
        string.Empty;

    public string LifecycleState { get; set; } =
        string.Empty;

    /*
     * Physical connection metadata remains control-plane only.
     * It is never accepted from normal tenant-data requests.
     */
    public string ServerHost { get; set; } =
        string.Empty;

    public string DatabaseName { get; set; } =
        string.Empty;

    /*
     * Secret values are never stored here. For externally
     * hosted databases this contains only a secretref:
     * indirection to the deployment secret infrastructure.
     */
    public string? DatabaseCredentialReference
    {
        get;
        set;
    }

    /*
     * Non-secret logical storage-boundary identifier.
     * Step 181 does not perform storage-authority transitions.
     */
    public string StorageBindingKey { get; set; } =
        string.Empty;

    public Guid? SourceInstanceId { get; set; }

    public Guid? RegisteredByUserId { get; set; }

    public Guid? RegisteredByActorOrganizationId
    {
        get;
        set;
    }

    public string RegisteredAccessPath { get; set; } =
        string.Empty;

    public Guid? RegisteredAccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class OrganizationAuthorityState
{
    public Guid OrganizationId { get; set; }

    public Guid CurrentInstanceId { get; set; }

    public long AuthorityEpoch { get; set; } = 1;

    public string Status { get; set; } =
        string.Empty;

    public Guid? PendingTransitionId { get; set; }

    public DateTime EstablishedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class OrganizationAuthorityTransition
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid OrganizationId { get; set; }

    public Guid BeginIdempotencyKey { get; set; }

    public Guid? ValidateIdempotencyKey { get; set; }

    public Guid? CommitIdempotencyKey { get; set; }

    public Guid? CancelIdempotencyKey { get; set; }

    public Guid? ReconcileIdempotencyKey { get; set; }

    public Guid FromInstanceId { get; set; }

    public Guid ToInstanceId { get; set; }

    public long ExpectedAuthorityEpoch { get; set; }

    public long TransitionEpoch { get; set; }

    public string State { get; set; } =
        string.Empty;

    public string Reason { get; set; } =
        string.Empty;

    public string? ReconciliationAction
    {
        get;
        set;
    }

    public Guid RequestedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime RequestedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? ValidatedAtUtc { get; set; }

    public DateTime? ReconciledAtUtc { get; set; }

    public DateTime? CommittedAtUtc { get; set; }

    public DateTime? CancelledAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class OrganizationAuthorityTransitionEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TransitionId { get; set; }

    public Guid OrganizationId { get; set; }

    public string EventType { get; set; } =
        string.Empty;

    public long AuthorityEpoch { get; set; }

    public Guid FromInstanceId { get; set; }

    public Guid ToInstanceId { get; set; }

    public Guid ActorUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string? Reason { get; set; }

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class OrganizationReplicaCheckpoint
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid OrganizationId { get; set; }

    public Guid IdempotencyKey { get; set; }

    public Guid SourceAuthorityInstanceId
    {
        get;
        set;
    }

    public Guid ReplicaInstanceId { get; set; }

    public long AuthorityEpoch { get; set; }

    public long SourceSequence { get; set; }

    public long ReplicaSequence { get; set; }

    public string SourceFingerprint { get; set; } =
        string.Empty;

    public string ReplicaFingerprint { get; set; } =
        string.Empty;

    public string Status { get; set; } =
        string.Empty;

    public Guid ReportedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public Guid? AccessGrantId { get; set; }

    public DateTime ObservedAtUtc { get; set; } =
        DateTime.UtcNow;
}