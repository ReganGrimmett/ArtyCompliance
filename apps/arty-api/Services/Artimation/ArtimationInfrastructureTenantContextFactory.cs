using Arty.Api.Data.Tenant;

namespace Arty.Api.Services.Artimation;

public interface IArtimationInfrastructureTenantContextFactory
{
    Task<TenantDbContext> CreateAsync(Guid targetOrganizationId, CancellationToken cancellationToken);
}

public sealed class ArtimationInfrastructureTenantContextFactory(TenantDbContextResolver resolver)
    : IArtimationInfrastructureTenantContextFactory
{
    public Task<TenantDbContext> CreateAsync(Guid targetOrganizationId, CancellationToken cancellationToken) =>
        resolver.CreateAsync(targetOrganizationId, cancellationToken);
}