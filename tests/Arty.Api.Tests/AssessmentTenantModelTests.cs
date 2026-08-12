using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Assessments;

public sealed class AssessmentTenantModelTests
{
    [Fact]
    public void AssessmentConcurrencyToken_IsConfigured()
    {
        using var db =
            CreateDbContext();

        var property =
            db.Model
                .FindEntityType(
                    typeof(Assessment))!
                .FindProperty(
                    nameof(
                        Assessment
                            .ConcurrencyToken));

        Assert.NotNull(property);

        Assert.True(
            property!.IsConcurrencyToken);
    }

    [Fact]
    public void TeamMembership_IsUniquePerAssessmentAndUser()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    AssessmentTeamMember))!;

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
                                AssessmentTeamMember
                                    .AssessmentId),

                            nameof(
                                AssessmentTeamMember
                                    .UserId)
                        }));
    }

    [Fact]
    public void CustomFieldKey_IsUniquePerAssessment()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    AssessmentCustomField))!;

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
                                AssessmentCustomField
                                    .AssessmentId),

                            nameof(
                                AssessmentCustomField
                                    .Key)
                        }));
    }

    [Fact]
    public void RevisionVersion_IsUniquePerAssessment()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    AssessmentRevision))!;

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
                                AssessmentRevision
                                    .AssessmentId),

                            nameof(
                                AssessmentRevision
                                    .VersionNumber)
                        }));
    }

    [Fact]
    public void ArtifactAssessmentRelationship_RemainsRestrictDelete()
    {
        using var db =
            CreateDbContext();

        var artifact =
            db.Model.FindEntityType(
                typeof(Artifact))!;

        var foreignKey =
            Assert.Single(
                artifact.GetForeignKeys(),
                x =>
                    x.PrincipalEntityType
                        .ClrType ==
                    typeof(Assessment));

        Assert.Equal(
            DeleteBehavior.Restrict,
            foreignKey.DeleteBehavior);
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