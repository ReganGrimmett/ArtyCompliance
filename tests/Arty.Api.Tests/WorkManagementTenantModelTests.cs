using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.WorkManagement;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.WorkManagement;

public sealed class WorkManagementTenantModelTests
{
    [Fact]
    public void ResourceRoleKey_IsUnique()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(ResourceRoleDefinition))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(x => x.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                ResourceRoleDefinition
                                    .RoleKey)
                        }));
    }

    [Fact]
    public void WorkItemKey_IsUniqueWithinAssessmentScope()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(AssessmentWorkItem))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(x => x.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                AssessmentWorkItem
                                    .AssessmentId),

                            nameof(
                                AssessmentWorkItem
                                    .WorkItemKey)
                        }));
    }

    [Fact]
    public void WorkItemHistory_IsBoundToWorkItem()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    AssessmentWorkItemHistory))!;

        Assert.Contains(
            entity.GetForeignKeys(),
            key =>
                key.Properties.Any(
                    property =>
                        property.Name ==
                        nameof(
                            AssessmentWorkItemHistory
                                .WorkItemId)));
    }

    private static TenantDbContext
        CreateDbContext()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new TenantDbContext(
            options);
    }
}