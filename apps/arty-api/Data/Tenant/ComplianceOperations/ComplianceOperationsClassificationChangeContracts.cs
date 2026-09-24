using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.ComplianceOperations;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

/// <summary>
/// Human classification changes use the existing immutable classification history.
/// They never impersonate a provider observation or another governance domain.
/// </summary>
/*
 * STEP240OBR33CR3D_CLASSIFICATION_LINEAGE_FAILURE
 *
 * This exception is reserved for a persisted normalized classification
 * change whose immutable historical lineage cannot be validated.
 * It is intentionally distinct from infrastructure, serialization,
 * concurrency, and programming failures so the Change Review
 * materializer can quarantine only deterministic poison-pill work.
 */
public sealed class ComplianceOperationsClassificationLineageException
    : InvalidOperationException
{
    public ComplianceOperationsClassificationLineageException(
        string code,
        string message)
        : base(message)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException(
                "A classification lineage failure code is required.",
                nameof(code));
        }

        Code = code.Trim();
    }

    public string Code { get; }
}

public static class ComplianceOperationsClassificationChangeContracts
{
    public const string UserChangeType = "users.classification-changed";
    public const string DeviceChangeType = "devices.classification-changed";
    public const string SourceKey = ComplianceOperationsGovernanceChangeContracts.SourceKey;
    public const string SourceAuthorityKey = ComplianceOperationsGovernanceChangeContracts.SourceAuthorityKey;
    public const int SnapshotSchemaVersion = 1;
    public const int MaximumReasonLength = 2000;

    public static bool HasClassificationReference(ComplianceNormalizedChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        return change.UserClassificationHistoryId.HasValue ||
            change.DeviceClassificationHistoryId.HasValue;
    }

    public static bool IsClassificationLineage(ComplianceNormalizedChange change)
    {
        ArgumentNullException.ThrowIfNull(change);

        if (change.Id == Guid.Empty ||
            change.TargetOrganizationId == Guid.Empty ||
            change.SubjectObjectId == Guid.Empty ||
            change.UserClassificationHistoryId.HasValue ==
                change.DeviceClassificationHistoryId.HasValue ||
            change.UserClassificationHistoryId == Guid.Empty ||
            change.DeviceClassificationHistoryId == Guid.Empty ||
            change.AutomationConditionId.HasValue ||
            change.SoftwareGovernanceHistoryId.HasValue ||
            change.ServiceAccountGovernanceHistoryId.HasValue ||
            change.SourceBindingId.HasValue ||
            change.BeforeObservationId.HasValue ||
            change.TriggerObservationId.HasValue ||
            !string.Equals(change.SourceKey, SourceKey, StringComparison.Ordinal) ||
            !string.Equals(change.SourceAuthorityKey, SourceAuthorityKey, StringComparison.Ordinal))
        {
            return false;
        }

        return change.UserClassificationHistoryId.HasValue
            ? change.ChangeType == UserChangeType &&
                change.CategoryKey == ComplianceOperationsChangeCategories.Users &&
                change.SubjectObjectKind == ComplianceOperationsSourceObjectKinds.User
            : change.ChangeType == DeviceChangeType &&
                change.CategoryKey == ComplianceOperationsChangeCategories.Devices &&
                change.SubjectObjectKind == ComplianceOperationsSourceObjectKinds.Device;
    }

    public static string BuildIdempotencyKey(
        Guid targetOrganizationId,
        Guid historyId,
        string changeType)
    {
        RequireIdentity(targetOrganizationId, nameof(targetOrganizationId));
        RequireIdentity(historyId, nameof(historyId));
        RequireChangeType(changeType);
        return $"classification:{targetOrganizationId:N}:{historyId:N}:{changeType}";
    }

