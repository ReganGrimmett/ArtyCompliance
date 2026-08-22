using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Productivity;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Step180;

public sealed class
    Step180PersistenceContractTests
{
    [Fact]
    public void Step180_entities_are_registered()
    {
        using var db =
            CreateDbContext();

        Assert.NotNull(
            db.Model.FindEntityType(
                typeof(TenantSavedView)));

        Assert.NotNull(
            db.Model.FindEntityType(
                typeof(TenantPinnedItem)));

        Assert.NotNull(
            db.Model.FindEntityType(
                typeof(TenantRecentItem)));

        Assert.NotNull(
            db.Model.FindEntityType(
                typeof(TenantNotification)));

        Assert.NotNull(
            db.Model.FindEntityType(
                typeof(TenantReportExport)));
    }

    [Fact]
    public void Saved_view_identity_is_unique()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(TenantSavedView))!;

        Assert.Contains(
            entity.GetIndexes(),
            x =>
                x.IsUnique &&
                x.Properties
                    .Select(p => p.Name)
                    .SequenceEqual(
                        new[]
                        {
                            "TargetOrganizationId",
                            "UserId",
                            "ScopeKey",
                            "ModuleKey",
                            "Name"
                        }));
    }

    [Fact]
    public void Notification_dedupe_identity_is_unique()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(TenantNotification))!;

        Assert.Contains(
            entity.GetIndexes(),
            x =>
                x.IsUnique &&
                x.Properties
                    .Select(p => p.Name)
                    .SequenceEqual(
                        new[]
                        {
                            "TargetOrganizationId",
                            "RecipientUserId",
                            "DedupeKey"
                        }));
    }

    [Fact]
    public void Pin_identity_is_unique_per_user_scope()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(TenantPinnedItem))!;

        Assert.Contains(
            entity.GetIndexes(),
            x =>
                x.IsUnique &&
                x.Properties
                    .Select(p => p.Name)
                    .Contains(
                        "ReferenceKey"));
    }

    [Fact]
    public void Recent_identity_is_unique_per_user_scope()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(TenantRecentItem))!;

        Assert.Contains(
            entity.GetIndexes(),
            x =>
                x.IsUnique &&
                x.Properties
                    .Select(p => p.Name)
                    .Contains(
                        "ReferenceKey"));
    }

    [Fact]
    public void Report_export_has_no_mutable_concurrency_token()
    {
        Assert.Null(
            typeof(TenantReportExport)
                .GetProperty(
                    "ConcurrencyToken"));
    }

    private static TenantDbContext
        CreateDbContext()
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