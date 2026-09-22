namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class
    ComplianceOperationsObservationDispositions
{
    public const string Accepted = "Accepted";
    public const string NoChange = "NoChange";
    public const string Duplicate = "Duplicate";
    public const string OutOfOrder = "OutOfOrder";
    public const string PotentialDuplicate = "PotentialDuplicate";
    public const string Deleted = "Deleted";
}

public sealed record
    StartComplianceSourceSyncRunCommand(
        Guid TargetOrganizationId,
        string SourceKey,
        string SourceAuthorityKey,
        string ScopeKey,
        string Mode,
        string IdempotencyKey,
        Guid? ConnectionId = null,
        Guid? ConnectionVersionId = null,
        Guid? RequestedByUserId = null,
        Guid? ActorOrganizationId = null,
        string? AccessPath = null,
        string? Designation = null,
        Guid? AccessGrantId = null);

public sealed record
    CompleteComplianceSourceSyncRunCommand(
        Guid TargetOrganizationId,
        Guid SyncRunId,
        string? CursorKind = null,
        string? CursorValue = null,
        bool ReconciliationCompleted = true,
        string? CapabilityLimitationCode = null);

public sealed record
    FailComplianceSourceSyncRunCommand(
        Guid TargetOrganizationId,
        Guid SyncRunId,
        string FailureCode,
        string FailureSummary);

public sealed record
    AcceptComplianceSourceObservationCommand(
        Guid TargetOrganizationId,
        string SourceKey,
        string SourceAuthorityKey,
        string ObjectKind,
        string SourceObjectId,
        string IdempotencyKey,
        string NormalizedPayloadJson,
        string TechnicalMetadataJson = "{}",
        string? SourceEventId = null,
        string? SourceVersion = null,
        Guid? ConnectionId = null,
        Guid? ConnectionVersionId = null,
        Guid? SyncRunId = null,
        DateTime? SourceModifiedAtUtc = null,
        DateTime? ObservedAtUtc = null,
        bool IsDeleted = false);

public sealed record
    ComplianceSourceSyncRunState(
        Guid SyncRunId,
        string Status,
        string SourceKey,
        string SourceAuthorityKey,
        string ScopeKey,
        string Mode);

public sealed record
    ComplianceObservationAcceptanceResult(
        Guid ObservationId,
        Guid SourceBindingId,
        string Disposition,
        Guid? CanonicalObjectId,
        bool CanonicalCreated,
        bool CanonicalChanged,
        int AmbiguousMatchCount);

public sealed class ComplianceUserObservationPayload
{
    public string DisplayName { get; set; } = string.Empty;
    public string? UserPrincipalName { get; set; }
    public string? Email { get; set; }
    public string UserType { get; set; } = "Unknown";
    public string Status { get; set; } = "Unknown";
    public string? Department { get; set; }
    public DateTime? LastSignInAtUtc { get; set; }
    public DateTime? LastNonInteractiveSignInAtUtc { get; set; }

    /*
     * Entra delta does not support signInActivity in $select. This flag
     * distinguishes an authoritative activity observation from a delta
     * payload where activity was intentionally omitted.
     *
     * Default true preserves the pre-Step240M ingestion contract for
     * existing producers that already supply these timestamps.
     */
    public bool SignInActivityObserved { get; set; } = true;

    public DateTime? SourceCreatedAtUtc { get; set; }

    /*
     * Service-account signals that depend on sign-in activity are only
     * authoritative when the collector observed that activity. The
     * default preserves existing non-Entra producers and tests.
     */
    public bool ServiceAccountSignalsObserved { get; set; } = true;

    public List<string>
        ServiceAccountSignals { get; set; } = [];

    public List<ComplianceUserLicenseObservationPayload>
        Licenses { get; set; } = [];
}

public sealed class ComplianceUserLicenseObservationPayload
{
    public string SourceLicenseId { get; set; } = string.Empty;
    public string? SkuId { get; set; }
    public string? SkuPartNumber { get; set; }
    public string? DisplayName { get; set; }
    public string State { get; set; } = "Assigned";
}

public sealed class ComplianceGroupObservationPayload
{
    public string DisplayName { get; set; } = string.Empty;
    public string GroupType { get; set; } = "Unknown";
    public string MembershipType { get; set; } = "Unknown";
    public string? Email { get; set; }
    public bool IsRoleAssignable { get; set; }
    public bool IsSecurityEnabled { get; set; }
}

public sealed class ComplianceDeviceObservationPayload
{
    public string DisplayName { get; set; } = string.Empty;
    public string? HostName { get; set; }
    public string? OperatingSystem { get; set; }
    public string? OperatingSystemVersion { get; set; }
    public string? Manufacturer { get; set; }
    public string? Model { get; set; }
    public string? SerialNumber { get; set; }
    public string? HardwareUuid { get; set; }
    public string? FirmwareVersion { get; set; }
    public string? ComplianceState { get; set; }
    public string? EncryptionState { get; set; }

    // STEP240GDB_INTUNE_LAST_CHECK_IN
    public DateTime? LastCheckInAtUtc { get; set; }

    public List<ComplianceDeviceIdentifierObservationPayload>
        Identifiers { get; set; } = [];
}

public sealed class
    ComplianceDeviceIdentifierObservationPayload
{
    public string Kind { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

public sealed class
    ComplianceOperationsInventoryIngestionException
    : Exception
{
    public ComplianceOperationsInventoryIngestionException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}
