using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Frameworks;

public sealed class
    BuiltInCmmcFrameworkSynchronizationVerifierTests
{
    [Fact]
    public async Task Verify_AcceptsObjectiveCompleteLevel2Baseline()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await BuiltInCmmcFrameworkSynchronizer
            .SynchronizeAsync(
                db,
                organizationId);

        await BuiltInCmmcFrameworkSynchronizationVerifier
            .VerifyAsync(
                db,
                organizationId);
    }

    [Fact]
    public async Task Verify_RejectsCurrentLevel2VersionWithoutObjectives()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await BuiltInCmmcFrameworkSynchronizer
            .SynchronizeAsync(
                db,
                organizationId);

        var level2 =
            await db.Frameworks
                .SingleAsync(
                    x =>
                        x.Code ==
                        "CMMC-L2-R2");

        Assert.True(
            level2
                .CurrentPublishedVersionId
                .HasValue);

        var currentVersionId =
            level2
                .CurrentPublishedVersionId
                .Value;

        var objectiveNodes =
            await db.FrameworkNodes
                .Where(
                    x =>
                        x.FrameworkVersionId ==
                            currentVersionId &&
                        x.CanonicalType ==
                            FrameworkNodeTypes.Objective)
                .ToArrayAsync();

        Assert.Equal(
            320,
            objectiveNodes.Length);

        db.FrameworkNodes.RemoveRange(
            objectiveNodes);

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                () =>
                    BuiltInCmmcFrameworkSynchronizationVerifier
                        .VerifyAsync(
                            db,
                            organizationId));

        Assert.Contains(
            "CMMC-L2-R2",
            exception.Message,
            StringComparison.Ordinal);

        Assert.Contains(
            "0/320 objectives",
            exception.Message,
            StringComparison.Ordinal);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        return new TenantDbContext(
            options);
    }
}
