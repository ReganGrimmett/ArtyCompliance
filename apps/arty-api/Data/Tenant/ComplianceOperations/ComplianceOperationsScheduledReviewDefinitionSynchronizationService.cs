using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.ComplianceOperations;
using Arty.Application.OperatingCalendar;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record
    ComplianceScheduledReviewDefinitionSynchronizationResult(
        int TemplateVersionsCreated,
        int ScheduleVersionsCreated,
        int CursorsCreated,
        int CursorsUpdated,
        int CursorsDisabled);

public sealed class
    ComplianceOperationsScheduledReviewDefinitionSynchronizationService
{
    private const int MaximumAttempts =
        3;

    public async Task<
        ComplianceScheduledReviewDefinitionSynchronizationResult>
        SynchronizeAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            DateTime nowUtc,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        if (nowUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Definition synchronization time must be UTC.",
                nameof(nowUtc));
        }

        Exception? finalException =
            null;

        for (
            var attempt = 1;
            attempt <= MaximumAttempts;
            attempt++)
        {
            try
            {
                if (!db.Database.IsRelational())
                {
                    var result =
                        await SynchronizeCoreAsync(
                            db,
                            targetOrganizationId,
                            nowUtc,
                            cancellationToken);

                    await db.SaveChangesAsync(
                        cancellationToken);

                    return result;
                }

                await using var transaction =
                    await db.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable,
                            cancellationToken);

                var relationalResult =
                    await SynchronizeCoreAsync(
                        db,
                        targetOrganizationId,
                        nowUtc,
                        cancellationToken);

                await db.SaveChangesAsync(
                    cancellationToken);

                await transaction.CommitAsync(
                    cancellationToken);

                return relationalResult;
            }
            catch (Exception exception)
                when (
                    !cancellationToken
                        .IsCancellationRequested &&
                    IsRetryable(
                        exception))
            {
                finalException =
                    exception;

                db.ChangeTracker.Clear();

                if (attempt < MaximumAttempts)
                {
                    await Task.Delay(
                        TimeSpan.FromMilliseconds(
                            25 * attempt),
                        cancellationToken);
                }
            }
        }

        throw new InvalidOperationException(
            "Scheduled Review definition synchronization did not converge after the allowed retry attempts.",
            finalException);
    }

    private static async Task<
        ComplianceScheduledReviewDefinitionSynchronizationResult>
        SynchronizeCoreAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            DateTime nowUtc,
            CancellationToken cancellationToken)
    {
        var templatesSection =
            await LoadSectionAsync<
                ComplianceReviewTemplatesConfiguration>(
                    db,
                    targetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .ReviewTemplates,
                    cancellationToken);

        var schedulesSection =
            await LoadSectionAsync<
                ComplianceReviewSchedulesConfiguration>(
                    db,
                    targetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .ReviewSchedules,
                    cancellationToken);

        var templates =
            templatesSection.Value.Templates
                .ToDictionary(
                    value =>
                        value.Id);

        var templateVersionsCreated =
            0;

        foreach (
            var template in
            templates.Values.OrderBy(
                value =>
                    value.Id))
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            var normalizedJson =
                JsonSerializer.Serialize(
                    template,
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions);

            var fingerprint =
                Fingerprint(
                    normalizedJson);

            var existing =
                await db
                    .Set<
                        ComplianceScheduledReviewTemplateVersion>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ReviewTemplateId ==
                                template.Id &&
                            value.DefinitionFingerprint ==
                                fingerprint,
                        cancellationToken);

            if (existing is not null)
            {
                continue;
            }

            var maximumVersion =
                await db
                    .Set<
                        ComplianceScheduledReviewTemplateVersion>()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ReviewTemplateId ==
                                template.Id)
                    .MaxAsync(
                        value =>
                            (int?)value.VersionNumber,
                        cancellationToken)
                    ?? 0;

            db.Set<
                    ComplianceScheduledReviewTemplateVersion>()
                .Add(
                    new ComplianceScheduledReviewTemplateVersion
                    {
                        TargetOrganizationId =
                            targetOrganizationId,

                        ReviewTemplateId =
                            template.Id,

                        SourceSettingsVersion =
                            templatesSection.Version,

                        VersionNumber =
                            checked(
                                maximumVersion + 1),

                        DefinitionFingerprint =
                            fingerprint,

                        Name =
                            template.Name,

                        ScopeKey =
                            template.ScopeKey,

                        ResponsibilityArea =
                            template.ResponsibilityArea,

                        RecurrenceRule =
                            template.RecurrenceRule,

                        RecurrenceAnchorUtc =
                            template.RecurrenceAnchorUtc!.Value,

                        TimeZoneId =
                            template.TimeZoneId,

                        DueAfterDays =
                            template.DueAfterDays,

                        ScopeFilterJson =
                            template.ScopeFilterJson,

                        ReminderOffsetsDaysJson =
                            JsonSerializer.Serialize(
                                template.ReminderOffsetsDays),

                        IsEnabled =
                            template.IsEnabled,

                        DefinitionJson =
                            normalizedJson,

                        CreatedAtUtc =
                            nowUtc
                    });

            templateVersionsCreated++;
        }

        var scheduleVersionsCreated =
            0;

        var cursorsCreated =
            0;

        var cursorsUpdated =
            0;

        var cursorsDisabled =
            0;

        var activeScheduleIds =
            schedulesSection.Value.Schedules
                .Select(
                    value =>
                        value.Id)
                .ToHashSet();

        foreach (
            var schedule in
            schedulesSection.Value.Schedules
                .OrderBy(
                    value =>
                        value.Id))
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            if (
                schedule.ReviewTemplateId.HasValue &&
                !templates.ContainsKey(
                    schedule.ReviewTemplateId.Value))
            {
                throw new InvalidOperationException(
                    $"Scheduled Review schedule '{schedule.Id}' references template '{schedule.ReviewTemplateId}' that is not present in the current Review Templates configuration.");
            }

            /*
             * STEP240FEB_TEMPLATE_VERSION_PIN
             *
             * An immutable schedule version includes the exact template
             * version identity. Template edits therefore force a new
             * schedule version even when the schedule authoring row did
             * not otherwise change.
             */
            Guid? templateVersionId =
                null;

            if (schedule.ReviewTemplateId.HasValue)
            {
                templateVersionId =
                    await ResolveTemplateVersionIdAsync(
                        db,
                        targetOrganizationId,
                        templates[
                            schedule.ReviewTemplateId.Value],
                        cancellationToken);
            }

            var authoringJson =
                JsonSerializer.Serialize(
                    schedule,
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions);

            var normalizedJson =
                templateVersionId.HasValue
                    ? JsonSerializer.Serialize(
                        new
                        {
                            schedule =
                                JsonSerializer.Deserialize<
                                    JsonElement>(
                                        authoringJson),
                            templateVersionId =
                                templateVersionId.Value
                        },
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions)
                    : authoringJson;

            var fingerprint =
                Fingerprint(
                    normalizedJson);

            var version =
                await db
                    .Set<
                        ComplianceScheduledReviewScheduleVersion>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ReviewScheduleId ==
                                schedule.Id &&
                            value.DefinitionFingerprint ==
                                fingerprint,
                        cancellationToken);

            if (version is null)
            {
                var maximumVersion =
                    await db
                        .Set<
                            ComplianceScheduledReviewScheduleVersion>()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.ReviewScheduleId ==
                                    schedule.Id)
                        .MaxAsync(
                            value =>
                                (int?)value.VersionNumber,
                            cancellationToken)
                        ?? 0;

                version =
                    new ComplianceScheduledReviewScheduleVersion
                    {
                        TargetOrganizationId =
                            targetOrganizationId,

                        ReviewScheduleId =
                            schedule.Id,

                        SourceSettingsVersion =
                            schedulesSection.Version,

                        VersionNumber =
                            checked(
                                maximumVersion + 1),

                        DefinitionFingerprint =
                            fingerprint,

                        Name =
                            schedule.Name,

                        ScopeKey =
                            schedule.ScopeKey,

                        ResponsibilityArea =
                            schedule.ResponsibilityArea,

                        ReviewTemplateId =
                            schedule.ReviewTemplateId,

                        TemplateVersionId =
                            templateVersionId,

                        RecurrenceRule =
                            schedule.RecurrenceRule,

                        RecurrenceAnchorUtc =
                            schedule.RecurrenceAnchorUtc,

                        TimeZoneId =
                            schedule.TimeZoneId,

                        DueAfterDays =
                            schedule.DueAfterDays,

                        ScopeFilterJson =
                            schedule.ScopeFilterJson,

                        IsEnabled =
                            schedule.IsEnabled,

                        DefinitionJson =
                            normalizedJson,

                        CreatedAtUtc =
                            nowUtc
                    };

                db.Set<
                        ComplianceScheduledReviewScheduleVersion>()
                    .Add(
                        version);

                scheduleVersionsCreated++;
            }

            var cursor =
                await db
                    .Set<
                        ComplianceScheduledReviewScheduleCursor>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ReviewScheduleId ==
                                schedule.Id,
                        cancellationToken);

            if (cursor is null)
            {
                cursor =
                    new ComplianceScheduledReviewScheduleCursor
                    {
                        TargetOrganizationId =
                            targetOrganizationId,

                        ReviewScheduleId =
                            schedule.Id,

                        CurrentScheduleVersionId =
                            version.Id,

                        NextOccurrenceAtUtc =
                            schedule.IsEnabled
                                ? CalendarRecurrenceSchedule
                                    .GetFirstOccurrenceAtOrAfter(
                                        schedule
                                            .RecurrenceAnchorUtc!
                                            .Value,
                                        schedule.TimeZoneId,
                                        schedule.RecurrenceRule,
                                        schedule
                                            .RecurrenceAnchorUtc
                                            .Value)
                                : null,

                        LastEvaluatedAtUtc =
                            nowUtc,

                        CreatedAtUtc =
                            nowUtc,

                        UpdatedAtUtc =
                            nowUtc,

                        ConcurrencyToken =
                            Guid.NewGuid()
                    };

                db.Set<
                        ComplianceScheduledReviewScheduleCursor>()
                    .Add(
                        cursor);

                cursorsCreated++;

                continue;
            }

            var definitionChanged =
                cursor.CurrentScheduleVersionId !=
                version.Id;

            if (definitionChanged)
            {
                cursor.CurrentScheduleVersionId =
                    version.Id;

                if (schedule.IsEnabled)
                {
                    var threshold =
                        cursor
                            .LastMaterializedOccurrenceAtUtc
                            .HasValue
                            ? cursor
                                .LastMaterializedOccurrenceAtUtc
                                .Value
                                .AddTicks(1)
                            : nowUtc;

                    if (threshold < nowUtc)
                    {
                        threshold =
                            nowUtc;
                    }

                    cursor.NextOccurrenceAtUtc =
                        CalendarRecurrenceSchedule
                            .GetFirstOccurrenceAtOrAfter(
                                schedule
                                    .RecurrenceAnchorUtc!
                                    .Value,
                                schedule.TimeZoneId,
                                schedule.RecurrenceRule,
                                threshold);
                }
                else
                {
                    cursor.NextOccurrenceAtUtc =
                        null;

                    cursorsDisabled++;
                }

                cursor.LastEvaluatedAtUtc =
                    nowUtc;

                cursor.UpdatedAtUtc =
                    nowUtc;

                cursor.ConcurrencyToken =
                    Guid.NewGuid();

                cursorsUpdated++;

                continue;
            }

            if (
                !schedule.IsEnabled &&
                cursor.NextOccurrenceAtUtc.HasValue)
            {
                cursor.NextOccurrenceAtUtc =
                    null;

                cursor.LastEvaluatedAtUtc =
                    nowUtc;

                cursor.UpdatedAtUtc =
                    nowUtc;

                cursor.ConcurrencyToken =
                    Guid.NewGuid();

                cursorsDisabled++;
                cursorsUpdated++;
            }
        }

        var removedCursors =
            await db
                .Set<
                    ComplianceScheduledReviewScheduleCursor>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !activeScheduleIds.Contains(
                            value.ReviewScheduleId) &&
                        value.NextOccurrenceAtUtc.HasValue)
                .ToArrayAsync(
                    cancellationToken);

        foreach (var cursor in removedCursors)
        {
            cursor.NextOccurrenceAtUtc =
                null;

            cursor.LastEvaluatedAtUtc =
                nowUtc;

            cursor.UpdatedAtUtc =
                nowUtc;

            cursor.ConcurrencyToken =
                Guid.NewGuid();

            cursorsDisabled++;
            cursorsUpdated++;
        }

        return new(
            templateVersionsCreated,
            scheduleVersionsCreated,
            cursorsCreated,
            cursorsUpdated,
            cursorsDisabled);
    }

    private static async Task<
        SettingsSection<T>>
        LoadSectionAsync<T>(
            TenantDbContext db,
            Guid targetOrganizationId,
            string sectionKey,
            CancellationToken cancellationToken)
        where T : class
    {
        var section =
            await db
                .Set<
                    ComplianceOperationsSettingsSection>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SectionKey ==
                            sectionKey,
                    cancellationToken);

        var json =
            section?.ConfigurationJson ??
            ComplianceOperationsSettingsDefaults
                .GetConfigurationJson(
                    sectionKey);

        var configuration =
            JsonSerializer.Deserialize<T>(
                json,
                ComplianceOperationsSettingsDefaults
                    .JsonOptions)
            ??
            throw new InvalidOperationException(
                $"Compliance Operations setting '{sectionKey}' is empty.");

        /*
         * Run the same canonical normalization used by mutation paths.
         * Persisted malformed/stale settings therefore fail closed
         * before version/cursor materialization.
         */
        var normalized =
            ComplianceOperationsSettingsSchema
                .Normalize(
                    sectionKey,
                    JsonSerializer.SerializeToElement(
                        configuration,
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions));

        configuration =
            JsonSerializer.Deserialize<T>(
                normalized.ConfigurationJson,
                ComplianceOperationsSettingsDefaults
                    .JsonOptions)
            ??
            throw new InvalidOperationException(
                $"Compliance Operations setting '{sectionKey}' did not normalize.");

        return new(
            configuration,
            section?.Version ?? 0);
    }

    private static async Task<Guid>
        ResolveTemplateVersionIdAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ComplianceReviewTemplateDefinition template,
            CancellationToken cancellationToken)
    {
        var normalizedJson =
            JsonSerializer.Serialize(
                template,
                ComplianceOperationsSettingsDefaults
                    .JsonOptions);

        var fingerprint =
            Fingerprint(
                normalizedJson);

        /*
         * Template rows created earlier in this synchronization are
         * still tracked until the enclosing transaction saves them.
         */
        var tracked =
            db.ChangeTracker
                .Entries<
                    ComplianceScheduledReviewTemplateVersion>()
                .Select(
                    entry =>
                        entry.Entity)
                .SingleOrDefault(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ReviewTemplateId ==
                            template.Id &&
                        value.DefinitionFingerprint ==
                            fingerprint);

        if (tracked is not null)
        {
            return tracked.Id;
        }

        var persisted =
            await db
                .Set<
                    ComplianceScheduledReviewTemplateVersion>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ReviewTemplateId ==
                            template.Id &&
                        value.DefinitionFingerprint ==
                            fingerprint,
                    cancellationToken);

        return persisted?.Id
            ??
            throw new InvalidOperationException(
                $"The current immutable version for Scheduled Review template '{template.Id}' could not be resolved.");
    }
    private static string Fingerprint(
        string value)
    {
        var bytes =
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    value));

        return Convert.ToHexString(
                bytes)
            .ToLowerInvariant();
    }

    private static bool IsRetryable(
        Exception exception)
    {
        if (
            exception is PostgresException postgres &&
            postgres.SqlState is
                "40001" or
                "40P01" or
                "23505")
        {
            return true;
        }

        return
            exception.InnerException is not null &&
            IsRetryable(
                exception.InnerException);
    }

    private sealed record SettingsSection<T>(
        T Value,
        int Version)
        where T : class;
}