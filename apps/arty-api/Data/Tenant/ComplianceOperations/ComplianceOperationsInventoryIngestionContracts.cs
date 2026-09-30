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
    public ComplianceIntuneManagedDeviceObservationPayload?
        IntuneInventory { get; set; }

    public List<ComplianceDeviceIdentifierObservationPayload>
        Identifiers { get; set; } = [];
}

public sealed class ComplianceIntuneManagedDeviceObservationPayload
{
    public string ManagedDeviceId { get; set; } =
        string.Empty;

    public string? UserId { get; set; }
    public string? UserPrincipalName { get; set; }
    public string? UserDisplayName { get; set; }
    public string? EmailAddress { get; set; }
    public string? ManagedDeviceOwnerType { get; set; }
    public DateTime? EnrolledAtUtc { get; set; }
    public string? JailBroken { get; set; }
    public string? ManagementAgent { get; set; }
    public bool? EasActivated { get; set; }
    public string? EasDeviceId { get; set; }
    public DateTime? EasActivationAtUtc { get; set; }
    public bool? AzureAdRegistered { get; set; }
    public string? DeviceEnrollmentType { get; set; }
    public string? DeviceRegistrationState { get; set; }
    public string? DeviceCategoryDisplayName { get; set; }
    public bool? IsSupervised { get; set; }
    public DateTime? ExchangeLastSuccessfulSyncAtUtc { get; set; }
    public string? ExchangeAccessState { get; set; }
    public string? ExchangeAccessStateReason { get; set; }
    public string? Imei { get; set; }
    public DateTime? ComplianceGracePeriodExpiresAtUtc { get; set; }
    public string? PhoneNumber { get; set; }
    public string? AndroidSecurityPatchLevel { get; set; }
    public string? WiFiMacAddress { get; set; }
    public string? SubscriberCarrier { get; set; }
    public string? Meid { get; set; }
    public long? TotalStorageSpaceInBytes { get; set; }
    public long? FreeStorageSpaceInBytes { get; set; }
    public string? PartnerReportedThreatState { get; set; }
    public bool? RequireUserEnrollmentApproval { get; set; }
    public DateTime? ManagementCertificateExpiresAtUtc { get; set; }
    public string? Iccid { get; set; }
    public string? Udid { get; set; }
    public string? EthernetMacAddress { get; set; }
    public long? PhysicalMemoryInBytes { get; set; }
    public string? EnrollmentProfileName { get; set; }

    public ComplianceIntuneConfigurationManagerFeaturesObservationPayload?
        ConfigurationManagerClientEnabledFeatures { get; set; }

    public ComplianceIntuneDeviceHealthAttestationObservationPayload?
        DeviceHealthAttestation { get; set; }
}

public sealed class
    ComplianceIntuneConfigurationManagerFeaturesObservationPayload
{
    public bool? Inventory { get; set; }
    public bool? ModernApps { get; set; }
    public bool? ResourceAccess { get; set; }
    public bool? DeviceConfiguration { get; set; }
    public bool? CompliancePolicy { get; set; }
    public bool? WindowsUpdateForBusiness { get; set; }
}

public sealed class
    ComplianceIntuneDeviceHealthAttestationObservationPayload
{
    public string? LastUpdateDateTime { get; set; }
    public string? ContentNamespaceUrl { get; set; }
    public string? DeviceHealthAttestationStatus { get; set; }
    public string? ContentVersion { get; set; }
    public DateTime? IssuedAtUtc { get; set; }
    public string? AttestationIdentityKey { get; set; }
    public long? ResetCount { get; set; }
    public long? RestartCount { get; set; }
    public string? DataExecutionPolicy { get; set; }
    public string? BitLockerStatus { get; set; }
    public string? BootManagerVersion { get; set; }
    public string? CodeIntegrityCheckVersion { get; set; }
    public string? SecureBoot { get; set; }
    public string? BootDebugging { get; set; }
    public string? OperatingSystemKernelDebugging { get; set; }
    public string? CodeIntegrity { get; set; }
    public string? TestSigning { get; set; }
    public string? SafeMode { get; set; }
    public string? WindowsPE { get; set; }
    public string? EarlyLaunchAntiMalwareDriverProtection { get; set; }
    public string? VirtualSecureMode { get; set; }
    public string? PcrHashAlgorithm { get; set; }
    public string? BootAppSecurityVersion { get; set; }
    public string? BootManagerSecurityVersion { get; set; }
    public string? TpmVersion { get; set; }
    public string? Pcr0 { get; set; }
    public string? SecureBootConfigurationPolicyFingerprint { get; set; }
    public string? CodeIntegrityPolicy { get; set; }
    public string? BootRevisionListInfo { get; set; }
    public string? OperatingSystemRevisionListInfo { get; set; }
    public string? HealthStatusMismatchInfo { get; set; }
    public string? HealthAttestationSupportedStatus { get; set; }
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
