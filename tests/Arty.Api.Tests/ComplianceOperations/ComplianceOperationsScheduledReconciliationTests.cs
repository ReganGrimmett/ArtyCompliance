using Arty.Api.Services.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsScheduledReconciliationTests
{
    [Fact]
    public void First_failure_retries_after_five_minutes()
    {
        Assert.Equal(
            TimeSpan.FromMinutes(
                5),
            ComplianceOperationsScheduledReconciliationRules
                .FailureRetryDelay(
                    1));
    }

    [Fact]
    public void Second_failure_retries_after_fifteen_minutes()
    {
        Assert.Equal(
            TimeSpan.FromMinutes(
                15),
            ComplianceOperationsScheduledReconciliationRules
                .FailureRetryDelay(
                    2));
    }

    [Fact]
    public void Third_failure_retries_after_one_hour()
    {
        Assert.Equal(
            TimeSpan.FromHours(
                1),
            ComplianceOperationsScheduledReconciliationRules
                .FailureRetryDelay(
                    3));
    }

    [Fact]
    public void Repeated_failures_are_capped_at_four_hours()
    {
        Assert.Equal(
            TimeSpan.FromHours(
                4),
            ComplianceOperationsScheduledReconciliationRules
                .FailureRetryDelay(
                    12));
    }

    [Fact]
    public void Unconfigured_source_is_never_scheduled()
    {
        var now =
            Utc(
                18,
                0);

        Assert.False(
            ComplianceOperationsScheduledReconciliationRules
                .ShouldAttempt(
                    Health(
                        configured:
                            false,
                        status:
                            ComplianceOperationsSourceHealthStatuses
                                .NotConfigured,
                        due:
                            true,
                        lastFailure:
                            null,
                        failures:
                            0),
                    now));
    }

    [Fact]
    public void Syncing_source_is_never_scheduled_again()
    {
        var now =
            Utc(
                18,
                0);

        Assert.False(
            ComplianceOperationsScheduledReconciliationRules
                .ShouldAttempt(
                    Health(
                        configured:
                            true,
                        status:
                            ComplianceOperationsSourceHealthStatuses
                                .Syncing,
                        due:
                            true,
                        lastFailure:
                            null,
                        failures:
                            0),
                    now));
    }

    [Fact]
    public void Normal_due_source_is_scheduled()
    {
        var now =
            Utc(
                18,
                0);

        Assert.True(
            ComplianceOperationsScheduledReconciliationRules
                .ShouldAttempt(
                    Health(
                        configured:
                            true,
                        status:
                            ComplianceOperationsSourceHealthStatuses
                                .Healthy,
                        due:
                            true,
                        lastFailure:
                            null,
                        failures:
                            0),
                    now));
    }

    [Fact]
    public void Failed_source_waits_for_retry_backoff()
    {
        var now =
            Utc(
                18,
                0);

        Assert.False(
            ComplianceOperationsScheduledReconciliationRules
                .ShouldAttempt(
                    Health(
                        configured:
                            true,
                        status:
                            ComplianceOperationsSourceHealthStatuses
                                .Failed,
                        due:
                            false,
                        lastFailure:
                            now.AddMinutes(
                                -4),
                        failures:
                            1),
                    now));

        Assert.True(
            ComplianceOperationsScheduledReconciliationRules
                .ShouldAttempt(
                    Health(
                        configured:
                            true,
                        status:
                            ComplianceOperationsSourceHealthStatuses
                                .Failed,
                        due:
                            false,
                        lastFailure:
                            now.AddMinutes(
                                -5),
                        failures:
                            1),
                    now));
    }

    [Fact]
    public void Scheduler_idempotency_is_stable_inside_same_bucket()
    {
        var first =
            ComplianceOperationsScheduledReconciliationRules
                .ScheduledIdempotencyKey(
                    ComplianceOperationsSourceKeys.Entra,
                    Utc(
                        18,
                        1));

        var second =
            ComplianceOperationsScheduledReconciliationRules
                .ScheduledIdempotencyKey(
                    ComplianceOperationsSourceKeys.Entra,
                    Utc(
                        18,
                        4));

        Assert.Equal(
            first,
            second);

        Assert.Equal(
            "scheduled:entra:202609151800",
            first);
    }

    [Fact]
    public void Scheduler_idempotency_changes_in_next_bucket()
    {
        var first =
            ComplianceOperationsScheduledReconciliationRules
                .ScheduledIdempotencyKey(
                    ComplianceOperationsSourceKeys.Intune,
                    Utc(
                        18,
                        4));

        var second =
            ComplianceOperationsScheduledReconciliationRules
                .ScheduledIdempotencyKey(
                    ComplianceOperationsSourceKeys.Intune,
                    Utc(
                        18,
                        5));

        Assert.NotEqual(
            first,
            second);
    }

    [Fact]
    public void Expected_multi_instance_conflicts_are_not_source_failures()
    {
        Assert.True(
            ComplianceOperationsScheduledReconciliationRules
                .IsExpectedConcurrencyConflict(
                    new ComplianceMicrosoftRuntimeException(
                        409,
                        "compliance.microsoft.sync.concurrent_start",
                        "Concurrent.")));

        Assert.True(
            ComplianceOperationsScheduledReconciliationRules
                .IsExpectedConcurrencyConflict(
                    new ComplianceMicrosoftRuntimeException(
                        409,
                        "compliance.azure.sync.idempotency_in_progress_or_terminal",
                        "Concurrent.")));

        Assert.False(
            ComplianceOperationsScheduledReconciliationRules
                .IsExpectedConcurrencyConflict(
                    new ComplianceMicrosoftRuntimeException(
                        409,
                        "compliance.microsoft.sync.idempotency_binding_mismatch",
                        "Binding changed.")));
    }

    [Fact]
    public void Hosted_scheduler_uses_trusted_authority_without_user_impersonation()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsScheduledReconciliationService.cs");

        Assert.Contains(
            ".CreateForTrustedMaintenanceAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "STEP240DH3_SYSTEM_EXECUTION_HAS_NO_USER_ACTOR",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationAuthorityStates",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "organization.IsActive",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsSyncModes.Full",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ICurrentSecurityContext",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "AccessPath.DirectMember",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "AccessPath.ExternalGrant",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_registers_sweep_and_hosted_worker()
    {
        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "ComplianceOperationsScheduledReconciliationSweepService",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsScheduledReconciliationHostedService",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "AddHostedService",
            program,
            StringComparison.Ordinal);
    }

    private static
        ComplianceOperationsSourceHealthResult
        Health(
            bool configured,
            string status,
            bool due,
            DateTime? lastFailure,
            int failures) =>
        new(
            ComplianceOperationsSourceKeys.Entra,
            true,
            configured,
            status,
            null,
            null,
            null,
            lastFailure,
            null,
            48,
            24,
            null,
            failures,
            due);

    private static DateTime Utc(
        int hour,
        int minute) =>
        new(
            2026,
            9,
            15,
            hour,
            minute,
            0,
            DateTimeKind.Utc);

    private static string ReadRepositoryFile(
        params string[] segments) =>
        File.ReadAllText(
            Path.Combine(
                new[]
                {
                    FindRepositoryRoot()
                }
                .Concat(
                    segments)
                .ToArray()));

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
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
                        "shared")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}