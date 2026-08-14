using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<TechnologyDefinition>
        TechnologyDefinitions =>
            Set<TechnologyDefinition>();

    public DbSet<TechnologyDefinitionVersion>
        TechnologyDefinitionVersions =>
            Set<TechnologyDefinitionVersion>();

    public DbSet<TechnologyTaxonomyValue>
        TechnologyTaxonomyValues =>
            Set<TechnologyTaxonomyValue>();

    public DbSet<AssessmentTechnology>
        AssessmentTechnologies =>
            Set<AssessmentTechnology>();

    public DbSet<TechnologyMapping>
        TechnologyMappings =>
            Set<TechnologyMapping>();

    public DbSet<TechnologyServiceOffering>
        TechnologyServiceOfferings =>
            Set<TechnologyServiceOffering>();

    public DbSet<TechnologyConnectorCapability>
        TechnologyConnectorCapabilities =>
            Set<TechnologyConnectorCapability>();

    public DbSet<TechnologyRegistryAuditEvent>
        TechnologyRegistryAuditEvents =>
            Set<TechnologyRegistryAuditEvent>();
}