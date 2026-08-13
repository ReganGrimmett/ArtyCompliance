using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Frameworks;

public sealed class FrameworkTenantModelTests
{
    [Fact]
    public void FrameworkCode_IsUnique()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(FrameworkDefinition))!;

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
                                FrameworkDefinition.Code)
                        }));
    }

    [Fact]
    public void FrameworkVersionLabel_IsUniqueWithinFramework()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(FrameworkVersion))!;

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
                                FrameworkVersion.FrameworkId),

                            nameof(
                                FrameworkVersion.VersionLabel)
                        }));
    }

    [Fact]
    public void FrameworkNodeKey_IsUniqueWithinVersion()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(FrameworkNode))!;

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
                                FrameworkNode.FrameworkVersionId),

                            nameof(
                                FrameworkNode.Key)
                        }));
    }

    [Fact]
    public void FrameworkVersion_UsesConcurrencyToken()
    {
        using var db =
            CreateDbContext();

        var property =
            db.Model
                .FindEntityType(
                    typeof(FrameworkVersion))!
                .FindProperty(
                    nameof(
                        FrameworkVersion.ConcurrencyToken));

        Assert.NotNull(property);

        Assert.True(
            property!.IsConcurrencyToken);
    }

    [Fact]
    public void FrameworkDefinition_UsesConcurrencyToken()
    {
        using var db =
            CreateDbContext();

        var property =
            db.Model
                .FindEntityType(
                    typeof(FrameworkDefinition))!
                .FindProperty(
                    nameof(
                        FrameworkDefinition.ConcurrencyToken));

        Assert.NotNull(property);

        Assert.True(
            property!.IsConcurrencyToken);
    }

    [Fact]
    public void AssessmentFrameworkNode_IsUniquePerAssessmentAndNode()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(AssessmentFrameworkNode))!;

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
                                AssessmentFrameworkNode.AssessmentId),

                            nameof(
                                AssessmentFrameworkNode.FrameworkNodeId)
                        }));
    }

    [Fact]
    public void PublishedFrameworkRelationships_DoNotCascadeDelete()
    {
        using var db =
            CreateDbContext();

        var versionEntity =
            db.Model.FindEntityType(
                typeof(FrameworkVersion))!;

        var frameworkForeignKey =
            Assert.Single(
                versionEntity.GetForeignKeys(),
                x =>
                    x.PrincipalEntityType.ClrType ==
                    typeof(FrameworkDefinition));

        Assert.Equal(
            DeleteBehavior.Restrict,
            frameworkForeignKey.DeleteBehavior);
    }

    [Fact]
    public void WorkflowState_IsRequired()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(AssessmentFrameworkNode))!;

        var workflowState =
            entity.FindProperty(
                nameof(
                    AssessmentFrameworkNode
                        .WorkflowState));

        var determination =
            entity.FindProperty(
                nameof(
                    AssessmentFrameworkNode
                        .Determination));

        Assert.NotNull(
            workflowState);

        Assert.False(
            workflowState!.IsNullable);

        Assert.NotNull(
            determination);

        Assert.True(
            determination!.IsNullable);
    }
    [Fact]
    public void LogicalNodeIdentity_IsUniqueWithinVersion()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(FrameworkNode))!;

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
                                FrameworkNode
                                    .FrameworkVersionId),

                            nameof(
                                FrameworkNode
                                    .LogicalNodeId)
                        }));
    }

    [Fact]
    public void AssessmentLogicalNodeIdentity_IsUnique()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(AssessmentFrameworkNode))!;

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
                                AssessmentFrameworkNode
                                    .AssessmentId),

                            nameof(
                                AssessmentFrameworkNode
                                    .LogicalNodeId)
                        }));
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