    public static string ComputeTransitionFingerprint(
        Guid targetOrganizationId,
        Guid historyId,
        Guid subjectObjectId,
        string changeType,
        string beforeSnapshotJson,
        string afterSnapshotJson)
    {
        RequireIdentity(targetOrganizationId, nameof(targetOrganizationId));
        RequireIdentity(historyId, nameof(historyId));
        RequireIdentity(subjectObjectId, nameof(subjectObjectId));
        RequireChangeType(changeType);
        ArgumentNullException.ThrowIfNull(beforeSnapshotJson);
        ArgumentNullException.ThrowIfNull(afterSnapshotJson);

        // An encoded array, rather than unescaped delimiters, makes boundaries unambiguous.
        var material = JsonSerializer.Serialize(new[]
        {
            targetOrganizationId.ToString("D"),
            historyId.ToString("D"),
            subjectObjectId.ToString("D"),
            changeType,
            beforeSnapshotJson,
            afterSnapshotJson
        });

        return Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(material)))
            .ToLowerInvariant();
    }

    public static ComplianceNormalizedChange CreateForUser(
        ComplianceUserClassificationHistory history)
    {
        ArgumentNullException.ThrowIfNull(history);
        RequireHistory(
            history.TargetOrganizationId, history.Id, history.ComplianceUserId,
            history.PreviousClassificationKey, history.ClassificationKey,
            history.ChangedByUserId, history.ActorOrganizationId,
            history.AccessPath, history.Designation, history.AccessGrantId,
            history.Reason, history.OccurredAtUtc, isDevice: false);

        var change = Create(
            history.TargetOrganizationId, history.Id, history.ComplianceUserId,
            UserChangeType, ComplianceOperationsChangeCategories.Users,
            ComplianceOperationsSourceObjectKinds.User,
            history.PreviousClassificationKey, history.ClassificationKey,
            history.OccurredAtUtc);
        change.UserClassificationHistoryId = history.Id;
        return change;
    }

    public static ComplianceNormalizedChange CreateForDevice(
        ComplianceDeviceClassificationHistory history)
    {
        ArgumentNullException.ThrowIfNull(history);
        RequireHistory(
            history.TargetOrganizationId, history.Id, history.ComplianceDeviceId,
            history.PreviousClassificationKey, history.ClassificationKey,
            history.ChangedByUserId, history.ActorOrganizationId,
            history.AccessPath, history.Designation, history.AccessGrantId,
            history.Reason, history.OccurredAtUtc, isDevice: true);

        var change = Create(
            history.TargetOrganizationId, history.Id, history.ComplianceDeviceId,
            DeviceChangeType, ComplianceOperationsChangeCategories.Devices,
            ComplianceOperationsSourceObjectKinds.Device,
            history.PreviousClassificationKey, history.ClassificationKey,
            history.OccurredAtUtc);
        change.DeviceClassificationHistoryId = history.Id;
        return change;
    }

    /// <summary>
    /// Validate against historical facts, never the mutable current classification.
    /// This also rejects a history row that points at another organization's subject.
    /// </summary>
    public static async Task ValidatePersistedAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        ComplianceNormalizedChange change,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(change);

        if (targetOrganizationId == Guid.Empty ||
            change.TargetOrganizationId != targetOrganizationId ||
            !IsClassificationLineage(change))
        {
            throw new ComplianceOperationsClassificationLineageException(
                "classification-lineage-invalid",
                "Classification change lineage is invalid.");
        }

        ComplianceNormalizedChange expected;
        bool subjectExists;

        if (change.UserClassificationHistoryId is Guid userHistoryId)
        {
            var history = await db.Set<ComplianceUserClassificationHistory>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value => value.Id == userHistoryId &&
                        value.TargetOrganizationId == targetOrganizationId,
                    cancellationToken)
                ?? throw new ComplianceOperationsClassificationLineageException(
                    "classification-history-not-found",
                    "Classification history was not found in the target Organization.");

            expected = CreateForUser(history);
            subjectExists = await db.Set<ComplianceUser>().AsNoTracking()
                .AnyAsync(
                    value => value.Id == history.ComplianceUserId &&
                        value.TargetOrganizationId == targetOrganizationId,
                    cancellationToken);
        }
        else
        {
            var deviceHistoryId = change.DeviceClassificationHistoryId!.Value;
            var history = await db.Set<ComplianceDeviceClassificationHistory>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value => value.Id == deviceHistoryId &&
                        value.TargetOrganizationId == targetOrganizationId,
                    cancellationToken)
                ?? throw new ComplianceOperationsClassificationLineageException(
                    "classification-history-not-found",
                    "Classification history was not found in the target Organization.");

            expected = CreateForDevice(history);
            subjectExists = await db.Set<ComplianceDevice>().AsNoTracking()
                .AnyAsync(
                    value => value.Id == history.ComplianceDeviceId &&
                        value.TargetOrganizationId == targetOrganizationId,
                    cancellationToken);
        }

        if (!subjectExists ||
            change.SubjectObjectId != expected.SubjectObjectId ||
            change.DetectedAtUtc != expected.DetectedAtUtc ||
            !string.Equals(change.IdempotencyKey, expected.IdempotencyKey, StringComparison.Ordinal) ||
            !string.Equals(change.BeforeSnapshotJson, expected.BeforeSnapshotJson, StringComparison.Ordinal) ||
            !string.Equals(change.AfterSnapshotJson, expected.AfterSnapshotJson, StringComparison.Ordinal) ||
            !string.Equals(change.TransitionFingerprint, expected.TransitionFingerprint, StringComparison.Ordinal))
        {
            throw new ComplianceOperationsClassificationLineageException(
                "classification-history-mismatch",
                "Classification change does not match its authoritative history.");
        }
    }

    /// <summary>
    /// Link only the review association. Do not rewrite prior classification,
    /// attribution, justification, or occurrence time. The caller owns the transaction.
    /// </summary>
    public static async Task AttachReviewAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        ComplianceNormalizedChange change,
        ComplianceChangeReview review,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(review);
        await ValidatePersistedAsync(db, targetOrganizationId, change, cancellationToken);

        if (review.Id == Guid.Empty ||
            review.TargetOrganizationId != targetOrganizationId ||
            review.NormalizedChangeId != change.Id ||
            review.UserClassificationHistoryId != change.UserClassificationHistoryId ||
            review.DeviceClassificationHistoryId != change.DeviceClassificationHistoryId ||
            review.SubjectObjectId != change.SubjectObjectId ||
            review.SubjectObjectKind != change.SubjectObjectKind ||
            review.CategoryKey != change.CategoryKey ||
            review.ChangeType != change.ChangeType ||
            review.SourceKey != change.SourceKey ||
            review.SourceAuthorityKey != change.SourceAuthorityKey ||
            review.AutomationConditionId.HasValue ||
            review.SoftwareGovernanceHistoryId.HasValue ||
            review.ServiceAccountGovernanceHistoryId.HasValue ||
            review.SourceBindingId.HasValue ||
            review.BeforeObservationId.HasValue ||
            review.TriggerObservationId.HasValue ||
            review.BeforeSnapshotJson != change.BeforeSnapshotJson ||
            review.AfterSnapshotJson != change.AfterSnapshotJson ||
            review.DetectedAtUtc != change.DetectedAtUtc)
        {
            throw new InvalidOperationException(
                "Classification Change Review does not preserve the originating lineage.");
        }

        if (change.UserClassificationHistoryId is Guid userHistoryId)
        {
            var history = await db.Set<ComplianceUserClassificationHistory>()
                .SingleAsync(
                    value => value.Id == userHistoryId &&
                        value.TargetOrganizationId == targetOrganizationId,
                    cancellationToken);
            RequireReviewLink(history.ChangeReviewId, review.Id);
            history.ChangeReviewId = review.Id;
        }
        else
        {
            var deviceHistoryId = change.DeviceClassificationHistoryId!.Value;
            var history = await db.Set<ComplianceDeviceClassificationHistory>()
                .SingleAsync(
                    value => value.Id == deviceHistoryId &&
                        value.TargetOrganizationId == targetOrganizationId,
                    cancellationToken);
            RequireReviewLink(history.ChangeReviewId, review.Id);
            history.ChangeReviewId = review.Id;
        }
    }

    /// <summary>
    /// Keep the existing four lineage alternatives verbatim, but exclude both new
    /// references from them. The two new alternatives are mutually exclusive.
    /// </summary>
    public static string ExtendLegacyLineage(string legacySql)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(legacySql);

        const string noClassification =
            "\"UserClassificationHistoryId\" IS NULL AND \"DeviceClassificationHistoryId\" IS NULL";
        const string governanceOnly =
            "\"AutomationConditionId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND " +
            "\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SourceBindingId\" IS NULL AND " +
            "\"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND " +
            "\"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System'";
        const string user =
            "\"UserClassificationHistoryId\" IS NOT NULL AND \"DeviceClassificationHistoryId\" IS NULL AND " +
            "\"CategoryKey\" = 'Users' AND \"SubjectObjectKind\" = 'User' AND " +
            "\"ChangeType\" = 'users.classification-changed'";
        const string device =
            "\"DeviceClassificationHistoryId\" IS NOT NULL AND \"UserClassificationHistoryId\" IS NULL AND " +
            "\"CategoryKey\" = 'Devices' AND \"SubjectObjectKind\" = 'Device' AND " +
            "\"ChangeType\" = 'devices.classification-changed'";

        return $"(({legacySql}) AND {noClassification}) OR " +
            $"({governanceOnly} AND {user}) OR ({governanceOnly} AND {device})";
    }

    private static ComplianceNormalizedChange Create(
        Guid targetOrganizationId, Guid historyId, Guid subjectObjectId,
        string changeType, string categoryKey, string objectKind,
        string? previousClassificationKey, string classificationKey,
        DateTime occurredAtUtc)
    {
        var before = Snapshot(subjectObjectId, objectKind, previousClassificationKey);
        var after = Snapshot(subjectObjectId, objectKind, classificationKey);

        return new ComplianceNormalizedChange
        {
            TargetOrganizationId = targetOrganizationId,
            IdempotencyKey = BuildIdempotencyKey(targetOrganizationId, historyId, changeType),
            ChangeType = changeType,
            CategoryKey = categoryKey,
            SubjectObjectKind = objectKind,
            SubjectObjectId = subjectObjectId,
            SourceKey = SourceKey,
            SourceAuthorityKey = SourceAuthorityKey,
            BeforeSnapshotJson = before,
            AfterSnapshotJson = after,
            TransitionFingerprint = ComputeTransitionFingerprint(
                targetOrganizationId, historyId, subjectObjectId, changeType, before, after),
            DetectedAtUtc = occurredAtUtc,
            ProcessingState = ComplianceOperationsNormalizedChangeStates.Pending,
            CreatedAtUtc = occurredAtUtc
        };
    }

    private static string Snapshot(
        Guid subjectObjectId, string objectKind, string? classificationKey) =>
        JsonSerializer.Serialize(new
        {
            schemaVersion = SnapshotSchemaVersion,
            subjectObjectId,
            subjectObjectKind = objectKind,
            classificationKey
        });

    private static void RequireHistory(
        Guid targetOrganizationId, Guid historyId, Guid subjectObjectId,
        string? previousClassificationKey, string classificationKey,
        Guid? userId, Guid? actorOrganizationId, string? accessPath,
        string? designation, Guid? accessGrantId, string? reason,
        DateTime occurredAtUtc, bool isDevice)
    {
        RequireIdentity(targetOrganizationId, nameof(targetOrganizationId));
        RequireIdentity(historyId, nameof(historyId));
        RequireIdentity(subjectObjectId, nameof(subjectObjectId));

        if (!userId.HasValue || userId.Value == Guid.Empty ||
            !actorOrganizationId.HasValue || actorOrganizationId.Value == Guid.Empty ||
            occurredAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new InvalidOperationException(
                "Classification history requires actor attribution and a UTC occurrence time.");
        }

        var direct = accessPath == AccessPath.DirectMember.ToString() &&
            actorOrganizationId.Value == targetOrganizationId &&
            designation is null && !accessGrantId.HasValue;
        var delegated = accessPath == AccessPath.ProviderDelegated.ToString() &&
            actorOrganizationId.Value != targetOrganizationId &&
            accessGrantId.HasValue && accessGrantId.Value != Guid.Empty &&
            (designation is null ||
                (Enum.TryParse<AccessDesignation>(designation, out var parsed) &&
                    Enum.IsDefined(parsed) &&
                    string.Equals(designation, parsed.ToString(), StringComparison.Ordinal)));

        if (!direct && !delegated)
        {
            throw new InvalidOperationException(
                "Classification history has an unsupported or inconsistent actor context.");
        }

        bool Supported(string? value) => isDevice
            ? ComplianceDeviceClassificationKeys.IsSupported(value)
            : ComplianceUserClassificationKeys.IsSupported(value);

        if (!Supported(classificationKey) ||
            (previousClassificationKey is not null && !Supported(previousClassificationKey)) ||
            string.Equals(previousClassificationKey, classificationKey, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Classification history must record a supported classification transition.");
        }

        if (reason?.Length > MaximumReasonLength)
        {
            throw new InvalidOperationException(
                "Classification justification exceeds the supported length.");
        }

        bool OutOfScope(string? value) => isDevice
            ? ComplianceDeviceClassificationKeys.IsOutOfScope(value)
            : ComplianceUserClassificationKeys.IsOutOfScope(value);

        if ((OutOfScope(previousClassificationKey) || OutOfScope(classificationKey)) &&
            string.IsNullOrWhiteSpace(reason))
        {
            throw new InvalidOperationException(
                "Entering or leaving OOS requires a classification justification.");
        }
    }

    private static void RequireReviewLink(Guid? existing, Guid requested)
    {
        if (existing.HasValue && existing.Value != requested)
        {
            throw new InvalidOperationException(
                "Classification history is already associated with a different Change Review.");
        }
    }

    private static void RequireIdentity(Guid value, string parameterName)
    {
        if (value == Guid.Empty)
            throw new ArgumentOutOfRangeException(parameterName);
    }

    private static void RequireChangeType(string changeType)
    {
        if (changeType is not UserChangeType and not DeviceChangeType)
            throw new ArgumentException("Unsupported classification change type.", nameof(changeType));
    }
}
