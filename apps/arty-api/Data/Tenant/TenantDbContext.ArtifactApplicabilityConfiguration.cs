using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtifactApplicabilityDefinition>
        ArtifactApplicabilityDefinitions =>
            Set<ArtifactApplicabilityDefinition>();

    public DbSet<ArtifactApplicabilityValue>
        ArtifactApplicabilityValues =>
            Set<ArtifactApplicabilityValue>();

    public DbSet<ArtifactApplicabilityConfigurationAuditEvent>
        ArtifactApplicabilityConfigurationAuditEvents =>
            Set<ArtifactApplicabilityConfigurationAuditEvent>();
    public DbSet<OrganizationArtifactApplicabilitySelection>
        OrganizationArtifactApplicabilitySelections =>
            Set<OrganizationArtifactApplicabilitySelection>();
}
