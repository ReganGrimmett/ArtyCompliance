using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Frameworks;

public sealed class FrameworkDrilldownTenantServiceTests
{
    [Fact]
    public async Task
        Overview_resolves_current_version_and_canonical_counts()
    {
        await using var db =
            CreateDb();

        var fixture =
            await SeedFrameworkAsync(
                db);

        var service =
            new FrameworkDrilldownTenantService(
                db);

        var result =
            await service.GetOverviewAsync(
                fixture.Framework.Id,
                requestedVersionId:
                    null);

        Assert.Equal(
            fixture.Version.Id,
            result.Version!.Id);

        Assert.True(
            result.Version.IsCurrentPublished);

        Assert.Equal(
            4,
            result.NodeCount);

        Assert.Equal(
            1,
            result.DomainCount);

        Assert.Equal(
            1,
            result.ControlCount);

        Assert.Equal(
            2,
            result.ObjectiveCount);

        Assert.Equal(
            0,
            result.OtherNodeCount);

        Assert.NotNull(
            result.Scoring);

        Assert.Equal(
            1,
            result.Scoring!.RuleCount);
    }

    [Fact]
    public async Task
        Hierarchy_defaults_to_roots_and_returns_descendant_counts()
    {
        await using var db =
            CreateDb();

        var fixture =
            await SeedFrameworkAsync(
                db);

        var service =
            new FrameworkDrilldownTenantService(
                db);

        var result =
            await service.GetHierarchyAsync(
                fixture.Framework.Id,
                fixture.Version.Id,
                new FrameworkDrilldownHierarchyQuery(
                    ParentNodeId:
                        null,
                    SearchAll:
                        false,
                    Search:
                        null,
                    CanonicalType:
                        null,
                    SortBy:
                        null,
                    SortDirection:
                        null,
                    Page:
                        1,
                    PageSize:
                        50));

        var root =
            Assert.Single(
                result.Items);

        Assert.Equal(
            fixture.Domain.Id,
            root.Id);

        Assert.Equal(
            1,
            root.ChildCount);

        Assert.Equal(
            1,
            root.DescendantControlCount);

        Assert.Equal(
            2,
            root.DescendantObjectiveCount);
    }

    [Fact]
    public async Task
        Hierarchy_search_all_finds_descendant_and_pages_server_query()
    {
        await using var db =
            CreateDb();

        var fixture =
            await SeedFrameworkAsync(
                db);

        var service =
            new FrameworkDrilldownTenantService(
                db);

        var result =
            await service.GetHierarchyAsync(
                fixture.Framework.Id,
                fixture.Version.Id,
                new FrameworkDrilldownHierarchyQuery(
                    ParentNodeId:
                        null,
                    SearchAll:
                        true,
                    Search:
                        "authorized devices",
                    CanonicalType:
                        "Objective",
                    SortBy:
                        "code",
                    SortDirection:
                        "asc",
                    Page:
                        1,
                    PageSize:
                        1));

        Assert.Equal(
            1,
            result.TotalCount);

        var item =
            Assert.Single(
                result.Items);

        Assert.Equal(
            fixture.ObjectiveB.Id,
            item.Id);

        Assert.Equal(
            "AC.L2-3.1.1[b]",
            item.Code);

        Assert.Equal(
            3,
            item.Breadcrumbs.Count);
    }

    [Fact]
    public async Task
        Control_node_detail_returns_exact_source_provenance_and_scoring()
    {
        await using var db =
            CreateDb();

        var fixture =
            await SeedFrameworkAsync(
                db);

        var service =
            new FrameworkDrilldownTenantService(
                db);

        var result =
            await service.GetNodeAsync(
                fixture.Framework.Id,
                fixture.Version.Id,
                fixture.Control.Id);

        Assert.Equal(
            "AC.L2-3.1.1",
            result.Code);

        Assert.Equal(
            "Limit system access to authorized users, processes acting on behalf of authorized users, and devices.",
            result.Description);

        Assert.Equal(
            "Discussion text",
            result.Discussion);

        Assert.Equal(
            "Further discussion text",
            result.FurtherDiscussion);

        Assert.Equal(
            "CMMC Assessment Guide - Level 2",
            result.SourceDocument);

        Assert.Equal(
            "2.13",
            result.SourceVersion);

        Assert.Equal(
            14,
            result.SourcePageStart);

        Assert.Equal(
            16,
            result.SourcePageEnd);

        Assert.Equal(
            2,
            result.DescendantObjectiveCount);

        Assert.Equal(
            2,
            result.Breadcrumbs.Count);

        Assert.NotNull(
            result.ScoringRule);

        Assert.Equal(
            -5m,
            result.ScoringRule!.NotMetDelta);
    }

