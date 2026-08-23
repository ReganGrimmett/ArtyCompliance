using Microsoft.EntityFrameworkCore;
using Arty.Api.Data.Tenant.Entities;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<AssessmentQaReview> AssessmentQaReviews =>
        Set<AssessmentQaReview>();

    public DbSet<AssessmentQaComment> AssessmentQaComments =>
        Set<AssessmentQaComment>();

    public DbSet<AssessmentQaFlag> AssessmentQaFlags =>
        Set<AssessmentQaFlag>();

    public DbSet<AssessmentQaUpdateRequest> AssessmentQaUpdateRequests =>
        Set<AssessmentQaUpdateRequest>();

    public DbSet<AssessmentQaHistory> AssessmentQaHistory =>
        Set<AssessmentQaHistory>();
}

