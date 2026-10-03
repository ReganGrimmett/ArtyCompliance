using Arty.Api.Services;
using Arty.Api.Services.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;

public interface IArtimationPublishedScriptRuntimeSourceResolver
{
    Task<ArtimationScriptPublishedSourceState>
        ResolveAsync(
            Guid ownerOrganizationId,
            Guid scriptDefinitionId,
            Guid scriptVersionId,
            CancellationToken cancellationToken = default);
}

public sealed class ArtimationPublishedScriptRuntimeSourceResolver
    : IArtimationPublishedScriptRuntimeSourceResolver
{
    private readonly TenantDbContextResolver
        _tenantResolver;

    private readonly IArtimationScriptContentProtector
        _protector;

    public ArtimationPublishedScriptRuntimeSourceResolver(
        TenantDbContextResolver tenantResolver,
        IArtimationScriptContentProtector protector)
    {
        _tenantResolver =
            tenantResolver ??
            throw new ArgumentNullException(
                nameof(tenantResolver));

        _protector =
            protector ??
            throw new ArgumentNullException(
                nameof(protector));
    }

    public async Task<ArtimationScriptPublishedSourceState>
        ResolveAsync(
            Guid ownerOrganizationId,
            Guid scriptDefinitionId,
            Guid scriptVersionId,
            CancellationToken cancellationToken = default)
    {
        await using var ownerDb =
            await _tenantResolver.CreateAsync(
                ownerOrganizationId,
                cancellationToken);

        var service =
            new ArtimationScriptTenantService(
                ownerDb,
                _protector);

        return await service
            .GetPublishedExecutionSourceAsync(
                ownerOrganizationId,
                scriptDefinitionId,
                scriptVersionId,
                cancellationToken);
    }
}