    [Fact]
    public async Task
        Objective_node_detail_returns_exact_objective_statement_and_guide_page()
    {
        await using var db =
            CreateDb();

        var fixture =
            await SeedFrameworkAsync(
                db);

        var service =
            new FrameworkDrilldownTenantService(
                db);

        var result =
            await service.GetNodeAsync(
                fixture.Framework.Id,
                fixture.Version.Id,
                fixture.ObjectiveA.Id);

        Assert.Equal(
            "AC.L2-3.1.1[a]",
            result.Code);

        Assert.Equal(
            "authorized users are identified",
            result.Title);

        Assert.Equal(
            14,
            result.ObjectiveSourcePage);

        Assert.Equal(
            "CMMC Assessment Guide - Level 2",
            result.SourceDocument);

        Assert.Equal(
            3,
            result.Breadcrumbs.Count);

        Assert.Equal(
            fixture.Control.Id,
            result.Breadcrumbs[1].Id);
    }

    [Fact]
    public async Task
        Relationships_are_exact_version_and_logical_node_scoped()
    {
        await using var db =
            CreateDb();

        var fixture =
            await SeedFrameworkAsync(
                db);

        var assessment =
            NewAssessment(
                fixture.Framework.Id,
                fixture.Version.Id,
                "Assessment A");

        db.Assessments.Add(
            assessment);

        db.AssessmentFrameworkNodes.Add(
            new AssessmentFrameworkNode
            {
                AssessmentId =
                    assessment.Id,

                FrameworkVersionId =
                    fixture.Version.Id,

                FrameworkNodeId =
                    fixture.ObjectiveA.Id,

                LogicalNodeId =
                    fixture.ObjectiveA.LogicalNodeId,

                ParentAssessmentNodeId =
                    null,

                NodeKey =
                    fixture.ObjectiveA.Key,

                CanonicalType =
                    fixture.ObjectiveA.CanonicalType,

                DisplayType =
                    fixture.ObjectiveA.DisplayType,

                Code =
                    fixture.ObjectiveA.Code,

                Title =
                    fixture.ObjectiveA.Title,

                IsAssessable =
                    true
            });

        db.Set<
                ArtifactDefinitionFrameworkMapping>()
            .Add(
                new ArtifactDefinitionFrameworkMapping
                {
                    ArtifactDefinitionVersionId =
                        Guid.NewGuid(),

                    FrameworkId =
                        fixture.Framework.Id,

                    FrameworkVersionId =
                        fixture.Version.Id,

                    LogicalNodeId =
                        fixture.ObjectiveA.LogicalNodeId,

                    MappingScope =
                        "Node"
                });

        db.Set<
                OrganizationArtifactObjectiveMapping>()
            .Add(
                new OrganizationArtifactObjectiveMapping
                {
                    TargetOrganizationId =
                        fixture.OrganizationId,

                    ArtifactId =
                        Guid.NewGuid(),

                    FrameworkId =
                        fixture.Framework.Id,

                    FrameworkVersionId =
                        fixture.Version.Id,

                    FrameworkNodeId =
                        fixture.ObjectiveA.Id,

                    LogicalNodeId =
                        fixture.ObjectiveA.LogicalNodeId,

                    ObjectiveCodeSnapshot =
                        fixture.ObjectiveA.Code,

                    ObjectiveTitleSnapshot =
                        fixture.ObjectiveA.Title,

                    CreatedByUserId =
                        Guid.NewGuid(),

                    AccessPath =
                        "DirectMember"
                });

        db.Set<
                AssessmentArtifactRequirementControlBinding>()
            .Add(
                new AssessmentArtifactRequirementControlBinding
                {
                    AssessmentId =
                        assessment.Id,

                    AssessmentArtifactRequirementId =
                        Guid.NewGuid(),

                    ArtifactDefinitionVersionId =
                        Guid.NewGuid(),

                    FrameworkVersionIdSnapshot =
                        fixture.Version.Id,

                    LogicalNodeIdSnapshot =
                        fixture.ObjectiveA.LogicalNodeId,

                    NodeKeySnapshot =
                        fixture.ObjectiveA.Key,

                    CodeSnapshot =
                        fixture.ObjectiveA.Code,

                    TitleSnapshot =
                        fixture.ObjectiveA.Title
                });

        db.Set<FrameworkVersionSemanticBridge>()
            .Add(
                new FrameworkVersionSemanticBridge
                {
                    FrameworkId =
                        fixture.Framework.Id,

                    SourceFrameworkVersionId =
                        fixture.OtherVersion.Id,

                    TargetFrameworkVersionId =
                        fixture.Version.Id,

                    RelationshipType =
                        "SemanticEquivalent",

                    SemanticFingerprint =
                        new string(
                            'a',
                            64),

                    SourceNodeCount =
                        4,

                    TargetNodeCount =
                        4,

                    MatchedLogicalNodeCount =
                        4,

                    CreatedByUserId =
                        Guid.NewGuid()
                });

        await db.SaveChangesAsync();

        var service =
            new FrameworkDrilldownTenantService(
                db);

        var result =
            await service.GetRelationshipsAsync(
                fixture.Framework.Id,
                fixture.Version.Id,
                fixture.ObjectiveA.LogicalNodeId);

        Assert.True(
            result.IsNodeScoped);

        Assert.Equal(
            1,
            result.AssessmentCount);

        Assert.Equal(
            1,
            result.AssessmentNodeCount);

        Assert.Equal(
            1,
            result.ArtifactDefinitionMappingCount);

        Assert.Equal(
            1,
            result.OrganizationArtifactMappingCount);

        Assert.Equal(
            1,
            result.EvidenceBindingCount);

        Assert.Equal(
            0,
            result.SourceDocumentLinkCount);

        Assert.Equal(
            1,
            result.VersionSemanticBridgeCount);
    }

