using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class ArtifactDefinitionTenantModelTests
{
    [Fact]
    public void DefinitionKey_IsUniqueWithinTenant()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(ArtifactDefinition))!;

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
                                ArtifactDefinition.Key)
                        }));
    }

    [Fact]
    public void VersionNumber_IsUniqueWithinDefinition()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(ArtifactDefinitionVersion))!;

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
                                ArtifactDefinitionVersion
                                    .ArtifactDefinitionId),

                            nameof(
                                ArtifactDefinitionVersion
                                    .VersionNumber)
                        }));
    }

    [Fact]
    public void AssessmentRequirement_IsUniquePerDefinition()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(AssessmentArtifactRequirement))!;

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
                                AssessmentArtifactRequirement
                                    .AssessmentId),

                            nameof(
                                AssessmentArtifactRequirement
                                    .ArtifactDefinitionId)
                        }));
    }

    [Fact]
    public void FrameworkMappingIdentity_IsUnique()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ArtifactDefinitionFrameworkMapping))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties.Count ==
                    5);
    }

    [Fact]
    public void RelationshipIdentity_IsUnique()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ArtifactDefinitionRelationship))!;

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
                                ArtifactDefinitionRelationship
                                    .ArtifactDefinitionVersionId),

                            nameof(
                                ArtifactDefinitionRelationship
                                    .RelationshipType),

                            nameof(
                                ArtifactDefinitionRelationship
                                    .TargetId),

                            nameof(
                                ArtifactDefinitionRelationship
                                    .ReferenceMode),

                            nameof(
                                ArtifactDefinitionRelationship
                                    .TargetVersionId),

                            nameof(
                                ArtifactDefinitionRelationship
                                    .LogicalNodeId)
                        }));
    }


    [Fact]
    public void PublishedVersion_CannotBeModified()
    {
        using var db =
            CreateDbContext();

        var graph =
            CreateDefinitionGraph();

        db.Add(
            graph.Definition);

        db.Add(
            graph.Version);

        db.SaveChanges();

        graph.Version.Name =
            "Rewritten History";

        var exception =
            Assert.Throws<InvalidOperationException>(
                () =>
                    db.SaveChanges());

        Assert.Contains(
            "immutable",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PublishedDefinitionIdentity_CannotChange()
    {
        using var db =
            CreateDbContext();

        var graph =
            CreateDefinitionGraph();

        graph.Definition
            .CurrentPublishedVersionNumber =
                1;

        db.Add(
            graph.Definition);

        db.Add(
            graph.Version);

        db.SaveChanges();

        graph.Definition.Key =
            "changed.identity";

        var exception =
            Assert.Throws<InvalidOperationException>(
                () =>
                    db.SaveChanges());

        Assert.Contains(
            "identity",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AssessmentRequirement_CannotBeRetargeted()
    {
        using var db =
            CreateDbContext();

        var graph =
            CreateDefinitionGraph();

        var assessment =
            new Assessment
            {
                Name =
                    "Assessment",

                Framework =
                    "CMMC",

                Level =
                    "2",

                Revision =
                    "2",

                AssessmentType =
                    "Self",

                Status =
                    "In Progress"
            };

        var requirement =
            new AssessmentArtifactRequirement
            {
                AssessmentId =
                    assessment.Id,

                ArtifactDefinitionId =
                    graph.Definition.Id,

                ArtifactDefinitionVersionId =
                    graph.Version.Id,

                DefinitionKey =
                    graph.Definition.Key,

                Name =
                    graph.Version.Name,

                ArtifactType =
                    graph.Version.ArtifactType,

                RequirementLevel =
                    graph.Version.RequirementLevel,

                CollectionMethod =
                    graph.Version.CollectionMethod,

                ExpectedEvidenceMetadataJson =
                    "{}"
            };

        db.Add(
            graph.Definition);

        db.Add(
            graph.Version);

        db.Add(
            assessment);

        db.Add(
            requirement);

        db.SaveChanges();

        requirement.AssessmentId =
            Guid.NewGuid();

        var exception =
            Assert.Throws<InvalidOperationException>(
                () =>
                    db.SaveChanges());

        Assert.Contains(
            "cannot be moved",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    private static DefinitionGraph
        CreateDefinitionGraph()
    {
        var definition =
            new ArtifactDefinition
            {
                Key =
                    "identity.conditional_access",

                SourceType =
                    "Customer",

                SourceOrganizationId =
                    Guid.NewGuid(),

                Status =
                    "Draft"
            };

        var version =
            new ArtifactDefinitionVersion
            {
                ArtifactDefinitionId =
                    definition.Id,

                VersionNumber =
                    1,

                Name =
                    "Conditional Access Configuration",

                ArtifactType =
                    "identity.conditional_access",

                RequirementLevel =
                    "Required",

                CollectionMethod =
                    "Manual",

                ExpectedEvidenceMetadataJson =
                    "{}",

                Fingerprint =
                    new string(
                        'a',
                        64)
            };

        return
            new DefinitionGraph(
                definition,
                version);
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

    private sealed record DefinitionGraph(
        ArtifactDefinition Definition,
        ArtifactDefinitionVersion Version);
}