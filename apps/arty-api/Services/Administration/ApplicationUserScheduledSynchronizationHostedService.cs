using System.Security.Cryptography;
using System.Text;
using Arty.Api.Data;
using Arty.Api.Data.Identity.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Administration;

public sealed record
    ApplicationUserScheduledSynchronizationSweepResult(
        int EvaluatedSources,
        int DueSources,
        int SucceededSources,
        int ReplayedSources,
        int FailedSources);

public sealed class
    ApplicationUserScheduledSynchronizationSweepService(
        ArtyDbContext db,
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<
            ApplicationUserScheduledSynchronizationSweepService>
            logger)
{
    public static readonly TimeSpan DefaultInterval =
        TimeSpan.FromMinutes(5);

    public static TimeSpan ResolveInterval(
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(
            configuration);

        var configured =
            configuration.GetValue<int?>(
                "ApplicationUserSync:RoutineIntervalMinutes");

        var minutes =
            configured ??
            (int)DefaultInterval.TotalMinutes;

        if (minutes is < 1 or > 1440)
        {
            throw new InvalidOperationException(
                "ApplicationUserSync:RoutineIntervalMinutes must be between 1 and 1440 minutes.");
        }

        return TimeSpan.FromMinutes(
            minutes);
    }

    public async Task<
        ApplicationUserScheduledSynchronizationSweepResult>
        SweepAsync(
            bool force = false,
            CancellationToken cancellationToken = default)
    {
        var interval =
            ResolveInterval(
                configuration);

        var now =
            DateTime.UtcNow;

        var candidates =
            await (
                from source
                in db.ApplicationUserSyncSources
                    .AsNoTracking()

                join version
                in db.ApplicationUserSyncSourceVersions
                    .AsNoTracking()

                on new
                {
                    SourceId =
                        source.Id,

                    TargetOrganizationId =
                        source.TargetOrganizationId,

                    VersionNumber =
                        source.CurrentVersionNumber
                }
                equals new
                {
                    version.SourceId,
                    version.TargetOrganizationId,
                    version.VersionNumber
                }

                where version.IsEnabled

                orderby
                    source.TargetOrganizationId,
                    source.Id

                select new ScheduledSource(
                    source.TargetOrganizationId,
                    source.Id,
                    source.CurrentVersionNumber)
            )
            .ToArrayAsync(
                cancellationToken);

        if (candidates.Length == 0)
        {
            return new(
                0,
                0,
                0,
                0,
                0);
        }

        var sourceIds =
            candidates
                .Select(
                    value =>
                        value.SourceId)
                .ToArray();

        var latestStarts =
            await db.ApplicationUserSyncRuns
                .AsNoTracking()
                .Where(
                    value =>
                        sourceIds.Contains(
                            value.SourceId))
                .GroupBy(
                    value =>
                        value.SourceId)
                .Select(
                    group =>
                        new
                        {
                            SourceId =
                                group.Key,

                            LastStartedAtUtc =
                                group.Max(
                                    value =>
                                        value.StartedAtUtc)
                        })
                .ToDictionaryAsync(
                    value =>
                        value.SourceId,
                    value =>
                        value.LastStartedAtUtc,
                    cancellationToken);

        var due =
            candidates
                .Where(
                    candidate =>
                        force ||
                        !latestStarts.TryGetValue(
                            candidate.SourceId,
                            out var lastStarted) ||
                        lastStarted <=
                            now - interval)
                .ToArray();

        var succeeded =
            0;

        var replayed =
            0;

        var failed =
            0;

        foreach (var candidate in due)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            await using var scope =
                scopeFactory
                    .CreateAsyncScope();

            var synchronization =
                scope.ServiceProvider
                    .GetRequiredService<
                        ApplicationUserSynchronizationService>();

            var idempotencyKey =
                BuildIdempotencyKey(
                    candidate.SourceId,
                    candidate.VersionNumber,
                    now,
                    interval);

            try
            {
                var result =
                    await synchronization
                        .SynchronizeScheduledAsync(
                            candidate
                                .TargetOrganizationId,
                            candidate.SourceId,
                            idempotencyKey,
                            cancellationToken);

                if (result.WasReplay)
                {
                    replayed++;
                }
                else
                {
                    succeeded++;
                }
            }
            catch (OperationCanceledException)
                when (
                    cancellationToken
                        .IsCancellationRequested)
            {
                throw;
            }
            catch (
                ApplicationUserDirectoryException
                    exception)
            {
                failed++;

                logger.LogWarning(
                    "Scheduled Application User synchronization failed closed for target {TargetOrganizationId} source {SourceId}. Code={Code}.",
                    candidate.TargetOrganizationId,
                    candidate.SourceId,
                    exception.Code);
            }
            catch (
                Services.ComplianceOperations.Microsoft
                    .ComplianceMicrosoftRuntimeException
                    exception)
            {
                failed++;

                logger.LogWarning(
                    "Scheduled Application User synchronization could not read the approved Microsoft source for target {TargetOrganizationId} source {SourceId}. Code={Code}.",
                    candidate.TargetOrganizationId,
                    candidate.SourceId,
                    exception.Code);
            }
            catch (Exception exception)
            {
                failed++;

                logger.LogError(
                    exception,
                    "Scheduled Application User synchronization encountered an unexpected failure for target {TargetOrganizationId} source {SourceId}.",
                    candidate.TargetOrganizationId,
                    candidate.SourceId);
            }
        }

        return new(
            candidates.Length,
            due.Length,
            succeeded,
            replayed,
            failed);
    }

    internal static Guid BuildIdempotencyKey(
        Guid sourceId,
        int versionNumber,
        DateTime nowUtc,
        TimeSpan interval)
    {
        var bucketSeconds =
            Math.Max(
                60L,
                checked(
                    (long)interval
                        .TotalSeconds));

        var bucket =
            new DateTimeOffset(
                DateTime.SpecifyKind(
                    nowUtc,
                    DateTimeKind.Utc))
                .ToUnixTimeSeconds() /
            bucketSeconds;

        var material =
            $"application-user-routine:{sourceId:D}:{versionNumber}:{bucket}";

        var digest =
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    material));

        var guidBytes =
            new byte[16];

        Array.Copy(
            digest,
            guidBytes,
            guidBytes.Length);

        return new Guid(
            guidBytes);
    }

    private sealed record ScheduledSource(
        Guid TargetOrganizationId,
        Guid SourceId,
        int VersionNumber);
}

