using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services;
using Arty.Application.ComplianceOperations;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations;

public sealed class ComplianceOperationsDevicesReadApiService
{
    private readonly ComplianceOperationsAccessService
        _access;

    private readonly TenantDbContextResolver
        _resolver;

    public ComplianceOperationsDevicesReadApiService(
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

    public async Task<ComplianceOperationsDevicesListResponse>
        ListAsync(
            ComplianceOperationsTarget target,
            ComplianceOperationsDevicesListQuery query,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(query);

        /*
         * Live control-plane authority is resolved before the tenant
         * database is opened. ProviderSelf, direct Organization access,
         * delegated provider access and external-grant ceilings therefore
         * remain governed by the canonical Compliance Operations boundary.
         */
        var access =
            await _access.RequireAsync(
                target,
                P.Devices.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new ComplianceOperationsDevicesReadService()
            .ListAsync(
                db,
                target.Id,
                access.SecurityContext.Permissions,
                query,
                DateTime.UtcNow,
                cancellationToken);
    }

    public async Task<ComplianceOperationsDeviceDetailResponse>
        GetDetailAsync(
            ComplianceOperationsTarget target,
            Guid deviceId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (deviceId == Guid.Empty)
        {
            throw new ComplianceOperationsDevicesReadException(
                400,
                "compliance.devices.device_id_invalid",
                "A valid Device identifier is required.");
        }

        /*
         * Authorization precedes dedicated tenant authority resolution.
         * Do not move this check below CreateAsync.
         */
        var access =
            await _access.RequireAsync(
                target,
                P.Devices.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new ComplianceOperationsDeviceDetailReadService()
            .GetAsync(
                db,
                target.Id,
                deviceId,
                access.SecurityContext.Permissions,
                cancellationToken);
    }
}