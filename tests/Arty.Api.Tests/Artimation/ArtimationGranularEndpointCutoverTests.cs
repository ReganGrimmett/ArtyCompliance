using System.Text.RegularExpressions;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationGranularEndpointCutoverTests
{
    [Fact]
    public void Existing_artimation_endpoints_use_granular_authorities()
    {
        var root =
            FindRepositoryRoot();

        var job =
            Compact(
                File.ReadAllText(
                    Path.Combine(
                        root,
                        "apps",
                        "arty-api",
                        "Endpoints",
                        "ArtimationJobEndpoints.cs")));

        var evidence =
            Compact(
                File.ReadAllText(
                    Path.Combine(
                        root,
                        "apps",
                        "arty-api",
                        "Endpoints",
                        "ArtimationEvidenceEndpoints.cs")));

        Assert.Equal(
            2,
            Regex.Matches(
                job,
                Regex.Escape(
                    "ArtyPermissions.Artimation.Runs.View"))
                .Count);

        Assert.Equal(
            4,
            Regex.Matches(
                job,
                Regex.Escape(
                    "ArtyPermissions.Artimation.Collection.Collect"))
                .Count);

        Assert.Equal(
            2,
            Regex.Matches(
                job,
                Regex.Escape(
                    "ArtyPermissions.Artimation.Runs.Cancel"))
                .Count);

        Assert.Contains(
            ".RequirePermission(ArtyPermissions.Artimation.Evidence.View)",
            evidence,
            StringComparison.Ordinal);
        Assert.Contains(
            "ArtimationWorkspaceAuthority.Require(current,organizationId,ArtyPermissions.Artimation.Evidence.View)",
            evidence,
            StringComparison.Ordinal);

        foreach (var legacy in new[]
        {
            "ArtyPermissions.Artimation.View",
            "ArtyPermissions.Artimation.Execute",
            "ArtyPermissions.Artimation.Manage",
            "ArtyPermissions.Artimation.Cancel"
        })
        {
            Assert.DoesNotContain(
                legacy,
                job,
                StringComparison.Ordinal);

            Assert.DoesNotContain(
                legacy,
                evidence,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Migration_registers_every_canonical_granular_permission()
    {
        var migration =
            ReadMigration();

        var expected =
            new[]
            {
            "artimation.audit.export",
            "artimation.audit.view",
            "artimation.automation.activate",
            "artimation.automation.deactivate",
            "artimation.automation.edit",
            "artimation.automation.publish",
            "artimation.automation.view",
            "artimation.collect",
            "artimation.collect.bulk",
            "artimation.evidence.download",
            "artimation.evidence.view",
            "artimation.runner.admin",
            "artimation.runs.cancel",
            "artimation.runs.diagnostics.view",
            "artimation.runs.rerun",
            "artimation.runs.retry",
            "artimation.runs.view",
            "artimation.schedule.manage",
            "artimation.schedule.pause",
            "artimation.schedule.resume",
            "artimation.script.edit",
            "artimation.script.execute",
            "artimation.script.view",
            "artimation.validation.manage",
            "artimation.validation.test"
            };

        Assert.Equal(
            25,
            expected.Length);

        foreach (var permission in expected)
        {
            Assert.Contains(
                "'" + permission + "'",
                migration,
                StringComparison.Ordinal);
        }

        Assert.Contains(
            "INSERT INTO permissions",
            migration,
            StringComparison.Ordinal);

        Assert.Contains(
            "INSERT INTO role_permissions",
            migration,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Legacy_grants_are_backfilled_without_removing_legacy_permissions()
    {
        var migration =
            ReadMigration();

        foreach (var legacy in new[]
        {
            "artimation.view",
            "artimation.execute",
            "artimation.manage",
            "artimation.cancel"
        })
        {
            Assert.Contains(
                "'" + legacy + "'",
                migration,
                StringComparison.Ordinal);
        }

        Assert.Equal(
            4,
            Regex.Matches(
                migration,
                "WHERE legacy\\.\"Name\"\\s*=")
                .Count);
    }

    private static string Compact(
        string source)
    {
        return Regex.Replace(
            source,
            @"\s+",
            string.Empty);
    }

    private static string ReadMigration()
    {
        return File.ReadAllText(
            Path.Combine(
                FindRepositoryRoot(),
                "apps",
                "arty-api",
                "Migrations",
                "20261001193000_Step241C3ArtimationGranularPermissionBackfill.cs"));
    }

    private static string FindRepositoryRoot()
    {
        var current =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        current.FullName,
                        "ArtyCompliance.sln")))
            {
                return current.FullName;
            }

            current =
                current.Parent;
        }

        throw new InvalidOperationException(
            "Could not locate the ArtyCompliance repository root.");
    }
}