using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services;
using Arty.Application.ComplianceOperations;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations;

public sealed class ComplianceOperationsGroupsPrivilegedReadApiService
{
    private readonly ComplianceOperationsAccessService
        _access;

    private readonly TenantDbContextResolver
        _resolver;

    public ComplianceOperationsGroupsPrivilegedReadApiService(
        ComplianceOperationsAccessService access,
        TenantDbContextResolver resolver)
    {
        _access =
            access ??
            throw new ArgumentNullException(
                nameof(access));

        _resolver =
            resolver ??
            throw new ArgumentNullException(
                nameof(resolver));
    }

    public async Task<ComplianceOperationsGroupsListResponse>
        ListGroupsAsync(
            ComplianceOperationsTarget target,
            ComplianceOperationsGroupsListQuery query,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(query);

        var access =
            await _access.RequireAsync(
                target,
                P.Groups.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new ComplianceOperationsGroupsReadService()
            .ListAsync(
                db,
                target.Id,
                access.SecurityContext.Permissions,
                query,
                cancellationToken);
    }

    public async Task<ComplianceOperationsGroupDetailResponse>
        GetGroupDetailAsync(
            ComplianceOperationsTarget target,
            Guid groupId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (groupId == Guid.Empty)
        {
            throw new ComplianceOperationsGroupsPrivilegedReadException(
                400,
                "compliance.groups.group_id_invalid",
                "A valid Group identifier is required.");
        }

        var access =
            await _access.RequireAsync(
                target,
                P.Groups.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new ComplianceOperationsGroupDetailReadService()
            .GetAsync(
                db,
                target.Id,
                groupId,
                access.SecurityContext.Permissions,
                cancellationToken);
    }

    public async Task<
        ComplianceOperationsPrivilegedAccessListResponse>
        ListPrivilegedAccessAsync(
            ComplianceOperationsTarget target,
            ComplianceOperationsPrivilegedAccessListQuery query,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(query);

        var access =
            await _access.RequireAsync(
                target,
                P.PrivilegedAccess.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new ComplianceOperationsPrivilegedAccessReadService()
            .ListAsync(
                db,
                target.Id,
                access.SecurityContext.Permissions,
                query,
                cancellationToken);
    }

    public async Task<
        ComplianceOperationsPrivilegedAccessDetailResponse>
        GetPrivilegedAccessDetailAsync(
            ComplianceOperationsTarget target,
            Guid assignmentId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (assignmentId == Guid.Empty)
        {
            throw new ComplianceOperationsGroupsPrivilegedReadException(
                400,
                "compliance.privileged_access.assignment_id_invalid",
                "A valid Privileged Access assignment identifier is required.");
        }

        var access =
            await _access.RequireAsync(
                target,
                P.PrivilegedAccess.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new
            ComplianceOperationsPrivilegedAccessDetailReadService()
            .GetAsync(
                db,
                target.Id,
                assignmentId,
                access.SecurityContext.Permissions,
                cancellationToken);
    }
}