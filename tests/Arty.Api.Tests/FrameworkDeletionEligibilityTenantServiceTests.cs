using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Frameworks;

public sealed class
    FrameworkDeletionEligibilityTenantServiceTests
{
    [Fact]
    public async Task
        Eligibility_allows_unused_organization_authored_draft()
    {
        await using var db =
            CreateDb();

        var owner =
            Guid.NewGuid();

        var framework =
            CreateFramework(
                owner);

        var version =
            CreateVersion(
                framework.Id);

        db.Frameworks.Add(
            framework);

        db.FrameworkVersions.Add(
            version);

        await db.SaveChangesAsync();

        var service =
            new FrameworkDeletionEligibilityTenantService(
                db);

        var result =
            await service.GetAsync(
                framework.Id,
                owner,
                CancellationToken.None);

        Assert.NotNull(
            result);

        Assert.True(
            result.CanDeletePermanently);

        Assert.Equal(
            0,
            result.References
                .TotalReferenceCount);
    }

    [Fact]
    public async Task
        Eligibility_blocks_non_organization_framework()
    {
        await using var db =
            CreateDb();

        var owner =
            Guid.NewGuid();

        var framework =
            CreateFramework(
                owner);

        framework.Layer =
            FrameworkLayers.Authoritative;

        db.Frameworks.Add(
            framework);

        await db.SaveChangesAsync();

        var service =
            new FrameworkDeletionEligibilityTenantService(
                db);

        var result =
            await service.GetAsync(
                framework.Id,
                owner,
                CancellationToken.None);

        Assert.NotNull(
            result);

        Assert.False(
            result.CanDeletePermanently);

        Assert.Equal(
            "framework.delete.policy_blocked",
            result.Code);
    }

    [Fact]
    public async Task
        Organization_artifact_mapping_blocks_permanent_deletion()
    {
        await using var db =
            CreateDb();

        var owner =
            Guid.NewGuid();

        var framework =
            CreateFramework(
                owner);

        var version =
            CreateVersion(
                framework.Id);

        db.Frameworks.Add(
            framework);

        db.FrameworkVersions.Add(
            version);

        db.Set<
                OrganizationArtifactObjectiveMapping>()
            .Add(
                new()
                {
                    TargetOrganizationId =
                        owner,
                    ArtifactId =
                        Guid.NewGuid(),
                    FrameworkId =
                        framework.Id,
                    FrameworkVersionId =
                        version.Id,
                    FrameworkNodeId =
                        Guid.NewGuid(),
                    LogicalNodeId =
                        Guid.NewGuid(),
                    ObjectiveCodeSnapshot =
                        "TEST[a]",
                    ObjectiveTitleSnapshot =
                        "Test objective"
                });

        await db.SaveChangesAsync();

        var service =
            new FrameworkDeletionEligibilityTenantService(
                db);

        var result =
            await service.GetAsync(
                framework.Id,
                owner,
                CancellationToken.None);

        Assert.NotNull(
            result);

        Assert.False(
            result.CanDeletePermanently);

        Assert.Equal(
            1,
            result.References
                .OrganizationArtifactMappingCount);
    }

    [Fact]
    public async Task
        Semantic_bridge_blocks_permanent_deletion()
    {
        await using var db =
            CreateDb();

        var owner =
            Guid.NewGuid();

        var framework =
            CreateFramework(
                owner);

        var version =
            CreateVersion(
                framework.Id);

        db.Frameworks.Add(
            framework);

        db.FrameworkVersions.Add(
            version);

        db.Set<
                FrameworkVersionSemanticBridge>()
            .Add(
                new()
                {
                    FrameworkId =
                        framework.Id,
                    SourceFrameworkVersionId =
                        version.Id,
                    TargetFrameworkVersionId =
                        Guid.NewGuid(),
                    RelationshipType =
                        "ValidatedSemanticIdentity",
                    SemanticFingerprint =
                        "test",
                    SourceNodeCount =
                        1,
                    TargetNodeCount =
                        1,
                    MatchedLogicalNodeCount =
                        1,
                    CreatedByUserId =
                        Guid.NewGuid()
                });

        await db.SaveChangesAsync();

        var service =
            new FrameworkDeletionEligibilityTenantService(
                db);

        var result =
            await service.GetAsync(
                framework.Id,
                owner,
                CancellationToken.None);

        Assert.NotNull(
            result);

        Assert.False(
            result.CanDeletePermanently);

        Assert.Equal(
            1,
            result.References
                .SemanticBridgeCount);
    }

    [Fact]
    public async Task
        Different_authoring_organization_is_blocked()
    {
        await using var db =
            CreateDb();

        var framework =
            CreateFramework(
                Guid.NewGuid());

        db.Frameworks.Add(
            framework);

        await db.SaveChangesAsync();

        var service =
            new FrameworkDeletionEligibilityTenantService(
                db);

        var result =
            await service.GetAsync(
                framework.Id,
                Guid.NewGuid(),
                CancellationToken.None);

        Assert.NotNull(
            result);

        Assert.False(
            result.CanDeletePermanently);
    }

    private static FrameworkDefinition
        CreateFramework(
            Guid ownerOrganizationId) =>
            new()
            {
                Id =
                    Guid.NewGuid(),
                Code =
                    "CUSTOM-" +
                    Guid.NewGuid()
                        .ToString("N"),
                Name =
                    "Custom Framework",
                Layer =
                    FrameworkLayers
                        .OrganizationConfiguration,
                OriginOrganizationId =
                    ownerOrganizationId,
                CreatedByUserId =
                    Guid.NewGuid(),
                ConcurrencyToken =
                    Guid.NewGuid()
            };

    private static FrameworkVersion
        CreateVersion(
            Guid frameworkId) =>
            new()
            {
                Id =
                    Guid.NewGuid(),
                FrameworkId =
                    frameworkId,
                VersionLabel =
                    "v1",
                Revision =
                    "1",
                Status =
                    FrameworkVersionStatuses.Draft,
                CreatedByUserId =
                    Guid.NewGuid(),
                ConcurrencyToken =
                    Guid.NewGuid()
            };

    private static TenantDbContext
        CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step238j-" +
                    Guid.NewGuid())
                .Options;

        return new(
            options);
    }
}