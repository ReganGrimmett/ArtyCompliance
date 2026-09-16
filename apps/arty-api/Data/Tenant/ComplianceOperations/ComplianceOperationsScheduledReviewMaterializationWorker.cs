using Arty.Api.Data;
using Arty.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed class
    ComplianceOperationsScheduledReviewMaterializationWorkerOptions
{
    public const string SectionName =
        "ComplianceOperations:ScheduledReviewMaterialization";

    public bool Enabled { get; set; } =
        true;

    public int IntervalSeconds { get; set; } =
        60;

    public int BatchSize { get; set; } =
        100;
}

public sealed class
    ComplianceOperationsScheduledReviewMaterializationWorker
    : BackgroundService
{
    private readonly IServiceScopeFactory
        _scopeFactory;

    private readonly ILogger<
        ComplianceOperationsScheduledReviewMaterializationWorker>
        _logger;

    private readonly
        ComplianceOperationsScheduledReviewMaterializationWorkerOptions
        _options;

    public ComplianceOperationsScheduledReviewMaterializationWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<
            ComplianceOperationsScheduledReviewMaterializationWorkerOptions>
            options,
        ILogger<
            ComplianceOperationsScheduledReviewMaterializationWorker>
            logger)
    {
        _scopeFactory =
            scopeFactory ??
            throw new ArgumentNullException(
                nameof(scopeFactory));

        _options =
            options?.Value ??
            throw new ArgumentNullException(
                nameof(options));

        _logger =
            logger ??
            throw new ArgumentNullException(
                nameof(logger));
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            return;
        }

        using var timer =
            new PeriodicTimer(
                TimeSpan.FromSeconds(
                    _options.IntervalSeconds));

        while (
            await timer.WaitForNextTickAsync(
                stoppingToken))
        {
            try
            {
                await ProcessCycleAsync(
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (
                    stoppingToken
                        .IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Compliance Operations Scheduled Review materialization cycle failed.");
            }
        }
    }

    internal async Task ProcessCycleAsync(
        CancellationToken cancellationToken)
    {
        using var scope =
            _scopeFactory.CreateScope();

        var controlPlane =
            scope.ServiceProvider
                .GetRequiredService<
                    ArtyDbContext>();

        var tenantResolver =
            scope.ServiceProvider
                .GetRequiredService<
                    TenantDbContextResolver>();

        var targetOrganizationIds =
            await controlPlane
                .OrganizationAuthorityStates
                .AsNoTracking()
                .OrderBy(
                    authority =>
                        authority.OrganizationId)
                .Select(
                    authority =>
                        authority.OrganizationId)
                .ToArrayAsync(
                    cancellationToken);

        foreach (
            var targetOrganizationId
            in targetOrganizationIds)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            try
            {
                await using var tenantDb =
                    await tenantResolver
                        .CreateForTrustedMaintenanceAsync(
                            targetOrganizationId,
                            cancellationToken);

                var nowUtc =
                    DateTime.UtcNow;

                var synchronization =
                    new ComplianceOperationsScheduledReviewDefinitionSynchronizationService();

                var synchronized =
                    await synchronization
                        .SynchronizeAsync(
                            tenantDb,
                            targetOrganizationId,
                            nowUtc,
                            cancellationToken);

                var liveReviewerAuthority =
                    new ComplianceOperationsRecipientAuthority(
                        controlPlane,
                        Arty.Application.Security
                            .ArtyPermissions
                            .ComplianceOperations
                            .ScheduledReviews
                            .Execute);

                var materialization =
                    new ComplianceOperationsScheduledReviewMaterializationService(
                        liveReviewerAuthority);

                var result =
                    await materialization
                        .ProcessDueAsync(
                            tenantDb,
                            targetOrganizationId,
                            nowUtc,
                            _options.BatchSize,
                            cancellationToken);
                /*
                 * STEP240FEB_NOTIFICATION_RECONCILIATION
                 *
                 * Use the same trusted-maintenance cycle and tenant
                 * authority boundary. No second Scheduled Review cron
                 * or worker is introduced.
                 */
                var notificationService =
                    new ComplianceOperationsScheduledReviewNotificationService(
                        controlPlane);

                var notificationResult =
                    await notificationService
                        .ProcessAsync(
                            tenantDb,
                            targetOrganizationId,
                            nowUtc,
                            _options.BatchSize,
                            cancellationToken);

                if (
                    notificationResult.NotificationsCreated > 0 ||
                    notificationResult.EventsCreated > 0)
                {
                    _logger.LogInformation(
                        "Compliance Operations Scheduled Review notifications reconciled for target {TargetOrganizationId}: examined={Examined}, stages={Stages}, notifications={Notifications}, events={Events}.",
                        targetOrganizationId,
                        notificationResult.Examined,
                        notificationResult.StagesEvaluated,
                        notificationResult.NotificationsCreated,
                        notificationResult.EventsCreated);
                }

                if (
                    synchronized.TemplateVersionsCreated > 0 ||
                    synchronized.ScheduleVersionsCreated > 0 ||
                    synchronized.CursorsCreated > 0 ||
                    synchronized.CursorsUpdated > 0 ||
                    result.Examined > 0)
                {
                    _logger.LogInformation(
                        "Compliance Operations Scheduled Review cycle completed for target {TargetOrganizationId}: templateVersions={TemplateVersions}, scheduleVersions={ScheduleVersions}, cursorsCreated={CursorsCreated}, cursorsUpdated={CursorsUpdated}, examined={Examined}, materialized={Materialized}, existing={Existing}, items={Items}, recipients={Recipients}.",
                        targetOrganizationId,
                        synchronized.TemplateVersionsCreated,
                        synchronized.ScheduleVersionsCreated,
                        synchronized.CursorsCreated,
                        synchronized.CursorsUpdated,
                        result.Examined,
                        result.Materialized,
                        result.Existing,
                        result.ItemsCreated,
                        result.RecipientsCreated);
                }
            }
            catch (OperationCanceledException)
                when (
                    cancellationToken
                        .IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Compliance Operations Scheduled Review materialization failed for target {TargetOrganizationId}.",
                    targetOrganizationId);
            }
        }
    }
}