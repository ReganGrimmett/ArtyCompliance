using Microsoft.EntityFrameworkCore;
using Arty.Api.Data.Tenant.Reporting;
using Arty.Api.Services;

namespace Arty.Api.Data.Tenant.Services;

public sealed class AssessmentReportingService
{
    private readonly TenantDbContextResolver _resolver;

    public AssessmentReportingService(
        TenantDbContextResolver resolver)
    {
        _resolver = resolver;
    }

    public async Task<List<AssessmentPortfolioReadModel>>
        GetAssessmentPortfolioAsync(
            Guid organizationId,
            CancellationToken cancellationToken = default)
    {
        await using var db =
            await _resolver.CreateAsync(
                organizationId,
                cancellationToken);

        return await db.AssessmentPortfolioReadModels
            .Where(
                x =>
                    x.OrganizationId ==
                    organizationId)
            .ToListAsync(
                cancellationToken);
    }

    public async Task<List<EvidenceHealthReadModel>>
        GetEvidenceHealthAsync(
            Guid organizationId,
            CancellationToken cancellationToken = default)
    {
        await using var db =
            await _resolver.CreateAsync(
                organizationId,
                cancellationToken);

        return await db.EvidenceHealthReadModels
            .Where(
                x =>
                    x.OrganizationId ==
                    organizationId)
            .ToListAsync(
                cancellationToken);
    }
}



