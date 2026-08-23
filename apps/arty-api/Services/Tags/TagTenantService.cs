using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Tags;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Tags;

public sealed class TagTenantService
{
    private readonly TenantDbContextResolver _resolver;

    public TagTenantService(
        TenantDbContextResolver resolver)
    {
        _resolver = resolver;
    }

    public async Task<List<TenantTag>> GetAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        await using var db =
            await _resolver.CreateAsync(
                organizationId,
                cancellationToken);

        return await db.TenantTags
            .AsNoTracking()
            .Where(
                x => x.IsActive)
            .OrderBy(
                x => x.Name)
            .ToListAsync(
                cancellationToken);
    }
}
