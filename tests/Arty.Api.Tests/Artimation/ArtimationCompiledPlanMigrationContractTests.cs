using System.Text.RegularExpressions;
using Xunit;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationCompiledPlanMigrationContractTests
{
    [Fact]
    public void Migration_adds_only_nullable_compiled_plan_columns()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Migrations",
                "20261001213500_Step241D2ArtimationCompiledPlans.cs");

        foreach (var column in new[]
        {
            "ExecutablePlanJson",
            "ExecutablePlanFingerprint",
            "ExecutablePlanSchemaVersion",
            "WorkflowCompatibilityMode"
        })
        {
            Assert.Matches(
                new Regex(
                    "name:\\s*\"" +
                    Regex.Escape(column) +
                    "\"[\\s\\S]{0,300}?nullable:\\s*true",
                    RegexOptions.CultureInvariant),
                source);
        }

        Assert.DoesNotContain(
            "migrationBuilder.Sql",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "UPDATE artimation_versions",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "DELETE FROM artimation_versions",
            source,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Tenant_snapshot_contains_nullable_compiled_plan_contract()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Migrations",
                "TenantDbContextModelSnapshot.cs");

        Assert.Contains(
            "ExecutablePlanJson",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ExecutablePlanFingerprint",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ExecutablePlanSchemaVersion",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "WorkflowCompatibilityMode",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] relativePath)
    {
        var current =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            var candidate =
                Path.Combine(
                    new[]
                    {
                        current.FullName
                    }
                    .Concat(relativePath)
                    .ToArray());

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            current =
                current.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be resolved.");
    }
}