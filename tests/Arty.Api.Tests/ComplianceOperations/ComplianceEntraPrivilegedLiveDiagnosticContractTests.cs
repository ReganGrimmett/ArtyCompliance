using System;
using System.IO;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceEntraPrivilegedLiveDiagnosticContractTests
{
    [Fact]
    public void
        Live_validator_distinguishes_bound_unbound_observation_and_current_canonical_counts()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraSourceSyncLiveValidationMaintenanceService.cs");

        foreach (var marker in new[]
        {
            "STEP240OBR33CR3GR2R2_PRIVILEGED_DROP_DIAGNOSTICS",
            "PrivilegedTotalBindingCount",
            "PrivilegedUnboundBindingCount",
            "PrivilegedObservationCount",
            "PrivilegedCurrentCanonicalCount",
            "PrivilegedUnboundMatchMethods",
            ".Set<ComplianceSourceObservation>()",
            ".Set<CompliancePrivilegedAssignment>()"
        })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        Live_command_surfaces_privileged_drop_diagnostics_without_secret_material()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        foreach (var marker in new[]
        {
            "privilegedTotal={state.PrivilegedTotalBindingCount}",
            "privilegedUnbound={state.PrivilegedUnboundBindingCount}",
            "privilegedObservations={state.PrivilegedObservationCount}",
            "privilegedCurrentCanonical={state.PrivilegedCurrentCanonicalCount}",
            "privilegedUnboundMethods={state.PrivilegedUnboundMatchMethods}"
        })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }

        Assert.DoesNotContain(
            "CredentialReference={state.",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate =
                Path.Combine(
                    new[]
                    {
                        directory.FullName
                    }
                    .Concat(
                        segments)
                    .ToArray());

            if (File.Exists(
                    candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            $"Repository file was not found: {string.Join("/", segments)}");
    }
}