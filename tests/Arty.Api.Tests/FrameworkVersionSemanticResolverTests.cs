using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks.Reconciliation;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Frameworks;

public sealed class
    FrameworkVersionSemanticResolverTests
{
    [Fact]
    public async Task
        Exact_target_is_available_without_bridge()
    {
        await using var db =
            CreateDb();

        var seeded =
            await SeedVersionsAsync(
                db);

        var versions =
            await FrameworkVersionSemanticResolver
                .ResolveMappingSourceVersionIdsAsync(
                    db,
                    seeded.FrameworkId,
                    seeded.TargetVersionId);

        Assert.Equal(
            new[]
            {
                seeded.TargetVersionId
            },
            versions);
    }

    [Fact]
    public async Task
        Directional_bridge_returns_target_then_source()
    {
        await using var db =
            CreateDb();

        var seeded =
            await SeedVersionsAsync(
                db);

        AddBridge(
            db,
            seeded);

        await db.SaveChangesAsync();

        var versions =
            await FrameworkVersionSemanticResolver
                .ResolveMappingSourceVersionIdsAsync(
                    db,
                    seeded.FrameworkId,
                    seeded.TargetVersionId);

        Assert.Equal(
            new[]
            {
                seeded.TargetVersionId,
                seeded.SourceVersionId
            },
            versions);
    }

    [Fact]
    public async Task
        Semantic_bridge_is_not_implicitly_reversible()
    {
        await using var db =
            CreateDb();

        var seeded =
            await SeedVersionsAsync(
                db);

        AddBridge(
            db,
            seeded);

        await db.SaveChangesAsync();

        var versions =
            await FrameworkVersionSemanticResolver
                .ResolveMappingSourceVersionIdsAsync(
                    db,
                    seeded.FrameworkId,
                    seeded.SourceVersionId);

        Assert.Equal(
            new[]
            {
                seeded.SourceVersionId
            },
            versions);
    }

    [Fact]
    public async Task
        Invalid_bridge_metadata_fails_closed()
    {
        await using var db =
            CreateDb();

        var seeded =
            await SeedVersionsAsync(
                db);

        db.Set<
                FrameworkVersionSemanticBridge>()
            .Add(
                new FrameworkVersionSemanticBridge
                {
                    FrameworkId =
                        seeded.FrameworkId,

                    SourceFrameworkVersionId =
                        seeded.SourceVersionId,

                    TargetFrameworkVersionId =
                        seeded.TargetVersionId,

                    RelationshipType =
                        FrameworkVersionSemanticRelationshipTypes
                            .SemanticEquivalent,

                    SemanticFingerprint =
                        new string(
                            'a',
                            64),

                    SourceNodeCount =
                        444,

                    TargetNodeCount =
                        443,

                    MatchedLogicalNodeCount =
                        443,

                    CreatedByUserId =
                        Guid.NewGuid()
                });

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () =>
                        FrameworkVersionSemanticResolver
                            .ResolveMappingSourceVersionIdsAsync(
                                db,
                                seeded.FrameworkId,
                                seeded.TargetVersionId));

        Assert.Contains(
            "fails closed",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void
        Artifact_live_resolution_paths_use_semantic_resolver()
    {
        var applicability =
            ReadRepositoryFile(
                "apps/arty-api/Data/Tenant/Artifacts/ArtifactApplicabilityTenantService.cs");

        var materialization =
            ReadRepositoryFile(
                "apps/arty-api/Data/Tenant/Artifacts/ArtifactApplicabilityTenantService.Materialization.cs");

        var definitions =
            ReadRepositoryFile(
                "apps/arty-api/Data/Tenant/Artifacts/ArtifactDefinitionTenantService.cs");

        Assert.Contains(
            "STEP238FD_BRIDGE_AWARE_APPLICABILITY",
            applicability,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResolveMappingSourceVersionIdsAsync",
            applicability,
            StringComparison.Ordinal);

        Assert.Contains(
            "STEP238FD_BRIDGE_AWARE_MATERIALIZATION",
            materialization,
            StringComparison.Ordinal);

        Assert.Contains(
            "compatibleFrameworkVersionIds.Contains",
            materialization,
            StringComparison.Ordinal);

        Assert.Contains(
            "STEP238FD_BRIDGE_AWARE_DEFINITION_DISCOVERY",
            definitions,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResolveMappingSourceVersionIdsAsync",
            definitions,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Framework_source_document_resolution_preserves_source_provenance()
    {
        var source =
            ReadRepositoryFile(
                "apps/arty-api/Data/Tenant/Documents/ManagedDocumentRegistryTenantService.cs");

        Assert.Contains(
            "STEP238FD_BRIDGE_AWARE_FRAMEWORK_SOURCE_DOCUMENT",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "requestedLogicalNodeId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResolveMappingSourceVersionIdsAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "link.FrameworkVersionId",
            source,
            StringComparison.Ordinal);

                Assert.False(
            System.Text.RegularExpressions.Regex.IsMatch(
                source,
                @"\bassessment\.FrameworkVersionId\s*=(?!=)",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase));
    }

    private static void AddBridge(
        TenantDbContext db,
        SeededVersions seeded)
    {
        db.Set<
                FrameworkVersionSemanticBridge>()
            .Add(
                new FrameworkVersionSemanticBridge
                {
                    FrameworkId =
                        seeded.FrameworkId,

                    SourceFrameworkVersionId =
                        seeded.SourceVersionId,

                    TargetFrameworkVersionId =
                        seeded.TargetVersionId,

                    RelationshipType =
                        FrameworkVersionSemanticRelationshipTypes
                            .SemanticEquivalent,

                    SemanticFingerprint =
                        new string(
                            'a',
                            64),

                    SourceNodeCount =
                        444,

                    TargetNodeCount =
                        444,

                    MatchedLogicalNodeCount =
                        444,

                    CreatedByUserId =
                        Guid.NewGuid()
                });
    }

    private static async Task<SeededVersions>
        SeedVersionsAsync(
            TenantDbContext db)
    {
        var frameworkId =
            Guid.NewGuid();

        var sourceVersionId =
            Guid.NewGuid();

        var targetVersionId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        db.Frameworks.Add(
            new FrameworkDefinition
            {
                Id =
                    frameworkId,

                Code =
                    $"TEST-{frameworkId:N}",

                Name =
                    "Semantic Resolution Framework",

                Layer =
                    FrameworkLayers
                        .OrganizationConfiguration,

                OriginOrganizationId =
                    Guid.NewGuid(),

                CurrentPublishedVersionId =
                    sourceVersionId,

                CreatedByUserId =
                    userId,

                CreatedAtUtc =
                    DateTime.UtcNow
            });

        db.FrameworkVersions.AddRange(
            new FrameworkVersion
            {
                Id =
                    sourceVersionId,

                FrameworkId =
                    frameworkId,

                VersionLabel =
                    "Source",

                Revision =
                    "1",

                Status =
                    FrameworkVersionStatuses
                        .Published,

                CreatedByUserId =
                    userId,

                PublishedByUserId =
                    userId,

                CreatedAtUtc =
                    DateTime.UtcNow,

                PublishedAtUtc =
                    DateTime.UtcNow
            },
            new FrameworkVersion
            {
                Id =
                    targetVersionId,

                FrameworkId =
                    frameworkId,

                VersionLabel =
                    "Target",

                Revision =
                    "2",

                Status =
                    FrameworkVersionStatuses
                        .Draft,

                CreatedByUserId =
                    userId,

                CreatedAtUtc =
                    DateTime.UtcNow
            });

        await db.SaveChangesAsync();

        return new(
            frameworkId,
            sourceVersionId,
            targetVersionId);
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

    private static string ReadRepositoryFile(
        string relativePath)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate =
                Path.Combine(
                    directory.FullName,
                    relativePath.Replace(
                        '/',
                        Path.DirectorySeparatorChar));

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            $"Repository file was not found: {relativePath}");
    }

    private sealed record SeededVersions(
        Guid FrameworkId,
        Guid SourceVersionId,
        Guid TargetVersionId);
}