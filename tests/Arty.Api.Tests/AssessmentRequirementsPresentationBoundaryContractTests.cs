using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    AssessmentRequirementsPresentationBoundaryContractTests
{
    [Fact]
    public void
        ObjectiveContract_PreservesCanonicalControlAndObjectiveContext()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionContracts.cs");

        foreach (
            var required in new[]
            {
                "AssessmentFrameworkNodeId",
                "ObjectiveId",
                "ObjectiveTitle",
                "ControlId",
                "ControlTitle"
            })
        {
            Assert.Contains(
                required,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        ObjectiveContract_DoesNotCreatePresentationOnlyHeaderFields()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionContracts.cs");

        foreach (
            var forbidden in new[]
            {
                "ObjectivesLabel",
                "RequirementLabel",
                "ObjectiveCollectionTitle",
                "ObjectiveCollectionDescription"
            })
        {
            Assert.DoesNotContain(
                forbidden,
                source,
                StringComparison.Ordinal);
        }
    }

    private static string ReadRepositoryFile(
        params string[] pathParts)
    {
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            var candidate =
                Path.Combine(
                    new[]
                    {
                        current.FullName
                    }
                    .Concat(pathParts)
                    .ToArray());

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            current =
                current.Parent;
        }

        throw new FileNotFoundException(
            $"Repository source was not found: {string.Join(Path.DirectorySeparatorChar, pathParts)}");
    }
}