public sealed class
    ApplicationUserScheduledSynchronizationHostedService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<
            ApplicationUserScheduledSynchronizationHostedService>
            logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var interval =
            ApplicationUserScheduledSynchronizationSweepService
                .ResolveInterval(
                    configuration);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope =
                    scopeFactory
                        .CreateAsyncScope();

                var sweep =
                    scope.ServiceProvider
                        .GetRequiredService<
                            ApplicationUserScheduledSynchronizationSweepService>();

                var result =
                    await sweep.SweepAsync(
                        force:
                            false,
                        stoppingToken);

                if (
                    result.DueSources > 0 ||
                    result.FailedSources > 0)
                {
                    logger.LogInformation(
                        "Application User routine synchronization sweep evaluated {EvaluatedSources} source(s); due={DueSources}, succeeded={SucceededSources}, replayed={ReplayedSources}, failed={FailedSources}.",
                        result.EvaluatedSources,
                        result.DueSources,
                        result.SucceededSources,
                        result.ReplayedSources,
                        result.FailedSources);
                }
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
                logger.LogError(
                    exception,
                    "Application User routine synchronization sweep failed. The hosted worker will retry on the next bounded interval.");
            }

            try
            {
                await Task.Delay(
                    interval,
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (
                    stoppingToken
                        .IsCancellationRequested)
            {
                break;
            }
        }
    }
}
