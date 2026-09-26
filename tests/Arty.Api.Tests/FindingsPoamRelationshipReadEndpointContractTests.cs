using Xunit;

namespace Arty.Api.Tests;

public sealed class
    FindingsPoamRelationshipReadEndpointContractTests
{
    private static readonly string Source =
        File.ReadAllText(
            RepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "FindingsPoamRelationshipReadEndpoints.cs"));

    [Fact]
    public void UsesCanonicalRelationshipEntities()
    {
        foreach (
            var marker
            in new[]
            {
                "AssessmentFindingLink",
                "AssessmentPoamPlan",
                "AssessmentPoamItem",
                "AssessmentWorkItemLink",
                "AssessmentWorkItem",
                "ComplianceChangeReview",
                "ComplianceDevice"
            })
        {
            Assert.Contains(
                marker,
                Source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void RejectsExternalGrantAndRequiresComplianceTargetAuthority()
    {
        Assert.Contains(
            "AccessPath.ExternalGrant",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsTargetPolicy",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.Workspace.View",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AppliesPermissionAwareRelationshipProjection()
    {
        Assert.Contains(
            "ArtyPermissions.Work.View",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.View",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Finding.View",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.Devices.View",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AppliesSubjectAwareChangeReviewAuthorization()
    {
        Assert.Contains(
            "CanAccessSubject",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.ChangeReviews.View",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CategoryKey",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void UsesCanonicalTaskLinkKinds()
    {
        Assert.Contains(
            "WorkItemLinkTypes.Finding",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "WorkItemLinkTypes.PoamPlan",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "WorkItemLinkTypes.PoamItem",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void UsesCanonicalFindingDeviceRelationship()
    {
        Assert.Contains(
            "ComplianceOperationsAutomationFindingContracts",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".DeviceLinkType",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceDevice",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ResolvesPoamItemToContainingPlanForNavigation()
    {
        Assert.Contains(
            "/poam/items/{itemId:guid}/route",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "PoamItemRouteResponse",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "item.PlanId",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RelationshipProjectionIsReadOnly()
    {
        Assert.DoesNotContain(
            "SaveChanges",
            Source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".Remove(",
            Source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ExecuteDelete",
            Source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ExecuteUpdate",
            Source,
            StringComparison.Ordinal);
    }

    private static string RepositoryFile(
        params string[] segments)
    {
        var current =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        current.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        current.FullName,
                        "tests")))
            {
                return Path.Combine(
                    new[]
                    {
                        current.FullName
                    }
                    .Concat(
                        segments)
                    .ToArray());
            }

            current =
                current.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be resolved.");
    }
}
