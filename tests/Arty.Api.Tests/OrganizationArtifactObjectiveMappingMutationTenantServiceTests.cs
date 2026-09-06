using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactObjectiveMappingMutationTenantServiceTests
{
    [Fact]
    public async Task
        AddObjectiveMappings_PersistsCanonicalMappingAuditsAndRotatesConcurrency()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var artifact =
            NewArtifact(
                target);

        var framework =
            await SeedFrameworkAsync(
                db);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var originalToken =
            artifact.ConcurrencyToken;

        var service =
            new OrganizationArtifactTenantService(
                db);

        var result =
            await service.AddObjectiveMappingsAsync(
                new(
                    target,
                    artifact.Id,
                    originalToken,
                    new[]
                    {
                        Mapping(
                            framework,
                            framework.FirstObjective,
                            "Initial rationale")
                    },
                    actor));

        Assert.NotEqual(
            originalToken,
            result.ConcurrencyToken);

        Assert.Equal(
            1,
            result.ObjectiveMappingCount);

        var mapping =
            Assert.Single(
                result.Mappings);

        Assert.Equal(
            framework.FirstObjective
                .LogicalNodeId,
            mapping.LogicalNodeId);

        Assert.Equal(
            framework.FirstObjective.Id,
            mapping.FrameworkNodeId);

        Assert.Equal(
            "Initial rationale",
            mapping.MappingRationale);

        Assert.NotEqual(
            default,
            mapping.CreatedAtUtc);

        Assert.Null(
            mapping.UpdatedAtUtc);

        var persisted =
            await db
                .OrganizationArtifactObjectiveMappings
                .SingleAsync();

        Assert.Equal(
            target,
            persisted.TargetOrganizationId);

        Assert.Equal(
            artifact.Id,
            persisted.ArtifactId);

        Assert.Equal(
            framework.FrameworkVersionId,
            persisted.FrameworkVersionId);

        var audit =
            Assert.Single(
                await db
                    .Set<
                        ArtifactEvidenceGovernanceAuditEvent>()
                    .Where(
                        value =>
                            value.ArtifactId ==
                                artifact.Id &&
                            value.EventType ==
                                "artifact.objective_mapping.added")
                    .ToArrayAsync());

        Assert.Contains(
            framework.FirstObjective
                .LogicalNodeId
                .ToString(),
            audit.DetailsJson,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task
        AddObjectiveMappings_RejectsDuplicateLogicalObjective()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var artifact =
            NewArtifact(
                target);

        var framework =
            await SeedFrameworkAsync(
                db);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var first =
            await service.AddObjectiveMappingsAsync(
                new(
                    target,
                    artifact.Id,
                    artifact.ConcurrencyToken,
                    new[]
                    {
                        Mapping(
                            framework,
                            framework.FirstObjective,
                            null)
                    },
                    actor));

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.AddObjectiveMappingsAsync(
                        new(
                            target,
                            artifact.Id,
                            first.ConcurrencyToken,
                            new[]
                            {
                                Mapping(
                                    framework,
                                    framework.FirstObjective,
                                    null)
                            },
                            actor)));

        Assert.Equal(
            "artifact.objective_mapping.duplicate",
            exception.Code);
    }

    [Fact]
    public async Task
        AddObjectiveMappings_RejectsFrameworkBoundaryChange()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var artifact =
            NewArtifact(
                target);

        var firstFramework =
            await SeedFrameworkAsync(
                db);

        var secondFramework =
            await SeedFrameworkAsync(
                db);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var first =
            await service.AddObjectiveMappingsAsync(
                new(
                    target,
                    artifact.Id,
                    artifact.ConcurrencyToken,
                    new[]
                    {
                        Mapping(
                            firstFramework,
                            firstFramework.FirstObjective,
                            null)
                    },
                    actor));

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.AddObjectiveMappingsAsync(
                        new(
                            target,
                            artifact.Id,
                            first.ConcurrencyToken,
                            new[]
                            {
                                Mapping(
                                    secondFramework,
                                    secondFramework.FirstObjective,
                                    null)
                            },
                            actor)));

        Assert.Equal(
            "artifact.objective_mapping.framework_boundary",
            exception.Code);
    }

    [Fact]
    public async Task
        UpdateRationale_UpdatesOnlyGovernedRationaleTimestampAndAudit()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var artifact =
            NewArtifact(
                target);

        var framework =
            await SeedFrameworkAsync(
                db);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var added =
            await service.AddObjectiveMappingsAsync(
                new(
                    target,
                    artifact.Id,
                    artifact.ConcurrencyToken,
                    new[]
                    {
                        Mapping(
                            framework,
                            framework.FirstObjective,
                            "Original")
                    },
                    actor));

        var original =
            Assert.Single(
                added.Mappings);

        var updated =
            await service
                .UpdateObjectiveMappingRationaleAsync(
                    new(
                        target,
                        artifact.Id,
                        original.MappingId,
                        added.ConcurrencyToken,
                        "Updated rationale",
                        actor));

        Assert.NotEqual(
            added.ConcurrencyToken,
            updated.ConcurrencyToken);

        var mapping =
            Assert.Single(
                updated.Mappings);

        Assert.Equal(
            original.MappingId,
            mapping.MappingId);

        Assert.Equal(
            original.LogicalNodeId,
            mapping.LogicalNodeId);

        Assert.Equal(
            "Updated rationale",
            mapping.MappingRationale);

        Assert.NotNull(
            mapping.UpdatedAtUtc);

        var audit =
            Assert.Single(
                await db
                    .Set<
                        ArtifactEvidenceGovernanceAuditEvent>()
                    .Where(
                        value =>
                            value.ArtifactId ==
                                artifact.Id &&
                            value.EventType ==
                                "artifact.objective_mapping.rationale_updated")
                    .ToArrayAsync());

        Assert.Contains(
            "Original",
            audit.DetailsJson,
            StringComparison.Ordinal);

        Assert.Contains(
            "Updated rationale",
            audit.DetailsJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task
        MappingMutation_RejectsStaleArtifactConcurrencyToken()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var artifact =
            NewArtifact(
                target);

        var framework =
            await SeedFrameworkAsync(
                db);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var staleToken =
            artifact.ConcurrencyToken;

        var service =
            new OrganizationArtifactTenantService(
                db);

        var added =
            await service.AddObjectiveMappingsAsync(
                new(
                    target,
                    artifact.Id,
                    staleToken,
                    new[]
                    {
                        Mapping(
                            framework,
                            framework.FirstObjective,
                            null)
                    },
                    actor));

        var mapping =
            Assert.Single(
                added.Mappings);

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.UpdateObjectiveMappingRationaleAsync(
                        new(
                            target,
                            artifact.Id,
                            mapping.MappingId,
                            staleToken,
                            "Stale update",
                            actor)));

        Assert.Equal(
            "artifact.objective_mapping.concurrency",
            exception.Code);
    }

    [Fact]
    public async Task
        RemoveObjectiveMapping_RemovesCurrentRelationshipAndAuditsHistoricalSnapshot()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var artifact =
            NewArtifact(
                target);

        var framework =
            await SeedFrameworkAsync(
                db);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var added =
            await service.AddObjectiveMappingsAsync(
                new(
                    target,
                    artifact.Id,
                    artifact.ConcurrencyToken,
                    new[]
                    {
                        Mapping(
                            framework,
                            framework.FirstObjective,
                            "Removal rationale")
                    },
                    actor));

        var mapping =
            Assert.Single(
                added.Mappings);

        var removed =
            await service.RemoveObjectiveMappingAsync(
                new(
                    target,
                    artifact.Id,
                    mapping.MappingId,
                    added.ConcurrencyToken,
                    actor));

        Assert.Equal(
            0,
            removed.ObjectiveMappingCount);

        Assert.Empty(
            removed.Mappings);

        Assert.Empty(
            await db
                .OrganizationArtifactObjectiveMappings
                .Where(
                    value =>
                        value.ArtifactId ==
                            artifact.Id)
                .ToArrayAsync());

        var audit =
            Assert.Single(
                await db
                    .Set<
                        ArtifactEvidenceGovernanceAuditEvent>()
                    .Where(
                        value =>
                            value.ArtifactId ==
                                artifact.Id &&
                            value.EventType ==
                                "artifact.objective_mapping.removed")
                    .ToArrayAsync());

        Assert.Contains(
            mapping.LogicalNodeId
                .ToString(),
            audit.DetailsJson,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "Removal rationale",
            audit.DetailsJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task
        MappingMutation_RejectsArchivedArtifact()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var artifact =
            NewArtifact(
                target);

        artifact.IsArchived =
            true;

        artifact.Status =
            "Archived";

        var framework =
            await SeedFrameworkAsync(
                db);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.AddObjectiveMappingsAsync(
                        new(
                            target,
                            artifact.Id,
                            artifact.ConcurrencyToken,
                            new[]
                            {
                                Mapping(
                                    framework,
                                    framework.FirstObjective,
                                    null)
                            },
                            actor)));

        Assert.Equal(
            "artifact.objective_mapping.artifact_not_found",
            exception.Code);
    }

    private static
        OrganizationArtifactObjectiveMappingInput
        Mapping(
            FrameworkFixture framework,
            FrameworkNode objective,
            string? rationale)
    {
        return new(
            framework.FrameworkId,
            framework.FrameworkVersionId,
            objective.Id,
            objective.LogicalNodeId,
            rationale);
    }

    private static Artifact NewArtifact(
        Guid targetOrganizationId)
    {
        return new Artifact
        {
            Id =
                Guid.NewGuid(),

            OwnerOrganizationId =
                targetOrganizationId,

            OwnershipKind =
                "Organization",

            AccessClassification =
                "Standard",

            Name =
                "Mapping Test Artifact",

            Description =
                "Mapping mutation test.",

            ArtifactType =
                "Evidence",

            CollectionMethod =
                "Manual",

            SourceType =
                "Manual",

            Status =
                "Pending",

            MetadataJson =
                "{}",

            ProvenanceJson =
                "{}",

            CreatedAtUtc =
                DateTime.UtcNow,

            ConcurrencyToken =
                Guid.NewGuid()
        };
    }

    private static async Task<FrameworkFixture>
        SeedFrameworkAsync(
            TenantDbContext db)
    {
        var frameworkId =
            Guid.NewGuid();

        var versionId =
            Guid.NewGuid();

        var framework =
            new FrameworkDefinition
            {
                Id =
                    frameworkId,

                Code =
                    $"F-{frameworkId:N}",

                Name =
                    $"Framework {frameworkId:N}",

                Layer =
                    "Organization",

                CurrentPublishedVersionId =
                    versionId
            };

        var version =
            new FrameworkVersion
            {
                Id =
                    versionId,

                FrameworkId =
                    frameworkId,

                VersionLabel =
                    "1.0",

                Revision =
                    "1",

                Status =
                    "Published",

                CreatedByUserId =
                    Guid.NewGuid()
            };

        var domain =
            new FrameworkNode
            {
                Id =
                    Guid.NewGuid(),

                LogicalNodeId =
                    Guid.NewGuid(),

                FrameworkVersionId =
                    versionId,

                Key =
                    "domain",

                CanonicalType =
                    "Domain",

                DisplayType =
                    "Domain",

                Code =
                    "D1",

                Title =
                    "Access Control",

                SortOrder =
                    1
            };

        var control =
            new FrameworkNode
            {
                Id =
                    Guid.NewGuid(),

                LogicalNodeId =
                    Guid.NewGuid(),

                FrameworkVersionId =
                    versionId,

                ParentNodeId =
                    domain.Id,

                Key =
                    "control",

                CanonicalType =
                    "Control",

                DisplayType =
                    "Control",

                Code =
                    "C1",

                Title =
                    "Limit system access.",

                SortOrder =
                    2
            };

        var firstObjective =
            new FrameworkNode
            {
                Id =
                    Guid.NewGuid(),

                LogicalNodeId =
                    Guid.NewGuid(),

                FrameworkVersionId =
                    versionId,

                ParentNodeId =
                    control.Id,

                Key =
                    "objective-a",

                CanonicalType =
                    "Objective",

                DisplayType =
                    "Objective",

                Code =
                    "C1[a]",

                Title =
                    "Verify authorized users.",

                SortOrder =
                    3,

                IsAssessable =
                    true
            };

        var secondObjective =
            new FrameworkNode
            {
                Id =
                    Guid.NewGuid(),

                LogicalNodeId =
                    Guid.NewGuid(),

                FrameworkVersionId =
                    versionId,

                ParentNodeId =
                    control.Id,

                Key =
                    "objective-b",

                CanonicalType =
                    "SubObjective",

                DisplayType =
                    "SubObjective",

                Code =
                    "C1[b]",

                Title =
                    "Verify authorized devices.",

                SortOrder =
                    4,

                IsAssessable =
                    true
            };

        db.Frameworks.Add(
            framework);

        db.FrameworkVersions.Add(
            version);

        db.FrameworkNodes.AddRange(
            domain,
            control,
            firstObjective,
            secondObjective);

        await db.SaveChangesAsync();

        return new(
            frameworkId,
            versionId,
            firstObjective,
            secondObjective);
    }

    private static DefinitionActorContext
        DirectActor(
            Guid organizationId)
    {
        return new(
            Guid.NewGuid(),
            organizationId,
            "DirectMember",
            null,
            null);
    }

    private static TenantDbContext
        CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                TenantDbContext>()
                .UseInMemoryDatabase(
                    "step236g-" +
                    Guid.NewGuid())
                .Options;

        return new(
            options);
    }

    private sealed record FrameworkFixture(
        Guid FrameworkId,
        Guid FrameworkVersionId,
        FrameworkNode FirstObjective,
        FrameworkNode SecondObjective);
}
