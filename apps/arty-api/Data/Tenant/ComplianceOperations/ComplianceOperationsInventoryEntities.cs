using Arty.Application.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed class ComplianceUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }

    public string DisplayName { get; set; } = string.Empty;
    public string? UserPrincipalName { get; set; }
    public string? Email { get; set; }

    public string UserType { get; set; } = "Unknown";
    public string Status { get; set; } = "Unknown";

    public string ClassificationKey { get; set; } =
        "Unclassified";

    public string? Department { get; set; }

    public DateTime? LastSignInAtUtc { get; set; }
    public DateTime? LastNonInteractiveSignInAtUtc { get; set; }
    public DateTime? SourceCreatedAtUtc { get; set; }

    public DateTime FirstObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public bool IsDeleted { get; set; }

    public string AggregateFingerprint { get; set; } =
        string.Empty;

    public int Version { get; set; } = 1;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ComplianceUserLicense
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid ComplianceUserId { get; set; }

    public string SourceKey { get; set; } =
        ComplianceOperationsSourceKeys.Entra;

    public string SourceAuthorityKey { get; set; } =
        string.Empty;

    public string SourceLicenseId { get; set; } =
        string.Empty;

    public string? SkuId { get; set; }
    public string? SkuPartNumber { get; set; }
    public string? DisplayName { get; set; }

    public string State { get; set; } = "Assigned";

    public DateTime FirstObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public bool IsCurrent { get; set; } = true;
}

public sealed class ComplianceUserClassificationHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid ComplianceUserId { get; set; }

    public string? PreviousClassificationKey { get; set; }

    public string ClassificationKey { get; set; } =
        "Unclassified";

    public Guid? ChangedByUserId { get; set; }
    public Guid? ActorOrganizationId { get; set; }
    public string? AccessPath { get; set; }
    public string? Designation { get; set; }
    public Guid? AccessGrantId { get; set; }

    public Guid? ChangeReviewId { get; set; }

    public string? Reason { get; set; }

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ComplianceGroup
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }

    public string DisplayName { get; set; } = string.Empty;
    public string GroupType { get; set; } = "Unknown";
    public string MembershipType { get; set; } = "Unknown";

    public string? Email { get; set; }

    public bool IsRoleAssignable { get; set; }
    public bool IsSecurityEnabled { get; set; }
    public bool IsDeleted { get; set; }

    public DateTime FirstObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public string AggregateFingerprint { get; set; } =
        string.Empty;

    public int Version { get; set; } = 1;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ComplianceGroupMembership
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid ComplianceGroupId { get; set; }

    public string MemberKind { get; set; } =
        ComplianceOperationsPrincipalKinds.User;

    public Guid MemberCanonicalId { get; set; }

    public string MembershipType { get; set; } = "Unknown";

    public string SourceKey { get; set; } =
        ComplianceOperationsSourceKeys.Entra;

    public string SourceAuthorityKey { get; set; } =
        string.Empty;

    public string SourceRelationshipId { get; set; } =
        string.Empty;

    public DateTime? AddedAtSourceUtc { get; set; }

    public DateTime FirstObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public bool IsCurrent { get; set; } = true;
}

public sealed class ComplianceGroupOwner
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid ComplianceGroupId { get; set; }
    public Guid ComplianceUserId { get; set; }

    public string SourceKey { get; set; } =
        ComplianceOperationsSourceKeys.Entra;

    public string SourceAuthorityKey { get; set; } =
        string.Empty;

    public string SourceRelationshipId { get; set; } =
        string.Empty;

    public DateTime FirstObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public bool IsCurrent { get; set; } = true;
}

public sealed class ComplianceDevice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }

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

    public string ClassificationKey { get; set; } =
        "Unclassified";

    public bool IsDeleted { get; set; }

    public DateTime FirstObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    /*
     * Microsoft Intune managedDevice.lastSyncDateTime.
     * This is source device activity and is intentionally distinct
     * from the time Arty most recently observed the source object.
     */
    public DateTime? IntuneLastCheckInAtUtc { get; set; }

    public string AggregateFingerprint { get; set; } =
        string.Empty;

    public int Version { get; set; } = 1;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ComplianceDeviceIdentifier
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid ComplianceDeviceId { get; set; }

    public string IdentifierKind { get; set; } =
        string.Empty;

    public string NormalizedValue { get; set; } =
        string.Empty;

    public string SourceKey { get; set; } =
        string.Empty;

    public string SourceAuthorityKey { get; set; } =
        string.Empty;

    public string SourceObjectId { get; set; } =
        string.Empty;

    public int StrengthRank { get; set; }

    public DateTime FirstObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public bool IsCurrent { get; set; } = true;
}

public sealed class ComplianceDeviceClassificationHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid ComplianceDeviceId { get; set; }

    public string? PreviousClassificationKey { get; set; }

    public string ClassificationKey { get; set; } =
        "Unclassified";

    public Guid? ChangedByUserId { get; set; }
    public Guid? ActorOrganizationId { get; set; }
    public string? AccessPath { get; set; }
    public string? Designation { get; set; }
    public Guid? AccessGrantId { get; set; }

    public Guid? ChangeReviewId { get; set; }

    public string? Reason { get; set; }

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ComplianceSourceBinding
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }

    public string SourceKey { get; set; } =
        string.Empty;

    /*
     * Stable non-secret identity of the external authority.
     * For Microsoft sources this is normally the Entra tenant ID.
     */
    public string SourceAuthorityKey { get; set; } =
        string.Empty;

    public string ObjectKind { get; set; } =
        string.Empty;

    public string SourceObjectId { get; set; } =
        string.Empty;

    public Guid? CanonicalObjectId { get; set; }

    public string BindingState { get; set; } =
        ComplianceOperationsSourceBindingStates.Unbound;

    public string? MatchMethod { get; set; }
    public int? MatchConfidence { get; set; }

    public DateTime? LatestSourceModifiedAtUtc { get; set; }

    public DateTime LatestObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public string? LastContentFingerprint { get; set; }

    public int Version { get; set; } = 1;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ComplianceSourceObservation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }

    public Guid SourceBindingId { get; set; }

    public string SourceKey { get; set; } =
        string.Empty;

    public string SourceAuthorityKey { get; set; } =
        string.Empty;

    public string ObjectKind { get; set; } =
        string.Empty;

    public string SourceObjectId { get; set; } =
        string.Empty;

    /*
     * Connector-supplied or deterministically generated retry identity.
     */
    public string IdempotencyKey { get; set; } =
        string.Empty;

    public string? SourceEventId { get; set; }
    public string? SourceVersion { get; set; }

    public Guid? ConnectionId { get; set; }
    public Guid? ConnectionVersionId { get; set; }
    public Guid? SyncRunId { get; set; }

    public DateTime? SourceModifiedAtUtc { get; set; }

    public DateTime ObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime IngestedAtUtc { get; set; } =
        DateTime.UtcNow;

    public bool IsDeleted { get; set; }

    public string ContentFingerprint { get; set; } =
        string.Empty;

    /*
     * Sanitized normalized source properties only.
     * Connector implementations must never persist credentials,
     * access tokens, refresh tokens, passwords, or secret values.
     */
    public string NormalizedPayloadJson { get; set; } =
        "{}";

    /*
     * Restricted technical metadata. This is not a raw secret dump
     * and is never exposed without the restricted-technical permission.
     */
    public string TechnicalMetadataJson { get; set; } =
        "{}";
}

