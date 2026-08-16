using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public static class BuiltInInScopeTechnologySynchronizer
{
    public static async Task<int> SynchronizeAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "A valid target organization is required to synchronize In-Scope Technology presets.");
        }

        var existing =
            await db
                .Set<InScopeTechnologyDefinition>()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId)
                .ToListAsync(
                    cancellationToken);

        var created = 0;

        foreach (
            var preset
            in BuiltInInScopeTechnologies.All)
        {
            var byKey =
                existing
                    .Where(
                        x =>
                            string.Equals(
                                x.StableKey,
                                preset.StableKey,
                                StringComparison.Ordinal))
                    .ToArray();

            if (byKey.Length > 1)
            {
                throw Drift(
                    preset.StableKey,
                    "multiple records use the authoritative stable key");
            }

            if (byKey.Length == 0)
            {
                var value =
                    new InScopeTechnologyDefinition
                    {
                        Id =
                            preset.Id,

                        StableKey =
                            preset.StableKey,

                        Name =
                            preset.DisplayName,

                        SourceType =
                            ApplicabilityDefinitionSourceTypes
                                .Arty,

                        TargetOrganizationId =
                            targetOrganizationId,

                        OwnerOrganizationId =
                            null,

                        IsBuiltIn =
                            true,

                        IsEnabled =
                            true,

                        IsArchived =
                            false,

                        CreatedAtUtc =
                            DateTime.UtcNow
                    };

                db.Set<
                        InScopeTechnologyDefinition>()
                    .Add(value);

                existing.Add(value);

                created++;

                continue;
            }

            Validate(
                byKey[0],
                preset,
                targetOrganizationId);
        }

        var knownKeys =
            BuiltInInScopeTechnologies.All
                .Select(x => x.StableKey)
                .ToHashSet(
                    StringComparer.Ordinal);

        var unexpectedBuiltIns =
            existing
                .Where(
                    x =>
                        x.IsBuiltIn &&
                        !knownKeys.Contains(
                            x.StableKey))
                .Select(x => x.StableKey)
                .OrderBy(x => x)
                .ToArray();

        if (unexpectedBuiltIns.Length > 0)
        {
            throw new InvalidOperationException(
                $"In-Scope Technology catalog drift detected. Unexpected Arty built-in preset(s): {string.Join(", ", unexpectedBuiltIns)}.");
        }

        if (created > 0)
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }

        return created;
    }

    private static void Validate(
        InScopeTechnologyDefinition actual,
        BuiltInInScopeTechnologyPreset expected,
        Guid targetOrganizationId)
    {
        if (
            actual.Id != expected.Id ||
            actual.TargetOrganizationId !=
                targetOrganizationId ||
            !actual.IsBuiltIn ||
            !actual.IsEnabled ||
            actual.IsArchived ||
            actual.OwnerOrganizationId.HasValue ||
            !string.Equals(
                actual.SourceType,
                ApplicabilityDefinitionSourceTypes
                    .Arty,
                StringComparison.Ordinal) ||
            !string.Equals(
                actual.StableKey,
                expected.StableKey,
                StringComparison.Ordinal) ||
            !string.Equals(
                actual.Name,
                expected.DisplayName,
                StringComparison.Ordinal))
        {
            throw Drift(
                expected.StableKey,
                "the stored preset does not match the authoritative Arty definition");
        }
    }

    private static InvalidOperationException Drift(
        string stableKey,
        string reason)
    {
        return new InvalidOperationException(
            $"In-Scope Technology catalog drift detected for '{stableKey}': {reason}.");
    }
}