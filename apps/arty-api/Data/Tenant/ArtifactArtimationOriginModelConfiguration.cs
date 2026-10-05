using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;
internal static class ArtifactArtimationOriginModelConfiguration
{
    internal static void ConfigureArtifactArtimationOrigins(this ModelBuilder builder)
    {
        builder.Entity<ArtifactArtimationOrigin>(entity =>
        {
            entity.ToTable("artifact_artimation_origins", table => table.HasCheckConstraint("ck_artifact_artimation_origin_identity",
                "\"ArtifactDefinitionId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"ArtifactId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"TargetOrganizationId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"CreatedByUserId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"ActorOrganizationId\" = \"TargetOrganizationId\""));
            entity.HasKey(x => x.ArtifactDefinitionId);
            entity.HasIndex(x => new { x.TargetOrganizationId, x.ArtifactId });
            entity.HasOne<Artifact>().WithMany().HasForeignKey(x => x.ArtifactId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtifactDefinition>().WithMany().HasForeignKey(x => x.ArtifactDefinitionId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}