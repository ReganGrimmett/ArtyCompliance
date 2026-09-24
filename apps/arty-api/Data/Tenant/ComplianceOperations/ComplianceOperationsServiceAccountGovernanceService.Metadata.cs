using System.Text.Json;
using Arty.Application.Security;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P =
    Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record
    GovernComplianceServiceAccountCommand(
        Guid TargetOrganizationId,
        Guid ServiceAccountProfileId,
        Guid ExpectedConcurrencyToken,
        string? Purpose,
        Guid? BusinessOwnerUserId,
        Guid? TechnicalOwnerUserId,
        string? AssociatedApplicationService,
        bool? InteractiveSignInAllowed,
        string? ExpectedPrivilegeLevel,
        IReadOnlyList<string>? ExpectedSystems,
        DateTime? ExpirationOrReviewDateUtc,
        string? ReviewCadence,
        DateTime? NextReviewAtUtc,
        string? Notes,
        string? ExceptionJustification,
        string? Reason)
{
    public ComplianceServiceAccountReviewScheduleInput? ReviewSchedule { get; init; }
    // Set only by the service's integrated-confirmation entry point, not by HTTP binding.
    internal string? ConfirmationSubtype { get; init; }
}

public sealed record
    ComplianceServiceAccountMetadataGovernanceResult(
        Guid ServiceAccountProfileId,
        Guid ComplianceUserId,
        string DetectionStatus,
        bool IsActive,
        string? Subtype,
        string? Purpose,
        Guid? BusinessOwnerUserId,
        Guid? TechnicalOwnerUserId,
        string? AssociatedApplicationService,
        bool? InteractiveSignInAllowed,
        string? ExpectedPrivilegeLevel,
        IReadOnlyList<string> ExpectedSystems,
        DateTime? ExpirationOrReviewDateUtc,
        string? ReviewCadence,
        DateTime? LastReviewedAtUtc,
        DateTime? NextReviewAtUtc,
        string? Notes,
        string? ExceptionJustification,
        Guid ConcurrencyToken,
        DateTime UpdatedAtUtc)
{
    public DateTime? ReviewAnchorUtc { get; init; }
    public DateTime? GovernanceExpiresAtUtc { get; init; }
}

