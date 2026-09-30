using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceDefenderPackageCorsContractTests
{
    [Fact]
    public void
        Development_portal_cors_exposes_governed_defender_package_headers()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        const string policyMarker =
            "options.AddPolicy(\"ArtyPortalDevelopment\"";

        var policyStart =
            source.IndexOf(
                policyMarker,
                StringComparison.Ordinal);

        Assert.True(
            policyStart >= 0);

        var policyWindowLength =
            Math.Min(
                1600,
                source.Length -
                    policyStart);

        var policy =
            source.Substring(
                policyStart,
                policyWindowLength);

        Assert.Contains(
            ".WithExposedHeaders(",
            policy,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"X-Arty-Enrollment-Id\"",
            policy,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"X-Arty-Enrollment-Expires-At\"",
            policy,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"X-Arty-Package-Sha256\"",
            policy,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"Content-Disposition\"",
            policy,
            StringComparison.Ordinal);
    }

    private static string
        ReadRepositoryFile(
            params string[] segments)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (
            directory is not null &&
            !Directory.Exists(
                Path.Combine(
                    directory.FullName,
                    ".git")))
        {
            directory =
                directory.Parent;
        }

        if (directory is null)
        {
            throw new InvalidOperationException(
                "Repository root could not be located.");
        }

        var path =
            segments.Aggregate(
                directory.FullName,
                Path.Combine);

        return File.ReadAllText(
            path);
    }
}