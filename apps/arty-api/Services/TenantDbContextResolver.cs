using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Services.Authority;
using Arty.Api.Services.Secrets;
using Arty.Application.ProviderOperations;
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

    private readonly ISecretReferenceResolver
        _secretResolver;

    public TenantDbContextResolver(
        ArtyDbContext controlPlaneDb,
        IConfiguration configuration,
        ICurrentSecurityContext securityContext,
        ISecretReferenceResolver? secretResolver = null)
    {
        _configuration =
            configuration;

        _securityContext =
            securityContext;

        _authorityResolver =
            new OrganizationDataAuthorityResolver(
                controlPlaneDb);

        _secretResolver =
            secretResolver ??
            new EnvironmentSecretReferenceResolver();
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

        var authority =
            await _authorityResolver.ResolveAsync(
                organizationId,
                cancellationToken);

        var connectionString =
            await ResolveConnectionStringAsync(
                authority,
                cancellationToken);

        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseNpgsql(
                    connectionString)
                .Options;

        return new TenantDbContext(
            options);
    }

    /*
     * STEP238IGA_TRUSTED_TENANT_MAINTENANCE_BOUNDARY
     *
     * This path is internal to Arty.Api and is intentionally not
     * exposed through HTTP. It exists for controlled startup
     * maintenance commands that must operate before a request
     * security context exists.
     *
     * Physical database selection still comes exclusively from
     * the canonical Organization data-authority resolver.
     */
    internal async Task<TenantDbContext>
        CreateForTrustedMaintenanceAsync(
            Guid organizationId,
            CancellationToken cancellationToken = default)
    {
        if (organizationId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "A valid Organization is required for trusted tenant maintenance.");
        }

        var authority =
            await _authorityResolver.ResolveExistingAsync(
                organizationId,
                cancellationToken);

        var connectionString =
            await ResolveConnectionStringAsync(
                authority,
                cancellationToken);

        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseNpgsql(
                    connectionString)
                .Options;

        return new TenantDbContext(
            options);
    }

    private async Task<string>
        ResolveConnectionStringAsync(
            ResolvedOrganizationDataAuthority authority,
            CancellationToken cancellationToken)
    {
        if (
            string.Equals(
                authority.HostingModel,
                OrganizationDataHostingModels.Hosted,
                StringComparison.Ordinal) &&
            string.IsNullOrWhiteSpace(
                authority.DatabaseCredentialReference))
        {
            var controlPlaneConnection =
                _configuration.GetConnectionString(
                    "DefaultConnection")
                ?? throw new InvalidOperationException(
                    "DefaultConnection is not configured.");

            var hostedBuilder =
                new NpgsqlConnectionStringBuilder(
                    controlPlaneConnection)
                {
                    Host =
                        authority.ServerHost,

                    Database =
                        authority.DatabaseName
                };

            return hostedBuilder.ConnectionString;
        }

        if (
            string.IsNullOrWhiteSpace(
                authority.DatabaseCredentialReference))
        {
            throw new InvalidOperationException(
                "The authoritative external Organization data instance has no database credential reference.");
        }

        string secret;

        try
        {
            secret =
                await _secretResolver.ResolveAsync(
                    authority.DatabaseCredentialReference,
                    cancellationToken);
        }
        catch (
            SecretReferenceResolutionException)
        {
            throw new InvalidOperationException(
                "The authoritative Organization database credential could not be resolved.");
        }

        NpgsqlConnectionStringBuilder builder;

        try
        {
            builder =
                new NpgsqlConnectionStringBuilder(
                    secret);
        }
        catch
        {
            throw new InvalidOperationException(
                "The authoritative Organization database credential is invalid.");
        }

        if (
            string.IsNullOrWhiteSpace(
                builder.Host) ||
            string.IsNullOrWhiteSpace(
                builder.Database) ||
            !string.Equals(
                builder.Host,
                authority.ServerHost,
                StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(
                builder.Database,
                authority.DatabaseName,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The authoritative Organization database credential does not match the registered data instance.");
        }

        return builder.ConnectionString;
    }
}