    [Fact]
    public async Task
        Usage_is_exact_version_scoped_searchable_and_does_not_repoint_history()
    {
        await using var db =
            CreateDb();

        var fixture =
            await SeedFrameworkAsync(
                db);

        var current =
            NewAssessment(
                fixture.Framework.Id,
                fixture.Version.Id,
                "Alpha Assessment");

        var historical =
            NewAssessment(
                fixture.Framework.Id,
                fixture.OtherVersion.Id,
                "Alpha Historical");

        db.Assessments.AddRange(
            current,
            historical);

        await db.SaveChangesAsync();

        var service =
            new FrameworkDrilldownTenantService(
                db);

        var result =
            await service.GetUsageAsync(
                fixture.Framework.Id,
                fixture.Version.Id,
                new FrameworkDrilldownUsageQuery(
                    LogicalNodeId:
                        null,
                    Search:
                        "alpha",
                    Status:
                        "In Progress",
                    AssessmentType:
                        "Internal",
                    SortBy:
                        "name",
                    SortDirection:
                        "asc",
                    Page:
                        1,
                    PageSize:
                        25));

        Assert.Equal(
            1,
            result.TotalCount);

        var item =
            Assert.Single(
                result.Items);

        Assert.Equal(
            current.Id,
            item.AssessmentId);

        Assert.DoesNotContain(
            result.Items,
            value =>
                value.AssessmentId ==
                    historical.Id);
    }

