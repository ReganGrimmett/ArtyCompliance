using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record SetComplianceUserClassificationCommand(
    Guid ExpectedConcurrencyToken,
    string ClassificationKey,
    string? Reason);

public sealed record SetComplianceDeviceClassificationCommand(
    Guid ExpectedConcurrencyToken,
    string ClassificationKey,
    string? Reason);

public sealed record ComplianceOperationsClassificationGovernanceResult(
    string SubjectKind,
    Guid SubjectId,
    string PreviousClassificationKey,
    string ClassificationKey,
    int Version,
    Guid ConcurrencyToken,
    Guid ClassificationHistoryId,
    Guid NormalizedChangeId,
    DateTime UpdatedAtUtc);

public sealed class ComplianceOperationsClassificationGovernanceException
    : Exception
{
    public ComplianceOperationsClassificationGovernanceException(
        int statusCode,
        string code,
        string message,
        Exception? innerException = null)
        : base(
            message,
            innerException)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

public sealed class ComplianceOperationsClassificationGovernanceService
{
    private readonly ICurrentSecurityContext _securityContext;

    public ComplianceOperationsClassificationGovernanceService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    public async Task<ComplianceOperationsClassificationGovernanceResult>
        SetUserClassificationAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid userId,
            SetComplianceUserClassificationCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        RequireIdentifiers(
            targetOrganizationId,
            userId);

        var current =
            await RequireAuthorizedAsync(
                targetOrganizationId,
                P.Users.Classify,
                cancellationToken);

        var classificationKey =
            NormalizeUserClassification(
                command.ClassificationKey);

        var user =
            await db
                .Set<ComplianceUser>()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.Id ==
                            userId &&
                        !value.IsDeleted,
                    cancellationToken)
            ??
            throw NotFound(
                "classification.user.not-found",
                "The User was not found.");

        RequireConcurrency(
            user.ConcurrencyToken,
            command.ExpectedConcurrencyToken);

        if (
            string.Equals(
                user.ClassificationKey,
                classificationKey,
                StringComparison.Ordinal)
        )
        {
            throw Conflict(
                "classification.user.unchanged",
                "The User already has the requested classification.");
        }

        var reason =
            NormalizeReason(
                command.Reason);

        RequireOutOfScopeReason(
            user.ClassificationKey,
            classificationKey,
            reason);

        var now =
            DateTime.UtcNow;

        var previousClassificationKey =
            user.ClassificationKey;

        var history =
            new ComplianceUserClassificationHistory
            {
                Id =
                    Guid.NewGuid(),

                TargetOrganizationId =
                    targetOrganizationId,

                ComplianceUserId =
                    user.Id,

                PreviousClassificationKey =
                    previousClassificationKey,

                ClassificationKey =
                    classificationKey,

                ChangedByUserId =
                    current.UserId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                Designation =
                    current.Designation?.ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                ChangeReviewId =
                    null,

                Reason =
                    reason,

                OccurredAtUtc =
                    now
            };

        user.ClassificationKey =
            classificationKey;

        user.Version =
            checked(
                user.Version + 1);

        user.ConcurrencyToken =
            Guid.NewGuid();

        user.UpdatedAtUtc =
            now;

        var change =
            ComplianceOperationsClassificationChangeContracts
                .CreateForUser(
                    history);

        db.Add(
            history);

        db.Add(
            change);

        await SaveAsync(
            db,
            cancellationToken);

        return new(
            ComplianceOperationsSourceObjectKinds.User,
            user.Id,
            previousClassificationKey,
            user.ClassificationKey,
            user.Version,
            user.ConcurrencyToken,
            history.Id,
            change.Id,
            user.UpdatedAtUtc);
    }

    public async Task<ComplianceOperationsClassificationGovernanceResult>
        SetDeviceClassificationAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid deviceId,
            SetComplianceDeviceClassificationCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        RequireIdentifiers(
            targetOrganizationId,
            deviceId);

        var current =
            await RequireAuthorizedAsync(
                targetOrganizationId,
                P.Devices.Classify,
                cancellationToken);

        var classificationKey =
            NormalizeDeviceClassification(
                command.ClassificationKey);

        var device =
            await db
                .Set<ComplianceDevice>()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.Id ==
                            deviceId &&
                        !value.IsDeleted,
                    cancellationToken)
            ??
            throw NotFound(
                "classification.device.not-found",
                "The Device was not found.");

        RequireConcurrency(
            device.ConcurrencyToken,
            command.ExpectedConcurrencyToken);

        if (
            string.Equals(
                device.ClassificationKey,
                classificationKey,
                StringComparison.Ordinal)
        )
        {
            throw Conflict(
                "classification.device.unchanged",
                "The Device already has the requested classification.");
        }

        var reason =
            NormalizeReason(
                command.Reason);

        RequireOutOfScopeReason(
            device.ClassificationKey,
            classificationKey,
            reason);

        var now =
            DateTime.UtcNow;

        var previousClassificationKey =
            device.ClassificationKey;

        var history =
            new ComplianceDeviceClassificationHistory
            {
                Id =
                    Guid.NewGuid(),

                TargetOrganizationId =
                    targetOrganizationId,

                ComplianceDeviceId =
                    device.Id,

                PreviousClassificationKey =
                    previousClassificationKey,

                ClassificationKey =
                    classificationKey,

                ChangedByUserId =
                    current.UserId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                Designation =
                    current.Designation?.ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                ChangeReviewId =
                    null,

                Reason =
                    reason,

                OccurredAtUtc =
                    now
            };

        device.ClassificationKey =
            classificationKey;

        device.Version =
            checked(
                device.Version + 1);

        device.ConcurrencyToken =
            Guid.NewGuid();

        device.UpdatedAtUtc =
            now;

        var change =
            ComplianceOperationsClassificationChangeContracts
                .CreateForDevice(
                    history);

        db.Add(
            history);

        db.Add(
            change);

        await SaveAsync(
            db,
            cancellationToken);

        return new(
            ComplianceOperationsSourceObjectKinds.Device,
            device.Id,
            previousClassificationKey,
            device.ClassificationKey,
            device.Version,
            device.ConcurrencyToken,
            history.Id,
            change.Id,
            device.UpdatedAtUtc);
    }

    private async Task<ActiveSecurityContext>
        RequireAuthorizedAsync(
            Guid targetOrganizationId,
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

        /*
         * Compliance Operations does not admit ExternalGrant
         * contexts. This also keeps OOS inventory fail-closed to
         * external assessors rather than relying on row redaction.
         */
        if (
            current is null ||
            current.AccessPath ==
                AccessPath.ExternalGrant ||
            !ComplianceOperationsTargetPolicy.CanUse(
                current,
                target,
                current.Permissions)
        )
        {
            throw Forbidden(
                "classification.security.target-denied",
                "The active security context is not authorized for classification governance.");
        }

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
                            required))
        )
        {
            throw Forbidden(
                "classification.security.permission-denied",
                "The active security context does not satisfy the required classification governance permissions.");
        }

        return current;
    }

    private static string NormalizeUserClassification(
        string? value)
    {
        var normalized =
            value?.Trim();

        if (
            string.IsNullOrWhiteSpace(
                normalized) ||
            !ComplianceUserClassificationKeys
                .IsSupported(
                    normalized)
        )
        {
            throw Validation(
                "classification.user.key-invalid",
                "The User classification is not supported.");
        }

        return normalized;
    }

    private static string NormalizeDeviceClassification(
        string? value)
    {
        var normalized =
            value?.Trim();

        if (
            string.IsNullOrWhiteSpace(
                normalized) ||
            !ComplianceDeviceClassificationKeys
                .IsSupported(
                    normalized)
        )
        {
            throw Validation(
                "classification.device.key-invalid",
                "The Device classification is not supported.");
        }

        return normalized;
    }

    private static string? NormalizeReason(
        string? reason)
    {
        var normalized =
            string.IsNullOrWhiteSpace(
                reason)
                ? null
                : reason.Trim();

        if (
            normalized is not null &&
            normalized.Length >
                ComplianceOperationsClassificationChangeContracts
                    .MaximumReasonLength
        )
        {
            throw Validation(
                "classification.reason.too-long",
                $"Classification reason cannot exceed {ComplianceOperationsClassificationChangeContracts.MaximumReasonLength} characters.");
        }

        return normalized;
    }

    private static void RequireOutOfScopeReason(
        string previousClassificationKey,
        string classificationKey,
        string? reason)
    {
        var crossesOutOfScopeBoundary =
            ComplianceUserClassificationKeys
                .IsOutOfScope(
                    previousClassificationKey) ||
            ComplianceUserClassificationKeys
                .IsOutOfScope(
                    classificationKey);

        if (
            crossesOutOfScopeBoundary &&
            string.IsNullOrWhiteSpace(
                reason)
        )
        {
            throw Validation(
                "classification.oos.reason-required",
                "A justification is required when entering or leaving Out of Scope classification.");
        }
    }

    private static void RequireIdentifiers(
        Guid targetOrganizationId,
        Guid subjectId)
    {
        if (
            targetOrganizationId ==
                Guid.Empty ||
            subjectId ==
                Guid.Empty
        )
        {
            throw Validation(
                "classification.identifier.invalid",
                "A valid target Organization and subject identifier are required.");
        }
    }

    private static void RequireConcurrency(
        Guid actualConcurrencyToken,
        Guid expectedConcurrencyToken)
    {
        if (
            expectedConcurrencyToken ==
                Guid.Empty ||
            actualConcurrencyToken !=
                expectedConcurrencyToken
        )
        {
            throw Conflict(
                "classification.concurrency.conflict",
                "The inventory classification changed during the operation. Reload before retrying.");
        }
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
                ComplianceOperationsClassificationGovernanceException(
                    StatusCodes.Status409Conflict,
                    "classification.concurrency.conflict",
                    "The inventory classification changed during the operation. Reload before retrying.",
                    exception);
        }
    }

    private static
        ComplianceOperationsClassificationGovernanceException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static
        ComplianceOperationsClassificationGovernanceException
        NotFound(
            string code,
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            code,
            message);

    private static
        ComplianceOperationsClassificationGovernanceException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);

    private static
        ComplianceOperationsClassificationGovernanceException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status422UnprocessableEntity,
            code,
            message);
}