using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsSourceOperationsTests
{
    [Fact]
    public void Data_sources_default_to_24_hour_reconciliation()
    {
        var configuration =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources)
                .Deserialize<
                    ComplianceDataSourcesConfiguration>(
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions)
            ??
            throw new InvalidOperationException(
                "Default Data Sources configuration is invalid.");

        Assert.Equal(
            ComplianceOperationsSourceKeys.All.Count,
            configuration.Sources.Count);

        Assert.All(
            configuration.Sources,
            source =>
                Assert.Equal(
                    24,
                    source.ReconciliationEveryHours));
    }

    [Fact]
    public void Data_source_reconciliation_cadence_normalizes()
    {
        var configuration =
            DefaultConfiguration();

        configuration.Sources[0]
            .ReconciliationEveryHours =
            12;

        var normalized =
            ComplianceOperationsSettingsSchema
                .Normalize(
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources,
                    JsonSerializer.SerializeToElement(
                        configuration,
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions));

        var roundTrip =
            JsonSerializer.Deserialize<
                ComplianceDataSourcesConfiguration>(
                    normalized.ConfigurationJson,
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions)
            ??
            throw new InvalidOperationException();

        Assert.Equal(
            12,
            roundTrip.Sources[0]
                .ReconciliationEveryHours);
    }

    [Fact]
    public void Invalid_data_source_reconciliation_cadence_is_rejected()
    {
        var configuration =
            DefaultConfiguration();

        configuration.Sources[0]
            .ReconciliationEveryHours =
            0;

        var exception =
            Assert.Throws<
                ComplianceOperationsSettingsValidationException>(
                    () =>
                        ComplianceOperationsSettingsSchema
                            .Normalize(
                                ComplianceOperationsSettingsSectionKeys
                                    .DataSources,
                                JsonSerializer
                                    .SerializeToElement(
                                        configuration,
                                        ComplianceOperationsSettingsDefaults
                                            .JsonOptions)));

        Assert.Equal(
            "compliance.settings.data_sources.reconciliation_cadence_invalid",
            exception.Code);
    }

    [Fact]
    public void Unconfigured_source_is_not_configured()
    {
        var now =
            Utc(
                2026,
                9,
                15,
                18);

        var result =
            ComplianceOperationsSourceHealthRules
                .Evaluate(
                    Rule(
                        configured:
                            false),
                    null,
                    null,
                    false,
                    now);

        Assert.False(
            result.IsConfigured);

        Assert.Equal(
            ComplianceOperationsSourceHealthStatuses
                .NotConfigured,
            result.Status);

        Assert.Null(
            result.NextReconciliationAtUtc);

        Assert.False(
            result.IsReconciliationDue);
    }

    [Fact]
    public void Configured_never_observed_source_is_stale_and_due()
    {
        var now =
            Utc(
                2026,
                9,
                15,
                18);

        var result =
            ComplianceOperationsSourceHealthRules
                .Evaluate(
                    Rule(
                        configured:
                            true),
                    null,
                    null,
                    false,
                    now);

        Assert.True(
            result.IsConfigured);

        Assert.Equal(
            ComplianceOperationsSourceHealthStatuses
                .Stale,
            result.Status);

        Assert.Equal(
            48,
            result.EffectiveStaleAfterHours);

        Assert.Equal(
            now,
            result.NextReconciliationAtUtc);

        Assert.True(
            result.IsReconciliationDue);
    }

    [Fact]
    public void Recent_source_activity_is_healthy()
    {
        var now =
            Utc(
                2026,
                9,
                15,
                18);

        var health =
            Health(
                now.AddHours(
                    -3));

        var result =
            ComplianceOperationsSourceHealthRules
                .Evaluate(
                    Rule(
                        configured:
                            true),
                    health,
                    now.AddHours(
                        -3),
                    false,
                    now);

        Assert.Equal(
            ComplianceOperationsSourceHealthStatuses
                .Healthy,
            result.Status);

        Assert.False(
            result.IsReconciliationDue);
    }

    [Fact]
    public void Old_source_activity_is_stale()
    {
        var now =
            Utc(
                2026,
                9,
                15,
                18);

        var health =
            Health(
                now.AddHours(
                    -60));

        var result =
            ComplianceOperationsSourceHealthRules
                .Evaluate(
                    Rule(
                        configured:
                            true),
                    health,
                    now.AddHours(
                        -25),
                    false,
                    now);

        Assert.Equal(
            ComplianceOperationsSourceHealthStatuses
                .Stale,
            result.Status);

        Assert.True(
            result.IsReconciliationDue);
    }

    [Fact]
    public void Current_source_failure_remains_failed()
    {
        var now =
            Utc(
                2026,
                9,
                15,
                18);

        var health =
            Health(
                now.AddHours(
                    -1));

        health.Status =
            ComplianceOperationsSourceHealthStatuses
                .Failed;

        health.LastFailureAtUtc =
            now;

        health.ConsecutiveFailures =
            2;

        var result =
            ComplianceOperationsSourceHealthRules
                .Evaluate(
                    Rule(
                        configured:
                            true),
                    health,
                    now,
                    false,
                    now);

        Assert.Equal(
            ComplianceOperationsSourceHealthStatuses
                .Failed,
            result.Status);

        Assert.Equal(
            2,
            result.ConsecutiveFailures);
    }

    [Fact]
    public void Active_running_sync_projects_syncing()
    {
        var now =
            Utc(
                2026,
                9,
                15,
                18);

        var result =
            ComplianceOperationsSourceHealthRules
                .Evaluate(
                    Rule(
                        configured:
                            true),
                    Health(
                        now.AddHours(
                            -1)),
                    now.AddHours(
                        -1),
                    true,
                    now);

        Assert.Equal(
            ComplianceOperationsSourceHealthStatuses
                .Syncing,
            result.Status);

        Assert.False(
            result.IsReconciliationDue);
    }

    [Fact]
    public void Next_reconciliation_uses_latest_snapshot_attempt()
    {
        var now =
            Utc(
                2026,
                9,
                15,
                18);

        var latestAttempt =
            now.AddHours(
                -5);

        var result =
            ComplianceOperationsSourceHealthRules
                .Evaluate(
                    Rule(
                        configured:
                            true),
                    Health(
                        now.AddHours(
                            -10)),
                    latestAttempt,
                    false,
                    now);

        Assert.Equal(
            latestAttempt.AddHours(
                24),
            result.NextReconciliationAtUtc);

        Assert.False(
            result.IsReconciliationDue);
    }

    [Fact]
    public async Task Manual_sync_completion_marks_reconciliation()
    {
        await using var db =
            CreateDb();

        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var target =
            Guid.NewGuid();

        var run =
            await service.StartSyncRunAsync(
                new StartComplianceSourceSyncRunCommand(
                    target,
                    ComplianceOperationsSourceKeys
                        .Entra,
                    Guid.NewGuid()
                        .ToString("D"),
                    ComplianceOperationsSyncScopes
                        .Users,
                    ComplianceOperationsSyncModes
                        .Manual,
                    "step240dh2a-manual"));

        await service.CompleteSyncRunAsync(
            new CompleteComplianceSourceSyncRunCommand(
                target,
                run.SyncRunId));

        var health =
            Assert.Single(
                await db
                    .Set<ComplianceSourceHealth>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsSourceHealthStatuses
                .Healthy,
            health.Status);

        Assert.NotNull(
            health.LastReconciliationAtUtc);
    }

    [Fact]
    public void Organization_wide_direct_member_can_create_sync_execution_context()
    {
        var target =
            Guid.NewGuid();

        var current =
            Context(
                target,
                AccessPath.DirectMember);

        Assert.True(
            ComplianceOperationsSourceSyncExecutionContextFactory
                .TryCreate(
                    current,
                    target,
                    out var execution));

        Assert.NotNull(
            execution);

        Assert.Equal(
            current.UserId,
            execution!.RequestedByUserId);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            execution.AccessPath);
    }

    [Fact]
    public void External_grant_cannot_create_sync_execution_context()
    {
        var target =
            Guid.NewGuid();

        Assert.False(
            ComplianceOperationsSourceSyncExecutionContextFactory
                .TryCreate(
                    Context(
                        target,
                        AccessPath.ExternalGrant),
                    target,
                    out _));
    }

    [Fact]
    public void Assessment_scoped_context_cannot_create_sync_execution_context()
    {
        var target =
            Guid.NewGuid();

        var current =
            Context(
                target,
                AccessPath.DirectMember)
            with
            {
                AssessmentId =
                    Guid.NewGuid()
            };

        Assert.False(
            ComplianceOperationsSourceSyncExecutionContextFactory
                .TryCreate(
                    current,
                    target,
                    out _));
    }

    [Fact]
    public void Dispatcher_recognizes_exactly_the_five_canonical_sources()
    {
        foreach (
            var source
            in ComplianceOperationsSourceKeys.All)
        {
            Assert.Equal(
                source,
                ComplianceOperationsSourceSyncDispatcherTenantService
                    .NormalizeSourceKey(
                        source.ToLowerInvariant()));
        }

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceOperationsSourceSyncDispatcherTenantService
                            .NormalizeSourceKey(
                                "UnknownSource"));

        Assert.Equal(
            "compliance.sources.sync.source_invalid",
            exception.Code);
    }

    [Fact]
    public async Task Health_service_returns_all_five_unconfigured_sources_by_default()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var service =
            new ComplianceOperationsSourceHealthTenantService();

        var results =
            await service.EvaluateAsync(
                db,
                target,
                Utc(
                    2026,
                    9,
                    15,
                    18));

        Assert.Equal(
            ComplianceOperationsSourceKeys.All.Count,
            results.Count);

        Assert.All(
            results,
            value =>
            {
                Assert.False(
                    value.IsConfigured);

                Assert.Equal(
                    ComplianceOperationsSourceHealthStatuses
                        .NotConfigured,
                    value.Status);
            });
    }

            [Fact]
    public void Endpoint_contract_requires_target_boundary_and_granular_source_permissions()
    {
        var endpoint =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsSourceEndpoints.cs");

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            endpoint,
            StringComparison.Ordinal);

        Assert.Matches(
            @"ArtyPermissions\s*\.\s*ComplianceOperations\s*\.\s*Sources\s*\.\s*ViewHealth",
            endpoint);

        Assert.Matches(
            @"ArtyPermissions\s*\.\s*ComplianceOperations\s*\.\s*Sources\s*\.\s*Sync",
            endpoint);

        Assert.Contains(
            "AccessPath.ExternalGrant",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.AssessmentId.HasValue",
            endpoint,
            StringComparison.Ordinal);
    }
    private static ComplianceDataSourcesConfiguration
        DefaultConfiguration() =>
        ComplianceOperationsSettingsDefaults
            .GetConfiguration(
                ComplianceOperationsSettingsSectionKeys
                    .DataSources)
            .Deserialize<
                ComplianceDataSourcesConfiguration>(
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions)
        ??
        throw new InvalidOperationException();

    private static ComplianceDataSourceRule Rule(
        bool configured) =>
        new()
        {
            SourceKey =
                ComplianceOperationsSourceKeys.Entra,

            IsVisible =
                true,

            StaleAfterHours =
                null,

            ReconciliationEveryHours =
                24,

            ConnectionId =
                configured
                    ? Guid.NewGuid()
                    : null,

            ConnectionVersionId =
                configured
                    ? Guid.NewGuid()
                    : null
        };

    private static ComplianceSourceHealth Health(
        DateTime activity) =>
        new()
        {
            TargetOrganizationId =
                Guid.NewGuid(),

            SourceKey =
                ComplianceOperationsSourceKeys.Entra,

            SourceAuthorityKey =
                Guid.NewGuid()
                    .ToString("D"),

            Status =
                ComplianceOperationsSourceHealthStatuses
                    .Healthy,

            LastSuccessfulSyncAtUtc =
                activity,

            LastEventReceivedAtUtc =
                activity,

            LastReconciliationAtUtc =
                activity
        };

    private static ActiveSecurityContext Context(
        Guid target,
        AccessPath accessPath) =>
        new(
            Guid.NewGuid(),
            target,
            target,
            null,
            accessPath,
            null,
            accessPath ==
                AccessPath.ExternalGrant
                ? Guid.NewGuid()
                : null,
            new HashSet<string>(
                new[]
                {
                    ArtyPermissions
                        .ComplianceOperations
                        .Sources
                        .Sync,

                    ArtyPermissions
                        .ComplianceOperations
                        .Sources
                        .ViewHealth,

                    ArtyPermissions
                        .ComplianceOperations
                        .Workspace
                        .View
                },
                StringComparer.Ordinal));

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240dh2a-" +
                    Guid.NewGuid().ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static DateTime Utc(
        int year,
        int month,
        int day,
        int hour) =>
        new(
            year,
            month,
            day,
            hour,
            0,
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