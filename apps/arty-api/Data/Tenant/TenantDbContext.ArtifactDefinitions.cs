using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtifactDefinition>
        ArtifactDefinitions =>
            Set<ArtifactDefinition>();

    public DbSet<ArtifactDefinitionVersion>
        ArtifactDefinitionVersions =>
            Set<ArtifactDefinitionVersion>();

    public DbSet<ArtifactDefinitionFrameworkMapping>
        ArtifactDefinitionFrameworkMappings =>
            Set<ArtifactDefinitionFrameworkMapping>();

    public DbSet<ArtifactDefinitionRelationship>
        ArtifactDefinitionRelationships =>
            Set<ArtifactDefinitionRelationship>();

    public DbSet<AssessmentArtifactRequirement>
        AssessmentArtifactRequirements =>
            Set<AssessmentArtifactRequirement>();
}