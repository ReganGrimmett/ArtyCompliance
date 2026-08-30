using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    AssessmentRequirementsCanonicalHeaderContractTests
{
    [Fact]
    public void
        AssessmentExecutionContracts_PreserveCanonicalFrameworkIdentityAndTitles()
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
                "ControlId",
                "ControlTitle",
                "ObjectiveId",
                "ObjectiveTitle"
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
        Backend_DoesNotExposePresentationOnlyRequirementCardLabels()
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
                "RequirementLabel",
                "AssessmentObjectiveLabel",
                "ControlCardHeading",
                "ObjectiveCardHeading",
                "ObjectiveLetterHeading",
                "ObjectiveDisplayLabel"
            })
        {
            Assert.DoesNotContain(
                forbidden,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        Backend_DoesNotNormalizeCanonicalObjectiveTitleForCardPresentation()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionContracts.cs");

        Assert.DoesNotContain(
            "NormalizeObjectiveCard",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "StripObjectivePrefix",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ObjectiveCardIdentifier",
            source,
            StringComparison.Ordinal);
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