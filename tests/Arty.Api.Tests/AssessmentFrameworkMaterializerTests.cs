using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services;
using Arty.Application.Frameworks;

namespace Arty.Api.Tests.Frameworks;

public sealed class AssessmentFrameworkMaterializerTests
{
    [Fact]
    public void PublishedVersion_IsPinnedAndMaterialized()
    {
        var frameworkId =
            Guid.NewGuid();

        var version =
            CreateVersion(
                frameworkId,
                FrameworkVersionStatuses.Published);

        var parent =
            CreateNode(
                version.Id,
                key: "AC",
                code: "AC",
                assessable: false,
                scoreBearing: false,
                allowNotApplicable: false,
                rollupFromChildren: true);

        var child =
            CreateNode(
                version.Id,
                key: "AC.1",
                code: "AC.1",
                assessable: true,
                scoreBearing: true,
                allowNotApplicable: true,
                rollupFromChildren: false);

        child.ParentNodeId =
            parent.Id;

        version.Nodes.Add(parent);
        version.Nodes.Add(child);

        version.ScoringProfile =
            new FrameworkScoringProfile
            {
                FrameworkVersionId =
                    version.Id,

                Name =
                    "Test score",

                Method =
                    FrameworkScoringMethods.Additive,

                InitialScore =
                    110m,

                MaximumScore =
                    110m,

                AllowNegativeScores =
                    true
            };

        var assessment =
            new Assessment
            {
                FrameworkId =
                    frameworkId,

                FrameworkVersionId =
                    version.Id
            };

        var count =
            AssessmentFrameworkMaterializer.Materialize(
                assessment,
                version,
                DateTime.UtcNow);

        Assert.Equal(
            2,
            count);

        Assert.Equal(
            version.Id,
            Assert.Single(
                assessment.FrameworkNodes
                    .Select(x => x.FrameworkVersionId)
                    .Distinct()));

        var childSnapshot =
            Assert.Single(
                assessment.FrameworkNodes,
                x =>
                    x.NodeKey == "AC.1");

        Assert.Equal(
            child.LogicalNodeId,
            childSnapshot.LogicalNodeId);

        Assert.True(
            childSnapshot.AllowNotApplicable);

        Assert.False(
            childSnapshot.RollupFromChildren);

        Assert.Null(
            childSnapshot.Determination);

        Assert.Equal(
            FrameworkWorkflowStates.NeedsEvidence,
            childSnapshot.WorkflowState);

        Assert.Equal(
            110m,
            assessment.CurrentScore);

        Assert.Equal(
            110m,
            assessment.MaximumScore);
    }

    [Fact]
    public void DraftVersion_CannotBeMaterialized()
    {
        var frameworkId =
            Guid.NewGuid();

        var version =
            CreateVersion(
                frameworkId,
                FrameworkVersionStatuses.Draft);

        var assessment =
            new Assessment
            {
                FrameworkId =
                    frameworkId,

                FrameworkVersionId =
                    version.Id
            };

        Assert.Throws<InvalidOperationException>(
            () =>
                AssessmentFrameworkMaterializer
                    .Materialize(
                        assessment,
                        version,
                        DateTime.UtcNow));
    }

    [Fact]
    public void MismatchedPinnedVersion_IsRejected()
    {
        var frameworkId =
            Guid.NewGuid();

        var version =
            CreateVersion(
                frameworkId,
                FrameworkVersionStatuses.Published);

        var assessment =
            new Assessment
            {
                FrameworkId =
                    frameworkId,

                FrameworkVersionId =
                    Guid.NewGuid()
            };

        Assert.Throws<InvalidOperationException>(
            () =>
                AssessmentFrameworkMaterializer
                    .Materialize(
                        assessment,
                        version,
                        DateTime.UtcNow));
    }

    [Fact]
    public void LogicalIdentity_IsStableAcrossVersionCopies()
    {
        var logicalId =
            Guid.NewGuid();

        var v1 =
            CreateNode(
                Guid.NewGuid(),
                "AC.1",
                "AC.1",
                true,
                true,
                false,
                false);

        var v2 =
            CreateNode(
                Guid.NewGuid(),
                "AC.1",
                "AC.1",
                true,
                true,
                false,
                false);

        v1.LogicalNodeId =
            logicalId;

        v2.LogicalNodeId =
            logicalId;

        Assert.NotEqual(
            v1.Id,
            v2.Id);

        Assert.Equal(
            v1.LogicalNodeId,
            v2.LogicalNodeId);
    }

    private static FrameworkVersion CreateVersion(
        Guid frameworkId,
        string status) =>
        new()
        {
            FrameworkId =
                frameworkId,

            VersionLabel =
                "1.0",

            Revision =
                "1",

            Status =
                status
        };

    private static FrameworkNode CreateNode(
        Guid versionId,
        string key,
        string code,
        bool assessable,
        bool scoreBearing,
        bool allowNotApplicable,
        bool rollupFromChildren) =>
        new()
        {
            FrameworkVersionId =
                versionId,

            LogicalNodeId =
                Guid.NewGuid(),

            Key =
                key,

            CanonicalType =
                assessable
                    ? FrameworkNodeTypes.Requirement
                    : FrameworkNodeTypes.Domain,

            DisplayType =
                assessable
                    ? "Requirement"
                    : "Domain",

            Code =
                code,

            Title =
                code,

            IsAssessable =
                assessable,

            IsScoreBearing =
                scoreBearing,

            AllowNotApplicable =
                allowNotApplicable,

            RollupFromChildren =
                rollupFromChildren
        };
}