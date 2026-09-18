using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services;
using Arty.Application.ComplianceOperations;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations;

public sealed class
    ComplianceOperationsInventoryOverviewService
{
    private readonly ComplianceOperationsAccessService
        _access;

    private readonly TenantDbContextResolver
        _resolver;

    public ComplianceOperationsInventoryOverviewService(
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

    public async Task<
        ComplianceOperationsInventoryOverviewProjection>
        GetAsync(
            ComplianceOperationsTarget target,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            target);

        /*
         * Control-plane authority is resolved before tenant database
         * access. This preserves ProviderSelf vs Organization,
         * direct/delegated authority, grant ceilings, membership
         * state, and canonical data-authority resolution.
         */
        var access =
            await _access.RequireAsync(
                target,
                P.Inventory.ViewOverview,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new
            ComplianceOperationsInventoryOverviewReadService()
            .ProjectAsync(
                db,
                target.Id,
                access.SecurityContext.Permissions,
                DateTime.UtcNow,
                cancellationToken);
    }
}