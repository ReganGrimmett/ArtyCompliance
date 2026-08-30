using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveHistoryRelationshipReconciliationContractTests
{
    [Fact]
    public void
        ObjectiveHistory_IncludesRevokedCanonicalTaskLinksForHistoricalDiscovery()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveConnectedExpansionTenantService.cs");

        var method =
            Between(
                source,
                "GetObjectiveAggregateHistoryAsync(",
                "return history");

        var discovery =
            Between(
                method,
                "var workItemIds =",
                "if (");

        Assert.Contains(
            "AssessmentWorkItemLink",
            discovery,
            StringComparison.Ordinal);

        Assert.Contains(
            "WorkItemLinkTypes",
            discovery,
            StringComparison.Ordinal);

        Assert.Contains(
            ".AssessmentNode",
            discovery,
            StringComparison.Ordinal);

        Assert.Contains(
            "link.TargetId",
            discovery,
            StringComparison.Ordinal);

        Assert.Contains(
            "assessmentNodeId",
            discovery,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "!link.IsRevoked",
            discovery,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.View",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentWorkItemHistory",
            method,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        LiveObjectiveTaskProjection_RemainsActiveLinkOnly()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveConnectedTenantService.cs");

        var taskProjection =
            Between(
                source,
                "if (canViewTasks)",
                "return new");

        Assert.Contains(
            "AssessmentWorkItemLink",
            taskProjection,
            StringComparison.Ordinal);

        Assert.Contains(
            "WorkItemLinkTypes",
            taskProjection,
            StringComparison.Ordinal);

        Assert.Contains(
            ".AssessmentNode",
            taskProjection,
            StringComparison.Ordinal);

        Assert.Contains(
            "!link.IsRevoked",
            taskProjection,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        WorkManagement_PreservesRevokedLinkAndWritesCanonicalHistory()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "WorkManagement",
                "WorkManagementTenantService.cs");

        foreach (
            var required
            in new[]
            {
                "\"LinkCreated\"",
                "\"LinkRevoked\"",
                "link.IsRevoked =",
                "link.RevokedAtUtc =",
                "link.RevokedByUserId =",
                "AssessmentWorkItemHistory"
            })
        {
            Assert.Contains(
                required,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        ObjectiveHistory_DoesNotRepeatAssessmentLevelQaOrPackageEvents()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveConnectedExpansionTenantService.cs");

        var method =
            Between(
                source,
                "GetObjectiveAggregateHistoryAsync(",
                "return history");

        /*
         * These canonical domains are currently Assessment-scoped.
         * They must remain excluded until a deterministic canonical
         * Objective target exists.
         */
        Assert.DoesNotContain(
            "AssessmentQaHistory",
            method,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "AssessmentDocumentCapture",
            method,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "AssessmentClosureSnapshot",
            method,
            StringComparison.Ordinal);
    }

    private static string Between(
        string source,
        string startMarker,
        string endMarker)
    {
        var start =
            source.IndexOf(
                startMarker,
                StringComparison.Ordinal);

        Assert.True(
            start >= 0,
            $"Start marker was not found: {startMarker}");

        var end =
            source.IndexOf(
                endMarker,
                start + startMarker.Length,
                StringComparison.Ordinal);

        Assert.True(
            end > start,
            $"End marker was not found after '{startMarker}': {endMarker}");

        return source.Substring(
            start,
            end - start);
    }

    private static string ReadRepositoryFile(
        params string[] pathParts)
    {
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            var candidate =
                Path.Combine(
                    new[]
                    {
                        current.FullName
                    }
                    .Concat(pathParts)
                    .ToArray());

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            current =
                current.Parent;
        }

        throw new FileNotFoundException(
            $"Repository source was not found: {string.Join(Path.DirectorySeparatorChar, pathParts)}");
    }
}