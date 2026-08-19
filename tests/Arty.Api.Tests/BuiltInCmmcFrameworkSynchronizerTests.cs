using System.Reflection;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Frameworks;

public sealed class BuiltInCmmcFrameworkSynchronizerTests
{
    [Fact]
    public async Task Synchronize_CreatesCurrentObjectiveCompleteBaselines()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        Assert.Equal(
            3,
            await BuiltInCmmcFrameworkSynchronizer
                .SynchronizeAsync(
                    db,
                    organizationId));

        var frameworks =
            await LoadFrameworksAsync(
                db);

        Assert.Equal(
            3,
            frameworks.Count);

        Assert.All(
            frameworks,
            framework =>
            {
                Assert.Equal(
                    FrameworkLayers.Authoritative,
                    framework.Layer);

                Assert.Equal(
                    organizationId,
                    framework.OriginOrganizationId);

                var version =
                    Assert.Single(
                        framework.Versions);

                Assert.Equal(
                    BuiltInCmmcFrameworkCatalog
                        .ObjectiveBaselineVersionLabel,
                    version.VersionLabel);

                Assert.Equal(
                    FrameworkVersionStatuses.Published,
                    version.Status);

                Assert.Equal(
                    version.Id,
                    framework.CurrentPublishedVersionId);
            });

        var level1Version =
            CurrentVersion(
                frameworks,
                "CMMC-L1");

        Assert.Equal(
            15,
            level1Version.Nodes.Count(
                x =>
                    x.CanonicalType ==
                    FrameworkNodeTypes.Requirement));

        Assert.All(
            level1Version.Nodes.Where(
                x =>
                    x.CanonicalType ==
                    FrameworkNodeTypes.Requirement),
            AssertRollupRequirement);

        Assert.Contains(
            level1Version.Nodes,
            x =>
                x.CanonicalType ==
                FrameworkNodeTypes.Objective);

        var level2Version =
            CurrentVersion(
                frameworks,
                "CMMC-L2-R2");

        Assert.Equal(
            110,
            level2Version.Nodes.Count(
                x =>
                    x.CanonicalType ==
                    FrameworkNodeTypes.Requirement));

        Assert.Equal(
            320,
            level2Version.Nodes.Count(
                x =>
                    x.CanonicalType ==
                    FrameworkNodeTypes.Objective));

        Assert.Equal(
            320,
            level2Version.Nodes.Count(
                x =>
                    x.CanonicalType ==
                        FrameworkNodeTypes.Objective &&
                    x.IsAssessable));

        Assert.Equal(
            0,
            level2Version.Nodes.Count(
                x =>
                    x.CanonicalType ==
                        FrameworkNodeTypes.Objective &&
                    x.IsScoreBearing));

        Assert.All(
            level2Version.Nodes.Where(
                x =>
                    x.CanonicalType ==
                    FrameworkNodeTypes.Requirement),
            AssertRollupRequirement);

        Assert.Equal(
            110,
            level2Version
                .ScoringProfile!
                .Rules
                .Count);

        Assert.All(
            level2Version
                .ScoringProfile!
                .Rules,
            rule =>
            {
                var node =
                    Assert.Single(
                        level2Version.Nodes,
                        x =>
                            x.Id ==
                            rule.FrameworkNodeId);

                Assert.Equal(
                    FrameworkNodeTypes.Requirement,
                    node.CanonicalType);
            });

        var level3Version =
            CurrentVersion(
                frameworks,
                "CMMC-L3-R2");

        Assert.Equal(
            134,
            level3Version.Nodes.Count(
                x =>
                    x.CanonicalType ==
                    FrameworkNodeTypes.Requirement));

        Assert.Equal(
            421,
            level3Version.Nodes.Count(
                x =>
                    x.CanonicalType ==
                    FrameworkNodeTypes.Objective));

