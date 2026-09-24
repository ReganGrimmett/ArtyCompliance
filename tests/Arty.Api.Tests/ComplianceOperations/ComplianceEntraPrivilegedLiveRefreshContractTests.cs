using System;
using System.IO;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceEntraPrivilegedLiveRefreshContractTests
{
    [Fact]
    public void
        Privileged_collection_always_unions_base_active_assignments_with_optional_Pim_enrichment()
    {
        var source =
            ReadCollector();

        Assert.Contains(
            "STEP240OBR33CR3GR1_ACTIVE_SOURCE_UNION",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "var baseSink =",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CollectBaseAssignmentsAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "var pimSink =",
            source,
            StringComparison.Ordinal);

        var baseCollection =
            source.IndexOf(
                "CollectBaseAssignmentsAsync(",
                StringComparison.Ordinal);

        var pimCapabilityCheck =
            source.IndexOf(
                "if (!CanCollectPim(",
                baseCollection,
                StringComparison.Ordinal);

        Assert.True(
            baseCollection >= 0);

        Assert.True(
            pimCapabilityCheck >
            baseCollection);
    }

    [Fact]
    public void
        Active_Pim_schedule_enriches_the_base_assignment_identity()
    {
        var source =
            ReadCollector();

        Assert.Contains(
            "preferRoleAssignmentOriginId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"roleAssignmentOriginId\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "sourceAssignmentIdPrefix:" +
            Environment.NewLine +
            "                    \"base:\"",
            source.Replace(
                "\r\n",
                "\n",
                StringComparison.Ordinal)
                .Replace(
                    "\n",
                    Environment.NewLine,
                    StringComparison.Ordinal),
            StringComparison.Ordinal);

        Assert.Contains(
            "preferRoleAssignmentOriginId:" +
            Environment.NewLine +
            "                    true",
            source.Replace(
                "\r\n",
                "\n",
                StringComparison.Ordinal)
                .Replace(
                    "\n",
                    Environment.NewLine,
                    StringComparison.Ordinal),
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Group_based_privileged_assignments_continue_to_expand_current_transitive_users()
    {
        var source =
            ReadCollector();

        Assert.Contains(
            "/transitiveMembers/microsoft.graph.user?$select=id",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsPrivilegedAssignmentPaths" +
            Environment.NewLine +
            "                            .GroupBased",
            source.Replace(
                "\r\n",
                "\n",
                StringComparison.Ordinal)
                .Replace(
                    "\n",
                    Environment.NewLine,
                    StringComparison.Ordinal),
            StringComparison.Ordinal);
    }

    private static string ReadCollector()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate =
                Path.Combine(
                    directory.FullName,
                    "apps",
                    "arty-api",
                    "Services",
                    "ComplianceOperations",
                    "Microsoft",
                    "ComplianceEntraCollectors.cs");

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
            "Repository root containing ComplianceEntraCollectors.cs could not be located.");
    }
}