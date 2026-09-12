using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Frameworks;

public sealed class
    CmmcCorrectedFrameworkCandidateStagerTests
{
    [Fact]
    public async Task
        Stage_creates_candidate_without_changing_current_pointer()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await BuiltInCmmcFrameworkSynchronizer
            .SynchronizeAsync(
                db,
                organizationId);

        var frameworkBefore =
            await db.Frameworks
                .AsNoTracking()
                .SingleAsync(
                    x =>
                        x.Code ==
                        "CMMC-L2-R2");

        var currentBefore =
            Assert.IsType<Guid>(
                frameworkBefore
                    .CurrentPublishedVersionId);

        var result =
            await CmmcCorrectedFrameworkCandidateStager
                .StageAsync(
                    db,
                    organizationId);

        Assert.True(
            result.Created);

        Assert.Equal(
            frameworkBefore.Id,
            result.FrameworkId);

        Assert.Equal(
            currentBefore,
            result.CurrentPublishedVersionId);

        Assert.Equal(
            CmmcCorrectedFrameworkCandidateStager
                .CandidateVersionId,
            result.CandidateVersionId);

        Assert.Equal(
            14,
            result.DomainCount);

        Assert.Equal(
            110,
            result.ControlCount);

        Assert.Equal(
            320,
            result.ObjectiveCount);

        var frameworkAfter =
            await db.Frameworks
                .AsNoTracking()
                .Include(x => x.Versions)
                    .ThenInclude(x => x.Nodes)
                .Include(x => x.Versions)
                    .ThenInclude(x => x.ScoringProfile)
                        .ThenInclude(x => x!.Rules)
                .SingleAsync(
                    x =>
                        x.Code ==
                        "CMMC-L2-R2");

        Assert.Equal(
            currentBefore,
            frameworkAfter
                .CurrentPublishedVersionId);

        var candidate =
            Assert.Single(
                frameworkAfter.Versions,
                x =>
                    x.Id ==
                    CmmcCorrectedFrameworkCandidateStager
                        .CandidateVersionId);

        Assert.Equal(
            FrameworkVersionStatuses.Draft,
            candidate.Status);

        Assert.Equal(
            14,
            candidate.Nodes.Count(
                x =>
                    x.CanonicalType ==
                    FrameworkNodeTypes.Family));

        Assert.Equal(
            110,
            candidate.Nodes.Count(
                x =>
                    x.CanonicalType ==
                    FrameworkNodeTypes.Requirement));

        Assert.Equal(
            320,
            candidate.Nodes.Count(
                x =>
                    x.CanonicalType ==
                    FrameworkNodeTypes.Objective));

        Assert.NotNull(
            candidate.ScoringProfile);

        Assert.Equal(
            110,
            candidate.ScoringProfile!
                .Rules.Count);
    }

    [Fact]
    public async Task
        Stage_persists_authoritative_control_and_objective_content()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await BuiltInCmmcFrameworkSynchronizer
            .SynchronizeAsync(
                db,
                organizationId);

        await CmmcCorrectedFrameworkCandidateStager
            .StageAsync(
                db,
                organizationId);

        var nodes =
            await db.FrameworkNodes
                .AsNoTracking()
                .Where(
                    x =>
                        x.FrameworkVersionId ==
                        CmmcCorrectedFrameworkCandidateStager
                            .CandidateVersionId)
                .ToArrayAsync();

        var control =
            Assert.Single(
                nodes,
                x =>
                    x.Code ==
                    "AC.L2-3.1.1");

        Assert.Equal(
            "Authorized Access Control [CUI Data]",
            control.Title);

        Assert.Contains(
            "Limit system access to authorized users",
            control.Description,
            StringComparison.Ordinal);

        Assert.False(
            string.IsNullOrWhiteSpace(
                control.Discussion));

        Assert.False(
            string.IsNullOrWhiteSpace(
                control.FurtherDiscussion));

        Assert.Equal(
            "CMMC Assessment Guide - Level 2",
            control.SourceDocument);

        Assert.Equal(
            "2.13",
            control.SourceVersion);

        Assert.Equal(
            CmmcCorrectedFrameworkCandidateStager
                .AuthoritativeSourceSha256,
            control.SourceSha256);

        Assert.Equal(
            14,
            control.SourcePageStart);

        Assert.Equal(
            16,
            control.SourcePageEnd);

        Assert.Equal(
            15,
            control.DiscussionSourcePage);

        var objective =
            Assert.Single(
                nodes,
                x =>
                    x.Code ==
                    "AC.L2-3.1.1[a]");

        Assert.Equal(
            "authorized users are identified",
            objective.Title);

        Assert.Equal(
            objective.Title,
            objective.Description);

        Assert.Equal(
            14,
            objective.SourcePageStart);

        Assert.Equal(
            14,
            objective.SourcePageEnd);

        Assert.Equal(
            14,
            objective.ObjectiveSourcePage);

        Assert.Null(
            objective.Discussion);

        Assert.Null(
            objective.FurtherDiscussion);
    }

    [Fact]
    public async Task
        Stage_preserves_logical_node_identity_across_versions()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await BuiltInCmmcFrameworkSynchronizer
            .SynchronizeAsync(
                db,
                organizationId);

        var framework =
            await db.Frameworks
                .AsNoTracking()
                .SingleAsync(
                    x =>
                        x.Code ==
                        "CMMC-L2-R2");

        var currentVersionId =
            Assert.IsType<Guid>(
                framework
                    .CurrentPublishedVersionId);

        await CmmcCorrectedFrameworkCandidateStager
            .StageAsync(
                db,
                organizationId);

        var current =
            await db.FrameworkNodes
                .AsNoTracking()
                .Where(
                    x =>
                        x.FrameworkVersionId ==
                        currentVersionId)
                .ToArrayAsync();

        var candidate =
            await db.FrameworkNodes
                .AsNoTracking()
                .Where(
                    x =>
                        x.FrameworkVersionId ==
                        CmmcCorrectedFrameworkCandidateStager
                            .CandidateVersionId)
                .ToArrayAsync();

        var candidateByIdentity =
            candidate.ToDictionary(
                x =>
                    (
                        x.CanonicalType,
                        x.Code
                    ));

        Assert.Equal(
            current.Length,
            candidate.Length);

        foreach (var currentNode in current)
        {
            Assert.True(
                candidateByIdentity.TryGetValue(
                    (
                        currentNode.CanonicalType,
                        currentNode.Code
                    ),
                    out var candidateNode));

            Assert.Equal(
                currentNode.LogicalNodeId,
                candidateNode!.LogicalNodeId);

            Assert.NotEqual(
                currentNode.Id,
                candidateNode.Id);
        }
    }

    [Fact]
    public async Task
        Stage_is_idempotent()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await BuiltInCmmcFrameworkSynchronizer
            .SynchronizeAsync(
                db,
                organizationId);

        var first =
            await CmmcCorrectedFrameworkCandidateStager
                .StageAsync(
                    db,
                    organizationId);

        var second =
            await CmmcCorrectedFrameworkCandidateStager
                .StageAsync(
                    db,
                    organizationId);

        Assert.True(
            first.Created);

        Assert.False(
            second.Created);

        Assert.Equal(
            first.CandidateVersionId,
            second.CandidateVersionId);

        Assert.Equal(
            1,
            await db.FrameworkVersions
                .CountAsync(
                    x =>
                        x.Id ==
                        CmmcCorrectedFrameworkCandidateStager
                            .CandidateVersionId));
    }

    [Fact]
    public async Task
        Stage_fails_closed_when_candidate_drift_is_detected()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await BuiltInCmmcFrameworkSynchronizer
            .SynchronizeAsync(
                db,
                organizationId);

        await CmmcCorrectedFrameworkCandidateStager
            .StageAsync(
                db,
                organizationId);

        var objective =
            await db.FrameworkNodes
                .SingleAsync(
                    x =>
                        x.FrameworkVersionId ==
                            CmmcCorrectedFrameworkCandidateStager
                                .CandidateVersionId &&
                        x.Code ==
                            "AC.L2-3.1.1[a]");

        objective.Title =
            "drifted objective";

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () =>
                        CmmcCorrectedFrameworkCandidateStager
                            .StageAsync(
                                db,
                                organizationId));

        Assert.Contains(
            "drift",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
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
}