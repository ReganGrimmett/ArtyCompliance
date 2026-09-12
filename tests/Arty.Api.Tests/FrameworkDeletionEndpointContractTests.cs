using System.Text.RegularExpressions;

namespace Arty.Api.Tests.Frameworks;

public sealed class
    FrameworkDeletionEndpointContractTests
{
    [Fact]
    public void
        Deletion_eligibility_requires_framework_manage()
    {
        var source =
            ReadRepositoryFile(
                "apps/arty-api/Endpoints/FrameworksEndpoints.cs");

        Assert.Contains(
            "STEP238JA_DELETION_ELIGIBILITY_ROUTE",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            new Regex(
                @"deletion-eligibility[\s\S]{0,300}Framework\.Manage",
                RegexOptions.CultureInvariant),
            source);
    }

    [Fact]
    public void
        Permanent_delete_uses_canonical_reference_inspector()
    {
        var source =
            ReadRepositoryFile(
                "apps/arty-api/Endpoints/FrameworksEndpoints.cs");

        Assert.Contains(
            "STEP238JA_CANONICAL_REFERENCE_GUARD",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "FrameworkDeletionReferenceInspector",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "var hasReferences =",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        string relativePath)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate =
                Path.Combine(
                    directory.FullName,
                    relativePath.Replace(
                        '/',
                        Path.DirectorySeparatorChar));

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            relativePath);
    }
}