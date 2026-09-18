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
        string? Reason);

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
        DateTime UpdatedAtUtc);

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

    // STEP240GEF2A_SERVICE_ACCOUNT_METADATA_GOVERNANCE
    public async Task<
        ComplianceServiceAccountMetadataGovernanceResult>
        GovernAsync(
            TenantDbContext db,
            GovernComplianceServiceAccountCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            command);

        RequireCommandIdentity(
            command.TargetOrganizationId,
            command.ServiceAccountProfileId);

        var authorized =
            await RequireProfileAsync(
                db,
                command.TargetOrganizationId,
                command.ServiceAccountProfileId,
                P.ServiceAccounts.Govern,
                cancellationToken);

        RequireConcurrency(
            authorized.Profile,
            command.ExpectedConcurrencyToken);

        await RequireOwnerAsync(
            db,
            command.TargetOrganizationId,
            command.BusinessOwnerUserId,
            "business owner",
            cancellationToken);

        await RequireOwnerAsync(
            db,
            command.TargetOrganizationId,
            command.TechnicalOwnerUserId,
            "technical owner",
            cancellationToken);

        var purpose =
            NormalizeOptionalMetadata(
                command.Purpose,
                MaximumPurposeLength,
                "purpose");

        var associatedApplicationService =
            NormalizeOptionalMetadata(
                command.AssociatedApplicationService,
                MaximumApplicationServiceLength,
                "associated application/service");

        var expectedPrivilegeLevel =
            NormalizeOptionalMetadata(
                command.ExpectedPrivilegeLevel,
                MaximumExpectedPrivilegeLength,
                "expected privilege level");

        var reviewCadence =
            NormalizeOptionalMetadata(
                command.ReviewCadence,
                MaximumReviewCadenceLength,
                "review cadence");

        var notes =
            NormalizeOptionalMetadata(
                command.Notes,
                MaximumGovernanceNotesLength,
                "notes");

        var exceptionJustification =
            NormalizeOptionalMetadata(
                command.ExceptionJustification,
                MaximumGovernanceNotesLength,
                "exception justification");

        var reason =
            OptionalReason(
                command.Reason);

        EnsureOptionalUtc(
            command.ExpirationOrReviewDateUtc,
            "expiration/review date");

        EnsureOptionalUtc(
            command.NextReviewAtUtc,
            "next review date");

        var expectedSystems =
            NormalizeExpectedSystems(
                command.ExpectedSystems);

        var expectedSystemsJson =
            JsonSerializer.Serialize(
                expectedSystems);

        var beforeSnapshot =
            BuildMetadataSnapshot(
                authorized.Profile);

        var unchanged =
            string.Equals(
                authorized.Profile.Purpose,
                purpose,
                StringComparison.Ordinal) &&
            authorized.Profile.BusinessOwnerUserId ==
                command.BusinessOwnerUserId &&
            authorized.Profile.TechnicalOwnerUserId ==
                command.TechnicalOwnerUserId &&
            string.Equals(
                authorized.Profile.AssociatedApplicationService,
                associatedApplicationService,
                StringComparison.Ordinal) &&
            authorized.Profile.InteractiveSignInAllowed ==
                command.InteractiveSignInAllowed &&
            string.Equals(
                authorized.Profile.ExpectedPrivilegeLevel,
                expectedPrivilegeLevel,
                StringComparison.Ordinal) &&
            string.Equals(
                authorized.Profile.ExpectedSystemsJson,
                expectedSystemsJson,
                StringComparison.Ordinal) &&
            authorized.Profile.ExpirationOrReviewDateUtc ==
                command.ExpirationOrReviewDateUtc &&
            string.Equals(
                authorized.Profile.ReviewCadence,
                reviewCadence,
                StringComparison.Ordinal) &&
            authorized.Profile.NextReviewAtUtc ==
                command.NextReviewAtUtc &&
            string.Equals(
                authorized.Profile.Notes,
                notes,
                StringComparison.Ordinal) &&
            string.Equals(
                authorized.Profile.ExceptionJustification,
                exceptionJustification,
                StringComparison.Ordinal);

        /*
         * A semantic no-op must not rotate concurrency, create audit
         * history, or manufacture a governance change.
         */
        if (unchanged)
        {
            return ProjectMetadata(
                authorized.Profile);
        }

        var now =
            DateTime.UtcNow;

        authorized.Profile.Purpose =
            purpose;

        authorized.Profile.BusinessOwnerUserId =
            command.BusinessOwnerUserId;

        authorized.Profile.TechnicalOwnerUserId =
            command.TechnicalOwnerUserId;

        authorized.Profile.AssociatedApplicationService =
            associatedApplicationService;

        authorized.Profile.InteractiveSignInAllowed =
            command.InteractiveSignInAllowed;

        authorized.Profile.ExpectedPrivilegeLevel =
            expectedPrivilegeLevel;

        authorized.Profile.ExpectedSystemsJson =
            expectedSystemsJson;

        authorized.Profile.ExpirationOrReviewDateUtc =
            command.ExpirationOrReviewDateUtc;

        authorized.Profile.ReviewCadence =
            reviewCadence;

        authorized.Profile.NextReviewAtUtc =
            command.NextReviewAtUtc;

        authorized.Profile.Notes =
            notes;

        authorized.Profile.ExceptionJustification =
            exceptionJustification;

        /*
         * A successful governed metadata mutation is itself a human
         * governance review of the profile.
         */
        authorized.Profile.LastReviewedAtUtc =
            now;

        Touch(
            authorized.Profile,
            now);

        var afterSnapshot =
            BuildMetadataSnapshot(
                authorized.Profile);

        var history =
            new ComplianceServiceAccountGovernanceHistory
            {
                TargetOrganizationId =
                    authorized.Profile.TargetOrganizationId,

                ComplianceServiceAccountProfileId =
                    authorized.Profile.Id,

                ComplianceUserId =
                    authorized.Profile.ComplianceUserId,

                BeforeSnapshotJson =
                    beforeSnapshot,

                AfterSnapshotJson =
                    afterSnapshot,

                ChangedByUserId =
                    authorized.Current.UserId,

                ActorOrganizationId = authorized.Current.ActorOrganizationId ?? throw Forbidden("service-account.security.actor-organization-required", "Service Account governance requires an attributed actor Organization."),

                AccessPath =
                    authorized.Current.AccessPath
                        .ToString(),

                Designation =
                    authorized.Current.Designation?
                        .ToString(),

                AccessGrantId =
                    authorized.Current.AccessGrantId,

                Reason =
                    reason,

                OccurredAtUtc =
                    now
            };

        db.Set<ComplianceServiceAccountGovernanceHistory>()
            .Add(
                history);

        QueueGovernanceChanged(
            db,
            authorized.Profile,
            history,
            beforeSnapshot,
            afterSnapshot,
            now);

        await SaveAsync(
            db,
            cancellationToken);

        return ProjectMetadata(
            authorized.Profile);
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
            profile.UpdatedAtUtc);
    }
}