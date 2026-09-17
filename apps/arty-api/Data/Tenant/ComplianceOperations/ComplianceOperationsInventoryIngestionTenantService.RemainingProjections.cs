using System.Text.Json;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed partial class
    ComplianceOperationsInventoryIngestionTenantService
{
    private async Task<ProjectionResult>
        ProjectGroupMembershipAsync(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceBinding binding,
            string payloadJson,
            string fingerprint,
            DateTime observedAtUtc,
            CancellationToken cancellationToken)
    {
        var payload =
            DeserializePayload<ComplianceGroupMembershipObservationPayload>(
                payloadJson);

        ValidateRequired(
            payload.GroupSourceObjectId,
            nameof(payload.GroupSourceObjectId),
            1000);

        ValidateRequired(
            payload.MemberSourceObjectId,
            nameof(payload.MemberSourceObjectId),
            1000);

        var memberKind =
            NormalizeOrDefault(
                payload.MemberKind,
                ComplianceOperationsPrincipalKinds.User);

        if (
            memberKind is not
                ComplianceOperationsPrincipalKinds.User and not
                ComplianceOperationsPrincipalKinds.Group)
        {
            throw Invalid(
                "compliance.inventory.group_membership.member_kind_invalid",
                "Group membership principal kind must be User or Group.");
        }

        var groupId =
            await ResolveRequiredCanonicalReferenceAsync<ComplianceGroup>(
                command.TargetOrganizationId,
                NormalizeReferenceSourceKey(
                    payload.GroupSourceKey,
                    ComplianceOperationsSourceKeys.Entra),
                command.SourceAuthorityKey,
                ComplianceOperationsSourceObjectKinds.Group,
                payload.GroupSourceObjectId,
                "compliance.inventory.group_membership.group_missing",
                cancellationToken);

        Guid memberCanonicalId;

        if (
            memberKind ==
                ComplianceOperationsPrincipalKinds.User)
        {
            memberCanonicalId =
                await ResolveRequiredCanonicalReferenceAsync<ComplianceUser>(
                    command.TargetOrganizationId,
                    NormalizeReferenceSourceKey(
                        payload.MemberSourceKey,
                        ComplianceOperationsSourceKeys.Entra),
                    command.SourceAuthorityKey,
                    ComplianceOperationsSourceObjectKinds.User,
                    payload.MemberSourceObjectId,
                    "compliance.inventory.group_membership.user_missing",
                    cancellationToken);
        }
        else
        {
            memberCanonicalId =
                await ResolveRequiredCanonicalReferenceAsync<ComplianceGroup>(
                    command.TargetOrganizationId,
                    NormalizeReferenceSourceKey(
                        payload.MemberSourceKey,
                        ComplianceOperationsSourceKeys.Entra),
                    command.SourceAuthorityKey,
                    ComplianceOperationsSourceObjectKinds.Group,
                    payload.MemberSourceObjectId,
                    "compliance.inventory.group_membership.group_member_missing",
                    cancellationToken);
        }

        var relationshipId =
            NormalizeSourceRelationshipId(
                payload.SourceRelationshipId,
                command.SourceObjectId);

        ComplianceGroupMembership? row = null;

        if (binding.CanonicalObjectId.HasValue)
        {
            row =
                await RequireCanonicalAsync<ComplianceGroupMembership>(
                    binding.CanonicalObjectId.Value,
                    command.TargetOrganizationId,
                    cancellationToken);
        }
        else
        {
            row =
                await _db
                    .Set<ComplianceGroupMembership>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                command.TargetOrganizationId &&
                            value.SourceKey ==
                                command.SourceKey &&
                            value.SourceAuthorityKey ==
                                command.SourceAuthorityKey &&
                            value.SourceRelationshipId ==
                                relationshipId,
                        cancellationToken);
        }

        var created =
            row is null;

        if (row is null)
        {
            row =
                new ComplianceGroupMembership
                {
                    TargetOrganizationId =
                        command.TargetOrganizationId,

                    FirstObservedAtUtc =
                        observedAtUtc
                };

            _db.Set<ComplianceGroupMembership>()
                .Add(row);
        }

        var changed =
            created ||
            !string.Equals(
                binding.LastContentFingerprint,
                fingerprint,
                StringComparison.Ordinal) ||
            !row.IsCurrent ||
            row.ComplianceGroupId != groupId ||
            row.MemberCanonicalId != memberCanonicalId ||
            !string.Equals(
                row.MemberKind,
                memberKind,
                StringComparison.Ordinal);

        if (changed)
        {
            row.ComplianceGroupId =
                groupId;

            row.MemberKind =
                memberKind;

            row.MemberCanonicalId =
                memberCanonicalId;

            row.MembershipType =
                NormalizeOrDefault(
                    payload.MembershipType,
                    "Unknown");

            row.SourceKey =
                command.SourceKey;

            row.SourceAuthorityKey =
                command.SourceAuthorityKey;

            row.SourceRelationshipId =
                relationshipId;

            row.AddedAtSourceUtc =
                NormalizeOptionalUtc(
                    payload.AddedAtSourceUtc);

            row.IsCurrent =
                true;
        }

        row.LastObservedAtUtc =
            Max(
                row.LastObservedAtUtc,
                observedAtUtc);

        BindProjection(
            binding,
            row.Id,
            "SourceRelationship");

        return new(
            row.Id,
            created,
            changed,
            0,
            false);
    }

    private async Task<ProjectionResult>
        ProjectGroupOwnerAsync(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceBinding binding,
            string payloadJson,
            string fingerprint,
            DateTime observedAtUtc,
            CancellationToken cancellationToken)
    {
        var payload =
            DeserializePayload<ComplianceGroupOwnerObservationPayload>(
                payloadJson);

        ValidateRequired(
            payload.GroupSourceObjectId,
            nameof(payload.GroupSourceObjectId),
            1000);

        ValidateRequired(
            payload.UserSourceObjectId,
            nameof(payload.UserSourceObjectId),
            1000);

        var groupId =
            await ResolveRequiredCanonicalReferenceAsync<ComplianceGroup>(
                command.TargetOrganizationId,
                NormalizeReferenceSourceKey(
                    payload.GroupSourceKey,
                    ComplianceOperationsSourceKeys.Entra),
                command.SourceAuthorityKey,
                ComplianceOperationsSourceObjectKinds.Group,
                payload.GroupSourceObjectId,
                "compliance.inventory.group_owner.group_missing",
                cancellationToken);

        var userId =
            await ResolveRequiredCanonicalReferenceAsync<ComplianceUser>(
                command.TargetOrganizationId,
                NormalizeReferenceSourceKey(
                    payload.UserSourceKey,
                    ComplianceOperationsSourceKeys.Entra),
                command.SourceAuthorityKey,
                ComplianceOperationsSourceObjectKinds.User,
                payload.UserSourceObjectId,
                "compliance.inventory.group_owner.user_missing",
                cancellationToken);

        var relationshipId =
            NormalizeSourceRelationshipId(
                payload.SourceRelationshipId,
                command.SourceObjectId);

        ComplianceGroupOwner? row = null;

        if (binding.CanonicalObjectId.HasValue)
        {
            row =
                await RequireCanonicalAsync<ComplianceGroupOwner>(
                    binding.CanonicalObjectId.Value,
                    command.TargetOrganizationId,
                    cancellationToken);
        }
        else
        {
            row =
                await _db
                    .Set<ComplianceGroupOwner>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                command.TargetOrganizationId &&
                            value.SourceKey ==
                                command.SourceKey &&
                            value.SourceAuthorityKey ==
                                command.SourceAuthorityKey &&
                            value.SourceRelationshipId ==
                                relationshipId,
                        cancellationToken);
        }

        var created =
            row is null;

        if (row is null)
        {
            row =
                new ComplianceGroupOwner
                {
                    TargetOrganizationId =
                        command.TargetOrganizationId,

                    FirstObservedAtUtc =
                        observedAtUtc
                };

            _db.Set<ComplianceGroupOwner>()
                .Add(row);
        }

        var changed =
            created ||
            !string.Equals(
                binding.LastContentFingerprint,
                fingerprint,
                StringComparison.Ordinal) ||
            !row.IsCurrent ||
            row.ComplianceGroupId != groupId ||
            row.ComplianceUserId != userId;

        if (changed)
        {
            row.ComplianceGroupId =
                groupId;

            row.ComplianceUserId =
                userId;

            row.SourceKey =
                command.SourceKey;

            row.SourceAuthorityKey =
                command.SourceAuthorityKey;

            row.SourceRelationshipId =
                relationshipId;

            row.IsCurrent =
                true;
        }

        row.LastObservedAtUtc =
            Max(
                row.LastObservedAtUtc,
                observedAtUtc);

        BindProjection(
            binding,
            row.Id,
            "SourceRelationship");

        return new(
            row.Id,
            created,
            changed,
            0,
            false);
    }

    private async Task<ProjectionResult>
        ProjectPrivilegedAssignmentAsync(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceBinding binding,
            string payloadJson,
            string fingerprint,
            DateTime observedAtUtc,
            CancellationToken cancellationToken)
    {
        var payload =
            DeserializePayload<CompliancePrivilegedAssignmentObservationPayload>(
                payloadJson);

        /*
         * Privileged inventory is governed by the canonical target-specific
         * Privilege Catalog. Unknown/disabled roles remain retained source
         * observations but are deliberately not promoted to canonical
         * privileged assignments.
         */
        var roleStableKey =
            NormalizeOptional(
                payload.RoleStableKey);

        if (roleStableKey is null)
        {
            MarkUnboundProjection(
                binding,
                "PrivilegeCatalogNotEnabled");

            return new(
                null,
                false,
                false,
                0,
                false);
        }

        var catalog =
            await LoadComplianceOperationsSettingAsync<
                CompliancePrivilegeCatalogConfiguration>(
                    command.TargetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .PrivilegeCatalog,
                    cancellationToken);

        var role =
            catalog.Entries
                .SingleOrDefault(
                    value =>
                        value.IsEnabled &&
                        string.Equals(
                            value.StableRoleKey,
                            roleStableKey,
                            StringComparison.Ordinal));

        if (role is null)
        {
            MarkUnboundProjection(
                binding,
                "PrivilegeCatalogNotEnabled");

            return new(
                null,
                false,
                false,
                0,
                false);
        }

        ValidateRequired(
            payload.UserSourceObjectId,
            nameof(payload.UserSourceObjectId),
            1000);

        var assignmentState =
            NormalizeOrDefault(
                payload.AssignmentState,
                ComplianceOperationsPrivilegedAssignmentStates.Active);

        if (
            assignmentState is not
                ComplianceOperationsPrivilegedAssignmentStates.Active
                and not
                ComplianceOperationsPrivilegedAssignmentStates.Eligible)
        {
            throw Invalid(
                "compliance.inventory.privileged.state_invalid",
                "Privileged assignment state must be Active or Eligible.");
        }

        var assignmentPath =
            NormalizeOrDefault(
                payload.AssignmentPath,
                ComplianceOperationsPrivilegedAssignmentPaths.Direct);

        if (
            assignmentPath is not
                ComplianceOperationsPrivilegedAssignmentPaths.Direct
                and not
                ComplianceOperationsPrivilegedAssignmentPaths.GroupBased)
        {
            throw Invalid(
                "compliance.inventory.privileged.path_invalid",
                "Privileged assignment path must be Direct or GroupBased.");
        }

        var userId =
            await ResolveRequiredCanonicalReferenceAsync<ComplianceUser>(
                command.TargetOrganizationId,
                NormalizeReferenceSourceKey(
                    payload.UserSourceKey,
                    ComplianceOperationsSourceKeys.Entra),
                command.SourceAuthorityKey,
                ComplianceOperationsSourceObjectKinds.User,
                payload.UserSourceObjectId,
                "compliance.inventory.privileged.user_missing",
                cancellationToken);

        Guid? groupId = null;

        if (
            assignmentPath ==
                ComplianceOperationsPrivilegedAssignmentPaths.GroupBased)
        {
            ValidateRequired(
                payload.GroupSourceObjectId,
                nameof(payload.GroupSourceObjectId),
                1000);

            groupId =
                await ResolveRequiredCanonicalReferenceAsync<ComplianceGroup>(
                    command.TargetOrganizationId,
                    NormalizeReferenceSourceKey(
                        payload.GroupSourceKey,
                        ComplianceOperationsSourceKeys.Entra),
                    command.SourceAuthorityKey,
                    ComplianceOperationsSourceObjectKinds.Group,
                    payload.GroupSourceObjectId!,
                    "compliance.inventory.privileged.group_missing",
                    cancellationToken);
        }

        var sourceAssignmentId =
            NormalizeSourceRelationshipId(
                payload.SourceAssignmentId,
                command.SourceObjectId);

        CompliancePrivilegedAssignment? row = null;

        if (binding.CanonicalObjectId.HasValue)
        {
            row =
                await RequireCanonicalAsync<CompliancePrivilegedAssignment>(
                    binding.CanonicalObjectId.Value,
                    command.TargetOrganizationId,
                    cancellationToken);
        }
        else
        {
            row =
                await _db
                    .Set<CompliancePrivilegedAssignment>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                command.TargetOrganizationId &&
                            value.SourceKey ==
                                command.SourceKey &&
                            value.SourceAuthorityKey ==
                                command.SourceAuthorityKey &&
                            value.SourceAssignmentId ==
                                sourceAssignmentId,
                        cancellationToken);
        }

        var created =
            row is null;

        if (row is null)
        {
            row =
                new CompliancePrivilegedAssignment
                {
                    TargetOrganizationId =
                        command.TargetOrganizationId,

                    FirstObservedAtUtc =
                        observedAtUtc,

                    ContentFingerprint =
                        fingerprint
                };

            _db.Set<CompliancePrivilegedAssignment>()
                .Add(row);
        }

        var changed =
            created ||
            !string.Equals(
                row.ContentFingerprint,
                fingerprint,
                StringComparison.Ordinal) ||
            !row.IsCurrent ||
            row.ComplianceUserId != userId ||
            row.ComplianceGroupId != groupId ||
            !string.Equals(
                row.RoleStableKey,
                role.StableRoleKey,
                StringComparison.Ordinal) ||
            !string.Equals(
                row.AssignmentState,
                assignmentState,
                StringComparison.Ordinal) ||
            !string.Equals(
                row.AssignmentPath,
                assignmentPath,
                StringComparison.Ordinal);

        if (changed)
        {
            row.ComplianceUserId =
                userId;

            row.ComplianceGroupId =
                groupId;

            row.SourceKey =
                command.SourceKey;

            row.SourceAuthorityKey =
                command.SourceAuthorityKey;

            row.SourceAssignmentId =
                sourceAssignmentId;

            row.RoleStableKey =
                role.StableRoleKey;

            /*
             * The configured Privilege Catalog is the governed display
             * authority, not source-specific role-label drift.
             */
            row.RoleDisplayName =
                role.DisplayName;

            row.AssignmentState =
                assignmentState;

            row.AssignmentPath =
                assignmentPath;

            row.ScopeType =
                NormalizeOptional(
                    payload.ScopeType);

            row.ScopeObjectId =
                NormalizeOptional(
                    payload.ScopeObjectId);

            row.ScopeDisplayName =
                NormalizeOptional(
                    payload.ScopeDisplayName);

            row.IsPimAssignment =
                payload.IsPimAssignment;

            row.AssignmentDateUtc =
                NormalizeOptionalUtc(
                    payload.AssignmentDateUtc);

            row.ExpirationUtc =
                NormalizeOptionalUtc(
                    payload.ExpirationUtc);

            row.IsCurrent =
                true;

            row.ContentFingerprint =
                fingerprint;

            if (!created)
            {
                row.Version++;
            }

            row.ConcurrencyToken =
                Guid.NewGuid();
        }

        row.LastObservedAtUtc =
            Max(
                row.LastObservedAtUtc,
                observedAtUtc);

        BindProjection(
            binding,
            row.Id,
            "PrivilegeCatalog");

        await ApplyServiceAccountCandidateSignalsAsync(
            command.TargetOrganizationId,
            userId,
            [
                "privileged-assignment"
            ],
            replacingUserBindingId: null,
            cancellationToken);

        return new(
            row.Id,
            created,
            changed,
            0,
            false);
    }

    private async Task<ProjectionResult>
        ProjectSoftwareProductAsync(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceBinding binding,
            string payloadJson,
            string fingerprint,
            DateTime observedAtUtc,
            CancellationToken cancellationToken)
    {
        var payload =
            DeserializePayload<ComplianceSoftwareProductObservationPayload>(
                payloadJson);

        var normalizedKey =
            NormalizeSoftwareProductKey(
                payload.NormalizedKey);

        ValidateRequired(
            payload.DisplayName,
            nameof(payload.DisplayName),
            500);

        ComplianceSoftwareProduct? product = null;

        if (binding.CanonicalObjectId.HasValue)
        {
            product =
                await RequireCanonicalAsync<ComplianceSoftwareProduct>(
                    binding.CanonicalObjectId.Value,
                    command.TargetOrganizationId,
                    cancellationToken);
        }
        else
        {
            product =
                await _db
                    .Set<ComplianceSoftwareProduct>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                command.TargetOrganizationId &&
                            value.NormalizedKey ==
                                normalizedKey,
                        cancellationToken);
        }

        var created =
            product is null;

        if (product is null)
        {
            product =
                new ComplianceSoftwareProduct
                {
                    TargetOrganizationId =
                        command.TargetOrganizationId,

                    NormalizedKey =
                        normalizedKey,

                    GovernanceStatus =
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .ReviewRequired,

                    FirstObservedAtUtc =
                        observedAtUtc,

                    AggregateFingerprint =
                        fingerprint
                };

            _db.Set<ComplianceSoftwareProduct>()
                .Add(product);
        }

        var changed =
            created ||
            !string.Equals(
                product.AggregateFingerprint,
                fingerprint,
                StringComparison.Ordinal) ||
            product.IsDeleted ||
            !string.Equals(
                product.DisplayName,
                payload.DisplayName.Trim(),
                StringComparison.Ordinal) ||
            !string.Equals(
                product.Publisher,
                NormalizeOptional(payload.Publisher),
                StringComparison.Ordinal);

        if (changed)
        {
            product.DisplayName =
                payload.DisplayName.Trim();

            product.Publisher =
                NormalizeOptional(
                    payload.Publisher);

            product.IsDeleted =
                false;

            product.AggregateFingerprint =
                fingerprint;

            if (!created)
            {
                product.Version++;
            }

            product.ConcurrencyToken =
                Guid.NewGuid();
        }

        product.LastObservedAtUtc =
            Max(
                product.LastObservedAtUtc,
                observedAtUtc);

        BindProjection(
            binding,
            product.Id,
            created
                ? "NewCanonical"
                : "SoftwareNormalizedKey");

        return new(
            product.Id,
            created,
            changed,
            0,
            false);
    }

    private async Task<ProjectionResult>
        ProjectSoftwareVersionAsync(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceBinding binding,
            string payloadJson,
            string fingerprint,
            DateTime observedAtUtc,
            CancellationToken cancellationToken)
    {
        var payload =
            DeserializePayload<ComplianceSoftwareVersionObservationPayload>(
                payloadJson);

        var product =
            await GetOrCreateSoftwareProductAsync(
                command.TargetOrganizationId,
                payload.ProductNormalizedKey,
                payload.ProductDisplayName,
                payload.Publisher,
                observedAtUtc,
                cancellationToken);

        var normalizedVersion =
            NormalizeSoftwareVersion(
                payload.NormalizedVersion);

        var displayVersion =
            string.IsNullOrWhiteSpace(
                payload.DisplayVersion)
                ? normalizedVersion
                : payload.DisplayVersion.Trim();

        ComplianceSoftwareVersion? version = null;

        if (binding.CanonicalObjectId.HasValue)
        {
            version =
                await RequireCanonicalAsync<ComplianceSoftwareVersion>(
                    binding.CanonicalObjectId.Value,
                    command.TargetOrganizationId,
                    cancellationToken);
        }
        else
        {
            version =
                await _db
                    .Set<ComplianceSoftwareVersion>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.ComplianceSoftwareProductId ==
                                product.Id &&
                            value.NormalizedVersion ==
                                normalizedVersion,
                        cancellationToken);
        }

        var created =
            version is null;

        if (version is null)
        {
            version =
                new ComplianceSoftwareVersion
                {
                    TargetOrganizationId =
                        command.TargetOrganizationId,

                    ComplianceSoftwareProductId =
                        product.Id,

                    NormalizedVersion =
                        normalizedVersion,

                    GovernanceStatus =
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .ReviewRequired,

                    FirstObservedAtUtc =
                        observedAtUtc,

                    AggregateFingerprint =
                        fingerprint
                };

            _db.Set<ComplianceSoftwareVersion>()
                .Add(version);
        }

        var changed =
            created ||
            !string.Equals(
                version.AggregateFingerprint,
                fingerprint,
                StringComparison.Ordinal) ||
            version.IsDeleted ||
            !string.Equals(
                version.DisplayVersion,
                displayVersion,
                StringComparison.Ordinal);

        if (changed)
        {
            version.DisplayVersion =
                displayVersion;

            version.IsDeleted =
                false;

            version.AggregateFingerprint =
                fingerprint;

            if (!created)
            {
                version.Version++;
            }

            version.ConcurrencyToken =
                Guid.NewGuid();
        }

        version.LastObservedAtUtc =
            Max(
                version.LastObservedAtUtc,
                observedAtUtc);

        BindProjection(
            binding,
            version.Id,
            created
                ? "NewCanonical"
                : "SoftwareProductVersionKey");

        return new(
            version.Id,
            created,
            changed,
            0,
            false);
    }

    private async Task<ProjectionResult>
        ProjectSoftwareInstallationAsync(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceBinding binding,
            string payloadJson,
            string fingerprint,
            DateTime observedAtUtc,
            CancellationToken cancellationToken)
    {
        var payload =
            DeserializePayload<ComplianceSoftwareInstallationObservationPayload>(
                payloadJson);

        var identifiers =
            NormalizeDeviceIdentifiers(
                payload.DeviceIdentifiers);

        if (identifiers.Count == 0)
        {
            throw Invalid(
                "compliance.inventory.software_installation.device_identifier_required",
                "Software installation requires at least one strong device identifier.");
        }

        var deviceMatches =
            await FindStrongDeviceMatchesAsync(
                command.TargetOrganizationId,
                identifiers,
                cancellationToken);

        if (deviceMatches.Count == 0)
        {
            throw Invalid(
                "compliance.inventory.software_installation.device_missing",
                "Software installation device could not be resolved.");
        }

        if (deviceMatches.Count > 1)
        {
            throw Invalid(
                "compliance.inventory.software_installation.device_ambiguous",
                "Software installation device matched multiple canonical devices.");
        }

        var device =
            await RequireCanonicalAsync<ComplianceDevice>(
                deviceMatches[0],
                command.TargetOrganizationId,
                cancellationToken);

        if (device.IsDeleted)
        {
            throw Invalid(
                "compliance.inventory.software_installation.device_deleted",
                "Software installation cannot target a deleted canonical device.");
        }

        var product =
            await GetOrCreateSoftwareProductAsync(
                command.TargetOrganizationId,
                payload.ProductNormalizedKey,
                payload.ProductDisplayName,
                payload.Publisher,
                observedAtUtc,
                cancellationToken);

        ComplianceSoftwareVersion? version = null;

        if (
            !string.IsNullOrWhiteSpace(
                payload.NormalizedVersion))
        {
            version =
                await GetOrCreateSoftwareVersionAsync(
                    command.TargetOrganizationId,
                    product,
                    payload.NormalizedVersion!,
                    payload.DisplayVersion,
                    observedAtUtc,
                    cancellationToken);
        }

        var installationKey =
            NormalizeSourceRelationshipId(
                payload.SourceInstallationKey,
                command.SourceObjectId);

        ComplianceSoftwareInstallation? installation = null;

        if (binding.CanonicalObjectId.HasValue)
        {
            installation =
                await RequireCanonicalAsync<ComplianceSoftwareInstallation>(
                    binding.CanonicalObjectId.Value,
                    command.TargetOrganizationId,
                    cancellationToken);
        }
        else
        {
            installation =
                await _db
                    .Set<ComplianceSoftwareInstallation>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                command.TargetOrganizationId &&
                            value.SourceKey ==
                                command.SourceKey &&
                            value.SourceAuthorityKey ==
                                command.SourceAuthorityKey &&
                            value.SourceInstallationKey ==
                                installationKey,
                        cancellationToken);
        }

        var created =
            installation is null;

        if (installation is null)
        {
            installation =
                new ComplianceSoftwareInstallation
                {
                    TargetOrganizationId =
                        command.TargetOrganizationId,

                    FirstObservedAtUtc =
                        observedAtUtc,

                    ContentFingerprint =
                        fingerprint
                };

            _db.Set<ComplianceSoftwareInstallation>()
                .Add(installation);
        }

        var changed =
            created ||
            !string.Equals(
                installation.ContentFingerprint,
                fingerprint,
                StringComparison.Ordinal) ||
            !installation.IsCurrent ||
            installation.ComplianceDeviceId !=
                device.Id ||
            installation.ComplianceSoftwareProductId !=
                product.Id ||
            installation.ComplianceSoftwareVersionId !=
                version?.Id;

        if (changed)
        {
            installation.ComplianceDeviceId =
                device.Id;

            installation.ComplianceSoftwareProductId =
                product.Id;

            installation.ComplianceSoftwareVersionId =
                version?.Id;

            installation.SourceKey =
                command.SourceKey;

            installation.SourceAuthorityKey =
                command.SourceAuthorityKey;

            installation.SourceInstallationKey =
                installationKey;

            installation.IsCurrent =
                true;

            installation.ContentFingerprint =
                fingerprint;
        }

        installation.LastObservedAtUtc =
            Max(
                installation.LastObservedAtUtc,
                observedAtUtc);

        BindProjection(
            binding,
            installation.Id,
            "SourceInstallation");

        return new(
            installation.Id,
            created,
            changed,
            0,
            false);
    }

    private async Task<ProjectionResult>
        ProjectSharePointAccessAsync(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceBinding binding,
            string payloadJson,
            string fingerprint,
            DateTime observedAtUtc,
            CancellationToken cancellationToken)
    {
        if (
            !string.Equals(
                command.SourceKey,
                ComplianceOperationsSourceKeys.SharePoint,
                StringComparison.Ordinal))
        {
            throw Invalid(
                "compliance.inventory.sharepoint.source_invalid",
                "SharePoint access relationships must originate from the SharePoint source.");
        }

        var payload =
            DeserializePayload<ComplianceSharePointAccessObservationPayload>(
                payloadJson);

        ValidateRequired(
            payload.PrincipalSourceObjectId,
            nameof(payload.PrincipalSourceObjectId),
            1000);

        ValidateRequired(
            payload.SourceResourceId,
            nameof(payload.SourceResourceId),
            1000);

        var principalKind =
            NormalizeOrDefault(
                payload.PrincipalKind,
                ComplianceOperationsPrincipalKinds.User);

        if (
            principalKind is not
                ComplianceOperationsPrincipalKinds.User and not
                ComplianceOperationsPrincipalKinds.Group)
        {
            throw Invalid(
                "compliance.inventory.sharepoint.principal_kind_invalid",
                "SharePoint principal kind must be User or Group.");
        }

        var principalSourceKey =
            NormalizeReferenceSourceKey(
                payload.PrincipalSourceKey,
                ComplianceOperationsSourceKeys.Entra);

        Guid principalCanonicalId;

        if (
            principalKind ==
                ComplianceOperationsPrincipalKinds.User)
        {
            principalCanonicalId =
                await ResolveRequiredCanonicalReferenceAsync<ComplianceUser>(
                    command.TargetOrganizationId,
                    principalSourceKey,
                    command.SourceAuthorityKey,
                    ComplianceOperationsSourceObjectKinds.User,
                    payload.PrincipalSourceObjectId,
                    "compliance.inventory.sharepoint.user_missing",
                    cancellationToken);
        }
        else
        {
            principalCanonicalId =
                await ResolveRequiredCanonicalReferenceAsync<ComplianceGroup>(
                    command.TargetOrganizationId,
                    principalSourceKey,
                    command.SourceAuthorityKey,
                    ComplianceOperationsSourceObjectKinds.Group,
                    payload.PrincipalSourceObjectId,
                    "compliance.inventory.sharepoint.group_missing",
                    cancellationToken);
        }

        var resourceKind =
            NormalizeOrDefault(
                payload.ResourceKind,
                ComplianceOperationsSharePointResourceKinds.Site);

        if (
            resourceKind is not
                ComplianceOperationsSharePointResourceKinds.Site and not
                ComplianceOperationsSharePointResourceKinds.Library)
        {
            throw Invalid(
                "compliance.inventory.sharepoint.resource_kind_invalid",
                "SharePoint resource kind must be Site or Library.");
        }

        var relationshipId =
            NormalizeSourceRelationshipId(
                payload.SourceRelationshipId,
                command.SourceObjectId);

        /*
         * Permission metadata receives its own canonicalization and
         * secret-bearing-property validation. It is not trusted merely
         * because the outer observation payload was sanitized.
         */
        var permissionSummaryJson =
            NormalizeAndValidateJson(
                payload.PermissionSummaryJson,
                "compliance.inventory.sharepoint.permission_invalid");

        ComplianceSharePointAccessRelationship? row = null;

        if (binding.CanonicalObjectId.HasValue)
        {
            row =
                await RequireCanonicalAsync<ComplianceSharePointAccessRelationship>(
                    binding.CanonicalObjectId.Value,
                    command.TargetOrganizationId,
                    cancellationToken);
        }
        else
        {
            row =
                await _db
                    .Set<ComplianceSharePointAccessRelationship>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                command.TargetOrganizationId &&
                            value.SourceKey ==
                                command.SourceKey &&
                            value.SourceAuthorityKey ==
                                command.SourceAuthorityKey &&
                            value.SourceRelationshipId ==
                                relationshipId,
                        cancellationToken);
        }

        var created =
            row is null;

        if (row is null)
        {
            row =
                new ComplianceSharePointAccessRelationship
                {
                    TargetOrganizationId =
                        command.TargetOrganizationId,

                    FirstObservedAtUtc =
                        observedAtUtc
                };

            _db.Set<ComplianceSharePointAccessRelationship>()
                .Add(row);
        }

        var changed =
            created ||
            !string.Equals(
                binding.LastContentFingerprint,
                fingerprint,
                StringComparison.Ordinal) ||
            !row.IsCurrent ||
            row.PrincipalCanonicalId !=
                principalCanonicalId ||
            !string.Equals(
                row.PrincipalKind,
                principalKind,
                StringComparison.Ordinal) ||
            !string.Equals(
                row.ResourceKind,
                resourceKind,
                StringComparison.Ordinal) ||
            !string.Equals(
                row.SourceResourceId,
                payload.SourceResourceId.Trim(),
                StringComparison.Ordinal) ||
            !JsonSemanticallyEquals(
                row.PermissionSummaryJson,
                permissionSummaryJson);

        if (changed)
        {
            row.PrincipalKind =
                principalKind;

            row.PrincipalCanonicalId =
                principalCanonicalId;

            row.SourceKey =
                command.SourceKey;

            row.SourceAuthorityKey =
                command.SourceAuthorityKey;

            row.SourceRelationshipId =
                relationshipId;

            row.ResourceKind =
                resourceKind;

            row.SourceResourceId =
                payload.SourceResourceId.Trim();

            row.ResourceDisplayName =
                NormalizeOptional(
                    payload.ResourceDisplayName);

            row.PermissionSummaryJson =
                permissionSummaryJson;

            row.IsCurrent =
                true;
        }

        row.LastObservedAtUtc =
            Max(
                row.LastObservedAtUtc,
                observedAtUtc);

        BindProjection(
            binding,
            row.Id,
            "SharePointPrincipalResource");

        return new(
            row.Id,
            created,
            changed,
            0,
            false);
    }

    // STEP240GEB_POSSIBLE_LIKELY_DETECTION
    private async Task ApplyServiceAccountCandidateSignalsAsync(
        Guid targetOrganizationId,
        Guid complianceUserId,
        IEnumerable<string>? suppliedSignals,
        Guid? replacingUserBindingId,
        CancellationToken cancellationToken)
    {
        var persistedSignals =
            await LoadCurrentUserServiceAccountSignalsAsync(
                targetOrganizationId,
                complianceUserId,
                replacingUserBindingId,
                cancellationToken);

        var supplied =
            suppliedSignals?
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(value))
                .Select(
                    value =>
                        value.Trim())
                .ToArray()
            ??
            [];

        var signals =
            persistedSignals
                .Concat(supplied)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(
                    value =>
                        value,
                    StringComparer.Ordinal)
                .ToArray();

        foreach (var signal in signals)
        {
            if (
                !ComplianceOperationsSettingsDefaults
                    .ServiceAccountSignalKeys
                    .Contains(
                        signal,
                        StringComparer.Ordinal))
            {
                throw Invalid(
                    "compliance.inventory.service_account.signal_invalid",
                    $"Unsupported service-account detection signal '{signal}'.");
            }
        }

        var settings =
            new ComplianceOperationsSettingsTenantService(
                _db);

        var section =
            await settings.GetSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys
                    .ServiceAccountRules,
                "Service Account Rules",
                cancellationToken);

        var rules =
            section.Configuration
                .Deserialize<
                    ComplianceServiceAccountRulesConfiguration>(
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions)
            ??
            throw Invalid(
                "compliance.inventory.service_account.rules_invalid",
                "Service-account detection rules could not be deserialized.");

        if (
            rules.ExcludedCanonicalUserIds.Contains(
                complianceUserId))
        {
            return;
        }

        var enabledSignals =
            signals
                .Where(
                    signal =>
                        rules.EnabledSignalKeys.Contains(
                            signal,
                            StringComparer.Ordinal))
                .OrderBy(
                    value =>
                        value,
                    StringComparer.Ordinal)
                .ToArray();

        var profile =
            await _db
                .Set<ComplianceServiceAccountProfile>()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceUserId ==
                            complianceUserId,
                    cancellationToken);

        if (enabledSignals.Length == 0)
        {
            return;
        }

        var automaticStatus =
            ComplianceOperationsServiceAccountDetectionRules
                .ResolveAutomaticStatus(
                    enabledSignals.Length,
                    rules.CandidateThreshold);

        var signalsJson =
            JsonSerializer.Serialize(
                enabledSignals);

        var now =
            DateTime.UtcNow;

        if (profile is null)
        {
            profile =
                new ComplianceServiceAccountProfile
                {
                    TargetOrganizationId =
                        targetOrganizationId,

                    ComplianceUserId =
                        complianceUserId,

                    DetectionStatus =
                        automaticStatus,

                    CandidateSignalsJson =
                        signalsJson,

                    CreatedAtUtc =
                        now,

                    UpdatedAtUtc =
                        now,

                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            _db.Set<ComplianceServiceAccountProfile>()
                .Add(profile);

            return;
        }

        var normalizedCurrentStatus =
            ComplianceOperationsServiceAccountDetectionStatuses
                .Normalize(
                    profile.DetectionStatus);

        var changed =
            false;

        if (
            !string.Equals(
                profile.CandidateSignalsJson,
                signalsJson,
                StringComparison.Ordinal))
        {
            profile.CandidateSignalsJson =
                signalsJson;

            changed =
                true;
        }

        if (
            ComplianceOperationsServiceAccountDetectionStatuses
                .IsAutomatic(
                    normalizedCurrentStatus) &&
            !string.Equals(
                normalizedCurrentStatus,
                automaticStatus,
                StringComparison.Ordinal))
        {
            profile.DetectionStatus =
                automaticStatus;

            profile.Subtype =
                null;

            changed =
                true;
        }
        else if (
            string.Equals(
                profile.DetectionStatus,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .LegacyCandidate,
                StringComparison.Ordinal))
        {
            profile.DetectionStatus =
                automaticStatus;

            profile.Subtype =
                null;

            changed =
                true;
        }
        else if (
            string.Equals(
                profile.DetectionStatus,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .LegacyExcluded,
                StringComparison.Ordinal))
        {
            profile.DetectionStatus =
                ComplianceOperationsServiceAccountDetectionStatuses
                    .NotServiceAccount;

            profile.Subtype =
                null;

            changed =
                true;
        }

        /*
         * Confirmed and NotServiceAccount are governed human decisions.
         * Detection evidence may refresh, but automation cannot silently
         * reverse either decision.
         */
        if (!changed)
        {
            return;
        }

        profile.UpdatedAtUtc =
            now;

        profile.ConcurrencyToken =
            Guid.NewGuid();
    }
    private async Task<IReadOnlyList<string>>
        LoadCurrentUserServiceAccountSignalsAsync(
            Guid targetOrganizationId,
            Guid complianceUserId,
            Guid? replacingUserBindingId,
            CancellationToken cancellationToken)
    {
        var bindingIds =
            await _db
                .Set<ComplianceSourceBinding>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds.User &&
                        value.CanonicalObjectId ==
                            complianceUserId &&
                        (
                            !replacingUserBindingId.HasValue ||
                            value.Id !=
                                replacingUserBindingId.Value
                        ))
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        if (bindingIds.Length == 0)
        {
            return Array.Empty<string>();
        }

        /*
         * Load immutable history and select the newest observation for
         * each source binding in memory. Only current, non-deleted
         * source state contributes service-account evidence.
         */
        var observations =
            await _db
                .Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds.User &&
                        bindingIds.Contains(
                            value.SourceBindingId))
                .OrderByDescending(
                    value =>
                        value.IngestedAtUtc)
                .ThenByDescending(
                    value =>
                        value.ObservedAtUtc)
                .ToArrayAsync(
                    cancellationToken);

        var signals =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (var bindingId in bindingIds)
        {
            var latest =
                observations.FirstOrDefault(
                    value =>
                        value.SourceBindingId ==
                            bindingId);

            if (
                latest is null ||
                latest.IsDeleted)
            {
                continue;
            }

            var payload =
                DeserializePayload<
                    ComplianceUserObservationPayload>(
                        latest.NormalizedPayloadJson);

            foreach (
                var signal
                in payload.ServiceAccountSignals ??
                    [])
            {
                if (
                    !string.IsNullOrWhiteSpace(
                        signal))
                {
                    signals.Add(
                        signal.Trim());
                }
            }
        }

        return signals
            .OrderBy(
                value =>
                    value,
                StringComparer.Ordinal)
            .ToArray();
    }
    private async Task<ComplianceSoftwareProduct>
        GetOrCreateSoftwareProductAsync(
            Guid targetOrganizationId,
            string normalizedKeyValue,
            string displayNameValue,
            string? publisherValue,
            DateTime observedAtUtc,
            CancellationToken cancellationToken)
    {
        var normalizedKey =
            NormalizeSoftwareProductKey(
                normalizedKeyValue);

        ValidateRequired(
            displayNameValue,
            nameof(displayNameValue),
            500);

        var displayName =
            displayNameValue.Trim();

        var publisher =
            NormalizeOptional(
                publisherValue);

        var product =
            await _db
                .Set<ComplianceSoftwareProduct>()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.NormalizedKey ==
                            normalizedKey,
                    cancellationToken);

        var aggregateFingerprint =
            ComputeSha256(
                $"software-product|{normalizedKey}|{displayName}|{publisher}");

        if (product is null)
        {
            product =
                new ComplianceSoftwareProduct
                {
                    TargetOrganizationId =
                        targetOrganizationId,

                    NormalizedKey =
                        normalizedKey,

                    DisplayName =
                        displayName,

                    Publisher =
                        publisher,

                    GovernanceStatus =
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .ReviewRequired,

                    FirstObservedAtUtc =
                        observedAtUtc,

                    LastObservedAtUtc =
                        observedAtUtc,

                    AggregateFingerprint =
                        aggregateFingerprint
                };

            _db.Set<ComplianceSoftwareProduct>()
                .Add(product);

            return product;
        }

        var changed =
            product.IsDeleted ||
            !string.Equals(
                product.DisplayName,
                displayName,
                StringComparison.Ordinal) ||
            !string.Equals(
                product.Publisher,
                publisher,
                StringComparison.Ordinal);

        if (changed)
        {
            product.DisplayName =
                displayName;

            product.Publisher =
                publisher;

            product.IsDeleted =
                false;

            product.AggregateFingerprint =
                aggregateFingerprint;

            product.Version++;

            product.ConcurrencyToken =
                Guid.NewGuid();
        }

        product.LastObservedAtUtc =
            Max(
                product.LastObservedAtUtc,
                observedAtUtc);

        return product;
    }

    private async Task<ComplianceSoftwareVersion>
        GetOrCreateSoftwareVersionAsync(
            Guid targetOrganizationId,
            ComplianceSoftwareProduct product,
            string normalizedVersionValue,
            string? displayVersionValue,
            DateTime observedAtUtc,
            CancellationToken cancellationToken)
    {
        var normalizedVersion =
            NormalizeSoftwareVersion(
                normalizedVersionValue);

        var displayVersion =
            string.IsNullOrWhiteSpace(
                displayVersionValue)
                ? normalizedVersion
                : displayVersionValue.Trim();

        var version =
            await _db
                .Set<ComplianceSoftwareVersion>()
                .SingleOrDefaultAsync(
                    value =>
                        value.ComplianceSoftwareProductId ==
                            product.Id &&
                        value.NormalizedVersion ==
                            normalizedVersion,
                    cancellationToken);

        var aggregateFingerprint =
            ComputeSha256(
                $"software-version|{product.Id:D}|{normalizedVersion}|{displayVersion}");

        if (version is null)
        {
            version =
                new ComplianceSoftwareVersion
                {
                    TargetOrganizationId =
                        targetOrganizationId,

                    ComplianceSoftwareProductId =
                        product.Id,

                    NormalizedVersion =
                        normalizedVersion,

                    DisplayVersion =
                        displayVersion,

                    GovernanceStatus =
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .ReviewRequired,

                    FirstObservedAtUtc =
                        observedAtUtc,

                    LastObservedAtUtc =
                        observedAtUtc,

                    AggregateFingerprint =
                        aggregateFingerprint
                };

            _db.Set<ComplianceSoftwareVersion>()
                .Add(version);

            return version;
        }

        var changed =
            version.IsDeleted ||
            !string.Equals(
                version.DisplayVersion,
                displayVersion,
                StringComparison.Ordinal);

        if (changed)
        {
            version.DisplayVersion =
                displayVersion;

            version.IsDeleted =
                false;

            version.AggregateFingerprint =
                aggregateFingerprint;

            version.Version++;

            version.ConcurrencyToken =
                Guid.NewGuid();
        }

        version.LastObservedAtUtc =
            Max(
                version.LastObservedAtUtc,
                observedAtUtc);

        return version;
    }

    private async Task<bool>
        ApplyRemainingProjectionDeletionAsync(
            ComplianceSourceBinding binding,
            string objectKind,
            DateTime observedAtUtc,
            CancellationToken cancellationToken)
    {
        if (!binding.CanonicalObjectId.HasValue)
        {
            return false;
        }

        switch (objectKind)
        {
            case ComplianceOperationsSourceObjectKinds.GroupMembership:
            {
                var row =
                    await RequireCanonicalAsync<ComplianceGroupMembership>(
                        binding.CanonicalObjectId.Value,
                        binding.TargetOrganizationId,
                        cancellationToken);

                var changed =
                    row.IsCurrent;

                row.IsCurrent = false;

                row.LastObservedAtUtc =
                    Max(
                        row.LastObservedAtUtc,
                        observedAtUtc);

                return changed;
            }

            case ComplianceOperationsSourceObjectKinds.GroupOwner:
            {
                var row =
                    await RequireCanonicalAsync<ComplianceGroupOwner>(
                        binding.CanonicalObjectId.Value,
                        binding.TargetOrganizationId,
                        cancellationToken);

                var changed =
                    row.IsCurrent;

                row.IsCurrent = false;

                row.LastObservedAtUtc =
                    Max(
                        row.LastObservedAtUtc,
                        observedAtUtc);

                return changed;
            }

            case ComplianceOperationsSourceObjectKinds.PrivilegedAssignment:
            {
                var row =
                    await RequireCanonicalAsync<CompliancePrivilegedAssignment>(
                        binding.CanonicalObjectId.Value,
                        binding.TargetOrganizationId,
                        cancellationToken);

                if (!row.IsCurrent)
                {
                    return false;
                }

                row.IsCurrent =
                    false;

                row.LastObservedAtUtc =
                    Max(
                        row.LastObservedAtUtc,
                        observedAtUtc);

                row.Version++;

                row.ConcurrencyToken =
                    Guid.NewGuid();

                return true;
            }

            case ComplianceOperationsSourceObjectKinds.SoftwareProduct:
            {
                var row =
                    await RequireCanonicalAsync<ComplianceSoftwareProduct>(
                        binding.CanonicalObjectId.Value,
                        binding.TargetOrganizationId,
                        cancellationToken);

                if (row.IsDeleted)
                {
                    return false;
                }

                row.IsDeleted =
                    true;

                row.LastObservedAtUtc =
                    Max(
                        row.LastObservedAtUtc,
                        observedAtUtc);

                row.Version++;

                row.ConcurrencyToken =
                    Guid.NewGuid();

                return true;
            }

            case ComplianceOperationsSourceObjectKinds.SoftwareVersion:
            {
                var row =
                    await RequireCanonicalAsync<ComplianceSoftwareVersion>(
                        binding.CanonicalObjectId.Value,
                        binding.TargetOrganizationId,
                        cancellationToken);

                if (row.IsDeleted)
                {
                    return false;
                }

                row.IsDeleted =
                    true;

                row.LastObservedAtUtc =
                    Max(
                        row.LastObservedAtUtc,
                        observedAtUtc);

                row.Version++;

                row.ConcurrencyToken =
                    Guid.NewGuid();

                return true;
            }

            case ComplianceOperationsSourceObjectKinds.SoftwareInstallation:
            {
                var row =
                    await RequireCanonicalAsync<ComplianceSoftwareInstallation>(
                        binding.CanonicalObjectId.Value,
                        binding.TargetOrganizationId,
                        cancellationToken);

                var changed =
                    row.IsCurrent;

                row.IsCurrent =
                    false;

                row.LastObservedAtUtc =
                    Max(
                        row.LastObservedAtUtc,
                        observedAtUtc);

                return changed;
            }

            case ComplianceOperationsSourceObjectKinds.SharePointAccess:
            {
                var row =
                    await RequireCanonicalAsync<ComplianceSharePointAccessRelationship>(
                        binding.CanonicalObjectId.Value,
                        binding.TargetOrganizationId,
                        cancellationToken);

                var changed =
                    row.IsCurrent;

                row.IsCurrent =
                    false;

                row.LastObservedAtUtc =
                    Max(
                        row.LastObservedAtUtc,
                        observedAtUtc);

                return changed;
            }

            default:
                return false;
        }
    }

    private async Task<Guid>
        ResolveRequiredCanonicalReferenceAsync<T>(
            Guid targetOrganizationId,
            string sourceKey,
            string sourceAuthorityKey,
            string objectKind,
            string sourceObjectId,
            string failureCode,
            CancellationToken cancellationToken)
        where T : class
    {
        ValidateSource(
            sourceKey,
            sourceAuthorityKey);

        ValidateRequired(
            sourceObjectId,
            nameof(sourceObjectId),
            1000);

        var binding =
            await _db
                .Set<ComplianceSourceBinding>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SourceKey ==
                            sourceKey &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey &&
                        value.ObjectKind ==
                            objectKind &&
                        value.SourceObjectId ==
                            sourceObjectId.Trim(),
                    cancellationToken);

        if (
            binding is null ||
            binding.BindingState !=
                ComplianceOperationsSourceBindingStates.Bound ||
            !binding.CanonicalObjectId.HasValue)
        {
            throw Invalid(
                failureCode,
                "Required canonical source dependency is not bound in the target organization.");
        }

        _ =
            await RequireCanonicalAsync<T>(
                binding.CanonicalObjectId.Value,
                targetOrganizationId,
                cancellationToken);

        return binding.CanonicalObjectId.Value;
    }

    private async Task<T>
        LoadComplianceOperationsSettingAsync<T>(
            Guid targetOrganizationId,
            string sectionKey,
            CancellationToken cancellationToken)
        where T : class
    {
        var persisted =
            await _db
                .Set<ComplianceOperationsSettingsSection>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SectionKey ==
                            sectionKey,
                    cancellationToken);

        var configurationJson =
            persisted?.ConfigurationJson ??
            ComplianceOperationsSettingsDefaults
                .GetConfigurationJson(
                    sectionKey);

        try
        {
            return JsonSerializer.Deserialize<T>(
                       configurationJson,
                       ComplianceOperationsSettingsDefaults.JsonOptions)
                   ??
                   throw Invalid(
                       "compliance.inventory.settings_invalid",
                       $"Compliance Operations setting '{sectionKey}' is empty.");
        }
        catch (
            ComplianceOperationsInventoryIngestionException)
        {
            throw;
        }
        catch (JsonException exception)
        {
            throw Invalid(
                "compliance.inventory.settings_invalid",
                $"Compliance Operations setting '{sectionKey}' is invalid: {exception.Message}");
        }
    }

    private static void BindProjection(
        ComplianceSourceBinding binding,
        Guid canonicalObjectId,
        string matchMethod)
    {
        binding.CanonicalObjectId =
            canonicalObjectId;

        binding.BindingState =
            ComplianceOperationsSourceBindingStates.Bound;

        binding.MatchMethod =
            matchMethod;

        binding.MatchConfidence =
            null;
    }

    private static void MarkUnboundProjection(
        ComplianceSourceBinding binding,
        string method)
    {
        binding.CanonicalObjectId =
            null;

        binding.BindingState =
            ComplianceOperationsSourceBindingStates.Unbound;

        binding.MatchMethod =
            method;

        binding.MatchConfidence =
            null;
    }

    private static string NormalizeReferenceSourceKey(
        string? value,
        string fallback)
    {
        return string.IsNullOrWhiteSpace(value)
            ? fallback
            : value.Trim();
    }

    private static string NormalizeSourceRelationshipId(
        string? value,
        string fallback)
    {
        var normalized =
            string.IsNullOrWhiteSpace(value)
                ? fallback.Trim()
                : value.Trim();

        ValidateRequired(
            normalized,
            "SourceRelationshipId",
            1000);

        return normalized;
    }

    private static string NormalizeSoftwareProductKey(
        string value)
    {
        ValidateRequired(
            value,
            nameof(value),
            500);

        return value
            .Trim()
            .ToLowerInvariant();
    }

    private static string NormalizeSoftwareVersion(
        string value)
    {
        ValidateRequired(
            value,
            nameof(value),
            300);

        return value
            .Trim()
            .ToLowerInvariant();
    }

    private static IReadOnlyList<string>
        DeserializeStringArray(
            string json)
    {
        try
        {
            return JsonSerializer.Deserialize<string[]>(
                       json) ??
                   [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static bool JsonSemanticallyEquals(
        string leftJson,
        string rightJson)
    {
        using var left =
            JsonDocument.Parse(
                leftJson);

        using var right =
            JsonDocument.Parse(
                rightJson);

        return JsonElement.DeepEquals(
            left.RootElement,
            right.RootElement);
    }
}