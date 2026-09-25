namespace Arty.Api.Tests;

public sealed class WorkManagementWorkspaceEndpointContractTests
{
    private static readonly string RepositoryRoot =
        FindRepositoryRoot();

    private static readonly string EndpointSource =
        File.ReadAllText(
            Path.Combine(
                RepositoryRoot,
                "apps",
                "arty-api",
                "Endpoints",
                "WorkManagementEndpoints.cs"));

    private static readonly string ServiceSource =
        File.ReadAllText(
            Path.Combine(
                RepositoryRoot,
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "WorkManagement",
                "WorkManagementWorkspaceReadService.cs"));

    [Fact]
    public void WorkspaceRoutes_AreAdditiveToCanonicalWorkApi()
    {
        Assert.Contains(
            "\"/workspace/items\"",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"/workspace/items/{workItemId:guid}\"",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"/items\"",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "STEP240OBR35BB1_TASK_WORKSPACE_ENDPOINTS",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void WorkspaceRoutes_RequireCanonicalWorkViewPermission()
    {
        var workspaceStart =
            EndpointSource.IndexOf(
                "STEP240OBR35BB1_TASK_WORKSPACE_ENDPOINTS",
                StringComparison.Ordinal);

        Assert.True(
            workspaceStart >=
                0);

        var workspaceSource =
            EndpointSource[
                workspaceStart..];

        Assert.Contains(
            "ArtyPermissions.Work.View",
            workspaceSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void MyTasks_IsServerAuthoritative()
    {
        Assert.Contains(
            "AssignedToMeOnly",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentWorkItemAssignment",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.UserId",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "OwnerUserId",
            ServiceSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AssessmentNarrowedContexts_AreFailClosed()
    {
        Assert.Contains(
            "current.AssessmentId.HasValue",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "requestedAssessmentId",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "The requested Task scope is not available",
            ServiceSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void WorkspaceProjection_IncludesCanonicalRelationshipsAndHistory()
    {
        Assert.Contains(
            "AssessmentWorkItemLink",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceChangeReview",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentWorkItemHistory",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "TargetStableKey",
            ServiceSource,
            StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps",
                        "arty-api",
                        "Arty.Api.csproj")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Arty repository root could not be located.");
    }
}