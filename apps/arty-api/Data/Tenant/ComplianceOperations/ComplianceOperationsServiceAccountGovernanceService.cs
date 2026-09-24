using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using P =
    Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record
    ConfirmComplianceServiceAccountCommand(
        Guid TargetOrganizationId,
        Guid ServiceAccountProfileId,
        Guid ExpectedConcurrencyToken,
        string Subtype,
        string? Reason);

public sealed record
    MarkComplianceServiceAccountNotServiceAccountCommand(
        Guid TargetOrganizationId,
        Guid ServiceAccountProfileId,
        Guid ExpectedConcurrencyToken,
        string Reason);

public sealed record
    ComplianceServiceAccountGovernanceResult(
        Guid ServiceAccountProfileId,
        Guid ComplianceUserId,
        string DetectionStatus,
        string? Subtype,
        DateTime? ConfirmedAtUtc,
        Guid? ConfirmedByUserId,
        DateTime? NotServiceAccountAtUtc,
        Guid? NotServiceAccountByUserId,
        DateTime? LastReviewedAtUtc,
        Guid ConcurrencyToken,
        DateTime UpdatedAtUtc);

public sealed class
    ComplianceOperationsServiceAccountGovernanceException
    : Exception
{
    public ComplianceOperationsServiceAccountGovernanceException(
        int statusCode,
        string code,
        string message)
        : base(
            message)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public ComplianceOperationsServiceAccountGovernanceException(
        int statusCode,
        string code,
        string message,
        Exception innerException)
        : base(
            message,
            innerException)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

public sealed partial class
    ComplianceOperationsServiceAccountGovernanceService
{
    private const int MaximumReasonLength =
        2000;

    private readonly ICurrentSecurityContext
        _securityContext;

    public ComplianceOperationsServiceAccountGovernanceService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    // STEP240GEDB_SERVICE_ACCOUNT_CONFIRMATION
    public async Task<
        ComplianceServiceAccountGovernanceResult>
        ConfirmAsync(
            TenantDbContext db,
            ConfirmComplianceServiceAccountCommand command,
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
                P.ServiceAccounts.Confirm,
                cancellationToken);

        RequireConcurrency(
            authorized.Profile,
            command.ExpectedConcurrencyToken);

        var subtype =
            NormalizeSubtype(
                command.Subtype);

        var reason =
            OptionalReason(
                command.Reason);

        var currentStatus =
            ComplianceOperationsServiceAccountDetectionStatuses
                .Normalize(
                    authorized.Profile.DetectionStatus);

        if (
            string.Equals(
                authorized.Profile.DetectionStatus,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Confirmed,
                StringComparison.Ordinal) &&
            string.Equals(
                authorized.Profile.Subtype,
                subtype,
                StringComparison.Ordinal))
        {
            return Project(
                authorized.Profile);
        }

        // STEP240OBR33B_CONFIRMATION_READINESS_AND_LINEAGE
        await RequireConfirmationReadyAsync(
            db,
            authorized.Profile,
            cancellationToken);

        var confirmationPolicy =
            await ComplianceServiceAccountReviewScheduling.LoadPolicyAsync(
                db, command.TargetOrganizationId, cancellationToken);
        ComplianceServiceAccountReviewSchedulePreview? confirmationSchedule = null;
        if (confirmationPolicy.Projection.IsConfigured || authorized.Profile.ReviewAnchorUtc.HasValue)
        {
            if (!authorized.Profile.ReviewAnchorUtc.HasValue ||
                string.IsNullOrWhiteSpace(authorized.Profile.ReviewCadence))
                throw Validation("service-account.review-schedule.required",
                    "Open Confirm Service Account and complete the governance form with a review start date.");
            confirmationSchedule = ComplianceServiceAccountReviewScheduling.Calculate(
                confirmationPolicy,
                new ComplianceServiceAccountReviewScheduleInput(
                    authorized.Profile.ReviewAnchorUtc.Value,
                    authorized.Profile.ReviewCadence,
                    confirmationPolicy.Projection.PolicyToken),
                DateTime.UtcNow);
        }

        var beforeSnapshot =
            BuildMetadataSnapshot(
                authorized.Profile);
        var previousSubtype =
            authorized.Profile.Subtype;

        var now =
            DateTime.UtcNow;

        authorized.Profile.DetectionStatus =
            ComplianceOperationsServiceAccountDetectionStatuses
                .Confirmed;

        authorized.Profile.IsActive =
            true;

        authorized.Profile.Subtype =
            subtype;

        authorized.Profile.ConfirmedAtUtc =
            now;

        authorized.Profile.ConfirmedByUserId =
            authorized.Current.UserId;

        authorized.Profile.ExcludedAtUtc =
            null;

        authorized.Profile.ExcludedByUserId =
            null;

        if (confirmationSchedule is not null)
            ComplianceServiceAccountReviewScheduling.Apply(
                authorized.Profile, confirmationSchedule, confirmationPolicy);

        authorized.Profile.LastReviewedAtUtc =
            now;

        Touch(
            authorized.Profile,
            now);
        var afterSnapshot =
            BuildMetadataSnapshot(
                authorized.Profile);

        AddClassificationHistory(
            db,
            authorized.Profile,
            authorized.Current,
            currentStatus,
            ComplianceOperationsServiceAccountDetectionStatuses
                .Confirmed,
            previousSubtype,
            subtype,
            reason,
            now);

        AppendGovernanceHistoryAndQueueChange(
            db,
            authorized.Profile,
            authorized.Current,
            beforeSnapshot,
            afterSnapshot,
            reason,
            now);
        await SaveAsync(
            db,
            cancellationToken);

        return Project(
            authorized.Profile);
    }

    // STEP240GEDB_NOT_SERVICE_ACCOUNT_CLASSIFICATION
    public async Task<
        ComplianceServiceAccountGovernanceResult>
        MarkNotServiceAccountAsync(
            TenantDbContext db,
            MarkComplianceServiceAccountNotServiceAccountCommand
                command,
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
                P.ServiceAccounts.Exclude,
                cancellationToken);

        RequireConcurrency(
            authorized.Profile,
            command.ExpectedConcurrencyToken);

        var reason =
            RequiredReason(
                command.Reason);

        var currentStatus =
            ComplianceOperationsServiceAccountDetectionStatuses
                .Normalize(
                    authorized.Profile.DetectionStatus);

        if (
            string.Equals(
                authorized.Profile.DetectionStatus,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .NotServiceAccount,
                StringComparison.Ordinal) &&
            authorized.Profile.Subtype is null)
        {
            return Project(
                authorized.Profile);
        }

        // STEP240OBR33B_EXCLUSION_LINEAGE
        var beforeSnapshot =
            BuildMetadataSnapshot(
                authorized.Profile);
        var previousSubtype =
            authorized.Profile.Subtype;

        var now =
            DateTime.UtcNow;

        authorized.Profile.DetectionStatus =
            ComplianceOperationsServiceAccountDetectionStatuses
                .NotServiceAccount;

        authorized.Profile.IsActive =
            false;

        authorized.Profile.Subtype =
            null;

        /*
         * ExcludedAtUtc / ExcludedByUserId are retained as the
         * persistence-compatible columns established by Step 240D.
         * Product semantics are now canonical NotServiceAccount.
         */
        authorized.Profile.ExcludedAtUtc =
            now;

        authorized.Profile.ExcludedByUserId =
            authorized.Current.UserId;

        authorized.Profile.ConfirmedAtUtc =
            null;

        authorized.Profile.ConfirmedByUserId =
            null;

        authorized.Profile.LastReviewedAtUtc =
            now;

        Touch(
            authorized.Profile,
            now);
        var afterSnapshot =
            BuildMetadataSnapshot(
                authorized.Profile);

        AddClassificationHistory(
            db,
            authorized.Profile,
            authorized.Current,
            currentStatus,
            ComplianceOperationsServiceAccountDetectionStatuses
                .NotServiceAccount,
            previousSubtype,
            newSubtype:
                null,
            reason,
            now);

        AppendGovernanceHistoryAndQueueChange(
            db,
            authorized.Profile,
            authorized.Current,
            beforeSnapshot,
            afterSnapshot,
            reason,
            now);
        await SaveAsync(
            db,
            cancellationToken);

        return Project(
            authorized.Profile);
    }

    private async Task<AuthorizedProfile>
        RequireProfileAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid serviceAccountProfileId,
            string permission,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken);

        var target =
            new ComplianceOperationsTarget(
                ComplianceOperationsTarget.Organization,
                targetOrganizationId);

        if (
            current is null ||
            current.AccessPath ==
                AccessPath.ExternalGrant ||
            !ComplianceOperationsTargetPolicy.CanUse(
                current,
                target,
                current.Permissions))
        {
            throw Forbidden(
                "service-account.security.target-denied",
                "The active security context is not authorized for this Service Account operation.");
        }

        /*
         * Service Account action permissions have dependency ceilings
         * in the canonical permission registry. Re-check all of them
         * here against the live effective permission set supplied by
         * the control-plane authority.
         */
        var definition =
            ComplianceOperationsPermissionCatalog.Find(
                permission);

        if (
            definition is null ||
            definition.RequiredPermissions.Any(
                required =>
                    !ComplianceOperationsPermissionCatalog
                        .IsGranted(
                            current.Permissions,
                            required)))
        {
            throw Forbidden(
                "service-account.security.permission-denied",
                "The active security context does not satisfy the required Service Account permissions.");
        }

        var profile =
            await db
                .Set<ComplianceServiceAccountProfile>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            serviceAccountProfileId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken)
            ??
            throw new
                ComplianceOperationsServiceAccountGovernanceException(
                    StatusCodes.Status404NotFound,
                    "service-account.not-found",
                    "The Service Account profile was not found.");

        return new(
            current,
            profile);
    }

    private static void AddClassificationHistory(
        TenantDbContext db,
        ComplianceServiceAccountProfile profile,
        ActiveSecurityContext current,
        string previousDetectionStatus,
        string detectionStatus,
        string? previousSubtype,
        string? newSubtype,
        string? reason,
        DateTime now)
    {
        db.Set<
                ComplianceServiceAccountClassificationHistory>()
            .Add(
                new
                    ComplianceServiceAccountClassificationHistory
                    {
                        TargetOrganizationId =
                            profile.TargetOrganizationId,

                        ComplianceServiceAccountProfileId =
                            profile.Id,

                        ComplianceUserId =
                            profile.ComplianceUserId,

                        PreviousDetectionStatus =
                            previousDetectionStatus,

                        DetectionStatus =
                            detectionStatus,

                        PreviousSubtype =
                            previousSubtype,

                        Subtype =
                            newSubtype,

                        ChangedByUserId =
                            current.UserId,

                        ActorOrganizationId =
                            current.ActorOrganizationId,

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
                            now
                    });
    }

    private static void RequireCommandIdentity(
        Guid targetOrganizationId,
        Guid serviceAccountProfileId)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw Validation(
                "service-account.target.required",
                "A target Organization is required.");
        }

        if (serviceAccountProfileId == Guid.Empty)
        {
            throw Validation(
                "service-account.id.required",
                "A Service Account profile identifier is required.");
        }
    }

    private static void RequireConcurrency(
        ComplianceServiceAccountProfile profile,
        Guid expectedConcurrencyToken)
    {
        if (
            expectedConcurrencyToken ==
                Guid.Empty ||
            profile.ConcurrencyToken !=
                expectedConcurrencyToken)
        {
            throw Conflict(
                "service-account.concurrency.stale",
                "The Service Account profile changed since it was loaded. Reload before retrying.");
        }
    }

    private static string NormalizeSubtype(
        string? value)
    {
        var normalized =
            value?.Trim();

        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw Validation(
                "service-account.subtype.required",
                "Confirming a Service Account requires a subtype.");
        }

        var canonical =
            ComplianceOperationsServiceAccountSubtypes
                .Values
                .FirstOrDefault(
                    candidate =>
                        string.Equals(
                            candidate,
                            normalized,
                            StringComparison.OrdinalIgnoreCase));

        return canonical
            ??
            throw Validation(
                "service-account.subtype.invalid",
                "The Service Account subtype is not supported.");
    }

    private static string RequiredReason(
        string? value)
    {
        var reason =
            OptionalReason(
                value);

        return reason
            ??
            throw Validation(
                "service-account.reason.required",
                "Classifying an account as Not a Service Account requires a reason.");
    }

    private static string? OptionalReason(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (normalized.Length > MaximumReasonLength)
        {
            throw Validation(
                "service-account.reason.too-long",
                $"Service Account governance reason cannot exceed {MaximumReasonLength} characters.");
        }

        return normalized;
    }

    private static void Touch(
        ComplianceServiceAccountProfile profile,
        DateTime now)
    {
        profile.UpdatedAtUtc =
            now;

        profile.ConcurrencyToken =
            Guid.NewGuid();
    }

    private static async Task SaveAsync(
        TenantDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (
            DbUpdateConcurrencyException
                exception)
        {
            throw new
                ComplianceOperationsServiceAccountGovernanceException(
                    StatusCodes.Status409Conflict,
                    "service-account.concurrency.conflict",
                    "The Service Account profile changed during the operation. Reload before retrying.",
                    exception);
        }
    }

    private static
        ComplianceServiceAccountGovernanceResult
        Project(
            ComplianceServiceAccountProfile profile) =>
        new(
            profile.Id,
            profile.ComplianceUserId,
            ComplianceOperationsServiceAccountDetectionStatuses
                .Normalize(
                    profile.DetectionStatus),
            profile.Subtype,
            profile.ConfirmedAtUtc,
            profile.ConfirmedByUserId,
            profile.ExcludedAtUtc,
            profile.ExcludedByUserId,
            profile.LastReviewedAtUtc,
            profile.ConcurrencyToken,
            profile.UpdatedAtUtc);

    private static
        ComplianceOperationsServiceAccountGovernanceException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static
        ComplianceOperationsServiceAccountGovernanceException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);

    private static
        ComplianceOperationsServiceAccountGovernanceException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status422UnprocessableEntity,
            code,
            message);

    private sealed record AuthorizedProfile(
        ActiveSecurityContext Current,
        ComplianceServiceAccountProfile Profile);
}