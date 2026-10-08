using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtimationAssessmentCollectionSession> ArtimationAssessmentCollectionSessions => Set<ArtimationAssessmentCollectionSession>();
    public DbSet<ArtimationAssessmentCollectionSessionItem> ArtimationAssessmentCollectionSessionItems => Set<ArtimationAssessmentCollectionSessionItem>();
}