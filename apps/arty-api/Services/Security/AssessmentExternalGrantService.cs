using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services;
using Arty.Application.Auditing;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Security;

public sealed record CreateAssessmentExternalGrantRequest(
    string UserId,
    Guid RoleId,
    string Designation,
    DateTime EffectiveFromUtc,
    DateTime ExpiresAtUtc);

public sealed record AssessmentExternalGrantResult(
    Guid GrantId,
    string UserId,
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid RoleId,
    string Designation,
    bool IsActive,
    DateTime EffectiveFromUtc,
    DateTime ExpiresAtUtc,
    DateTime? RevokedAtUtc,
    DateTime CreatedAtUtc);

public sealed class AssessmentExternalGrantException
    : Exception
{
    public AssessmentExternalGrantException(
        int statusCode,
        string code,
        string message)
        : base(message)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

public sealed class AssessmentExternalGrantService
{
    private static readonly TimeSpan
        MaximumGrantDuration =
            TimeSpan.FromDays(366);

    private readonly ArtyDbContext
        _controlDb;

    private readonly TenantDbContextResolver
        _tenantResolver;

    private readonly ICurrentSecurityContext
        _securityContext;

    private readonly ISecurityAuditWriter?
        _auditWriter;

    public AssessmentExternalGrantService(
        ArtyDbContext controlDb,
        TenantDbContextResolver tenantResolver,
        ICurrentSecurityContext securityContext,
        ISecurityAuditWriter? auditWriter = null)
    {
        _controlDb =
            controlDb ??
            throw new ArgumentNullException(
                nameof(controlDb));

        _tenantResolver =
            tenantResolver ??
            throw new ArgumentNullException(
                nameof(tenantResolver));

        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));

        _auditWriter =
            auditWriter;
    }

    public async Task<
        IReadOnlyList<AssessmentExternalGrantResult>>
        ListAsync(
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken =
                default)
    {
        await RequireAdministrativeContextAsync(
            organizationId,
            assessmentId,
            cancellationToken);

        var grants =
            await _controlDb.ThirdPartyAccessGrants
                .AsNoTracking()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.AssessmentId ==
                            assessmentId &&
                        x.AccessPath ==
                            AccessPath.ExternalGrant)
                .OrderByDescending(x => x.CreatedAtUtc)
                .ThenBy(x => x.Id)
                .ToListAsync(cancellationToken);

        return grants
            .Select(ToResult)
            .ToArray();
    }

    public async Task<AssessmentExternalGrantResult>
        CreateAsync(
            Guid organizationId,
            Guid assessmentId,
            CreateAssessmentExternalGrantRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var current =
            await RequireAdministrativeContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        var userId =
            request.UserId?.Trim();

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw Validation(
                "assurance.grant.user_required",
                "An active canonical Arty user is required.");
        }

        if (
            request.EffectiveFromUtc.Kind !=
                DateTimeKind.Utc ||
            request.ExpiresAtUtc.Kind !=
                DateTimeKind.Utc)
        {
            throw Validation(
                "assurance.grant.utc_required",
                "External grant effective and expiration timestamps must be UTC.");
        }

        if (
            request.ExpiresAtUtc <=
                request.EffectiveFromUtc)
        {
            throw Validation(
                "assurance.grant.time_range_invalid",
                "External grant expiration must be later than its effective time.");
        }

        if (
            request.ExpiresAtUtc -
                request.EffectiveFromUtc >
            MaximumGrantDuration)
        {
            throw Validation(
                "assurance.grant.duration_invalid",
                "Assessment external grants may not exceed 366 days.");
        }

        if (
            !Enum.TryParse<AccessDesignation>(
                request.Designation,
                ignoreCase: true,
                out var designation) ||
            designation is not (
                AccessDesignation.Assessor or
                AccessDesignation.Consultant or
                AccessDesignation.Reviewer))
        {
            throw Validation(
                "assurance.grant.designation_invalid",
                "Assessment external grants require Assessor, Consultant, or Reviewer designation.");
        }

        var userExists =
            await _controlDb
                .Set<User>()
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id == userId &&
                        x.IsActive,
                    cancellationToken);

        if (!userExists)
        {
            throw NotFound(
                "assurance.grant.user_not_found",
                "The requested active canonical Arty user was not found.");
        }

        var targetOrganizationExists =
            await _controlDb
                .Set<Organization>()
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id == organizationId &&
                        x.IsActive,
                    cancellationToken);

        if (!targetOrganizationExists)
        {
            throw NotFound(
                "assurance.grant.organization_not_found",
                "The target Organization was not found or is inactive.");
        }

        var roleExists =
            await _controlDb
                .Set<ArtyRole>()
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == request.RoleId,
                    cancellationToken);

        if (!roleExists)
        {
            throw NotFound(
                "assurance.grant.role_not_found",
                "The requested Arty role was not found.");
        }

        var overlaps =
            await _controlDb.ThirdPartyAccessGrants
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.UserId == userId &&
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.AssessmentId ==
                            assessmentId &&
                        x.AccessPath ==
                            AccessPath.ExternalGrant &&
                        x.IsActive &&
                        !x.RevokedAtUtc.HasValue &&
                        x.EffectiveFromUtc <
                            request.ExpiresAtUtc &&
                        (
                            !x.ExpiresAtUtc.HasValue ||
                            x.ExpiresAtUtc.Value >
                                request.EffectiveFromUtc
                        ),
                    cancellationToken);

        if (overlaps)
        {
            throw Conflict(
                "assurance.grant.overlap",
                "This user already has an overlapping active external grant for the Assessment.");
        }

        var grant =
            new ThirdPartyAccessGrant
            {
                UserId =
                    userId,

                TargetOrganizationId =
                    organizationId,

                AssessmentId =
                    assessmentId,

                ActorOrganizationId =
                    null,

                OrganizationRelationshipId =
                    null,

                RoleId =
                    request.RoleId,

                AccessPath =
                    AccessPath.ExternalGrant,

                Designation =
                    designation,

                IsActive =
                    true,

                EffectiveFromUtc =
                    request.EffectiveFromUtc,

                ExpiresAtUtc =
                    request.ExpiresAtUtc,

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        _controlDb.ThirdPartyAccessGrants.Add(
            grant);

        await _controlDb.SaveChangesAsync(
            cancellationToken);

        await AuditAsync(
            current,
            organizationId,
            assessmentId,
            grant.Id,
            "AssessmentExternalGrantCreated",
            $"Assessment external grant created for designation {designation}.",
            cancellationToken);

        return ToResult(grant);
    }

    public async Task<AssessmentExternalGrantResult>
        RevokeAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid grantId,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireAdministrativeContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        var grant =
            await _controlDb.ThirdPartyAccessGrants
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == grantId &&
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.AssessmentId ==
                            assessmentId &&
                        x.AccessPath ==
                            AccessPath.ExternalGrant,
                    cancellationToken)
                ?? throw NotFound(
                    "assurance.grant.not_found",
                    "Assessment external grant was not found.");

        if (
            grant.IsActive ||
            !grant.RevokedAtUtc.HasValue)
        {
            var now =
                DateTime.UtcNow;

            grant.IsActive =
                false;

            grant.RevokedAtUtc ??=
                now;

            grant.UpdatedAtUtc =
                now;

            await _controlDb.SaveChangesAsync(
                cancellationToken);

            await AuditAsync(
                current,
                organizationId,
                assessmentId,
                grant.Id,
                "AssessmentExternalGrantRevoked",
                "Assessment external grant revoked.",
                cancellationToken);
        }

        return ToResult(grant);
    }

    private async Task<ActiveSecurityContext>
        RequireAdministrativeContextAsync(
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext.GetCurrentAsync(
                cancellationToken)
            ?? throw Forbidden(
                "assurance.grant.context_required",
                "An active security context is required.");

        if (
            current.TargetOrganizationId !=
                organizationId)
        {
            throw Forbidden(
                "assurance.grant.target_mismatch",
                "The active target Organization does not match this request.");
        }

        if (
            current.AssessmentId.HasValue &&
            current.AssessmentId.Value !=
                assessmentId)
        {
            throw Forbidden(
                "assurance.grant.assessment_mismatch",
                "The active security context is scoped to a different Assessment.");
        }

        if (
            current.AccessPath ==
                AccessPath.ExternalGrant)
        {
            throw Forbidden(
                "assurance.grant.external_admin_forbidden",
                "External-grant identities cannot administer external grants.");
        }

        if (
            !current.HasPermission(
                ArtyPermissions.Assurance.ManageGrants))
        {
            throw Forbidden(
                "assurance.grant.permission_denied",
                "External grant administration requires assurance.grants.manage.");
        }

        await using var tenantDb =
            await _tenantResolver.CreateAsync(
                organizationId,
                cancellationToken);

        var assessmentExists =
            await tenantDb.Assessments
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

        if (!assessmentExists)
        {
            throw NotFound(
                "assurance.grant.assessment_not_found",
                "The target Assessment was not found.");
        }

        return current;
    }

    private async Task AuditAsync(
        ActiveSecurityContext current,
        Guid organizationId,
        Guid assessmentId,
        Guid grantId,
        string eventType,
        string reason,
        CancellationToken cancellationToken)
    {
        if (_auditWriter is null)
        {
            return;
        }

        await _auditWriter.WriteAsync(
            new SecurityAuditWriteRequest(
                EventType:
                    eventType,

                Outcome:
                    SecurityAuditOutcomes.Succeeded,

                UserId:
                    current.UserId.ToString(),

                TargetOrganizationId:
                    organizationId,

                ActorOrganizationId:
                    current.ActorOrganizationId,

                AccessPath:
                    current.AccessPath.ToString(),

                Designation:
                    current.Designation?.ToString(),

                AccessGrantId:
                    grantId,

                Permission:
                    ArtyPermissions
                        .Assurance
                        .ManageGrants,

                Reason:
                    $"{reason} AssessmentId={assessmentId}."),
            cancellationToken);
    }

    private static AssessmentExternalGrantResult
        ToResult(
            ThirdPartyAccessGrant grant)
    {
        if (
            !grant.AssessmentId.HasValue ||
            !grant.Designation.HasValue ||
            !grant.ExpiresAtUtc.HasValue)
        {
            throw Conflict(
                "assurance.grant.shape_invalid",
                "Assessment external grant is missing required scoped-grant data.");
        }

        return new AssessmentExternalGrantResult(
            grant.Id,
            grant.UserId,
            grant.TargetOrganizationId,
            grant.AssessmentId.Value,
            grant.RoleId,
            grant.Designation.Value.ToString(),
            grant.IsActive,
            grant.EffectiveFromUtc,
            grant.ExpiresAtUtc.Value,
            grant.RevokedAtUtc,
            grant.CreatedAtUtc);
    }

    private static AssessmentExternalGrantException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            code,
            message);

    private static AssessmentExternalGrantException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static AssessmentExternalGrantException
        NotFound(
            string code,
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            code,
            message);

    private static AssessmentExternalGrantException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);
}