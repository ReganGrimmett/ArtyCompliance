using System;
using System.IO;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceEntraPrivilegedLiveReadProjectionContractTests
{
    [Fact]
    public void
        Live_validator_uses_canonical_privileged_access_read_service()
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
            "STEP240OBR33CR3GR3_LIVE_PRIVILEGED_READ_PROJECTION",
            "ComplianceOperationsPrivilegedAccessReadService",
            "ComplianceOperationsPrivilegedAccessListQuery",
            "PrivilegedReadTotalCount",
            "PrivilegedReadDistinctUserCount",
            "PrivilegedReadDirectCount",
            "PrivilegedReadGroupBasedCount",
            "PrivilegedReadProjectionValidated",
            "privileged_read_projection_invalid"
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
        Live_command_surfaces_privileged_read_projection_acceptance()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        foreach (var marker in new[]
        {
            "privilegedReadTotal={state.PrivilegedReadTotalCount}",
            "privilegedReadUsers={state.PrivilegedReadDistinctUserCount}",
            "privilegedReadDirect={state.PrivilegedReadDirectCount}",
            "privilegedReadGroupBased={state.PrivilegedReadGroupBasedCount}",
            "privilegedReadValid={state.PrivilegedReadProjectionValidated}"
        })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }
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