using Arty.Api.Data.Tenant.Documents;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<AssessmentDocumentCapture>
        AssessmentDocumentCaptures =>
            Set<AssessmentDocumentCapture>();

    public DbSet<AssessmentDocumentCaptureItem>
        AssessmentDocumentCaptureItems =>
            Set<AssessmentDocumentCaptureItem>();
}