using Arty.Api.Data.Tenant.Execution;

namespace Arty.Api.Tests;

public sealed class AssessmentObjectiveContentProjectionContractTests
{
    [Fact]
    public void OperationalWorkspace_ExposesPinnedFrameworkContent()
    {
        var type =
            typeof(
                AssessmentObjectiveOperationalWorkspaceResult);

        foreach (
            var propertyName
            in new[]
            {
                "ObjectiveCode",
                "ObjectiveStatement",
                "ControlCode",
                "ControlStatement",
                "FrameworkSource"
            })
        {
            Assert.NotNull(
                type.GetProperty(
                    propertyName));
        }
    }

    [Fact]
    public void OperationalWorkspace_DoesNotExposeRemovedExecutionFields()
    {
        var type =
            typeof(
                AssessmentObjectiveOperationalWorkspaceResult);

        foreach (
            var propertyName
            in new[]
            {
                "WorkflowStatus",
                "EvaluationState",
                "AssignedAssessorUserId",
                "ObjectiveDueDate",
                "FrameworkVersion"
            })
        {
            Assert.Null(
                type.GetProperty(
                    propertyName));
        }
    }

    [Fact]
    public void FrameworkProjection_UsesAssessmentBoundFrameworkNodes()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveFrameworkContextTenantService.cs");

        Assert.Contains(
            "objective.FrameworkNodeId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "control.FrameworkNodeId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "node.Description",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "OrderByDescending",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "FrameworkVersions",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void OperationalResultBuilder_ConsumesFrameworkProjection()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveOperationalTenantService.cs");

        Assert.Contains(
            "LoadObjectiveFrameworkContextAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "frameworkContext.ObjectiveStatement",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "frameworkContext.ControlStatement",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "frameworkContext.FrameworkSource",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] parts)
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
                        "ArtyCompliance.sln")))
            {
                return File.ReadAllText(
                    Path.Combine(
                        new[]
                        {
                            directory.FullName
                        }
                        .Concat(
                            parts)
                        .ToArray()));
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Arty repository root could not be located.");
    }
}