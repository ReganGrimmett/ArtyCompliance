namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsManualSyncChangeReviewHandoffContractTests
{
    [Fact]
    public void Manual_sync_waits_for_change_review_handoff_before_success()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsSourceEndpoints.cs");

        var manualStart =
            source.IndexOf(
                "ManualSyncAsync(",
                StringComparison.Ordinal);

        var runtimeFailure =
            source.IndexOf(
                "private static IResult RuntimeFailure(",
                StringComparison.Ordinal);

        Assert.True(
            manualStart >= 0 &&
            runtimeFailure > manualStart);

        var method =
            source[
                manualStart..
                runtimeFailure];

        var dispatch =
            method.IndexOf(
                "await dispatcher.DispatchAsync(",
                StringComparison.Ordinal);

        var scopedMaterialization =
            method.IndexOf(
                ".ProcessPendingForSyncRunsAsync(",
                StringComparison.Ordinal);

        var backlogDrain =
            method.IndexOf(
                ".ProcessPendingAsync(",
                StringComparison.Ordinal);

        var success =
            method.IndexOf(
                "return Results.Ok(",
                StringComparison.Ordinal);

        Assert.True(
            dispatch >= 0);

        Assert.True(
            scopedMaterialization >
            dispatch);

        Assert.True(
            backlogDrain >
            scopedMaterialization);

        Assert.True(
            success >
            backlogDrain);

        Assert.Contains(
            "ArtyDbContext controlPlane",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "db.ChangeTracker.Clear();",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "result.Runs",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.SyncRunId",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "STEP240OBR33CR3B_MANUAL_SYNC_CHANGE_REVIEW_HANDOFF",
            method,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Sync_run_materialization_is_target_and_run_scoped()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewMaterializationService.cs");

        Assert.Contains(
            "ProcessPendingForSyncRunsAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "STEP240OBR33CR3B_SYNC_RUN_MATERIALIZATION",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "change.TargetOrganizationId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "observation.TargetOrganizationId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "observation.SyncRunId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "normalizedSyncRunIds.Contains(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "change.TriggerObservationId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsNormalizedChangeStates",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Pending",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "MaterializeOneWithRetryAsync(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Manual_sync_security_boundary_still_precedes_tenant_and_control_plane_work()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsSourceEndpoints.cs");

        var manualStart =
            source.IndexOf(
                "ManualSyncAsync(",
                StringComparison.Ordinal);

        var runtimeFailure =
            source.IndexOf(
                "private static IResult RuntimeFailure(",
                StringComparison.Ordinal);

        var method =
            source[
                manualStart..
                runtimeFailure];

        var externalGrant =
            method.IndexOf(
                "AccessPath.ExternalGrant",
                StringComparison.Ordinal);

        var permission =
            method.IndexOf(
                ".Sources",
                StringComparison.Ordinal);

        var tenantOpen =
            method.IndexOf(
                "await resolver.CreateAsync(",
                StringComparison.Ordinal);

        var materialization =
            method.IndexOf(
                "new ComplianceOperationsChangeReviewMaterializationService(",
                StringComparison.Ordinal);

        Assert.True(
            externalGrant >= 0);

        Assert.True(
            permission >
            externalGrant);

        Assert.True(
            tenantOpen >
            permission);

        Assert.True(
            materialization >
            tenantOpen);
    }

    [Fact]
    public void Periodic_worker_remains_the_durable_fallback()
    {
        var worker =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewMaterializationWorker.cs");

        Assert.Contains(
            "PeriodicTimer",
            worker,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ProcessPendingAsync(",
            worker,
            StringComparison.Ordinal);

        Assert.Contains(
            ".CreateForTrustedMaintenanceAsync(",
            worker,
            StringComparison.Ordinal);

        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "AddHostedService<",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ComplianceOperationsChangeReviewMaterializationWorker>();",
            program,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] parts)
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
                    .Concat(parts)
                    .ToArray());

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            $"Repository file '{string.Join("/", parts)}' was not found.");
    }
}