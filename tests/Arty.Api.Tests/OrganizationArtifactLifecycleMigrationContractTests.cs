using Xunit;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactLifecycleMigrationContractTests
{
    [Fact]
    public void
        MigrationSeparatesLegacyArchiveRowsFromDeletionTombstones()
    {
        var source =
            ReadMigration();

        Assert.Contains(
            "STEP236D_LEGACY_ARCHIVE_BACKFILL",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"IsArchived\" = TRUE",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"IsDeleted\" = FALSE",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"DeletedAtUtc\" = NULL",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"Status\" = 'Archived'",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "UPDATE \"artifacts\"\n                SET\n                    \"IsArchived\" = TRUE\n                WHERE\n                    \"IsDeleted\" = TRUE;",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        DownMigrationReconstitutesLegacyArchiveEncoding()
    {
        var source =
            ReadMigration();

        Assert.Contains(
            "STEP236D_LEGACY_ARCHIVE_ROLLBACK",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"IsDeleted\" = TRUE",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"DeletedAtUtc\" = COALESCE",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"IsArchived\" = TRUE",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CURRENT_TIMESTAMP",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadMigration()
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var migrationDirectory =
                Path.Combine(
                    directory.FullName,
                    "apps",
                    "arty-api",
                    "Data",
                    "Tenant",
                    "Migrations");

            if (
                Directory.Exists(
                    migrationDirectory)
            )
            {
                var matches =
                    Directory
                        .GetFiles(
                            migrationDirectory,
                            "*Step236DArtifactLifecycleSeparation.cs",
                            SearchOption.TopDirectoryOnly)
                        .Where(
                            path =>
                                !path.EndsWith(
                                    ".Designer.cs",
                                    StringComparison.OrdinalIgnoreCase))
                        .ToArray();

                Assert.Single(
                    matches);

                return File.ReadAllText(
                    matches[0]);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}