public sealed class ComplianceSourceSyncCursor
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }

    public string SourceKey { get; set; } =
        string.Empty;

    public string SourceAuthorityKey { get; set; } =
        string.Empty;

    public string ScopeKey { get; set; } =
        string.Empty;

    public Guid? ConnectionId { get; set; }
    public Guid? ConnectionVersionId { get; set; }

    public string CursorKind { get; set; } =
        string.Empty;

    /*
     * Internal connector cursor/delta-link material.
     * It is not returned by normal Compliance Operations read APIs.
     */
    public string CursorValue { get; set; } =
        string.Empty;

    public string CursorFingerprint { get; set; } =
        string.Empty;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class ComplianceSourceSyncRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }

    public string SourceKey { get; set; } =
        string.Empty;

    public string SourceAuthorityKey { get; set; } =
        string.Empty;

    public string ScopeKey { get; set; } =
        string.Empty;

    public string Mode { get; set; } =
        ComplianceOperationsSyncModes.Delta;

    public string Status { get; set; } =
        ComplianceOperationsSyncRunStatuses.Pending;

    public string IdempotencyKey { get; set; } =
        string.Empty;

    public Guid? ConnectionId { get; set; }
    public Guid? ConnectionVersionId { get; set; }

    public Guid? RequestedByUserId { get; set; }
    public Guid? ActorOrganizationId { get; set; }
    public string? AccessPath { get; set; }
    public string? Designation { get; set; }
    public Guid? AccessGrantId { get; set; }

    public DateTime StartedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? CompletedAtUtc { get; set; }

    public int ObservationsReceived { get; set; }
    public int ObservationsAccepted { get; set; }
    public int DuplicateObservations { get; set; }
    public int OutOfOrderObservations { get; set; }
    public int CanonicalObjectsCreated { get; set; }
    public int CanonicalObjectsUpdated { get; set; }
    public int AmbiguousMatches { get; set; }

    public string? FailureCode { get; set; }
    public string? FailureSummary { get; set; }

    /*
     * A successful synchronization scope may retain a bounded
     * capability limitation while still producing valid canonical
     * inventory. Keep that machine-readable state with the run.
     */
    public string? CapabilityLimitationCode { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class ComplianceSourceHealth
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }

    public string SourceKey { get; set; } =
        string.Empty;

    public string SourceAuthorityKey { get; set; } =
        string.Empty;

    public string Status { get; set; } =
        ComplianceOperationsSourceHealthStatuses.NotConfigured;

    public Guid? ConnectionId { get; set; }
    public Guid? ConnectionVersionId { get; set; }
    public Guid? ActiveSyncRunId { get; set; }

    public DateTime? LastSuccessfulSyncAtUtc { get; set; }
    public DateTime? LastEventReceivedAtUtc { get; set; }
    public DateTime? LastAttemptAtUtc { get; set; }
    public DateTime? LastFailureAtUtc { get; set; }

    public DateTime? LastReconciliationAtUtc { get; set; }
    public DateTime? NextReconciliationAtUtc { get; set; }

    public int? EffectiveStaleAfterHours { get; set; }

    public int ConsecutiveFailures { get; set; }

    public string? LastFailureCode { get; set; }
    public string? LastFailureSummary { get; set; }

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class ComplianceDeviceReconciliationItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }

    public string ReconciliationKey { get; set; } =
        string.Empty;

    public Guid PrimaryDeviceId { get; set; }
    public Guid? CandidateDeviceId { get; set; }

    public Guid? TriggerObservationId { get; set; }

    public string Status { get; set; } =
        ComplianceOperationsDeviceReconciliationStatuses.Open;

    public string? Disposition { get; set; }

    public int? MatchConfidence { get; set; }

    public string EvidenceJson { get; set; } =
        "{}";

    public Guid? ResolvedByUserId { get; set; }
    public Guid? ActorOrganizationId { get; set; }
    public string? AccessPath { get; set; }
    public string? Designation { get; set; }
    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? ResolvedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class CompliancePrivilegedAssignment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }

    public Guid ComplianceUserId { get; set; }
    public Guid? ComplianceGroupId { get; set; }

    public string SourceKey { get; set; } =
        string.Empty;

    public string SourceAuthorityKey { get; set; } =
        string.Empty;

    public string SourceAssignmentId { get; set; } =
        string.Empty;

    public string RoleStableKey { get; set; } =
        string.Empty;

    public string RoleDisplayName { get; set; } =
        string.Empty;

    public string AssignmentState { get; set; } =
        ComplianceOperationsPrivilegedAssignmentStates.Active;

    public string AssignmentPath { get; set; } =
        ComplianceOperationsPrivilegedAssignmentPaths.Direct;

    public string? ScopeType { get; set; }
    public string? ScopeObjectId { get; set; }
    public string? ScopeDisplayName { get; set; }

    public bool IsPimAssignment { get; set; }

    public DateTime? AssignmentDateUtc { get; set; }
    public DateTime? ExpirationUtc { get; set; }

    public DateTime FirstObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public bool IsCurrent { get; set; } = true;

    public string ContentFingerprint { get; set; } =
        string.Empty;

    public int Version { get; set; } = 1;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class ComplianceServiceAccountProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid ComplianceUserId { get; set; }

    public string DetectionStatus { get; set; } =
        ComplianceOperationsServiceAccountDetectionStatuses.Possible;

    public string CandidateSignalsJson { get; set; } =
        "[]";

    /*
     * Automatic Possible/Likely profiles are retained for historical
     * integrity when their detection evidence disappears, but are no
     * longer active inventory. Human Confirmed/NotServiceAccount
     * decisions remain sticky independently of signal count.
     */
    public bool IsActive { get; set; } = true;

    public string? Subtype { get; set; }
    public string? Purpose { get; set; }

    public Guid? BusinessOwnerUserId { get; set; }
    public Guid? TechnicalOwnerUserId { get; set; }

    public string? AssociatedApplicationService { get; set; }

    public bool? InteractiveSignInAllowed { get; set; }

    public string? ExpectedPrivilegeLevel { get; set; }

    public string ExpectedSystemsJson { get; set; } =
        "[]";

    public DateTime? ExpirationOrReviewDateUtc { get; set; }

    // STEP240OBR33CR2B2_REVIEW_SCHEDULE_PERSISTENCE
    // Nullable legacy rows require explicit enrollment, not an invented anchor.
    public DateTime? ReviewAnchorUtc { get; set; }
    public DateTime? GovernanceExpiresAtUtc { get; set; }
    public string? ReviewPolicySnapshotJson { get; set; }

    public string? ReviewCadence { get; set; }
    public string? Notes { get; set; }
    public string? ExceptionJustification { get; set; }

    public DateTime? ConfirmedAtUtc { get; set; }
    public Guid? ConfirmedByUserId { get; set; }

    public DateTime? ExcludedAtUtc { get; set; }
    public Guid? ExcludedByUserId { get; set; }

    public DateTime? LastReviewedAtUtc { get; set; }
    public DateTime? NextReviewAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class ComplianceServiceAccountClassificationHistory
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ComplianceServiceAccountProfileId { get; set; }

    public Guid ComplianceUserId { get; set; }

    public string? PreviousDetectionStatus { get; set; }

    public string DetectionStatus { get; set; } =
        ComplianceOperationsServiceAccountDetectionStatuses.Confirmed;

    public string? PreviousSubtype { get; set; }

    public string? Subtype { get; set; }

    public Guid? ChangedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string? Reason { get; set; }

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}
public sealed class ComplianceServiceAccountGovernanceHistory
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ComplianceServiceAccountProfileId { get; set; }

    public Guid ComplianceUserId { get; set; }

    /*
     * Canonical complete governance snapshots. The history row is
     * append-only; snapshots make later audits independent of the
     * mutable current profile.
     */
    public string BeforeSnapshotJson { get; set; } =
        "{}";

    public string AfterSnapshotJson { get; set; } =
        "{}";

    public Guid ChangedByUserId { get; set; }

    public Guid ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string? Reason { get; set; }

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}
public sealed class ComplianceSoftwareProduct
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }

    public string NormalizedKey { get; set; } =
        string.Empty;

    public string DisplayName { get; set; } =
        string.Empty;

    public string? Publisher { get; set; }

    public string GovernanceStatus { get; set; } =
        ComplianceOperationsSoftwareGovernanceStatuses.ReviewRequired;

    public string? GovernanceReason { get; set; }

    public DateTime FirstObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public bool IsDeleted { get; set; }

    public string AggregateFingerprint { get; set; } =
        string.Empty;

    public int Version { get; set; } = 1;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class ComplianceSoftwareVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid ComplianceSoftwareProductId { get; set; }

    public string NormalizedVersion { get; set; } =
        string.Empty;

    public string DisplayVersion { get; set; } =
        string.Empty;

    public string GovernanceStatus { get; set; } =
        ComplianceOperationsSoftwareGovernanceStatuses.ReviewRequired;

    public string? GovernanceReason { get; set; }

    public DateTime FirstObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public bool IsDeleted { get; set; }

    public string AggregateFingerprint { get; set; } =
        string.Empty;

    public int Version { get; set; } = 1;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class ComplianceSoftwareInstallation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }

    public Guid ComplianceDeviceId { get; set; }
    public Guid ComplianceSoftwareProductId { get; set; }
    public Guid? ComplianceSoftwareVersionId { get; set; }

    public string SourceKey { get; set; } =
        string.Empty;

    public string SourceAuthorityKey { get; set; } =
        string.Empty;

    public string SourceInstallationKey { get; set; } =
        string.Empty;

    public DateTime FirstObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public bool IsCurrent { get; set; } = true;

    public string ContentFingerprint { get; set; } =
        string.Empty;
}

