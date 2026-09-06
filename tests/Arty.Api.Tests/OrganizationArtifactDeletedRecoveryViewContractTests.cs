namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactDeletedRecoveryViewContractTests
{
    [Fact]
    public void
        LibraryQuery_HasExplicitDeletedOnlyProjection()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantContracts.cs");

        Assert.Contains(
            "bool IncludeDeleted = false",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "bool DeletedOnly = false",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        DeletedProjection_RequiresGovernancePermission()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactLibraryEndpoints.cs");

        Assert.Contains(
            "deletedOnly == true",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GovernanceManage",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.HasPermission",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        TenantQuery_SeparatesDeletedOnlyFromArchiveVisibility()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.cs");

        Assert.Contains(
            "if (request.DeletedOnly)",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "artifact.IsDeleted",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "!request.DeletedOnly",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "!artifact.IsArchived",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests"))
            )
            {
                var path =
                    segments.Aggregate(
                        directory.FullName,
                        Path.Combine);

                return File.ReadAllText(
                    path);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}