    [Fact]
    public async Task
        Node_detail_fails_closed_for_cross_version_physical_node()
    {
        await using var db =
            CreateDb();

        var fixture =
            await SeedFrameworkAsync(
                db);

        var service =
            new FrameworkDrilldownTenantService(
                db);

        await Assert.ThrowsAsync<
            FrameworkDrilldownNotFoundException>(
                () =>
                    service.GetNodeAsync(
                        fixture.Framework.Id,
                        fixture.Version.Id,
                        fixture.OtherNode.Id));
    }

    private static async Task<FrameworkFixture>
        SeedFrameworkAsync(
            TenantDbContext db)
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        var framework =
            new FrameworkDefinition
            {
                Code =
                    "CMMC-L2-R2",

                Name =
                    "CMMC Level 2",

                Description =
                    "CMMC Level 2 Rev 2",

                Layer =
                    "Authoritative",

                OriginOrganizationId =
                    organizationId,

                CreatedByUserId =
                    userId
            };

        var version =
            new FrameworkVersion
            {
                FrameworkId =
                    framework.Id,

                VersionLabel =
                    "CMMC Level 2 Rev 2 - Assessment Guide 2.13",

                Revision =
                    "Rev 2",

                Level =
                    "2",

                Profile =
                    "Level 2",

                Status =
                    "Published",

                CreatedByUserId =
                    userId,

                PublishedByUserId =
                    userId,

                CreatedAtUtc =
                    DateTime.UtcNow.AddDays(-2),

                PublishedAtUtc =
                    DateTime.UtcNow.AddDays(-1)
            };

        var otherVersion =
            new FrameworkVersion
            {
                FrameworkId =
                    framework.Id,

                VersionLabel =
                    "Previous Version",

                Revision =
                    "Rev 2",

                Level =
                    "2",

                Status =
                    "Published",

                CreatedByUserId =
                    userId,

                PublishedByUserId =
                    userId,

                CreatedAtUtc =
                    DateTime.UtcNow.AddDays(-10),

                PublishedAtUtc =
                    DateTime.UtcNow.AddDays(-9)
            };

        framework.CurrentPublishedVersionId =
            version.Id;

        var domain =
            new FrameworkNode
            {
                FrameworkVersionId =
                    version.Id,

                LogicalNodeId =
                    Guid.NewGuid(),

                Key =
                    "AC",

                CanonicalType =
                    "Family",

                DisplayType =
                    "Domain",

                Code =
                    "AC",

                Title =
                    "Access Control",

                SortOrder =
                    10
            };

        var control =
            new FrameworkNode
            {
                FrameworkVersionId =
                    version.Id,

                LogicalNodeId =
                    Guid.NewGuid(),

                ParentNodeId =
                    domain.Id,

                Key =
                    "AC.L2-3.1.1",

                CanonicalType =
                    "Requirement",

                DisplayType =
                    "Control",

                Code =
                    "AC.L2-3.1.1",

                Title =
                    "Authorized Access Control [CUI Data]",

                Description =
                    "Limit system access to authorized users, processes acting on behalf of authorized users, and devices.",

                Guidance =
                    "Assessment procedure guidance",

                Discussion =
                    "Discussion text",

                FurtherDiscussion =
                    "Further discussion text",

                SourceDocument =
                    "CMMC Assessment Guide - Level 2",

                SourceVersion =
                    "2.13",

                SourcePublication =
                    "September 2024",

                SourceUrl =
                    "https://example.test/cmmc-guide.pdf",

                SourceSha256 =
                    new string(
                        'b',
                        64),

                SourceReference =
                    "AC.L2-3.1.1",

                SourcePageStart =
                    14,

                SourcePageEnd =
                    16,

                DiscussionSourcePage =
                    15,

                FurtherDiscussionSourcePageStart =
                    15,

                FurtherDiscussionSourcePageEnd =
                    16,

                SortOrder =
                    20,

                IsAssessable =
                    true,

                IsScoreBearing =
                    true
            };

