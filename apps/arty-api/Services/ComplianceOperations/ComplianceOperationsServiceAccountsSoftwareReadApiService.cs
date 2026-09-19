using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services;
using Arty.Application.ComplianceOperations;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations;

public sealed class
    ComplianceOperationsServiceAccountsSoftwareReadApiService
{
    private readonly ComplianceOperationsAccessService
        _access;

    private readonly TenantDbContextResolver
        _resolver;

    public ComplianceOperationsServiceAccountsSoftwareReadApiService(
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

    public async Task<ComplianceOperationsServiceAccountsListResponse>
        ListServiceAccountsAsync(
            ComplianceOperationsTarget target,
            ComplianceOperationsServiceAccountsListQuery query,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(query);

        var access =
            await _access.RequireAsync(
                target,
                P.ServiceAccounts.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new ComplianceOperationsServiceAccountsReadService()
            .ListAsync(
                db,
                target.Id,
                access.SecurityContext.Permissions,
                query,
                cancellationToken);
    }

    public async Task<ComplianceOperationsServiceAccountDetailResponse>
        GetServiceAccountDetailAsync(
            ComplianceOperationsTarget target,
            Guid profileId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (profileId == Guid.Empty)
        {
            throw new ComplianceOperationsServiceAccountsSoftwareReadException(
                400,
                "compliance.service_accounts.profile_id_invalid",
                "A valid Service Account profile identifier is required.");
        }

        var access =
            await _access.RequireAsync(
                target,
                P.ServiceAccounts.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new
            ComplianceOperationsServiceAccountDetailReadService()
            .GetAsync(
                db,
                target.Id,
                profileId,
                access.SecurityContext.Permissions,
                cancellationToken);
    }

    public async Task<ComplianceOperationsSoftwareListResponse>
        ListSoftwareAsync(
            ComplianceOperationsTarget target,
            ComplianceOperationsSoftwareListQuery query,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(query);

        var access =
            await _access.RequireAsync(
                target,
                P.Software.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new ComplianceOperationsSoftwareReadService()
            .ListAsync(
                db,
                target.Id,
                access.SecurityContext.Permissions,
                query,
                cancellationToken);
    }

    public async Task<ComplianceOperationsSoftwareDetailResponse>
        GetSoftwareDetailAsync(
            ComplianceOperationsTarget target,
            Guid productId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (productId == Guid.Empty)
        {
            throw new ComplianceOperationsServiceAccountsSoftwareReadException(
                400,
                "compliance.software.product_id_invalid",
                "A valid Software Product identifier is required.");
        }

        var access =
            await _access.RequireAsync(
                target,
                P.Software.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new ComplianceOperationsSoftwareDetailReadService()
            .GetAsync(
                db,
                target.Id,
                productId,
                access.SecurityContext.Permissions,
                cancellationToken);
    }
}