public sealed class ComplianceSoftwareGovernanceHistory
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ComplianceSoftwareProductId { get; set; }

    public Guid? ComplianceSoftwareVersionId { get; set; }

    public string GovernanceLevel { get; set; } =
        ComplianceOperationsSoftwareGovernanceLevels.Product;

    public string PreviousGovernanceStatus { get; set; } =
        ComplianceOperationsSoftwareGovernanceStatuses.ReviewRequired;

    public string GovernanceStatus { get; set; } =
        ComplianceOperationsSoftwareGovernanceStatuses.ReviewRequired;

    public string? PreviousGovernanceReason { get; set; }

    public string? GovernanceReason { get; set; }

    public Guid? ChangedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ComplianceSharePointAccessRelationship
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }

    public string PrincipalKind { get; set; } =
        string.Empty;

    public Guid PrincipalCanonicalId { get; set; }

    public string SourceKey { get; set; } =
        ComplianceOperationsSourceKeys.SharePoint;

    public string SourceAuthorityKey { get; set; } =
        string.Empty;

    public string SourceRelationshipId { get; set; } =
        string.Empty;

    public string ResourceKind { get; set; } =
        string.Empty;

    public string SourceResourceId { get; set; } =
        string.Empty;

    public string? ResourceDisplayName { get; set; }

    public string PermissionSummaryJson { get; set; } =
        "{}";

    public DateTime FirstObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastObservedAtUtc { get; set; } =
        DateTime.UtcNow;

    public bool IsCurrent { get; set; } = true;
}