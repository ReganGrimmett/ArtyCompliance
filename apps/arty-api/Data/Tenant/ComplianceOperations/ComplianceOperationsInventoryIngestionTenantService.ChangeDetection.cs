using System.Text.Json;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed partial class
    ComplianceOperationsInventoryIngestionTenantService
{
    private async Task QueueNormalizedChangesAsync(
        AcceptComplianceSourceObservationCommand command,
        ComplianceSourceObservation observation,
        ComplianceSourceBinding binding,
        ProjectionResult projection,
        DateTime observedAtUtc,
        CancellationToken cancellationToken)
    {
        if (
            !projection.CanonicalObjectId.HasValue ||
            (
                !projection.Created &&
                !projection.Changed
            ))
        {
            return;
        }

        var previousObservation =
            await _db
                .Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.SourceBindingId ==
                            binding.Id &&
                        value.Id !=
                            observation.Id)
                .OrderByDescending(
                    value =>
                        value.IngestedAtUtc)
                .ThenByDescending(
                    value =>
                        value.ObservedAtUtc)
                .FirstOrDefaultAsync(
                    cancellationToken);

        var changeTypes =
            DetectSourceDrivenChangeTypes(
                command,
                observation,
                previousObservation,
                projection)
            .Distinct(
                StringComparer.Ordinal)
            .OrderBy(
                value =>
                    value,
                StringComparer.Ordinal)
            .ToArray();

        if (changeTypes.Length == 0)
        {
            return;
        }

        var beforeSnapshotJson =
            previousObservation is not null &&
            !previousObservation.IsDeleted
                ? previousObservation
                    .NormalizedPayloadJson
                : null;

        var afterSnapshotJson =
            command.IsDeleted
                ? null
                : observation.NormalizedPayloadJson;

        foreach (var changeType in changeTypes)
        {
            var idempotencyKey =
                ComplianceOperationsChangeDetectionRules
                    .BuildIdempotencyKey(
                        observation.Id,
                        changeType);

            var tracked =
                _db
                    .Set<ComplianceNormalizedChange>()
                    .Local
                    .Any(
                        value =>
                            value.TargetOrganizationId ==
                                command.TargetOrganizationId &&
                            string.Equals(
                                value.IdempotencyKey,
                                idempotencyKey,
                                StringComparison.Ordinal));

            if (tracked)
            {
                continue;
            }

            var exists =
                await _db
                    .Set<ComplianceNormalizedChange>()
                    .AsNoTracking()
                    .AnyAsync(
                        value =>
                            value.TargetOrganizationId ==
                                command.TargetOrganizationId &&
                            value.IdempotencyKey ==
                                idempotencyKey,
                        cancellationToken);

            if (exists)
            {
                continue;
            }

            _db.Set<ComplianceNormalizedChange>()
                .Add(
                    new ComplianceNormalizedChange
                    {
                        TargetOrganizationId =
                            command.TargetOrganizationId,

                        IdempotencyKey =
                            idempotencyKey,

                        ChangeType =
                            changeType,

                        CategoryKey =
                            ComplianceOperationsChangeDetectionRules
                                .CategoryFor(
                                    changeType),

                        SubjectObjectKind =
                            command.ObjectKind,

                        SubjectObjectId =
                            projection
                                .CanonicalObjectId
                                .Value,

                        SourceKey =
                            command.SourceKey,

                        SourceAuthorityKey =
                            command.SourceAuthorityKey,

                        SourceBindingId =
                            binding.Id,

                        BeforeObservationId =
                            previousObservation?.Id,

                        TriggerObservationId =
                            observation.Id,

                        BeforeSnapshotJson =
                            beforeSnapshotJson,

                        AfterSnapshotJson =
                            afterSnapshotJson,

                        TransitionFingerprint =
                            ComplianceOperationsChangeDetectionRules
                                .ComputeTransitionFingerprint(
                                    changeType,
                                    projection
                                        .CanonicalObjectId
                                        .Value,
                                    beforeSnapshotJson,
                                    afterSnapshotJson),

                        DetectedAtUtc =
                            observedAtUtc,

                        ProcessingState =
                            ComplianceOperationsNormalizedChangeStates
                                .Pending,

                        CreatedAtUtc =
                            DateTime.UtcNow
                    });
        }
    }

    private static IReadOnlyList<string>
        DetectSourceDrivenChangeTypes(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceObservation observation,
            ComplianceSourceObservation? previousObservation,
            ProjectionResult projection)
    {
        return command.ObjectKind switch
        {
            ComplianceOperationsSourceObjectKinds.User =>
                DetectUserChanges(
                    command,
                    observation,
                    previousObservation,
                    projection),

            ComplianceOperationsSourceObjectKinds
                .GroupMembership =>
                DetectGroupMembershipChanges(
                    command,
                    previousObservation,
                    projection),

            ComplianceOperationsSourceObjectKinds
                .GroupOwner =>
                DetectGroupOwnerChanges(
                    command,
                    projection),

            ComplianceOperationsSourceObjectKinds
                .PrivilegedAssignment =>
                DetectPrivilegedAssignmentChanges(
                    command,
                    observation,
                    previousObservation,
                    projection),

            ComplianceOperationsSourceObjectKinds.Device =>
                DetectDeviceChanges(
                    command,
                    projection),

            ComplianceOperationsSourceObjectKinds
                .SoftwareProduct =>
                DetectSoftwareProductChanges(
                    command,
                    projection),

            ComplianceOperationsSourceObjectKinds
                .SoftwareVersion =>
                DetectSoftwareVersionChanges(
                    command,
                    projection),

            ComplianceOperationsSourceObjectKinds
                .SharePointAccess =>
                DetectSharePointAccessChanges(
                    command,
                    observation,
                    previousObservation,
                    projection),

            _ =>
                Array.Empty<string>()
        };
    }

    private static IReadOnlyList<string>
        DetectUserChanges(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceObservation observation,
            ComplianceSourceObservation? previousObservation,
            ProjectionResult projection)
    {
        if (
            command.IsDeleted &&
            projection.Changed)
        {
            return
            [
                "users.deleted"
            ];
        }

        if (projection.Created)
        {
            return
            [
                "users.new"
            ];
        }

        if (
            previousObservation is null ||
            previousObservation.IsDeleted)
        {
            return
            [
                "users.re-enabled"
            ];
        }

        var before =
            DeserializePayload<
                ComplianceUserObservationPayload>(
                    previousObservation
                        .NormalizedPayloadJson);

        var after =
            DeserializePayload<
                ComplianceUserObservationPayload>(
                    observation
                        .NormalizedPayloadJson);

        var changes =
            new List<string>();

        var wasDisabled =
            IsDisabledUserStatus(
                before.Status);

        var isDisabled =
            IsDisabledUserStatus(
                after.Status);

        if (!wasDisabled && isDisabled)
        {
            changes.Add(
                "users.disabled");
        }
        else if (wasDisabled && !isDisabled)
        {
            changes.Add(
                "users.re-enabled");
        }

        if (
            !string.Equals(
                NormalizeChangeText(
                    before.UserType),
                NormalizeChangeText(
                    after.UserType),
                StringComparison.OrdinalIgnoreCase))
        {
            if (
                IsGuestUserType(
                    before.UserType) ||
                IsGuestUserType(
                    after.UserType))
            {
                changes.Add(
                    "users.guest-changed");
            }
            else
            {
                changes.Add(
                    "users.user-type-changed");
            }
        }

        if (
            !string.Equals(
                BuildLicenseSignature(
                    before.Licenses),
                BuildLicenseSignature(
                    after.Licenses),
                StringComparison.Ordinal))
        {
            changes.Add(
                "users.license-changed");
        }

        if (
            UserProfileChanged(
                before,
                after))
        {
            changes.Add(
                "users.profile-changed");
        }

        return changes;
    }

    private static IReadOnlyList<string>
        DetectGroupMembershipChanges(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceObservation? previousObservation,
            ProjectionResult projection)
    {
        if (
            command.IsDeleted &&
            projection.Changed)
        {
            return
            [
                "groups.member-removed"
            ];
        }

        if (
            projection.Created ||
            previousObservation?.IsDeleted ==
                true)
        {
            return
            [
                "groups.member-added"
            ];
        }

        return Array.Empty<string>();
    }

    private static IReadOnlyList<string>
        DetectGroupOwnerChanges(
            AcceptComplianceSourceObservationCommand command,
            ProjectionResult projection)
    {
        if (
            projection.Created ||
            projection.Changed ||
            command.IsDeleted)
        {
            return
            [
                "groups.owner-changed"
            ];
        }

        return Array.Empty<string>();
    }

    private static IReadOnlyList<string>
        DetectPrivilegedAssignmentChanges(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceObservation observation,
            ComplianceSourceObservation? previousObservation,
            ProjectionResult projection)
    {
        var changes =
            new List<string>();

        if (
            string.Equals(
                command.SourceKey,
                Arty.Application.ComplianceOperations
                    .ComplianceOperationsSourceKeys.Entra,
                StringComparison.Ordinal))
        {
            changes.Add(
                "privileged.directory-role-changed");
        }
        else if (
            string.Equals(
                command.SourceKey,
                Arty.Application.ComplianceOperations
                    .ComplianceOperationsSourceKeys.Azure,
                StringComparison.Ordinal))
        {
            changes.Add(
                "privileged.azure-rbac-changed");
        }

        if (
            command.IsDeleted ||
            previousObservation is null ||
            previousObservation.IsDeleted)
        {
            if (
                previousObservation is not null &&
                !previousObservation.IsDeleted)
            {
                var previous =
                    DeserializePayload<
                        CompliancePrivilegedAssignmentObservationPayload>(
                            previousObservation
                                .NormalizedPayloadJson);

                if (
                    IsGroupBasedAssignment(
                        previous.AssignmentPath))
                {
                    changes.Add(
                        "groups.privileged-assignment-changed");
                }
            }

            return changes;
        }

        var before =
            DeserializePayload<
                CompliancePrivilegedAssignmentObservationPayload>(
                    previousObservation
                        .NormalizedPayloadJson);

        var after =
            DeserializePayload<
                CompliancePrivilegedAssignmentObservationPayload>(
                    observation
                        .NormalizedPayloadJson);

        if (
            !string.Equals(
                NormalizeChangeText(
                    before.AssignmentState),
                NormalizeChangeText(
                    after.AssignmentState),
                StringComparison.OrdinalIgnoreCase))
        {
            changes.Add(
                "privileged.pim-assignment-state-changed");
        }

        if (
            !string.Equals(
                NormalizeChangeText(
                    before.AssignmentPath),
                NormalizeChangeText(
                    after.AssignmentPath),
                StringComparison.OrdinalIgnoreCase))
        {
            changes.Add(
                "privileged.assignment-path-changed");
        }

        if (
            IsGroupBasedAssignment(
                before.AssignmentPath) ||
            IsGroupBasedAssignment(
                after.AssignmentPath) ||
            !string.Equals(
                NormalizeChangeText(
                    before.GroupSourceObjectId),
                NormalizeChangeText(
                    after.GroupSourceObjectId),
                StringComparison.Ordinal))
        {
            changes.Add(
                "groups.privileged-assignment-changed");
        }

        return changes;
    }

    private static IReadOnlyList<string>
        DetectDeviceChanges(
            AcceptComplianceSourceObservationCommand command,
            ProjectionResult projection)
    {
        if (
            command.IsDeleted &&
            projection.Changed)
        {
            return
            [
                "devices.deleted"
            ];
        }

        if (projection.Created)
        {
            return
            [
                "devices.new"
            ];
        }

        /*
         * Firmware/profile drift is intentionally not promoted here.
         * Device coverage/classification/reconciliation are governed by
         * their dedicated Phase G or human-governance paths.
         */
        return Array.Empty<string>();
    }

    private static IReadOnlyList<string>
        DetectSoftwareProductChanges(
            AcceptComplianceSourceObservationCommand command,
            ProjectionResult projection)
    {
        if (
            !command.IsDeleted &&
            projection.Created)
        {
            return
            [
                "software.new-product"
            ];
        }

        return Array.Empty<string>();
    }

    private static IReadOnlyList<string>
        DetectSoftwareVersionChanges(
            AcceptComplianceSourceObservationCommand command,
            ProjectionResult projection)
    {
        if (
            !command.IsDeleted &&
            projection.Created)
        {
            return
            [
                "software.version-detected"
            ];
        }

        return Array.Empty<string>();
    }

    private static IReadOnlyList<string>
        DetectSharePointAccessChanges(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceObservation observation,
            ComplianceSourceObservation? previousObservation,
            ProjectionResult projection)
    {
        ComplianceSharePointAccessObservationPayload?
            current =
                null;

        ComplianceSharePointAccessObservationPayload?
            previous =
                null;

        if (!command.IsDeleted)
        {
            current =
                DeserializePayload<
                    ComplianceSharePointAccessObservationPayload>(
                        observation
                            .NormalizedPayloadJson);
        }

        if (
            previousObservation is not null &&
            !previousObservation.IsDeleted)
        {
            previous =
                DeserializePayload<
                    ComplianceSharePointAccessObservationPayload>(
                        previousObservation
                            .NormalizedPayloadJson);
        }

        var groupAffected =
            IsGroupPrincipal(
                current?.PrincipalKind) ||
            IsGroupPrincipal(
                previous?.PrincipalKind);

        if (
            groupAffected &&
            (
                projection.Created ||
                projection.Changed ||
                command.IsDeleted
            ))
        {
            return
            [
                "groups.sharepoint-access-changed"
            ];
        }

        return Array.Empty<string>();
    }

    private static bool UserProfileChanged(
        ComplianceUserObservationPayload before,
        ComplianceUserObservationPayload after) =>
        !string.Equals(
            NormalizeChangeText(
                before.DisplayName),
            NormalizeChangeText(
                after.DisplayName),
            StringComparison.Ordinal) ||
        !string.Equals(
            NormalizeChangeText(
                before.UserPrincipalName),
            NormalizeChangeText(
                after.UserPrincipalName),
            StringComparison.OrdinalIgnoreCase) ||
        !string.Equals(
            NormalizeChangeText(
                before.Email),
            NormalizeChangeText(
                after.Email),
            StringComparison.OrdinalIgnoreCase) ||
        !string.Equals(
            NormalizeChangeText(
                before.Department),
            NormalizeChangeText(
                after.Department),
            StringComparison.Ordinal);

    private static string BuildLicenseSignature(
        IReadOnlyList<
            ComplianceUserLicenseObservationPayload>?
            licenses)
    {
        if (
            licenses is null ||
            licenses.Count == 0)
        {
            return string.Empty;
        }

        return string.Join(
            "\u001e",
            licenses
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(
                            value.SourceLicenseId))
                .Select(
                    value =>
                        string.Join(
                            "\u001f",
                            NormalizeChangeText(
                                value.SourceLicenseId),
                            NormalizeChangeText(
                                value.SkuId),
                            NormalizeChangeText(
                                value.SkuPartNumber),
                            NormalizeChangeText(
                                value.DisplayName),
                            NormalizeChangeText(
                                value.State)))
                .OrderBy(
                    value =>
                        value,
                    StringComparer.Ordinal));
    }

    private static bool IsDisabledUserStatus(
        string? value)
    {
        var normalized =
            NormalizeChangeText(
                value);

        return
            string.Equals(
                normalized,
                "Disabled",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                normalized,
                "Blocked",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                normalized,
                "Inactive",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                normalized,
                "False",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                normalized,
                "0",
                StringComparison.Ordinal);
    }

    private static bool IsGuestUserType(
        string? value) =>
        string.Equals(
            NormalizeChangeText(
                value),
            "Guest",
            StringComparison.OrdinalIgnoreCase);

    private static bool IsGroupBasedAssignment(
        string? value) =>
        string.Equals(
            NormalizeChangeText(
                value),
            ComplianceOperationsPrivilegedAssignmentPaths
                .GroupBased,
            StringComparison.OrdinalIgnoreCase);

    private static bool IsGroupPrincipal(
        string? value) =>
        string.Equals(
            NormalizeChangeText(
                value),
            ComplianceOperationsPrincipalKinds.Group,
            StringComparison.OrdinalIgnoreCase);

    private static string NormalizeChangeText(
        string? value) =>
        string.IsNullOrWhiteSpace(
            value)
            ? string.Empty
            : value.Trim();
}