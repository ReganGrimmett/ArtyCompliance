using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsInventoryRemainingProjectionTests
{
    [Fact]
    public async Task User_single_service_account_signal_creates_possible_profile()
    {
        await using var db = CreateDb();
        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var target =
            Guid.NewGuid();

        var userId =
            await IngestUserAsync(
                service,
                target,
                "svc-user-1",
                []);

        var profile =
            Assert.Single(
                await db
                    .Set<ComplianceServiceAccountProfile>()
                    .ToArrayAsync());

        Assert.Equal(
            userId,
            profile.ComplianceUserId);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Possible,
            profile.DetectionStatus);

        var signals =
            JsonSerializer.Deserialize<string[]>(
                profile.CandidateSignalsJson)!;

        Assert.Single(signals);

        Assert.Contains(
            "name-pattern",
            signals);
    }
    [Fact]
    public async Task User_service_account_signals_create_likely_profile_at_threshold()
    {
        await using var db = CreateDb();
        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var target =
            Guid.NewGuid();

        var user =
            await IngestUserAsync(
                service,
                target,
                "svc-user-1",
                [
                    "source-type"
                ]);

        var profile =
            Assert.Single(
                await db
                    .Set<ComplianceServiceAccountProfile>()
                    .ToArrayAsync());

        Assert.Equal(
            user,
            profile.ComplianceUserId);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Likely,
            profile.DetectionStatus);

        var signals =
            JsonSerializer.Deserialize<string[]>(
                profile.CandidateSignalsJson)!;

        Assert.Contains(
            "name-pattern",
            signals);

        Assert.Contains(
            "source-type",
            signals);
    }
    [Fact]
    public async Task Service_account_exclusion_setting_suppresses_candidate()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var userId =
            await IngestUserAsync(
                service,
                target,
                "user-1",
                []);

        await PersistServiceAccountRulesAsync(
            db,
            target,
            new ComplianceServiceAccountRulesConfiguration
            {
                EnabledSignalKeys =
                    ComplianceOperationsSettingsDefaults
                        .ServiceAccountSignalKeys
                        .ToList(),

                CandidateThreshold = 2,

                ExcludedCanonicalUserIds =
                [
                    userId
                ]
            });

        await IngestUserAsync(
            service,
            target,
            "user-1",
            [
                "name-pattern",
                "source-type"
            ],
            idempotencyKey:
                "user-1-second");

        Assert.Equal(
            0,
            await db.Set<ComplianceServiceAccountProfile>()
                .CountAsync());
    }

    [Fact]
    public async Task Group_membership_projects_user_member()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var userId =
            await IngestUserAsync(
                service,
                target,
                "user-1",
                []);

        var groupId =
            await IngestGroupAsync(
                service,
                target,
                "group-1");

        var result =
            await service.AcceptObservationAsync(
                GroupMembershipCommand(
                    target,
                    "membership-1",
                    "group-1",
                    ComplianceOperationsPrincipalKinds.User,
                    "user-1"));

        var membership =
            Assert.Single(
                await db.Set<ComplianceGroupMembership>()
                    .ToArrayAsync());

        Assert.Equal(
            groupId,
            membership.ComplianceGroupId);

        Assert.Equal(
            userId,
            membership.MemberCanonicalId);

        Assert.Equal(
            ComplianceOperationsPrincipalKinds.User,
            membership.MemberKind);

        Assert.Equal(
            membership.Id,
            result.CanonicalObjectId);
    }

    [Fact]
    public async Task Group_membership_projects_group_member()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var parentId =
            await IngestGroupAsync(
                service,
                target,
                "group-parent");

        var childId =
            await IngestGroupAsync(
                service,
                target,
                "group-child");

        await service.AcceptObservationAsync(
            GroupMembershipCommand(
                target,
                "membership-1",
                "group-parent",
                ComplianceOperationsPrincipalKinds.Group,
                "group-child"));

        var membership =
            Assert.Single(
                await db.Set<ComplianceGroupMembership>()
                    .ToArrayAsync());

        Assert.Equal(
            parentId,
            membership.ComplianceGroupId);

        Assert.Equal(
            childId,
            membership.MemberCanonicalId);

        Assert.Equal(
            ComplianceOperationsPrincipalKinds.Group,
            membership.MemberKind);
    }

    [Fact]
    public async Task Group_membership_missing_dependency_fails_closed_and_clears_tracking()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        await IngestGroupAsync(
            service,
            target,
            "group-1");

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsInventoryIngestionException>(
                    () =>
                        service.AcceptObservationAsync(
                            GroupMembershipCommand(
                                target,
                                "membership-missing",
                                "group-1",
                                ComplianceOperationsPrincipalKinds.User,
                                "missing-user")));

        Assert.Equal(
            "compliance.inventory.group_membership.user_missing",
            exception.Code);

        Assert.Equal(
            0,
            await db.Set<ComplianceSourceObservation>()
                .CountAsync(
                    value =>
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .GroupMembership));

        Assert.Equal(
            0,
            await db.Set<ComplianceGroupMembership>()
                .CountAsync());

        Assert.Equal(
            0,
            db.ChangeTracker
                .Entries()
                .Count(
                    entry =>
                        entry.State ==
                            EntityState.Added));
    }

    [Fact]
    public async Task Group_owner_projects_bound_user_and_group()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var userId =
            await IngestUserAsync(
                service,
                target,
                "owner-user",
                []);

        var groupId =
            await IngestGroupAsync(
                service,
                target,
                "owned-group");

        await service.AcceptObservationAsync(
            new(
                target,
                ComplianceOperationsSourceKeys.Entra,
                "tenant-01",
                ComplianceOperationsSourceObjectKinds.GroupOwner,
                "owner-relation-1",
                "owner-obs-1",
                JsonSerializer.Serialize(
                    new ComplianceGroupOwnerObservationPayload
                    {
                        GroupSourceObjectId =
                            "owned-group",

                        UserSourceObjectId =
                            "owner-user",

                        SourceRelationshipId =
                            "owner-relation-1"
                    })));

        var owner =
            Assert.Single(
                await db.Set<ComplianceGroupOwner>()
                    .ToArrayAsync());

        Assert.Equal(
            groupId,
            owner.ComplianceGroupId);

        Assert.Equal(
            userId,
            owner.ComplianceUserId);

        Assert.True(
            owner.IsCurrent);
    }

    [Fact]
    public async Task Enabled_privileged_role_projects_assignment()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var userId =
            await IngestUserAsync(
                service,
                target,
                "admin-user",
                []);

        var result =
            await service.AcceptObservationAsync(
                PrivilegedCommand(
                    target,
                    "assignment-1",
                    "admin-user",
                    "entra.global-administrator"));

        var assignment =
            Assert.Single(
                await db.Set<CompliancePrivilegedAssignment>()
                    .ToArrayAsync());

        Assert.Equal(
            userId,
            assignment.ComplianceUserId);

        Assert.Equal(
            "entra.global-administrator",
            assignment.RoleStableKey);

        Assert.Equal(
            "Global Administrator",
            assignment.RoleDisplayName);

        Assert.Equal(
            ComplianceOperationsPrivilegedAssignmentStates.Active,
            assignment.AssignmentState);

        Assert.Equal(
            assignment.Id,
            result.CanonicalObjectId);
    }

    [Fact]
    public async Task Unknown_privileged_role_projects_authoritative_assignment_without_catalog_governance()
    {
        await using var db =
            CreateDb();

        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var target =
            Guid.NewGuid();

        var userId =
            await IngestUserAsync(
                service,
                target,
                "user-1",
                []);

        var result =
            await service.AcceptObservationAsync(
                PrivilegedCommand(
                    target,
                    "assignment-unknown",
                    "user-1",
                    "entra.not-configured"));

        var assignment =
            Assert.Single(
                await db
                    .Set<CompliancePrivilegedAssignment>()
                    .ToArrayAsync());

        Assert.Equal(
            userId,
            assignment.ComplianceUserId);

        Assert.Equal(
            "entra.not-configured",
            assignment.RoleStableKey);

        Assert.Equal(
            "entra.not-configured",
            assignment.RoleDisplayName);

        Assert.Equal(
            ComplianceOperationsPrivilegedAssignmentStates
                .Active,
            assignment.AssignmentState);

        Assert.Equal(
            assignment.Id,
            result.CanonicalObjectId);

        var binding =
            await db
                .Set<ComplianceSourceBinding>()
                .SingleAsync(
                    value =>
                        value.ObjectKind ==
                        ComplianceOperationsSourceObjectKinds
                            .PrivilegedAssignment);

        Assert.Equal(
            ComplianceOperationsSourceBindingStates
                .Bound,
            binding.BindingState);

        Assert.Equal(
            "AuthoritativeSource",
            binding.MatchMethod);
    }
    [Fact]
    public async Task Group_based_privileged_assignment_links_group()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var userId =
            await IngestUserAsync(
                service,
                target,
                "admin-user",
                []);

        var groupId =
            await IngestGroupAsync(
                service,
                target,
                "admin-group");

        var payload =
            new CompliancePrivilegedAssignmentObservationPayload
            {
                UserSourceObjectId =
                    "admin-user",

                GroupSourceObjectId =
                    "admin-group",

                SourceAssignmentId =
                    "assignment-group-1",

                RoleStableKey =
                    "entra.global-administrator",

                AssignmentState =
                    ComplianceOperationsPrivilegedAssignmentStates.Active,

                AssignmentPath =
                    ComplianceOperationsPrivilegedAssignmentPaths.GroupBased
            };

        await service.AcceptObservationAsync(
            new(
                target,
                ComplianceOperationsSourceKeys.Entra,
                "tenant-01",
                ComplianceOperationsSourceObjectKinds.PrivilegedAssignment,
                "assignment-group-1",
                "assignment-group-obs-1",
                JsonSerializer.Serialize(payload)));

        var assignment =
            Assert.Single(
                await db.Set<CompliancePrivilegedAssignment>()
                    .ToArrayAsync());

        Assert.Equal(
            userId,
            assignment.ComplianceUserId);

        Assert.Equal(
            groupId,
            assignment.ComplianceGroupId);

        Assert.Equal(
            ComplianceOperationsPrivilegedAssignmentPaths.GroupBased,
            assignment.AssignmentPath);
    }

    [Fact]
    public async Task Group_based_non_catalog_privileged_assignment_projects_authoritative_source_truth()
    {
        await using var db =
            CreateDb();

        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var target =
            Guid.NewGuid();

        var userId =
            await IngestUserAsync(
                service,
                target,
                "custom-admin-user",
                []);

        var groupId =
            await IngestGroupAsync(
                service,
                target,
                "custom-admin-group");

        var payload =
            new CompliancePrivilegedAssignmentObservationPayload
            {
                UserSourceObjectId =
                    "custom-admin-user",

                GroupSourceObjectId =
                    "custom-admin-group",

                SourceAssignmentId =
                    "assignment-custom-group-1",

                RoleStableKey =
                    "entra.role.custom-group-role",

                RoleDisplayName =
                    "Custom Group Privileged Role",

                AssignmentState =
                    ComplianceOperationsPrivilegedAssignmentStates
                        .Active,

                AssignmentPath =
                    ComplianceOperationsPrivilegedAssignmentPaths
                        .GroupBased
            };

        var result =
            await service.AcceptObservationAsync(
                new(
                    target,
                    ComplianceOperationsSourceKeys.Entra,
                    "tenant-01",
                    ComplianceOperationsSourceObjectKinds
                        .PrivilegedAssignment,
                    "assignment-custom-group-1",
                    "assignment-custom-group-obs-1",
                    JsonSerializer.Serialize(
                        payload)));

        var assignment =
            Assert.Single(
                await db
                    .Set<CompliancePrivilegedAssignment>()
                    .ToArrayAsync());

        Assert.Equal(
            userId,
            assignment.ComplianceUserId);

        Assert.Equal(
            groupId,
            assignment.ComplianceGroupId);

        Assert.Equal(
            "entra.role.custom-group-role",
            assignment.RoleStableKey);

        Assert.Equal(
            "Custom Group Privileged Role",
            assignment.RoleDisplayName);

        Assert.Equal(
            ComplianceOperationsPrivilegedAssignmentPaths
                .GroupBased,
            assignment.AssignmentPath);

        Assert.Equal(
            assignment.Id,
            result.CanonicalObjectId);

        var binding =
            await db
                .Set<ComplianceSourceBinding>()
                .SingleAsync(
                    value =>
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .PrivilegedAssignment &&
                        value.SourceObjectId ==
                            "assignment-custom-group-1");

        Assert.Equal(
            ComplianceOperationsSourceBindingStates
                .Bound,
            binding.BindingState);

        Assert.Equal(
            "AuthoritativeSource",
            binding.MatchMethod);
    }
    [Fact]
    public async Task Privileged_signal_promotes_possible_service_account_to_likely()
    {
        await using var db = CreateDb();
        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var target =
            Guid.NewGuid();

        var userId =
            await IngestUserAsync(
                service,
                target,
                "service-like-user",
                [
                    "name-pattern"
                ]);

        var possibleProfile =
            Assert.Single(
                await db
                    .Set<ComplianceServiceAccountProfile>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Possible,
            possibleProfile.DetectionStatus);

        var possibleSignals =
            JsonSerializer.Deserialize<string[]>(
                possibleProfile.CandidateSignalsJson)!;

        Assert.Single(
            possibleSignals);

        Assert.Contains(
            "name-pattern",
            possibleSignals);

        await service.AcceptObservationAsync(
            PrivilegedCommand(
                target,
                "assignment-1",
                "service-like-user",
                "entra.global-administrator"));

        var profile =
            Assert.Single(
                await db
                    .Set<ComplianceServiceAccountProfile>()
                    .ToArrayAsync());

        Assert.Equal(
            userId,
            profile.ComplianceUserId);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Likely,
            profile.DetectionStatus);

        var signals =
            JsonSerializer.Deserialize<string[]>(
                profile.CandidateSignalsJson)!;

        Assert.Contains(
            "name-pattern",
            signals);

        Assert.Contains(
            "privileged-assignment",
            signals);
    }
    [Fact]
    public async Task Software_product_normalizes_and_merges_across_sources()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        await service.AcceptObservationAsync(
            SoftwareProductCommand(
                target,
                ComplianceOperationsSourceKeys.Intune,
                "product-intune",
                "product-intune-obs",
                "  MICROSOFT.EDGE  "));

        await service.AcceptObservationAsync(
            SoftwareProductCommand(
                target,
                ComplianceOperationsSourceKeys.Defender,
                "product-defender",
                "product-defender-obs",
                "microsoft.edge"));

        var product =
            Assert.Single(
                await db.Set<ComplianceSoftwareProduct>()
                    .ToArrayAsync());

        Assert.Equal(
            "microsoft.edge",
            product.NormalizedKey);

        Assert.Equal(
            ComplianceOperationsSoftwareGovernanceStatuses.ReviewRequired,
            product.GovernanceStatus);

        Assert.Equal(
            2,
            await db.Set<ComplianceSourceBinding>()
                .CountAsync(
                    value =>
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .SoftwareProduct));
    }

    [Fact]
    public async Task Software_version_materializes_product_and_version()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var result =
            await service.AcceptObservationAsync(
                new(
                    target,
                    ComplianceOperationsSourceKeys.Intune,
                    "tenant-01",
                    ComplianceOperationsSourceObjectKinds.SoftwareVersion,
                    "version-1",
                    "version-obs-1",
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
                        })));

        var product =
            Assert.Single(
                await db.Set<ComplianceSoftwareProduct>()
                    .ToArrayAsync());

        var version =
            Assert.Single(
                await db.Set<ComplianceSoftwareVersion>()
                    .ToArrayAsync());

        Assert.Equal(
            product.Id,
            version.ComplianceSoftwareProductId);

        Assert.Equal(
            "1.2.3",
            version.NormalizedVersion);

        Assert.Equal(
            version.Id,
            result.CanonicalObjectId);
    }

    [Fact]
    public async Task Software_installation_resolves_exactly_one_device()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var deviceId =
            await IngestDeviceAsync(
                service,
                target,
                "device-1",
                "SERIAL-001");

        var result =
            await service.AcceptObservationAsync(
                SoftwareInstallationCommand(
                    target,
                    "installation-1",
                    "SERIAL-001"));

        var installation =
            Assert.Single(
                await db.Set<ComplianceSoftwareInstallation>()
                    .ToArrayAsync());

        Assert.Equal(
            deviceId,
            installation.ComplianceDeviceId);

        Assert.True(
            installation.IsCurrent);

        Assert.Equal(
            installation.Id,
            result.CanonicalObjectId);

        Assert.Single(
            await db.Set<ComplianceSoftwareProduct>()
                .ToArrayAsync());

        Assert.Single(
            await db.Set<ComplianceSoftwareVersion>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task Software_installation_missing_device_fails_closed()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsInventoryIngestionException>(
                    () =>
                        service.AcceptObservationAsync(
                            SoftwareInstallationCommand(
                                target,
                                "installation-1",
                                "MISSING-SERIAL")));

        Assert.Equal(
            "compliance.inventory.software_installation.device_missing",
            exception.Code);

        Assert.Equal(
            0,
            await db.Set<ComplianceSoftwareInstallation>()
                .CountAsync());

        Assert.Equal(
            0,
            await db.Set<ComplianceSourceObservation>()
                .CountAsync(
                    value =>
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .SoftwareInstallation));
    }

    [Fact]
    public async Task SharePoint_user_access_projects()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var userId =
            await IngestUserAsync(
                service,
                target,
                "sharepoint-user",
                []);

        var result =
            await service.AcceptObservationAsync(
                SharePointCommand(
                    target,
                    "sp-relation-1",
                    ComplianceOperationsPrincipalKinds.User,
                    "sharepoint-user",
                    """{"roles":["Read"]}"""));

        var relationship =
            Assert.Single(
                await db.Set<ComplianceSharePointAccessRelationship>()
                    .ToArrayAsync());

        Assert.Equal(
            userId,
            relationship.PrincipalCanonicalId);

        Assert.Equal(
            ComplianceOperationsPrincipalKinds.User,
            relationship.PrincipalKind);

        Assert.Equal(
            relationship.Id,
            result.CanonicalObjectId);
    }

    [Fact]
    public async Task SharePoint_group_access_projects()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var groupId =
            await IngestGroupAsync(
                service,
                target,
                "sharepoint-group");

        await service.AcceptObservationAsync(
            SharePointCommand(
                target,
                "sp-relation-1",
                ComplianceOperationsPrincipalKinds.Group,
                "sharepoint-group",
                """{"roles":["Edit"]}"""));

        var relationship =
            Assert.Single(
                await db.Set<ComplianceSharePointAccessRelationship>()
                    .ToArrayAsync());

        Assert.Equal(
            groupId,
            relationship.PrincipalCanonicalId);

        Assert.Equal(
            ComplianceOperationsPrincipalKinds.Group,
            relationship.PrincipalKind);
    }

    [Fact]
    public async Task SharePoint_permission_secret_is_rejected()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        await IngestUserAsync(
            service,
            target,
            "sharepoint-user",
            []);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsInventoryIngestionException>(
                    () =>
                        service.AcceptObservationAsync(
                            SharePointCommand(
                                target,
                                "sp-secret",
                                ComplianceOperationsPrincipalKinds.User,
                                "sharepoint-user",
                                """{"accessToken":"must-not-persist"}""")));

        Assert.Equal(
            "compliance.inventory.secret_material_rejected",
            exception.Code);

        Assert.Equal(
            0,
            await db.Set<ComplianceSharePointAccessRelationship>()
                .CountAsync());
    }

    [Fact]
    public async Task Relationship_deletion_marks_membership_not_current()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        await IngestUserAsync(
            service,
            target,
            "user-1",
            []);

        await IngestGroupAsync(
            service,
            target,
            "group-1");

        await service.AcceptObservationAsync(
            GroupMembershipCommand(
                target,
                "membership-1",
                "group-1",
                ComplianceOperationsPrincipalKinds.User,
                "user-1"));

        var deletion =
            new AcceptComplianceSourceObservationCommand(
                target,
                ComplianceOperationsSourceKeys.Entra,
                "tenant-01",
                ComplianceOperationsSourceObjectKinds.GroupMembership,
                "membership-1",
                "membership-delete",
                "{}",
                IsDeleted: true);

        var result =
            await service.AcceptObservationAsync(
                deletion);

        var membership =
            Assert.Single(
                await db.Set<ComplianceGroupMembership>()
                    .ToArrayAsync());

        Assert.False(
            membership.IsCurrent);

        Assert.Equal(
            ComplianceOperationsObservationDispositions.Deleted,
            result.Disposition);
    }

    [Fact]
    public async Task Latest_user_observation_removes_stale_binding_signal_and_preserves_possible_profile()
    {
        await using var db = CreateDb();
        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var target =
            Guid.NewGuid();

        await IngestUserAsync(
            service,
            target,
            "user-replacement",
            [],
            idempotencyKey:
                "user-replacement-first",
            displayName:
                "svc-user-replacement");

        var initialProfile =
            Assert.Single(
                await db
                    .Set<ComplianceServiceAccountProfile>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Possible,
            initialProfile.DetectionStatus);

        await IngestUserAsync(
            service,
            target,
            "user-replacement",
            [],
            idempotencyKey:
                "user-replacement-second",
            displayName:
                "user-replacement");

        await service.AcceptObservationAsync(
            PrivilegedCommand(
                target,
                "replacement-assignment",
                "user-replacement",
                "entra.global-administrator"));

        /*
         * The newer User observation changes the canonical display name,
         * so the configured name-pattern no longer matches. The
         * independent privileged-assignment signal remains valid,
         * so the canonical profile remains Possible rather than
         * retaining stale evidence or disappearing.
         */
        var profile =
            Assert.Single(
                await db
                    .Set<ComplianceServiceAccountProfile>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Possible,
            profile.DetectionStatus);

        var signals =
            JsonSerializer.Deserialize<string[]>(
                profile.CandidateSignalsJson)!;

        Assert.Single(
            signals);

        Assert.Contains(
            "privileged-assignment",
            signals);

        Assert.DoesNotContain(
            "name-pattern",
            signals);
    }
    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    $"step240df4-{Guid.NewGuid():N}")
                .Options;

        return new TenantDbContext(
            options);
    }

    private static async Task<Guid> IngestUserAsync(
        ComplianceOperationsInventoryIngestionTenantService service,
        Guid target,
        string sourceObjectId,
        IReadOnlyList<string> signals,
        string? idempotencyKey = null,
        string? displayName = null)
    {
        var result =
            await service.AcceptObservationAsync(
                new(
                    target,
                    ComplianceOperationsSourceKeys.Entra,
                    "tenant-01",
                    ComplianceOperationsSourceObjectKinds.User,
                    sourceObjectId,
                    idempotencyKey ??
                        $"{sourceObjectId}-obs",
                    JsonSerializer.Serialize(
                        new ComplianceUserObservationPayload
                        {
                            DisplayName =
                                displayName ??
                                    sourceObjectId,

                            UserPrincipalName =
                                $"{sourceObjectId}@example.com",

                            UserType =
                                "Member",

                            Status =
                                "Enabled",

                            ServiceAccountSignals =
                                signals.ToList()
                        },
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions)));

        return Assert.IsType<Guid>(
            result.CanonicalObjectId);
    }

    private static async Task<Guid> IngestGroupAsync(
        ComplianceOperationsInventoryIngestionTenantService service,
        Guid target,
        string sourceObjectId)
    {
        var result =
            await service.AcceptObservationAsync(
                new(
                    target,
                    ComplianceOperationsSourceKeys.Entra,
                    "tenant-01",
                    ComplianceOperationsSourceObjectKinds.Group,
                    sourceObjectId,
                    $"{sourceObjectId}-obs",
                    JsonSerializer.Serialize(
                        new ComplianceGroupObservationPayload
                        {
                            DisplayName =
                                sourceObjectId,

                            GroupType =
                                "Security",

                            MembershipType =
                                "Assigned",

                            IsSecurityEnabled =
                                true
                        })));

        return Assert.IsType<Guid>(
            result.CanonicalObjectId);
    }

    private static async Task<Guid> IngestDeviceAsync(
        ComplianceOperationsInventoryIngestionTenantService service,
        Guid target,
        string sourceObjectId,
        string serialNumber)
    {
        var result =
            await service.AcceptObservationAsync(
                new(
                    target,
                    ComplianceOperationsSourceKeys.Intune,
                    "tenant-01",
                    ComplianceOperationsSourceObjectKinds.Device,
                    sourceObjectId,
                    $"{sourceObjectId}-obs",
                    JsonSerializer.Serialize(
                        new ComplianceDeviceObservationPayload
                        {
                            DisplayName =
                                sourceObjectId,

                            HostName =
                                sourceObjectId,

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
                                        serialNumber
                                }
                            ]
                        })));

        return Assert.IsType<Guid>(
            result.CanonicalObjectId);
    }

    private static AcceptComplianceSourceObservationCommand
        GroupMembershipCommand(
            Guid target,
            string relationshipId,
            string groupSourceObjectId,
            string memberKind,
            string memberSourceObjectId)
    {
        return new(
            target,
            ComplianceOperationsSourceKeys.Entra,
            "tenant-01",
            ComplianceOperationsSourceObjectKinds.GroupMembership,
            relationshipId,
            $"{relationshipId}-obs",
            JsonSerializer.Serialize(
                new ComplianceGroupMembershipObservationPayload
                {
                    GroupSourceObjectId =
                        groupSourceObjectId,

                    MemberKind =
                        memberKind,

                    MemberSourceObjectId =
                        memberSourceObjectId,

                    MembershipType =
                        "Assigned",

                    SourceRelationshipId =
                        relationshipId
                }));
    }

    private static AcceptComplianceSourceObservationCommand
        PrivilegedCommand(
            Guid target,
            string assignmentId,
            string userSourceObjectId,
            string roleStableKey)
    {
        return new(
            target,
            ComplianceOperationsSourceKeys.Entra,
            "tenant-01",
            ComplianceOperationsSourceObjectKinds.PrivilegedAssignment,
            assignmentId,
            $"{assignmentId}-obs",
            JsonSerializer.Serialize(
                new CompliancePrivilegedAssignmentObservationPayload
                {
                    UserSourceObjectId =
                        userSourceObjectId,

                    SourceAssignmentId =
                        assignmentId,

                    RoleStableKey =
                        roleStableKey,

                    AssignmentState =
                        ComplianceOperationsPrivilegedAssignmentStates.Active,

                    AssignmentPath =
                        ComplianceOperationsPrivilegedAssignmentPaths.Direct,

                    IsPimAssignment =
                        false
                }));
    }

    private static AcceptComplianceSourceObservationCommand
        SoftwareProductCommand(
            Guid target,
            string sourceKey,
            string sourceObjectId,
            string idempotencyKey,
            string normalizedKey)
    {
        return new(
            target,
            sourceKey,
            "tenant-01",
            ComplianceOperationsSourceObjectKinds.SoftwareProduct,
            sourceObjectId,
            idempotencyKey,
            JsonSerializer.Serialize(
                new ComplianceSoftwareProductObservationPayload
                {
                    NormalizedKey =
                        normalizedKey,

                    DisplayName =
                        "Microsoft Edge",

                    Publisher =
                        "Microsoft"
                }));
    }

    private static AcceptComplianceSourceObservationCommand
        SoftwareInstallationCommand(
            Guid target,
            string installationId,
            string serialNumber)
    {
        return new(
            target,
            ComplianceOperationsSourceKeys.Intune,
            "tenant-01",
            ComplianceOperationsSourceObjectKinds.SoftwareInstallation,
            installationId,
            $"{installationId}-obs",
            JsonSerializer.Serialize(
                new ComplianceSoftwareInstallationObservationPayload
                {
                    SourceInstallationKey =
                        installationId,

                    DeviceIdentifiers =
                    [
                        new()
                        {
                            Kind =
                                ComplianceOperationsDeviceIdentifierKinds
                                    .SerialNumber,

                            Value =
                                serialNumber
                        }
                    ],

                    ProductNormalizedKey =
                        "contoso.agent",

                    ProductDisplayName =
                        "Contoso Agent",

                    Publisher =
                        "Contoso",

                    NormalizedVersion =
                        "1.0.0",

                    DisplayVersion =
                        "1.0.0"
                }));
    }

    private static AcceptComplianceSourceObservationCommand
        SharePointCommand(
            Guid target,
            string relationshipId,
            string principalKind,
            string principalSourceObjectId,
            string permissionSummaryJson)
    {
        return new(
            target,
            ComplianceOperationsSourceKeys.SharePoint,
            "tenant-01",
            ComplianceOperationsSourceObjectKinds.SharePointAccess,
            relationshipId,
            $"{relationshipId}-obs",
            JsonSerializer.Serialize(
                new ComplianceSharePointAccessObservationPayload
                {
                    PrincipalKind =
                        principalKind,

                    PrincipalSourceKey =
                        ComplianceOperationsSourceKeys.Entra,

                    PrincipalSourceObjectId =
                        principalSourceObjectId,

                    SourceRelationshipId =
                        relationshipId,

                    ResourceKind =
                        ComplianceOperationsSharePointResourceKinds.Site,

                    SourceResourceId =
                        "site-001",

                    ResourceDisplayName =
                        "Compliance Site",

                    PermissionSummaryJson =
                        permissionSummaryJson
                }));
    }

    private static async Task PersistServiceAccountRulesAsync(
        TenantDbContext db,
        Guid target,
        ComplianceServiceAccountRulesConfiguration configuration)
    {
        var actor =
            Guid.NewGuid();

        db.Set<ComplianceOperationsSettingsSection>()
            .Add(
                new ComplianceOperationsSettingsSection
                {
                    TargetOrganizationId =
                        target,

                    SectionKey =
                        ComplianceOperationsSettingsSectionKeys
                            .ServiceAccountRules,

                    SchemaVersion =
                        1,

                    ConfigurationJson =
                        JsonSerializer.Serialize(
                            configuration,
                            ComplianceOperationsSettingsDefaults
                                .JsonOptions),

                    Version =
                        1,

                    CreatedByUserId =
                        actor,

                    UpdatedByUserId =
                        actor
                });

        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();
    }
}