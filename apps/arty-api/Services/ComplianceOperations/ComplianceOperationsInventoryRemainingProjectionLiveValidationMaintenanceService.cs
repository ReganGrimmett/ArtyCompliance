using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record
    ComplianceOperationsInventoryRemainingProjectionLiveValidationState(
        Guid OrganizationId,
        bool AuthorityResolved,
        bool PostgreSqlProvider,
        bool MigrationApplied,
        bool GroupMembershipValidated,
        bool GroupOwnerValidated,
        bool PrivilegedAssignmentValidated,
        bool UnknownPrivilegeRetentionValidated,
        bool ServiceAccountLikelyValidated,
        bool SoftwareProductValidated,
        bool SoftwareVersionValidated,
        bool SoftwareInstallationValidated,
        bool SharePointAccessValidated,
        bool RelationshipDeletionValidated,
        bool RollbackValidated,
        bool CleanupValidated,
        bool SyntheticPersistenceRetained,
        bool Passed,
        string? FailureCode,
        string? FailureMessage);

public sealed class
    ComplianceOperationsInventoryRemainingProjectionLiveValidationMaintenanceService
{
    private const string Step240DMigrationId =
        "20260914221437_Step240DComplianceOperationsInventoryFoundation";

    private readonly ArtyDbContext _controlPlane;
    private readonly TenantDbContextResolver _resolver;

    public
        ComplianceOperationsInventoryRemainingProjectionLiveValidationMaintenanceService(
            ArtyDbContext controlPlane,
            TenantDbContextResolver resolver)
    {
        _controlPlane =
            controlPlane ??
            throw new ArgumentNullException(
                nameof(controlPlane));

        _resolver =
            resolver ??
            throw new ArgumentNullException(
                nameof(resolver));
    }

    public async Task<
            IReadOnlyList<
                ComplianceOperationsInventoryRemainingProjectionLiveValidationState>>
        ValidateAllAsync(
            CancellationToken cancellationToken = default)
    {
        /*
         * Trusted maintenance enumerates only Organizations with
         * established canonical authority. Validation must never
         * bootstrap authority or use any legacy tenant-registration path.
         */
        var targetOrganizationIds =
            await _controlPlane
                .OrganizationAuthorityStates
                .AsNoTracking()
                .OrderBy(
                    value =>
                        value.OrganizationId)
                .Select(
                    value =>
                        value.OrganizationId)
                .ToArrayAsync(
                    cancellationToken);

        var results =
            new List<
                ComplianceOperationsInventoryRemainingProjectionLiveValidationState>(
                    targetOrganizationIds.Length);

        foreach (
            var targetOrganizationId
            in targetOrganizationIds)
        {
            results.Add(
                await ValidateOneAsync(
                    targetOrganizationId,
                    cancellationToken));
        }

        return results;
    }

    private async Task<
            ComplianceOperationsInventoryRemainingProjectionLiveValidationState>
        ValidateOneAsync(
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {
        var authorityResolved = false;
        var postgreSqlProvider = false;
        var migrationApplied = false;
        var groupMembershipValidated = false;
        var groupOwnerValidated = false;
        var privilegedAssignmentValidated = false;
        var unknownPrivilegeRetentionValidated = false;
        var serviceAccountLikelyValidated = false;
        var softwareProductValidated = false;
        var softwareVersionValidated = false;
        var softwareInstallationValidated = false;
        var sharePointAccessValidated = false;
        var relationshipDeletionValidated = false;
        var rollbackValidated = false;
        var cleanupValidated = false;

        string? failureCode = null;
        string? failureMessage = null;

        var fixture =
            $"step240df4d-{Guid.NewGuid():N}";

        var sourceAuthorityKey =
            fixture;

        var canonicalIds =
            new ProjectionIds();

        try
        {
            await using var db =
                await _resolver
                    .CreateForTrustedMaintenanceAsync(
                        targetOrganizationId,
                        cancellationToken);

            authorityResolved = true;

            postgreSqlProvider =
                string.Equals(
                    db.Database.ProviderName,
                    "Npgsql.EntityFrameworkCore.PostgreSQL",
                    StringComparison.Ordinal);

            Require(
                postgreSqlProvider,
                "compliance.inventory.remaining_live.provider_invalid",
                "The resolved authoritative tenant database is not PostgreSQL.");

            var appliedMigrations =
                await db.Database
                    .GetAppliedMigrationsAsync(
                        cancellationToken);

            migrationApplied =
                appliedMigrations.Contains(
                    Step240DMigrationId,
                    StringComparer.Ordinal);

            Require(
                migrationApplied,
                "compliance.inventory.remaining_live.migration_missing",
                "The Step 240D inventory migration is not applied to the resolved authority.");

            var fixtureRowsBefore =
                await CountFixtureSourceRowsAsync(
                    db,
                    targetOrganizationId,
                    sourceAuthorityKey,
                    cancellationToken);

            Require(
                fixtureRowsBefore == 0,
                "compliance.inventory.remaining_live.fixture_collision",
                "The live validation source authority already exists.");

            await using var transaction =
                await db.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                var service =
                    new ComplianceOperationsInventoryIngestionTenantService(
                        db);

                var userResult =
                    await service.AcceptObservationAsync(
                        new(
                            targetOrganizationId,
                            ComplianceOperationsSourceKeys.Entra,
                            sourceAuthorityKey,
                            ComplianceOperationsSourceObjectKinds.User,
                            $"{fixture}-user",
                            $"{fixture}-user-1",
                            JsonSerializer.Serialize(
                                new ComplianceUserObservationPayload
                                {
                                    DisplayName =
                                        "Step 240D F4 User",

                                    UserPrincipalName =
                                        $"{fixture}@example.invalid",

                                    UserType =
                                        "Member",

                                    Status =
                                        "Enabled",

                                    ServiceAccountSignals =
                                    [
                                        "name-pattern"
                                    ]
                                })),
                        cancellationToken);

                canonicalIds.UserId =
                    RequireCanonicalId(
                        userResult,
                        "compliance.inventory.remaining_live.user_projection_invalid",
                        "Canonical validation user was not created.");

                var possibleServiceAccount =
                    await db
                        .Set<ComplianceServiceAccountProfile>()
                        .AsNoTracking()
                        .SingleAsync(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.ComplianceUserId ==
                                    canonicalIds.UserId,
                            cancellationToken);

                var possibleServiceAccountSignals =
                    JsonSerializer.Deserialize<string[]>(
                        possibleServiceAccount.CandidateSignalsJson) ??
                    [];

                Require(
                    possibleServiceAccount.DetectionStatus ==
                        ComplianceOperationsServiceAccountDetectionStatuses
                            .Possible &&
                    possibleServiceAccountSignals.Length == 1 &&
                    possibleServiceAccountSignals.Contains(
                        "name-pattern",
                        StringComparer.Ordinal),
                    "compliance.inventory.remaining_live.service_account_possible_invalid",
                    "A single enabled service-account signal did not create the expected Possible profile.");

                var groupResult =
                    await service.AcceptObservationAsync(
                        new(
                            targetOrganizationId,
                            ComplianceOperationsSourceKeys.Entra,
                            sourceAuthorityKey,
                            ComplianceOperationsSourceObjectKinds.Group,
                            $"{fixture}-group",
                            $"{fixture}-group-1",
                            JsonSerializer.Serialize(
                                new ComplianceGroupObservationPayload
                                {
                                    DisplayName =
                                        "Step 240D F4 Group",

                                    GroupType =
                                        "Security",

                                    MembershipType =
                                        "Assigned",

                                    IsSecurityEnabled =
                                        true
                                })),
                        cancellationToken);

                canonicalIds.GroupId =
                    RequireCanonicalId(
                        groupResult,
                        "compliance.inventory.remaining_live.group_projection_invalid",
                        "Canonical validation group was not created.");

                var deviceResult =
                    await service.AcceptObservationAsync(
                        new(
                            targetOrganizationId,
                            ComplianceOperationsSourceKeys.Intune,
                            sourceAuthorityKey,
                            ComplianceOperationsSourceObjectKinds.Device,
                            $"{fixture}-device",
                            $"{fixture}-device-1",
                            JsonSerializer.Serialize(
                                new ComplianceDeviceObservationPayload
                                {
                                    DisplayName =
                                        "Step 240D F4 Device",

                                    HostName =
                                        "STEP240DF4D",

                                    OperatingSystem =
                                        "Windows",

                                    Identifiers =
                                    [
                                        new()
                                        {
                                            Kind =
                                                ComplianceOperationsDeviceIdentifierKinds
                                                    .SerialNumber,

                                            Value =
                                                $"{fixture}-SERIAL"
                                        }
                                    ]
                                })),
                        cancellationToken);

                canonicalIds.DeviceId =
                    RequireCanonicalId(
                        deviceResult,
                        "compliance.inventory.remaining_live.device_projection_invalid",
                        "Canonical validation device was not created.");

                var membershipResult =
                    await service.AcceptObservationAsync(
                        new(
                            targetOrganizationId,
                            ComplianceOperationsSourceKeys.Entra,
                            sourceAuthorityKey,
                            ComplianceOperationsSourceObjectKinds.GroupMembership,
                            $"{fixture}-membership",
                            $"{fixture}-membership-1",
                            JsonSerializer.Serialize(
                                new ComplianceGroupMembershipObservationPayload
                                {
                                    GroupSourceObjectId =
                                        $"{fixture}-group",

                                    MemberKind =
                                        ComplianceOperationsPrincipalKinds.User,

                                    MemberSourceObjectId =
                                        $"{fixture}-user",

                                    MembershipType =
                                        "Assigned",

                                    SourceRelationshipId =
                                        $"{fixture}-membership"
                                })),
                        cancellationToken);

                canonicalIds.GroupMembershipId =
                    RequireCanonicalId(
                        membershipResult,
                        "compliance.inventory.remaining_live.membership_projection_invalid",
                        "Group membership projection did not produce a canonical relationship.");

                var membership =
                    await db
                        .Set<ComplianceGroupMembership>()
                        .AsNoTracking()
                        .SingleAsync(
                            value =>
                                value.Id ==
                                    canonicalIds.GroupMembershipId &&
                                value.TargetOrganizationId ==
                                    targetOrganizationId,
                            cancellationToken);

                groupMembershipValidated =
                    membership.ComplianceGroupId ==
                        canonicalIds.GroupId &&
                    membership.MemberCanonicalId ==
                        canonicalIds.UserId &&
                    membership.MemberKind ==
                        ComplianceOperationsPrincipalKinds.User &&
                    membership.IsCurrent;

                Require(
                    groupMembershipValidated,
                    "compliance.inventory.remaining_live.membership_invalid",
                    "Live Group Membership projection did not preserve the expected canonical references.");

                var ownerResult =
                    await service.AcceptObservationAsync(
                        new(
                            targetOrganizationId,
                            ComplianceOperationsSourceKeys.Entra,
                            sourceAuthorityKey,
                            ComplianceOperationsSourceObjectKinds.GroupOwner,
                            $"{fixture}-owner",
                            $"{fixture}-owner-1",
                            JsonSerializer.Serialize(
                                new ComplianceGroupOwnerObservationPayload
                                {
                                    GroupSourceObjectId =
                                        $"{fixture}-group",

                                    UserSourceObjectId =
                                        $"{fixture}-user",

                                    SourceRelationshipId =
                                        $"{fixture}-owner"
                                })),
                        cancellationToken);

                canonicalIds.GroupOwnerId =
                    RequireCanonicalId(
                        ownerResult,
                        "compliance.inventory.remaining_live.owner_projection_invalid",
                        "Group Owner projection did not produce a canonical relationship.");

                var owner =
                    await db
                        .Set<ComplianceGroupOwner>()
                        .AsNoTracking()
                        .SingleAsync(
                            value =>
                                value.Id ==
                                    canonicalIds.GroupOwnerId &&
                                value.TargetOrganizationId ==
                                    targetOrganizationId,
                            cancellationToken);

                groupOwnerValidated =
                    owner.ComplianceGroupId ==
                        canonicalIds.GroupId &&
                    owner.ComplianceUserId ==
                        canonicalIds.UserId &&
                    owner.IsCurrent;

                Require(
                    groupOwnerValidated,
                    "compliance.inventory.remaining_live.owner_invalid",
                    "Live Group Owner projection did not preserve the expected canonical references.");

                var privilegedResult =
                    await service.AcceptObservationAsync(
                        new(
                            targetOrganizationId,
                            ComplianceOperationsSourceKeys.Entra,
                            sourceAuthorityKey,
                            ComplianceOperationsSourceObjectKinds.PrivilegedAssignment,
                            $"{fixture}-privileged",
                            $"{fixture}-privileged-1",
                            JsonSerializer.Serialize(
                                new CompliancePrivilegedAssignmentObservationPayload
                                {
                                    UserSourceObjectId =
                                        $"{fixture}-user",

                                    SourceAssignmentId =
                                        $"{fixture}-privileged",

                                    RoleStableKey =
                                        "entra.global-administrator",

                                    AssignmentState =
                                        ComplianceOperationsPrivilegedAssignmentStates
                                            .Active,

                                    AssignmentPath =
                                        ComplianceOperationsPrivilegedAssignmentPaths
                                            .Direct,

                                    IsPimAssignment =
                                        false
                                })),
                        cancellationToken);

                canonicalIds.PrivilegedAssignmentId =
                    RequireCanonicalId(
                        privilegedResult,
                        "compliance.inventory.remaining_live.privileged_projection_invalid",
                        "Configured privileged role did not project.");

                var privileged =
                    await db
                        .Set<CompliancePrivilegedAssignment>()
                        .AsNoTracking()
                        .SingleAsync(
                            value =>
                                value.Id ==
                                    canonicalIds.PrivilegedAssignmentId &&
                                value.TargetOrganizationId ==
                                    targetOrganizationId,
                            cancellationToken);

                privilegedAssignmentValidated =
                    privileged.ComplianceUserId ==
                        canonicalIds.UserId &&
                    privileged.RoleStableKey ==
                        "entra.global-administrator" &&
                    privileged.RoleDisplayName ==
                        "Global Administrator" &&
                    privileged.AssignmentState ==
                        ComplianceOperationsPrivilegedAssignmentStates
                            .Active &&
                    privileged.AssignmentPath ==
                        ComplianceOperationsPrivilegedAssignmentPaths
                            .Direct &&
                    privileged.IsCurrent;

                Require(
                    privilegedAssignmentValidated,
                    "compliance.inventory.remaining_live.privileged_invalid",
                    "Live privileged assignment did not follow the configured Privilege Catalog.");

                var serviceAccount =
                    await db
                        .Set<ComplianceServiceAccountProfile>()
                        .AsNoTracking()
                        .SingleAsync(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.ComplianceUserId ==
                                    canonicalIds.UserId,
                            cancellationToken);

                canonicalIds.ServiceAccountProfileId =
                    serviceAccount.Id;

                var serviceAccountSignals =
                    JsonSerializer.Deserialize<string[]>(
                        serviceAccount.CandidateSignalsJson) ??
                    [];

                serviceAccountLikelyValidated =
                    serviceAccount.DetectionStatus ==
                        ComplianceOperationsServiceAccountDetectionStatuses
                            .Likely &&
                    serviceAccountSignals.Contains(
                        "name-pattern",
                        StringComparer.Ordinal) &&
                    serviceAccountSignals.Contains(
                        "privileged-assignment",
                        StringComparer.Ordinal);

                Require(
                    serviceAccountLikelyValidated,
                    "compliance.inventory.remaining_live.service_account_likely_invalid",
                    "Live service-account evidence did not reach the governed Likely threshold.");

                var unknownPrivilegeResult =
                    await service.AcceptObservationAsync(
                        new(
                            targetOrganizationId,
                            ComplianceOperationsSourceKeys.Entra,
                            sourceAuthorityKey,
                            ComplianceOperationsSourceObjectKinds.PrivilegedAssignment,
                            $"{fixture}-unknown-privileged",
                            $"{fixture}-unknown-privileged-1",
                            JsonSerializer.Serialize(
                                new CompliancePrivilegedAssignmentObservationPayload
                                {
                                    UserSourceObjectId =
                                        $"{fixture}-user",

                                    SourceAssignmentId =
                                        $"{fixture}-unknown-privileged",

                                    RoleStableKey =
                                        "entra.unconfigured-validation-role",

                                    AssignmentState =
                                        ComplianceOperationsPrivilegedAssignmentStates
                                            .Active,

                                    AssignmentPath =
                                        ComplianceOperationsPrivilegedAssignmentPaths
                                            .Direct
                                })),
                        cancellationToken);

                var unknownBinding =
                    await db
                        .Set<ComplianceSourceBinding>()
                        .AsNoTracking()
                        .SingleAsync(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.SourceAuthorityKey ==
                                    sourceAuthorityKey &&
                                value.SourceObjectId ==
                                    $"{fixture}-unknown-privileged",
                            cancellationToken);

                unknownPrivilegeRetentionValidated =
                    !unknownPrivilegeResult.CanonicalObjectId.HasValue &&
                    unknownBinding.BindingState ==
                        ComplianceOperationsSourceBindingStates.Unbound &&
                    unknownBinding.MatchMethod ==
                        "PrivilegeCatalogNotEnabled";

                Require(
                    unknownPrivilegeRetentionValidated,
                    "compliance.inventory.remaining_live.unknown_privilege_invalid",
                    "Unknown privileged role was not retained safely as an unbound source observation.");

                var productResult =
                    await service.AcceptObservationAsync(
                        new(
                            targetOrganizationId,
                            ComplianceOperationsSourceKeys.Intune,
                            sourceAuthorityKey,
                            ComplianceOperationsSourceObjectKinds.SoftwareProduct,
                            $"{fixture}-product",
                            $"{fixture}-product-1",
                            JsonSerializer.Serialize(
                                new ComplianceSoftwareProductObservationPayload
                                {
                                    NormalizedKey =
                                        "  CONTOSO.AGENT  ",

                                    DisplayName =
                                        "Contoso Agent",

                                    Publisher =
                                        "Contoso"
                                })),
                        cancellationToken);

                canonicalIds.SoftwareProductId =
                    RequireCanonicalId(
                        productResult,
                        "compliance.inventory.remaining_live.software_product_projection_invalid",
                        "Software Product projection did not produce a canonical product.");

                var product =
                    await db
                        .Set<ComplianceSoftwareProduct>()
                        .AsNoTracking()
                        .SingleAsync(
                            value =>
                                value.Id ==
                                    canonicalIds.SoftwareProductId &&
                                value.TargetOrganizationId ==
                                    targetOrganizationId,
                            cancellationToken);

                softwareProductValidated =
                    product.NormalizedKey ==
                        "contoso.agent" &&
                    product.DisplayName ==
                        "Contoso Agent" &&
                    product.GovernanceStatus ==
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .ReviewRequired &&
                    !product.IsDeleted;

                Require(
                    softwareProductValidated,
                    "compliance.inventory.remaining_live.software_product_invalid",
                    "Live Software Product projection did not preserve normalization and governance defaults.");

                var versionResult =
                    await service.AcceptObservationAsync(
                        new(
                            targetOrganizationId,
                            ComplianceOperationsSourceKeys.Intune,
                            sourceAuthorityKey,
                            ComplianceOperationsSourceObjectKinds.SoftwareVersion,
                            $"{fixture}-version",
                            $"{fixture}-version-1",
                            JsonSerializer.Serialize(
                                new ComplianceSoftwareVersionObservationPayload
                                {
                                    ProductNormalizedKey =
                                        "contoso.agent",

                                    ProductDisplayName =
                                        "Contoso Agent",

                                    Publisher =
                                        "Contoso",

                                    NormalizedVersion =
                                        " 1.2.3 ",

                                    DisplayVersion =
                                        "1.2.3"
                                })),
                        cancellationToken);

                canonicalIds.SoftwareVersionId =
                    RequireCanonicalId(
                        versionResult,
                        "compliance.inventory.remaining_live.software_version_projection_invalid",
                        "Software Version projection did not produce a canonical version.");

                var version =
                    await db
                        .Set<ComplianceSoftwareVersion>()
                        .AsNoTracking()
                        .SingleAsync(
                            value =>
                                value.Id ==
                                    canonicalIds.SoftwareVersionId &&
                                value.TargetOrganizationId ==
                                    targetOrganizationId,
                            cancellationToken);

                softwareVersionValidated =
                    version.ComplianceSoftwareProductId ==
                        canonicalIds.SoftwareProductId &&
                    version.NormalizedVersion ==
                        "1.2.3" &&
                    version.DisplayVersion ==
                        "1.2.3" &&
                    version.GovernanceStatus ==
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .ReviewRequired &&
                    !version.IsDeleted;

                Require(
                    softwareVersionValidated,
                    "compliance.inventory.remaining_live.software_version_invalid",
                    "Live Software Version projection did not preserve its canonical Product relationship.");

                var installationResult =
                    await service.AcceptObservationAsync(
                        new(
                            targetOrganizationId,
                            ComplianceOperationsSourceKeys.Intune,
                            sourceAuthorityKey,
                            ComplianceOperationsSourceObjectKinds.SoftwareInstallation,
                            $"{fixture}-installation",
                            $"{fixture}-installation-1",
                            JsonSerializer.Serialize(
                                new ComplianceSoftwareInstallationObservationPayload
                                {
                                    SourceInstallationKey =
                                        $"{fixture}-installation",

                                    DeviceIdentifiers =
                                    [
                                        new()
                                        {
                                            Kind =
                                                ComplianceOperationsDeviceIdentifierKinds
                                                    .SerialNumber,

                                            Value =
                                                $"{fixture}-SERIAL"
                                        }
                                    ],

                                    ProductNormalizedKey =
                                        "contoso.agent",

                                    ProductDisplayName =
                                        "Contoso Agent",

                                    Publisher =
                                        "Contoso",

                                    NormalizedVersion =
                                        "1.2.3",

                                    DisplayVersion =
                                        "1.2.3"
                                })),
                        cancellationToken);

                canonicalIds.SoftwareInstallationId =
                    RequireCanonicalId(
                        installationResult,
                        "compliance.inventory.remaining_live.software_installation_projection_invalid",
                        "Software Installation projection did not produce a canonical installation.");

                var installation =
                    await db
                        .Set<ComplianceSoftwareInstallation>()
                        .AsNoTracking()
                        .SingleAsync(
                            value =>
                                value.Id ==
                                    canonicalIds.SoftwareInstallationId &&
                                value.TargetOrganizationId ==
                                    targetOrganizationId,
                            cancellationToken);

                softwareInstallationValidated =
                    installation.ComplianceDeviceId ==
                        canonicalIds.DeviceId &&
                    installation.ComplianceSoftwareProductId ==
                        canonicalIds.SoftwareProductId &&
                    installation.ComplianceSoftwareVersionId ==
                        canonicalIds.SoftwareVersionId &&
                    installation.IsCurrent;

                Require(
                    softwareInstallationValidated,
                    "compliance.inventory.remaining_live.software_installation_invalid",
                    "Live Software Installation did not resolve exactly one canonical Device/Product/Version chain.");

                var sharePointResult =
                    await service.AcceptObservationAsync(
                        new(
                            targetOrganizationId,
                            ComplianceOperationsSourceKeys.SharePoint,
                            sourceAuthorityKey,
                            ComplianceOperationsSourceObjectKinds.SharePointAccess,
                            $"{fixture}-sharepoint",
                            $"{fixture}-sharepoint-1",
                            JsonSerializer.Serialize(
                                new ComplianceSharePointAccessObservationPayload
                                {
                                    PrincipalKind =
                                        ComplianceOperationsPrincipalKinds.User,

                                    PrincipalSourceKey =
                                        ComplianceOperationsSourceKeys.Entra,

                                    PrincipalSourceObjectId =
                                        $"{fixture}-user",

                                    SourceRelationshipId =
                                        $"{fixture}-sharepoint",

                                    ResourceKind =
                                        ComplianceOperationsSharePointResourceKinds.Site,

                                    SourceResourceId =
                                        $"{fixture}-site",

                                    ResourceDisplayName =
                                        "Step 240D F4 Compliance Site",

                                    PermissionSummaryJson =
                                        """{"roles":["Read"]}"""
                                })),
                        cancellationToken);

                canonicalIds.SharePointAccessId =
                    RequireCanonicalId(
                        sharePointResult,
                        "compliance.inventory.remaining_live.sharepoint_projection_invalid",
                        "SharePoint Access projection did not produce a canonical relationship.");

                var sharePoint =
                    await db
                        .Set<ComplianceSharePointAccessRelationship>()
                        .AsNoTracking()
                        .SingleAsync(
                            value =>
                                value.Id ==
                                    canonicalIds.SharePointAccessId &&
                                value.TargetOrganizationId ==
                                    targetOrganizationId,
                            cancellationToken);

                sharePointAccessValidated =
                    sharePoint.PrincipalKind ==
                        ComplianceOperationsPrincipalKinds.User &&
                    sharePoint.PrincipalCanonicalId ==
                        canonicalIds.UserId &&
                    sharePoint.ResourceKind ==
                        ComplianceOperationsSharePointResourceKinds.Site &&
                    sharePoint.SourceResourceId ==
                        $"{fixture}-site" &&
                    sharePoint.IsCurrent;

                Require(
                    sharePointAccessValidated,
                    "compliance.inventory.remaining_live.sharepoint_invalid",
                    "Live SharePoint Access projection did not preserve the canonical principal/resource relationship.");

                var deletion =
                    await service.AcceptObservationAsync(
                        new(
                            targetOrganizationId,
                            ComplianceOperationsSourceKeys.Entra,
                            sourceAuthorityKey,
                            ComplianceOperationsSourceObjectKinds.GroupMembership,
                            $"{fixture}-membership",
                            $"{fixture}-membership-delete",
                            "{}",
                            IsDeleted:
                                true),
                        cancellationToken);

                db.ChangeTracker.Clear();

                var deletedMembership =
                    await db
                        .Set<ComplianceGroupMembership>()
                        .AsNoTracking()
                        .SingleAsync(
                            value =>
                                value.Id ==
                                    canonicalIds.GroupMembershipId &&
                                value.TargetOrganizationId ==
                                    targetOrganizationId,
                            cancellationToken);

                relationshipDeletionValidated =
                    deletion.Disposition ==
                        ComplianceOperationsObservationDispositions.Deleted &&
                    !deletedMembership.IsCurrent;

                Require(
                    relationshipDeletionValidated,
                    "compliance.inventory.remaining_live.relationship_delete_invalid",
                    "Relationship deletion did not retain history while marking the canonical relationship non-current.");
            }
            finally
            {
                try
                {
                    await transaction.RollbackAsync(
                        cancellationToken);

                    rollbackValidated = true;
                }
                catch (Exception rollbackException)
                {
                    rollbackValidated = false;

                    if (failureCode is null)
                    {
                        failureCode =
                            "compliance.inventory.remaining_live.rollback_failed";

                        failureMessage =
                            $"{rollbackException.GetType().Name}: {rollbackException.Message}";
                    }
                }
            }
        }
        catch (
            ComplianceOperationsInventoryRemainingProjectionLiveValidationException
                exception)
        {
            failureCode ??=
                exception.Code;

            failureMessage ??=
                exception.Message;
        }
        catch (Exception exception)
        {
            failureCode ??=
                "compliance.inventory.remaining_live.unexpected_failure";

            failureMessage ??=
                $"{exception.GetType().Name}: {exception.Message}";
        }

        if (authorityResolved)
        {
            try
            {
                await using var verificationDb =
                    await _resolver
                        .CreateForTrustedMaintenanceAsync(
                            targetOrganizationId,
                            cancellationToken);

                var retainedSourceRows =
                    await CountFixtureSourceRowsAsync(
                        verificationDb,
                        targetOrganizationId,
                        sourceAuthorityKey,
                        cancellationToken);

                var retainedCanonicalRows =
                    await CountRetainedCanonicalRowsAsync(
                        verificationDb,
                        targetOrganizationId,
                        canonicalIds,
                        cancellationToken);

                cleanupValidated =
                    retainedSourceRows == 0 &&
                    retainedCanonicalRows == 0;
            }
            catch (Exception cleanupException)
            {
                cleanupValidated = false;

                failureCode ??=
                    "compliance.inventory.remaining_live.cleanup_validation_failed";

                failureMessage ??=
                    $"{cleanupException.GetType().Name}: {cleanupException.Message}";
            }
        }

        var syntheticPersistenceRetained =
            authorityResolved &&
            !cleanupValidated;

        var passed =
            authorityResolved &&
            postgreSqlProvider &&
            migrationApplied &&
            groupMembershipValidated &&
            groupOwnerValidated &&
            privilegedAssignmentValidated &&
            unknownPrivilegeRetentionValidated &&
            serviceAccountLikelyValidated &&
            softwareProductValidated &&
            softwareVersionValidated &&
            softwareInstallationValidated &&
            sharePointAccessValidated &&
            relationshipDeletionValidated &&
            rollbackValidated &&
            cleanupValidated &&
            !syntheticPersistenceRetained &&
            failureCode is null;

        return new(
            targetOrganizationId,
            authorityResolved,
            postgreSqlProvider,
            migrationApplied,
            groupMembershipValidated,
            groupOwnerValidated,
            privilegedAssignmentValidated,
            unknownPrivilegeRetentionValidated,
            serviceAccountLikelyValidated,
            softwareProductValidated,
            softwareVersionValidated,
            softwareInstallationValidated,
            sharePointAccessValidated,
            relationshipDeletionValidated,
            rollbackValidated,
            cleanupValidated,
            syntheticPersistenceRetained,
            passed,
            failureCode,
            failureMessage);
    }

    private static Guid RequireCanonicalId(
        ComplianceObservationAcceptanceResult result,
        string code,
        string message)
    {
        if (!result.CanonicalObjectId.HasValue)
        {
            throw new
                ComplianceOperationsInventoryRemainingProjectionLiveValidationException(
                    code,
                    message);
        }

        return result.CanonicalObjectId.Value;
    }

    private static async Task<int> CountFixtureSourceRowsAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        string sourceAuthorityKey,
        CancellationToken cancellationToken)
    {
        return
            await db
                .Set<ComplianceSourceBinding>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey,
                    cancellationToken) +
            await db
                .Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey,
                    cancellationToken) +
            await db
                .Set<ComplianceSourceHealth>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey,
                    cancellationToken) +
            await db
                .Set<ComplianceSourceSyncRun>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey,
                    cancellationToken) +
            await db
                .Set<ComplianceSourceSyncCursor>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey,
                    cancellationToken);
    }

    private static async Task<int> CountRetainedCanonicalRowsAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        ProjectionIds ids,
        CancellationToken cancellationToken)
    {
        var count = 0;

        if (ids.UserId != Guid.Empty)
        {
            count +=
                await db.Set<ComplianceUser>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.Id ==
                                ids.UserId,
                        cancellationToken);
        }

        if (ids.GroupId != Guid.Empty)
        {
            count +=
                await db.Set<ComplianceGroup>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.Id ==
                                ids.GroupId,
                        cancellationToken);
        }

        if (ids.DeviceId != Guid.Empty)
        {
            count +=
                await db.Set<ComplianceDevice>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.Id ==
                                ids.DeviceId,
                        cancellationToken);
        }

        if (ids.GroupMembershipId != Guid.Empty)
        {
            count +=
                await db.Set<ComplianceGroupMembership>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.Id ==
                                ids.GroupMembershipId,
                        cancellationToken);
        }

        if (ids.GroupOwnerId != Guid.Empty)
        {
            count +=
                await db.Set<ComplianceGroupOwner>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.Id ==
                                ids.GroupOwnerId,
                        cancellationToken);
        }

        if (ids.PrivilegedAssignmentId != Guid.Empty)
        {
            count +=
                await db.Set<CompliancePrivilegedAssignment>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.Id ==
                                ids.PrivilegedAssignmentId,
                        cancellationToken);
        }

        if (ids.ServiceAccountProfileId != Guid.Empty)
        {
            count +=
                await db.Set<ComplianceServiceAccountProfile>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.Id ==
                                ids.ServiceAccountProfileId,
                        cancellationToken);
        }

        if (ids.SoftwareProductId != Guid.Empty)
        {
            count +=
                await db.Set<ComplianceSoftwareProduct>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.Id ==
                                ids.SoftwareProductId,
                        cancellationToken);
        }

        if (ids.SoftwareVersionId != Guid.Empty)
        {
            count +=
                await db.Set<ComplianceSoftwareVersion>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.Id ==
                                ids.SoftwareVersionId,
                        cancellationToken);
        }

        if (ids.SoftwareInstallationId != Guid.Empty)
        {
            count +=
                await db.Set<ComplianceSoftwareInstallation>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.Id ==
                                ids.SoftwareInstallationId,
                        cancellationToken);
        }

        if (ids.SharePointAccessId != Guid.Empty)
        {
            count +=
                await db.Set<ComplianceSharePointAccessRelationship>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.Id ==
                                ids.SharePointAccessId,
                        cancellationToken);
        }

        return count;
    }

    private static void Require(
        bool condition,
        string code,
        string message)
    {
        if (!condition)
        {
            throw new
                ComplianceOperationsInventoryRemainingProjectionLiveValidationException(
                    code,
                    message);
        }
    }

    private sealed class ProjectionIds
    {
        public Guid UserId { get; set; }
        public Guid GroupId { get; set; }
        public Guid DeviceId { get; set; }
        public Guid GroupMembershipId { get; set; }
        public Guid GroupOwnerId { get; set; }
        public Guid PrivilegedAssignmentId { get; set; }
        public Guid ServiceAccountProfileId { get; set; }
        public Guid SoftwareProductId { get; set; }
        public Guid SoftwareVersionId { get; set; }
        public Guid SoftwareInstallationId { get; set; }
        public Guid SharePointAccessId { get; set; }
    }

    private sealed class
        ComplianceOperationsInventoryRemainingProjectionLiveValidationException
        : Exception
    {
        public
            ComplianceOperationsInventoryRemainingProjectionLiveValidationException(
                string code,
                string message)
            : base(message)
        {
            Code = code;
        }

        public string Code { get; }
    }
}