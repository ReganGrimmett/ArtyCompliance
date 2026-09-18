using Arty.Api.Data;
using Arty.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewMaterializationWorkerOptions
{
    public const string SectionName =
        "ComplianceOperations:ChangeReviewMaterialization";

    public bool Enabled { get; set; } =
        true;

    public int IntervalSeconds { get; set; } =
        30;

    public int BatchSize { get; set; } =
        100;
}

public sealed class
    ComplianceOperationsChangeReviewMaterializationWorker
    : BackgroundService
{
    private readonly IServiceScopeFactory
        _scopeFactory;

    private readonly ILogger<
        ComplianceOperationsChangeReviewMaterializationWorker>
        _logger;

    private readonly
        ComplianceOperationsChangeReviewMaterializationWorkerOptions
        _options;

    public ComplianceOperationsChangeReviewMaterializationWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<
            ComplianceOperationsChangeReviewMaterializationWorkerOptions>
            options,
        ILogger<
            ComplianceOperationsChangeReviewMaterializationWorker>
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

        /*
         * The first cycle waits for a full interval so application
         * startup and controlled tenant maintenance can settle.
         */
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
                    "Compliance Operations Change Review materialization cycle failed.");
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

        /*
         * Canonical trusted-maintenance authority.
         *
         * Do not enumerate legacy TenantDatabase registrations and
         * never bootstrap authority as a materialization side effect.
         * Resolver authority checks remain fail-closed.
         */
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

        var materialization =
            new ComplianceOperationsChangeReviewMaterializationService(
                controlPlane);

        /*
         * STEP240GHB_FINDING_NOTIFICATION_AUTHORITY
         *
         * Reuse the same authoritative control-plane and tenant
         * maintenance cycle. Finding responsibility provenance is
         * resolved through live RBAC/delegation before a human
         * notification is retained.
         */
        var findingRecipientAuthority =
            new ComplianceOperationsFindingRecipientAuthority(
                controlPlane);

        var findingNotifications =
            new ComplianceOperationsFindingNotificationService(
                findingRecipientAuthority);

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

                var result =
                    await materialization
                        .ProcessPendingAsync(
                            tenantDb,
                            targetOrganizationId,
                            _options.BatchSize,
                            cancellationToken);

                if (result.Examined > 0)
                {
                    _logger.LogInformation(
                        "Compliance Operations Change Review materialization completed for target {TargetOrganizationId}: examined={Examined}, materialized={Materialized}, suppressed={Suppressed}, notifications={NotificationsCreated}.",
                        targetOrganizationId,
                        result.Examined,
                        result.Materialized,
                        result.Suppressed,
                        result.NotificationsCreated);
                }

                var findingNotificationResult =
                    await findingNotifications
                        .ProcessAsync(
                            tenantDb,
                            targetOrganizationId,
                            DateTime.UtcNow,
                            _options.BatchSize,
                            cancellationToken);

                if (
                    findingNotificationResult.Examined > 0 ||
                    findingNotificationResult.NotificationsWithdrawn > 0 ||
                    findingNotificationResult.RoutingAuditsCreated > 0)
                {
                    _logger.LogInformation(
                        "Compliance Operations Finding notification reconciliation completed for target {TargetOrganizationId}: examined={Examined}, authorityEvaluations={AuthorityEvaluations}, created={Created}, withdrawn={Withdrawn}, reactivated={Reactivated}, routingAudits={RoutingAudits}.",
                        targetOrganizationId,
                        findingNotificationResult.Examined,
                        findingNotificationResult.AuthorityEvaluations,
                        findingNotificationResult.NotificationsCreated,
                        findingNotificationResult.NotificationsWithdrawn,
                        findingNotificationResult.NotificationsReactivated,
                        findingNotificationResult.RoutingAuditsCreated);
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
                /*
                 * Pending normalized changes remain durable. Failure
                 * of one authoritative tenant must not prevent other
                 * target Organizations from being processed.
                 */
                _logger.LogError(
                    exception,
                    "Compliance Operations Change Review materialization failed for target {TargetOrganizationId}.",
                    targetOrganizationId);
            }
        }
    }
}