using Arty.Api.Data.Tenant.Assessments;
using Microsoft.EntityFrameworkCore;
using Arty.Api.Data.Tenant;

namespace Arty.Api.Tests.Assessments;

public sealed class AssessmentQaTenantServiceTests
{
    [Fact]
    public async Task MissingReview_ReturnsNull()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        await using var db =
            new TenantDbContext(options);

        var service =
            new AssessmentQaTenantService(db);

        var result =
            await service.GetAsync(
                Guid.NewGuid(),
                CancellationToken.None);

        Assert.Null(result);
    }
}
