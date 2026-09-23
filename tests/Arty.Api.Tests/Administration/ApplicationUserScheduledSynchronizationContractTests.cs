namespace Arty.Api.Tests.Administration;

public sealed class
    ApplicationUserScheduledSynchronizationContractTests
{
    [Fact]
    public void Scheduled_path_is_server_owned_and_preserves_manual_authorization()
    {
        var synchronization =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "Administration",
                "ApplicationUserSynchronizationService.cs");

        var start =
            synchronization.IndexOf(
                "SynchronizeScheduledAsync(",
                StringComparison.Ordinal);

        var end =
            synchronization.IndexOf(
                "public async Task<ApplicationUserSynchronizationHealthResult>",
                start,
                StringComparison.Ordinal);

        Assert.True(
            start >= 0);

        Assert.True(
            end > start);

        var scheduled =
            synchronization[
                start..
                end];

        Assert.DoesNotContain(
            "directory.RequireManagementAsync",
            scheduled,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateScheduledSecurityContextAsync",
            scheduled,
            StringComparison.Ordinal);

        Assert.Contains(
            "AccessPath =\n                    \"System\"",
            scheduled,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequestedByUserId =\n                    version.ApprovedByUserId",
            scheduled,
            StringComparison.Ordinal);

        Assert.Contains(
            "systemExecution:\n                    true",
            scheduled,
            StringComparison.Ordinal);

        var endpoint =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ApplicationUserSynchronizationEndpoints.cs");

        Assert.Contains(
            ".RequirePermission(ArtyPermissions.Users.View)",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            ".RequirePermission(ArtyPermissions.Users.Manage)",
            endpoint,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Scheduled_audit_does_not_impersonate_the_source_approver()
    {
        var synchronization =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "Administration",
                "ApplicationUserSynchronizationService.cs");

        Assert.Contains(
            "UserId = systemExecution\n            ? null",
            synchronization,
            StringComparison.Ordinal);

        Assert.Contains(
            "AccessPath = systemExecution\n            ? \"System\"",
            synchronization,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"ScheduledEnterpriseApplicationSync\"",
            synchronization,
            StringComparison.Ordinal);

        Assert.Contains(
            "Approval provenance only",
            synchronization,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Routine_worker_is_bounded_idempotent_and_uses_approved_sources()
    {
        var worker =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "Administration",
                "ApplicationUserScheduledSynchronizationHostedService.cs");

        Assert.Contains(
            "BackgroundService",
            worker,
            StringComparison.Ordinal);

        Assert.Contains(
            "ApplicationUserSync:RoutineIntervalMinutes",
            worker,
            StringComparison.Ordinal);

        Assert.Contains(
            "minutes is < 1 or > 1440",
            worker,
            StringComparison.Ordinal);

        Assert.Contains(
            "version.IsEnabled",
            worker,
            StringComparison.Ordinal);

        Assert.Contains(
            "BuildIdempotencyKey(",
            worker,
            StringComparison.Ordinal);

        Assert.Contains(
            "application-user-routine:",
            worker,
            StringComparison.Ordinal);

        Assert.Contains(
            "SynchronizeScheduledAsync(",
            worker,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ICurrentSecurityContext",
            worker,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_registers_routine_worker_and_explicit_validation_sweep()
    {
        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "ApplicationUserScheduledSynchronizationSweepService",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "AddHostedService<Arty.Api.Services.Administration.ApplicationUserScheduledSynchronizationHostedService>()",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "--run-application-user-sync-sweep",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "APPLICATION_USER_SYNC_SWEEP|",
            program,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Scheduled_preview_boundary_uses_trusted_maintenance_and_is_not_public()
    {
        var synchronization =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "Administration",
                "ApplicationUserSynchronizationService.cs");

        var scheduledStart =
            synchronization.IndexOf(
                "SynchronizeScheduledAsync(",
                StringComparison.Ordinal);

        var scheduledEnd =
            synchronization.IndexOf(
                "public async Task<ApplicationUserSynchronizationHealthResult>",
                scheduledStart,
                StringComparison.Ordinal);

        Assert.True(
            scheduledStart >= 0);

        Assert.True(
            scheduledEnd > scheduledStart);

        var scheduled =
            synchronization[
                scheduledStart..
                scheduledEnd];

        Assert.Contains(
            "previews.PreviewScheduledAsync(",
            scheduled,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "previews.PreviewAsync(",
            scheduled,
            StringComparison.Ordinal);

        Assert.Contains(
            "ValidateScheduledConfigurationAsync(",
            scheduled,
            StringComparison.Ordinal);

        var preview =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "Administration",
                "ApplicationUserSyncPreviewService.cs");

        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            preview,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResolveForScheduledSynchronizationAsync",
            preview,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"System\"",
            preview,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"ScheduledEnterpriseApplicationSync\"",
            preview,
            StringComparison.Ordinal);

        var endpoint =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ApplicationUserSyncPreviewEndpoints.cs");

        Assert.Contains(
            "service.PreviewAsync(",
            endpoint,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "PreviewScheduledAsync(",
            endpoint,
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
                    .Concat(
                        parts)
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
            "Repository source file could not be located.");
    }
}
