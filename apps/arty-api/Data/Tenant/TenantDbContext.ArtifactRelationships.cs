using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<AssessmentArtifactRelationship>
        AssessmentArtifactRelationships =>
            Set<AssessmentArtifactRelationship>();

    public DbSet<ArtifactRelationshipReplacement>
        ArtifactRelationshipReplacements =>
            Set<ArtifactRelationshipReplacement>();
}