public sealed partial class
    ComplianceOperationsServiceAccountGovernanceService
{
    private const int MaximumPurposeLength =
        2000;

    private const int MaximumApplicationServiceLength =
        500;

    private const int MaximumExpectedPrivilegeLength =
        200;

    private const int MaximumExpectedSystemLength =
        500;

    private const int MaximumExpectedSystems =
        100;

    private const int MaximumReviewCadenceLength =
        500;

    private const int MaximumGovernanceNotesLength =
        4000;

    // STEP240OBR33CR2B2_ATOMIC_GOVERNANCE_CONFIRMATION
    // One validation boundary and one SaveAsync commit for metadata, scheduling,
    // classification history, governance history, and the normalized change.
    public async Task<ComplianceServiceAccountMetadataGovernanceResult> GovernAsync(
        TenantDbContext db,
        GovernComplianceServiceAccountCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);
        RequireCommandIdentity(command.TargetOrganizationId, command.ServiceAccountProfileId);

        var authorized = await RequireProfileAsync(db, command.TargetOrganizationId,
            command.ServiceAccountProfileId, P.ServiceAccounts.Govern, cancellationToken);
        var profile = authorized.Profile;
        RequireConcurrency(profile, command.ExpectedConcurrencyToken);

        var confirmationSubtype = command.ConfirmationSubtype is null
            ? null : NormalizeSubtype(command.ConfirmationSubtype);
        if (confirmationSubtype is not null)
            RequireAdditionalGovernancePermission(authorized.Current, P.ServiceAccounts.Confirm);

        if (!await db.Set<ComplianceUser>().AsNoTracking().AnyAsync(
                value => value.Id == profile.ComplianceUserId &&
                    value.TargetOrganizationId == profile.TargetOrganizationId && !value.IsDeleted,
                cancellationToken))
            throw Validation("service-account.user.unavailable",
                "An available canonical User in the target Organization is required for Service Account governance.");

        await RequireOwnerAsync(db, command.TargetOrganizationId, command.BusinessOwnerUserId,
            "business owner", cancellationToken);
        await RequireOwnerAsync(db, command.TargetOrganizationId, command.TechnicalOwnerUserId,
            "technical owner", cancellationToken);

        var purpose = NormalizeOptionalMetadata(command.Purpose, MaximumPurposeLength, "purpose");
        var application = NormalizeOptionalMetadata(command.AssociatedApplicationService,
            MaximumApplicationServiceLength, "associated application/service");
        var privilege = NormalizeOptionalMetadata(command.ExpectedPrivilegeLevel,
            MaximumExpectedPrivilegeLength, "expected privilege level");
        var cadence = NormalizeOptionalMetadata(command.ReviewCadence, MaximumReviewCadenceLength, "review cadence");
        var notes = NormalizeOptionalMetadata(command.Notes, MaximumGovernanceNotesLength, "notes");
        var exception = NormalizeOptionalMetadata(command.ExceptionJustification,
            MaximumGovernanceNotesLength, "exception justification");
        var reason = OptionalReason(command.Reason);
        var systems = NormalizeExpectedSystems(command.ExpectedSystems);
        var systemsJson = JsonSerializer.Serialize(systems);
        var now = DateTime.UtcNow;

        var policy = await ComplianceServiceAccountReviewScheduling.LoadPolicyAsync(
            db, command.TargetOrganizationId, cancellationToken);
        ComplianceServiceAccountReviewSchedulePreview? schedule = null;

        if (command.ReviewSchedule is not null)
        {
            if (command.ExpirationOrReviewDateUtc is not null || command.NextReviewAtUtc is not null)
                throw Validation("service-account.review-schedule.derived-dates",
                    "Next review and governance expiration dates are calculated by Arty, not supplied by the client.");
            if (cadence is not null && !string.Equals(cadence,
                    command.ReviewSchedule.ReviewCadenceKey, StringComparison.Ordinal))
                throw Validation("service-account.review-schedule.cadence-mismatch",
                    "The submitted review cadence conflicts with the selected policy cadence.");

            schedule = ComplianceServiceAccountReviewScheduling.Calculate(
                policy, command.ReviewSchedule, now);
            cadence = schedule.ReviewCadenceKey;
        }
        else if (policy.Projection.IsConfigured || profile.ReviewAnchorUtc.HasValue ||
                 confirmationSubtype is not null)
        {
            // Once a tenant configures policy (or a profile is enrolled), an old
            // client cannot bypass it with free-text cadence or arbitrary dates.
            throw Validation("service-account.review-schedule.required",
                "Select a review start date and an allowed review period in the governance editor.");
        }
        else
        {
            // Compatibility for genuinely unconfigured legacy tenants only.
            // The new GUI never submits this form without an explicit policy.
            EnsureOptionalUtc(command.ExpirationOrReviewDateUtc, "expiration/review date");
            EnsureOptionalUtc(command.NextReviewAtUtc, "next review date");
        }

        if (confirmationSubtype is not null)
        {
            var missing = new List<string>();
            if (purpose is null) missing.Add("Purpose");
            if (!command.BusinessOwnerUserId.HasValue) missing.Add("Business Owner");
            if (!command.TechnicalOwnerUserId.HasValue) missing.Add("Technical Owner");
            if (application is null) missing.Add("Associated Application / Service");
            if (!command.InteractiveSignInAllowed.HasValue) missing.Add("Interactive Sign-In Policy");
            if (privilege is null) missing.Add("Expected Privilege Level");
            if (systems.Count == 0) missing.Add("Expected Systems");
            if (schedule is null) missing.Add("Review Schedule");
            if (missing.Count != 0)
                throw Validation("service-account.confirmation.not-ready",
                    "Complete the required governance fields: " + string.Join(", ", missing) + ".");
        }

        var scheduleUnchanged = command.ReviewSchedule is null
            ? profile.ExpirationOrReviewDateUtc == command.ExpirationOrReviewDateUtc &&
              profile.NextReviewAtUtc == command.NextReviewAtUtc &&
              string.Equals(profile.ReviewCadence, cadence, StringComparison.Ordinal)
            : ComplianceServiceAccountReviewScheduling.SameSelection(profile, command.ReviewSchedule, policy);

        var currentStatus = ComplianceOperationsServiceAccountDetectionStatuses.Normalize(profile.DetectionStatus);
        var classificationChanged = confirmationSubtype is not null &&
            (currentStatus != ComplianceOperationsServiceAccountDetectionStatuses.Confirmed ||
             !string.Equals(profile.Subtype, confirmationSubtype, StringComparison.Ordinal));

        var unchanged =
            string.Equals(profile.Purpose, purpose, StringComparison.Ordinal) &&
            profile.BusinessOwnerUserId == command.BusinessOwnerUserId &&
            profile.TechnicalOwnerUserId == command.TechnicalOwnerUserId &&
            string.Equals(profile.AssociatedApplicationService, application, StringComparison.Ordinal) &&
            profile.InteractiveSignInAllowed == command.InteractiveSignInAllowed &&
            string.Equals(profile.ExpectedPrivilegeLevel, privilege, StringComparison.Ordinal) &&
            string.Equals(profile.ExpectedSystemsJson, systemsJson, StringComparison.Ordinal) &&
            string.Equals(profile.Notes, notes, StringComparison.Ordinal) &&
            string.Equals(profile.ExceptionJustification, exception, StringComparison.Ordinal) &&
            scheduleUnchanged && !classificationChanged;

        // A semantic no-op does not roll an overdue date forward or rotate a token.
        if (unchanged) return ProjectMetadata(profile);

        var beforeSnapshot = BuildMetadataSnapshot(profile);
        var previousSubtype = profile.Subtype;

        profile.Purpose = purpose;
        profile.BusinessOwnerUserId = command.BusinessOwnerUserId;
        profile.TechnicalOwnerUserId = command.TechnicalOwnerUserId;
        profile.AssociatedApplicationService = application;
        profile.InteractiveSignInAllowed = command.InteractiveSignInAllowed;
        profile.ExpectedPrivilegeLevel = privilege;
        profile.ExpectedSystemsJson = systemsJson;
        profile.Notes = notes;
        profile.ExceptionJustification = exception;
        if (schedule is not null)
            ComplianceServiceAccountReviewScheduling.Apply(profile, schedule, policy);
        else
        {
            profile.ExpirationOrReviewDateUtc = command.ExpirationOrReviewDateUtc;
            profile.ReviewCadence = cadence;
            profile.NextReviewAtUtc = command.NextReviewAtUtc;
        }

        if (confirmationSubtype is not null)
        {
            profile.DetectionStatus = ComplianceOperationsServiceAccountDetectionStatuses.Confirmed;
            profile.IsActive = true;
            profile.Subtype = confirmationSubtype;
            if (classificationChanged)
            {
                profile.ConfirmedAtUtc = now;
                profile.ConfirmedByUserId = authorized.Current.UserId;
            }
            profile.ExcludedAtUtc = null;
            profile.ExcludedByUserId = null;
        }

        profile.LastReviewedAtUtc = now;
        Touch(profile, now);
        if (classificationChanged)
            AddClassificationHistory(db, profile, authorized.Current, currentStatus,
                ComplianceOperationsServiceAccountDetectionStatuses.Confirmed,
                previousSubtype, confirmationSubtype, reason, now);

        AppendGovernanceHistoryAndQueueChange(db, profile, authorized.Current,
            beforeSnapshot, BuildMetadataSnapshot(profile), reason, now);
        await SaveAsync(db, cancellationToken);
        return ProjectMetadata(profile);
    }

    public Task<ComplianceServiceAccountMetadataGovernanceResult> ConfirmWithGovernanceAsync(
        TenantDbContext db,
        ConfirmComplianceServiceAccountCommand confirmation,
        GovernComplianceServiceAccountCommand governance,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(confirmation);
        ArgumentNullException.ThrowIfNull(governance);
        if (confirmation.TargetOrganizationId != governance.TargetOrganizationId ||
            confirmation.ServiceAccountProfileId != governance.ServiceAccountProfileId ||
            confirmation.ExpectedConcurrencyToken != governance.ExpectedConcurrencyToken)
            throw Validation("service-account.confirmation.identity-mismatch",
                "Governance and confirmation must refer to the same Organization, profile, and opening concurrency token.");

        return GovernAsync(db, governance with
        {
            ConfirmationSubtype = NormalizeSubtype(confirmation.Subtype),
            Reason = confirmation.Reason
        }, cancellationToken);
    }

    public async Task<ComplianceServiceAccountReviewSchedulePreview> PreviewReviewScheduleAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid profileId,
        Guid expectedConcurrencyToken, ComplianceServiceAccountReviewScheduleInput input,
        CancellationToken cancellationToken = default)
    {
        if (input is null)
            throw Validation("service-account.review-schedule.required",
                "A review start date and an allowed review period are required.");
        RequireCommandIdentity(targetOrganizationId, profileId);
        var authorized = await RequireProfileAsync(db, targetOrganizationId,
            profileId, P.ServiceAccounts.Govern, cancellationToken);
        RequireConcurrency(authorized.Profile, expectedConcurrencyToken);
        var policy = await ComplianceServiceAccountReviewScheduling.LoadPolicyAsync(
            db, targetOrganizationId, cancellationToken);
        return ComplianceServiceAccountReviewScheduling.Calculate(policy, input, DateTime.UtcNow);
    }

    private static void RequireAdditionalGovernancePermission(
        ActiveSecurityContext current, string permission)
    {
        var definition = ComplianceOperationsPermissionCatalog.Find(permission);
        if (definition is null ||
            definition.RequiredPermissions.Any(required =>
                !ComplianceOperationsPermissionCatalog.IsGranted(current.Permissions, required)))
            throw Forbidden("service-account.security.permission-denied",
                "Saving governance and confirming a Service Account requires both Govern and Confirm permissions.");
    }

    // STEP240OBR33B_SHARED_GOVERNANCE_LINEAGE
    private static void AppendGovernanceHistoryAndQueueChange(
        TenantDbContext db,
        ComplianceServiceAccountProfile profile,
        ActiveSecurityContext current,
        string beforeSnapshotJson,
        string afterSnapshotJson,
        string? reason,
        DateTime occurredAtUtc)
    {
        var actorOrganizationId =
            current.ActorOrganizationId ??
            throw Forbidden(
                "service-account.security.actor-organization-required",
                "Service Account governance requires an attributed actor Organization.");

        var history =
            new ComplianceServiceAccountGovernanceHistory
            {
                TargetOrganizationId =
                    profile.TargetOrganizationId,

                ComplianceServiceAccountProfileId =
                    profile.Id,

                ComplianceUserId =
                    profile.ComplianceUserId,

                BeforeSnapshotJson =
                    beforeSnapshotJson,

                AfterSnapshotJson =
                    afterSnapshotJson,

                ChangedByUserId =
                    current.UserId,

                ActorOrganizationId =
                    actorOrganizationId,

                AccessPath =
                    current.AccessPath
                        .ToString(),

                Designation =
                    current.Designation?
                        .ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                Reason =
                    reason,

                OccurredAtUtc =
                    occurredAtUtc
            };

        db.Set<ComplianceServiceAccountGovernanceHistory>()
            .Add(
                history);

        QueueGovernanceChanged(
            db,
            profile,
            history,
            beforeSnapshotJson,
            afterSnapshotJson,
            occurredAtUtc);
    }
    private static void QueueGovernanceChanged(
        TenantDbContext db,
        ComplianceServiceAccountProfile profile,
        ComplianceServiceAccountGovernanceHistory history,
        string beforeSnapshotJson,
        string afterSnapshotJson,
        DateTime detectedAtUtc)
    {
        var idempotencyKey =
            ComplianceOperationsServiceAccountGovernanceChangeContracts
                .BuildIdempotencyKey(
                    history.Id);

        var tracked =
            db.Set<ComplianceNormalizedChange>()
                .Local
                .Any(
                    value =>
                        value.TargetOrganizationId ==
                            profile.TargetOrganizationId &&
                        string.Equals(
                            value.IdempotencyKey,
                            idempotencyKey,
                            StringComparison.Ordinal));

        if (tracked)
        {
            return;
        }

        db.Set<ComplianceNormalizedChange>()
            .Add(
                new ComplianceNormalizedChange
                {
                    TargetOrganizationId =
                        profile.TargetOrganizationId,

                    IdempotencyKey =
                        idempotencyKey,

                    ChangeType =
                        ComplianceOperationsServiceAccountGovernanceChangeContracts
                            .ChangeType,

                    CategoryKey =
                        ComplianceOperationsChangeCategories
                            .ServiceAccounts,

                    /*
                     * A Service Account remains a canonical User. The
                     * governance-history FK carries profile-specific
                     * identity without inventing another canonical
                     * inventory object.
                     */
                    SubjectObjectKind =
                        ComplianceOperationsSourceObjectKinds
                            .User,

                    SubjectObjectId =
                        profile.ComplianceUserId,

                    AutomationConditionId =
                        null,

                    SoftwareGovernanceHistoryId =
                        null,

                    ServiceAccountGovernanceHistoryId =
                        history.Id,

                    SourceKey =
                        ComplianceOperationsServiceAccountGovernanceChangeContracts
                            .SourceKey,

                    SourceAuthorityKey =
                        ComplianceOperationsServiceAccountGovernanceChangeContracts
                            .SourceAuthorityKey,

                    SourceBindingId =
                        null,

                    BeforeObservationId =
                        null,

                    TriggerObservationId =
                        null,

                    BeforeSnapshotJson =
                        beforeSnapshotJson,

                    AfterSnapshotJson =
                        afterSnapshotJson,

                    TransitionFingerprint =
                        ComplianceOperationsServiceAccountGovernanceChangeContracts
                            .ComputeTransitionFingerprint(
                                history.Id,
                                profile.ComplianceUserId,
                                beforeSnapshotJson,
                                afterSnapshotJson),

                    DetectedAtUtc =
                        detectedAtUtc,

                    ProcessingState =
                        ComplianceOperationsNormalizedChangeStates
                            .Pending,

                    ProcessingFailureCode =
                        null,

                    ProcessedAtUtc =
                        null,

                    ConcurrencyToken =
                        Guid.NewGuid(),

                    CreatedAtUtc =
                        detectedAtUtc
                });
    }
    // STEP240OBR33B_SERVER_CONFIRMATION_READINESS
    private static async Task RequireConfirmationReadyAsync(
        TenantDbContext db,
        ComplianceServiceAccountProfile profile,
        CancellationToken cancellationToken)
    {
        var missing =
            new List<string>();

        if (
            string.IsNullOrWhiteSpace(
                profile.Purpose))
        {
            missing.Add(
                "Purpose");
        }

        var ownerIds =
            new[]
            {
                profile.BusinessOwnerUserId,
                profile.TechnicalOwnerUserId
            }
            .Where(
                value =>
                    value.HasValue &&
                    value.Value !=
                        Guid.Empty)
            .Select(
                value =>
                    value!.Value)
            .Distinct()
            .ToArray();

        var validOwnerIds =
            ownerIds.Length ==
                0
                ? new HashSet<Guid>()
                : (
                    await db
                        .Set<ComplianceUser>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    profile.TargetOrganizationId &&
                                ownerIds.Contains(
                                    value.Id) &&
                                !value.IsDeleted)
                        .Select(
                            value =>
                                value.Id)
                        .ToArrayAsync(
                            cancellationToken)
                )
                .ToHashSet();

        if (
            !profile.BusinessOwnerUserId.HasValue ||
            profile.BusinessOwnerUserId.Value ==
                Guid.Empty ||
            !validOwnerIds.Contains(
                profile.BusinessOwnerUserId.Value))
        {
            missing.Add(
                "Business Owner");
        }

        if (
            !profile.TechnicalOwnerUserId.HasValue ||
            profile.TechnicalOwnerUserId.Value ==
                Guid.Empty ||
            !validOwnerIds.Contains(
                profile.TechnicalOwnerUserId.Value))
        {
            missing.Add(
                "Technical Owner");
        }

        if (
            string.IsNullOrWhiteSpace(
                profile.AssociatedApplicationService))
        {
            missing.Add(
                "Associated Application / Service");
        }

        if (
            string.IsNullOrWhiteSpace(
                profile.ReviewCadence))
        {
            missing.Add(
                "Review Cadence");
        }

        if (profile.ReviewAnchorUtc.HasValue)
        {
            if (!profile.InteractiveSignInAllowed.HasValue)
                missing.Add("Interactive Sign-In Policy");
            if (string.IsNullOrWhiteSpace(profile.ExpectedPrivilegeLevel))
                missing.Add("Expected Privilege Level");
            try
            {
                if (!(JsonSerializer.Deserialize<string[]>(profile.ExpectedSystemsJson) ?? [])
                    .Any(value => !string.IsNullOrWhiteSpace(value)))
                    missing.Add("Expected Systems");
            }
            catch (JsonException)
            {
                missing.Add("Valid Expected Systems");
            }
        }

        if (missing.Count == 0)
        {
            return;
        }

        throw Validation(
            "service-account.confirmation.not-ready",
            "Service Account confirmation requires: " +
            string.Join(
                ", ",
                missing) +
            ".");
    }
    private static async Task RequireOwnerAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        Guid? ownerUserId,
        string fieldName,
        CancellationToken cancellationToken)
    {
        if (!ownerUserId.HasValue)
        {
            return;
        }

        if (ownerUserId.Value == Guid.Empty)
        {
            throw Validation(
                "service-account.owner.invalid",
                $"The Service Account {fieldName} is invalid.");
        }

        var exists =
            await db.Set<ComplianceUser>()
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.Id ==
                            ownerUserId.Value &&
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted,
                    cancellationToken);

        if (!exists)
        {
            throw Validation(
                "service-account.owner.not-found",
                $"The Service Account {fieldName} was not found in the target Organization.");
        }
    }

    private static string?
        NormalizeOptionalMetadata(
            string? value,
            int maximumLength,
            string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (normalized.Length > maximumLength)
        {
            throw Validation(
                "service-account.governance.value_too_long",
                $"Service Account {fieldName} cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static IReadOnlyList<string>
        NormalizeExpectedSystems(
            IReadOnlyList<string>? values)
    {
        var normalized =
            (values ?? Array.Empty<string>())
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(value))
                .Select(
                    value =>
                        value.Trim())
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .OrderBy(
                    value =>
                        value,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        if (normalized.Length > MaximumExpectedSystems)
        {
            throw Validation(
                "service-account.expected-systems.limit_exceeded",
                $"Service Account expected systems cannot exceed {MaximumExpectedSystems} entries.");
        }

        foreach (var value in normalized)
        {
            if (value.Length > MaximumExpectedSystemLength)
            {
                throw Validation(
                    "service-account.expected-systems.value_too_long",
                    $"A Service Account expected system cannot exceed {MaximumExpectedSystemLength} characters.");
            }
        }

        return normalized;
    }

    private static void EnsureOptionalUtc(
        DateTime? value,
        string fieldName)
    {
        if (
            value.HasValue &&
            value.Value.Kind !=
                DateTimeKind.Utc)
        {
            throw Validation(
                "service-account.governance.date_not_utc",
                $"Service Account {fieldName} must be UTC.");
        }
    }

    private static string BuildMetadataSnapshot(
        ComplianceServiceAccountProfile profile) =>
        JsonSerializer.Serialize(
            new
            {
                profile.DetectionStatus,
                profile.IsActive,
                profile.Subtype,
                profile.Purpose,
                profile.BusinessOwnerUserId,
                profile.TechnicalOwnerUserId,
                profile.AssociatedApplicationService,
                profile.InteractiveSignInAllowed,
                profile.ExpectedPrivilegeLevel,
                profile.ExpectedSystemsJson,
                profile.ExpirationOrReviewDateUtc,
                profile.ReviewAnchorUtc,
                profile.GovernanceExpiresAtUtc,
                profile.ReviewPolicySnapshotJson,
                profile.ReviewCadence,
                profile.LastReviewedAtUtc,
                profile.NextReviewAtUtc,
                profile.Notes,
                profile.ExceptionJustification,
                profile.ConcurrencyToken,
                profile.UpdatedAtUtc
            });

    private static
        ComplianceServiceAccountMetadataGovernanceResult
        ProjectMetadata(
            ComplianceServiceAccountProfile profile)
    {
        var expectedSystems =
            JsonSerializer.Deserialize<string[]>(
                profile.ExpectedSystemsJson)
            ??
            [];

        return new(
            profile.Id,
            profile.ComplianceUserId,
            ComplianceOperationsServiceAccountDetectionStatuses
                .Normalize(
                    profile.DetectionStatus),
            profile.IsActive,
            profile.Subtype,
            profile.Purpose,
            profile.BusinessOwnerUserId,
            profile.TechnicalOwnerUserId,
            profile.AssociatedApplicationService,
            profile.InteractiveSignInAllowed,
            profile.ExpectedPrivilegeLevel,
            expectedSystems,
            profile.ExpirationOrReviewDateUtc,
            profile.ReviewCadence,
            profile.LastReviewedAtUtc,
            profile.NextReviewAtUtc,
            profile.Notes,
            profile.ExceptionJustification,
            profile.ConcurrencyToken,
            profile.UpdatedAtUtc)
        {
            ReviewAnchorUtc = profile.ReviewAnchorUtc,
            GovernanceExpiresAtUtc = profile.GovernanceExpiresAtUtc
        };
    }
}