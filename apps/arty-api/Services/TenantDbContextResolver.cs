using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Services.Authority;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Services;

public class TenantDbContextResolver
{
    private readonly IConfiguration
        _configuration;

    private readonly ICurrentSecurityContext
        _securityContext;

    private readonly OrganizationDataAuthorityResolver
        _authorityResolver;

    public TenantDbContextResolver(
        ArtyDbContext controlPlaneDb,
        IConfiguration configuration,
        ICurrentSecurityContext securityContext)
    {
        _configuration =
            configuration;

        _securityContext =
            securityContext;

        _authorityResolver =
            new OrganizationDataAuthorityResolver(
                controlPlaneDb);
    }

    public async Task<TenantDbContext> CreateAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var current =
            await _securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            throw new UnauthorizedAccessException(
                "An active security context is required.");
        }

        if (
            current.TargetOrganizationId !=
                organizationId)
        {
            throw new UnauthorizedAccessException(
                "The requested organization does not match the active security context.");
        }

        /*
         * No caller, runner, Provider, or request parameter
         * chooses the physical tenant database.
         *
         * During authority transition or unresolved divergence,
         * resolution fails closed.
         */
        var authority =
            await _authorityResolver.ResolveAsync(
                organizationId,
                cancellationToken);

        var controlPlaneConnection =
            _configuration.GetConnectionString(
                "DefaultConnection")
            ?? throw new InvalidOperationException(
                "DefaultConnection is not configured.");

        var connectionBuilder =
            new NpgsqlConnectionStringBuilder(
                controlPlaneConnection)
            {
                Host =
                    authority.ServerHost,

                Database =
                    authority.DatabaseName
            };

        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseNpgsql(
                    connectionBuilder.ConnectionString)
                .Options;

        return new TenantDbContext(
            options);
    }
}