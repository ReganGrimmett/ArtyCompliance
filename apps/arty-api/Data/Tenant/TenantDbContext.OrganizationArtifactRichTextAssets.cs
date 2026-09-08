using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<
        OrganizationArtifactRichTextAsset>
        OrganizationArtifactRichTextAssets =>
            Set<
                OrganizationArtifactRichTextAsset>();

    public DbSet<
        OrganizationArtifactRichTextAssetPart>
        OrganizationArtifactRichTextAssetParts =>
            Set<
                OrganizationArtifactRichTextAssetPart>();
}
