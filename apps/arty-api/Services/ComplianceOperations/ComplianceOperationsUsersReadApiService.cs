using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services;
using Arty.Application.ComplianceOperations;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations;

public sealed class ComplianceOperationsUsersReadApiService
{
    private readonly ComplianceOperationsAccessService
        _access;

    private readonly TenantDbContextResolver
        _resolver;

    public ComplianceOperationsUsersReadApiService(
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

    public async Task<ComplianceOperationsUsersListResponse>
        ListAsync(
            ComplianceOperationsTarget target,
            ComplianceOperationsUsersListQuery query,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(query);

        /*
         * Live control-plane authorization precedes tenant resolution.
         * ProviderSelf and Organization targets therefore retain the
         * established direct/delegated/external-grant ceilings.
         */
        var access =
            await _access.RequireAsync(
                target,
                P.Users.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new ComplianceOperationsUsersReadService()
            .ListAsync(
                db,
                target.Id,
                access.SecurityContext.Permissions,
                query,
                DateTime.UtcNow,
                cancellationToken);
    }

    public async Task<ComplianceOperationsUserDetailResponse>
        GetDetailAsync(
            ComplianceOperationsTarget target,
            Guid userId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (userId == Guid.Empty)
        {
            throw new ComplianceOperationsUsersReadException(
                400,
                "compliance.users.user_id_invalid",
                "A valid User identifier is required.");
        }

        /*
         * Resolve live target authority before opening the dedicated
         * tenant database. This preserves ProviderSelf vs Organization
         * semantics and the established authority boundary.
         */
        var access =
            await _access.RequireAsync(
                target,
                P.Users.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new ComplianceOperationsUserDetailReadService()
            .GetAsync(
                db,
                target.Id,
                userId,
                access.SecurityContext.Permissions,
                cancellationToken);
    }
}