        var objectiveA =
            new FrameworkNode
            {
                FrameworkVersionId =
                    version.Id,

                LogicalNodeId =
                    Guid.NewGuid(),

                ParentNodeId =
                    control.Id,

                Key =
                    "AC.L2-3.1.1[a]",

                CanonicalType =
                    "Objective",

                DisplayType =
                    "Objective",

                Code =
                    "AC.L2-3.1.1[a]",

                Title =
                    "authorized users are identified",

                SourceDocument =
                    "CMMC Assessment Guide - Level 2",

                SourceVersion =
                    "2.13",

                SourcePublication =
                    "September 2024",

                SourceReference =
                    "AC.L2-3.1.1[a]",

                ObjectiveSourcePage =
                    14,

                SortOrder =
                    30,

                IsAssessable =
                    true
            };

        var objectiveB =
            new FrameworkNode
            {
                FrameworkVersionId =
                    version.Id,

                LogicalNodeId =
                    Guid.NewGuid(),

                ParentNodeId =
                    control.Id,

                Key =
                    "AC.L2-3.1.1[b]",

                CanonicalType =
                    "SubObjective",

                DisplayType =
                    "Objective",

                Code =
                    "AC.L2-3.1.1[b]",

                Title =
                    "authorized devices are identified",

                SourceDocument =
                    "CMMC Assessment Guide - Level 2",

                ObjectiveSourcePage =
                    14,

                SortOrder =
                    40,

                IsAssessable =
                    true
            };

        var otherNode =
            new FrameworkNode
            {
                FrameworkVersionId =
                    otherVersion.Id,

                LogicalNodeId =
                    objectiveA.LogicalNodeId,

                Key =
                    objectiveA.Key,

                CanonicalType =
                    objectiveA.CanonicalType,

                DisplayType =
                    objectiveA.DisplayType,

                Code =
                    objectiveA.Code,

                Title =
                    objectiveA.Title,

                SortOrder =
                    objectiveA.SortOrder,

                IsAssessable =
                    true
            };

        var profile =
            new FrameworkScoringProfile
            {
                FrameworkVersionId =
                    version.Id,

                Name =
                    "CMMC Level 2",

                Method =
                    "Additive",

                PresetKey =
                    "CMMC-L2-110",

                InitialScore =
                    110m,

                AllowNegativeScores =
                    true,

                MaximumScore =
                    110m
            };

        var rule =
            new FrameworkScoringRule
            {
                FrameworkScoringProfileId =
                    profile.Id,

                FrameworkNodeId =
                    control.Id,

                MetDelta =
                    0m,

                NotMetDelta =
                    -5m,

                NeedsEvidenceDelta =
                    0m,

                NotApplicableDelta =
                    0m,

                IsRequiredForCompletion =
                    true
            };

        db.Frameworks.Add(
            framework);

        db.FrameworkVersions.AddRange(
            version,
            otherVersion);

        db.FrameworkNodes.AddRange(
            domain,
            control,
            objectiveA,
            objectiveB,
            otherNode);

        db.FrameworkScoringProfiles.Add(
            profile);

        db.FrameworkScoringRules.Add(
            rule);

        await db.SaveChangesAsync();

        return
            new FrameworkFixture(
                organizationId,
                framework,
                version,
                otherVersion,
                domain,
                control,
                objectiveA,
                objectiveB,
                otherNode);
    }

    private static Assessment NewAssessment(
        Guid frameworkId,
        Guid frameworkVersionId,
        string name)
    {
        return
            new Assessment
            {
                Name =
                    name,

                FrameworkId =
                    frameworkId,

                FrameworkVersionId =
                    frameworkVersionId,

                Framework =
                    "CMMC",

                Level =
                    "L2",

                Revision =
                    "Rev 2",

                AssessmentType =
                    "Internal",

                Status =
                    "In Progress",

                ProgressPercent =
                    25m,

                ReadinessPercent =
                    20m,

                IsFinalized =
                    false,

                CreatedAtUtc =
                    DateTime.UtcNow
            };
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

        return
            new TenantDbContext(
                options);
    }

    private sealed record FrameworkFixture(
        Guid OrganizationId,
        FrameworkDefinition Framework,
        FrameworkVersion Version,
        FrameworkVersion OtherVersion,
        FrameworkNode Domain,
        FrameworkNode Control,
        FrameworkNode ObjectiveA,
        FrameworkNode ObjectiveB,
        FrameworkNode OtherNode);
}