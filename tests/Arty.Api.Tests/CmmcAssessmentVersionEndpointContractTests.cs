using System.Text.RegularExpressions;

namespace Arty.Api.Tests.Frameworks;

public sealed class CmmcAssessmentVersionEndpointContractTests
{
    [Fact]
    public void AssessmentEndpoints_EnforceCurrentCmmcVersionForNewAssessments()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentsEndpoints.cs");

        Assert.Equal(
            2,
            Regex.Matches(
                source,
                @"CmmcAssessmentVersionRules\s*\.\s*CanCreateAgainstVersion\s*\(")
                .Count);

        Assert.Equal(
            2,
            Regex.Matches(
                source,
                Regex.Escape(
                    "New CMMC assessments must use the current authoritative framework version."))
                .Count);

        Assert.Contains(
            "request.TargetFrameworkVersionId",
            source);

        Assert.Contains(
            "request.FrameworkVersionId",
            source);

        Assert.Contains(
            "CurrentPublishedVersionId",
            source);
    }

    private static string ReadSource(
        params string[] segments)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var path =
                Path.Combine(
                    new[]
                    {
                        directory.FullName
                    }
                    .Concat(segments)
                    .ToArray());

            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            "Repository source file was not found.");
    }
}