        Assert.Equal(
            24,
            level3Version
                .ScoringProfile!
                .Rules
                .Count);
    }

    [Fact]
    public async Task Synchronize_IsIdempotentForCurrentRelease()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        Assert.Equal(
            3,
            await BuiltInCmmcFrameworkSynchronizer
                .SynchronizeAsync(
                    db,
                    organizationId));

        Assert.Equal(
            0,
            await BuiltInCmmcFrameworkSynchronizer
                .SynchronizeAsync(
                    db,
                    organizationId));

        Assert.Equal(
            3,
            await db.Frameworks
                .CountAsync());

        Assert.Equal(
            3,
            await db.FrameworkVersions
                .CountAsync());
    }

    [Fact]
    public async Task Synchronize_UpgradesLegacyReleaseWithoutRewritingIt()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var catalog =
            BuiltInCmmcFrameworkCatalog
                .Current;

        foreach (var specification in catalog.Frameworks)
        {
            db.Frameworks.Add(
                BuildLegacyFramework(
                    specification,
                    organizationId));
        }

        await db.SaveChangesAsync();

        
        db.ChangeTracker.Clear();
var legacyVersionsBefore =
            await db.FrameworkVersions
                .AsNoTracking()
                .OrderBy(x => x.Id)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.VersionLabel,
                            x.ConcurrencyToken
                        })
                .ToArrayAsync();

        Assert.Equal(
            3,
            await BuiltInCmmcFrameworkSynchronizer
                .SynchronizeAsync(
                    db,
                    organizationId));

        var frameworks =
            await LoadFrameworksAsync(
                db);

        Assert.All(
            frameworks,
            framework =>
            {
                Assert.Equal(
                    2,
                    framework.Versions.Count);

                Assert.Contains(
                    framework.Versions,
                    x =>
                        x.VersionLabel ==
                        "32 CFR Part 170");

                var current =
                    Assert.Single(
                        framework.Versions,
                        x =>
                            x.VersionLabel ==
                            BuiltInCmmcFrameworkCatalog
                                .ObjectiveBaselineVersionLabel);

                Assert.Equal(
                    current.Id,
                    framework.CurrentPublishedVersionId);
            });

        var legacyVersionsAfter =
            await db.FrameworkVersions
                .AsNoTracking()
                .Where(
                    x =>
                        x.VersionLabel ==
                        "32 CFR Part 170")
                .OrderBy(x => x.Id)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.VersionLabel,
                            x.ConcurrencyToken
                        })
                .ToArrayAsync();

        Assert.Equal(
            legacyVersionsBefore,
            legacyVersionsAfter);

        Assert.Equal(
            0,
            await BuiltInCmmcFrameworkSynchronizer
                .SynchronizeAsync(
                    db,
                    organizationId));
    }

    [Fact]
    public async Task Synchronize_AllowsLegacyGuidanceDifferenceWithoutRewritingHistory()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var specification =
            Assert.Single(
                BuiltInCmmcFrameworkCatalog
                    .Current
                    .Frameworks,
                x =>
                    x.Code ==
                    "CMMC-L2-R2");

        var framework =
            BuildLegacyFramework(
                specification,
                organizationId);

        var legacyVersion =
            Assert.Single(
                framework.Versions);

        var requirement =
            Assert.Single(
                legacyVersion.Nodes,
                x =>
                    x.Code ==
                    "AC.L2-3.1.11");

        requirement.Guidance =
            "Historical legacy guidance retained exactly as stored.";

        db.Frameworks.Add(
            framework);

        await db.SaveChangesAsync();

        var legacyVersionId =
            legacyVersion.Id;

        var historicalGuidance =
            requirement.Guidance;

        Assert.Equal(
            3,
            await BuiltInCmmcFrameworkSynchronizer
                .SynchronizeAsync(
                    db,
                    organizationId));

        db.ChangeTracker.Clear();

        var persistedLegacyRequirement =
            await db.FrameworkNodes
                .AsNoTracking()
                .SingleAsync(
                    x =>
                        x.FrameworkVersionId ==
                            legacyVersionId &&
                        x.Code ==
                            "AC.L2-3.1.11");

        Assert.Equal(
            historicalGuidance,
            persistedLegacyRequirement.Guidance);

        var persistedFramework =
            await db.Frameworks
                .AsNoTracking()
                .SingleAsync(
                    x =>
                        x.Code ==
                        "CMMC-L2-R2");

        Assert.NotEqual(
            legacyVersionId,
            persistedFramework
                .CurrentPublishedVersionId);
    }

    [Fact]
    public async Task Synchronize_FailsClosedOnCurrentGuidanceDrift()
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
                .Include(x => x.Versions)
                    .ThenInclude(x => x.Nodes)
                .SingleAsync(
                    x =>
                        x.Code ==
                        "CMMC-L2-R2");

        var currentVersion =
            Assert.Single(
                level2.Versions,
                x =>
                    x.Id ==
                    level2.CurrentPublishedVersionId);

        var requirement =
            Assert.Single(
                currentVersion.Nodes,
                x =>
                    x.Code ==
                    "AC.L2-3.1.11");

        requirement.Guidance =
            "Tampered current guidance";

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                () =>
                    BuiltInCmmcFrameworkSynchronizer
                        .SynchronizeAsync(
                            db,
                            organizationId));

        Assert.Contains(
            "Guidance",
            exception.Message,
            StringComparison.Ordinal);

        Assert.Contains(
            "AC.L2-3.1.11",
            exception.Message,
            StringComparison.Ordinal);
    }
    [Fact]
    public async Task Synchronize_FailsClosedOnCurrentBaselineDrift()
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

        level2.Name =
            "Tampered baseline";

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                () =>
                    BuiltInCmmcFrameworkSynchronizer
                        .SynchronizeAsync(
                            db,
                            organizationId));

        Assert.Contains(
            "drift",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "CMMC-L2-R2",
            exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Synchronize_FailsClosedOnLegacyVersionDrift()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var specification =
            Assert.Single(
                BuiltInCmmcFrameworkCatalog
                    .Current
                    .Frameworks,
                x =>
                    x.Code ==
                    "CMMC-L2-R2");

        var framework =
            BuildLegacyFramework(
                specification,
                organizationId);

        db.Frameworks.Add(
            framework);

        await db.SaveChangesAsync();

        var legacyVersion =
            await db.FrameworkVersions
                .Include(x => x.Nodes)
                .SingleAsync(
                    x =>
                        x.FrameworkId ==
                            framework.Id);

        var requirement =
            Assert.Single(
                legacyVersion.Nodes,
                x =>
                    x.Code ==
                    "AC.L2-3.1.1");

        requirement.Title =
            "Tampered historical requirement";

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                () =>
                    BuiltInCmmcFrameworkSynchronizer
                        .SynchronizeAsync(
                            db,
                            organizationId));

        Assert.Contains(
            "drift",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
        Assert.Contains(
            "Title",
            exception.Message,
            StringComparison.Ordinal);
    }

    private static void AssertRollupRequirement(
        FrameworkNode node)
    {
        Assert.False(
            node.IsAssessable);

        Assert.True(
            node.RollupFromChildren);

        Assert.False(
            node.AllowNotApplicable);

        Assert.False(
            node.InheritanceAllowed);
    }

    private static FrameworkVersion CurrentVersion(
        IReadOnlyList<FrameworkDefinition> frameworks,
        string code)
    {
        var framework =
            Assert.Single(
                frameworks,
                x =>
                    x.Code ==
                    code);

        return Assert.Single(
            framework.Versions,
            x =>
                x.Id ==
                framework.CurrentPublishedVersionId);
    }

    private static FrameworkDefinition
        BuildLegacyFramework(
            CmmcBaselineFramework specification,
            Guid organizationId)
    {
        var method =
            typeof(
                BuiltInCmmcFrameworkSynchronizer)
                .GetMethod(
                    "BuildLegacyFramework",
                    BindingFlags.NonPublic |
                    BindingFlags.Static)
            ?? throw new InvalidOperationException(
                "Legacy CMMC framework factory was not found.");

        return (
            FrameworkDefinition?
        )method.Invoke(
            null,
            new object[]
            {
                specification,
                organizationId
            })
            ?? throw new InvalidOperationException(
                "Legacy CMMC framework factory returned null.");
    }

    private static async Task<List<FrameworkDefinition>>
        LoadFrameworksAsync(
            TenantDbContext db) =>
        await db.Frameworks
            .AsNoTracking()
            .Include(x => x.Versions)
                .ThenInclude(x => x.Nodes)
            .Include(x => x.Versions)
                .ThenInclude(x => x.ScoringProfile)
                .ThenInclude(x => x!.Rules)
            .OrderBy(x => x.Code)
            .ToListAsync();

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
