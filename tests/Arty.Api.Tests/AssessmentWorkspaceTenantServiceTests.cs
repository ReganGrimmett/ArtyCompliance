using Arty.Api.Data.Tenant.Assessments;
using Microsoft.EntityFrameworkCore;
using Arty.Api.Data.Tenant;

namespace Arty.Api.Tests.Assessments;

public sealed class AssessmentWorkspaceTenantServiceTests
{
    [Fact]
    public async Task MissingAssessment_ReturnsNull()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        await using var db =
            new TenantDbContext(options);

        var service =
            new AssessmentWorkspaceTenantService(db);

        var result =
            await service.GetAsync(
                Guid.NewGuid(),
                CancellationToken.None);

        Assert.Null(result);
    }
}
