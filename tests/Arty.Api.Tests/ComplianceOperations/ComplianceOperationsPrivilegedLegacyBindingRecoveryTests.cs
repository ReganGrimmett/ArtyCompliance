using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsPrivilegedLegacyBindingRecoveryTests
{
    private const string Authority =
        "legacy-privileged-authority";

    [Fact]
    public async Task
        Duplicate_replay_promotes_legacy_catalog_suppressed_direct_assignment()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            SeedUser(
                db,
                target,
                "legacy-direct-user");

        var sourceObjectId =
            "privilege:active:base:assignment-direct:direct:legacy-direct-user";

        var payload =
            new CompliancePrivilegedAssignmentObservationPayload
            {
                UserSourceKey =
                    ComplianceOperationsSourceKeys.Entra,

                UserSourceObjectId =
                    "legacy-direct-user",

                SourceAssignmentId =
                    sourceObjectId,

                RoleStableKey =
                    "entra.role.custom-directory-role",

                RoleDisplayName =
                    "Custom Directory Role",

                AssignmentState =
                    ComplianceOperationsPrivilegedAssignmentStates
                        .Active,

                AssignmentPath =
                    ComplianceOperationsPrivilegedAssignmentPaths
                        .Direct,

                ScopeType =
                    "Tenant",

                ScopeObjectId =
                    "/",

                ScopeDisplayName =
                    "Tenant",

                IsPimAssignment =
                    false
            };

        var idempotencyKey =
            "legacy-privileged-direct";

        SeedLegacyUnboundPrivilegedObservation(
            db,
            target,
            sourceObjectId,
            idempotencyKey,
            payload);

        await db.SaveChangesAsync();

        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var result =
            await service.AcceptObservationAsync(
                Command(
                    target,
                    sourceObjectId,
                    idempotencyKey,
                    payload));

        Assert.Equal(
            ComplianceOperationsObservationDispositions
                .Duplicate,
            result.Disposition);

        Assert.NotNull(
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
                            sourceObjectId);

        Assert.Equal(
            ComplianceOperationsSourceBindingStates.Bound,
            binding.BindingState);

        Assert.Equal(
            "AuthoritativeSource",
            binding.MatchMethod);

        Assert.Equal(
            result.CanonicalObjectId,
            binding.CanonicalObjectId);

        var assignment =
            Assert.Single(
                await db
                    .Set<CompliancePrivilegedAssignment>()
                    .ToArrayAsync());

        Assert.Equal(
            user.Id,
            assignment.ComplianceUserId);

        Assert.Equal(
            "entra.role.custom-directory-role",
            assignment.RoleStableKey);

        Assert.Equal(
            "Custom Directory Role",
            assignment.RoleDisplayName);

        Assert.True(
            assignment.IsCurrent);

        Assert.Single(
            await db
                .Set<ComplianceSourceObservation>()
                .Where(
                    value =>
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .PrivilegedAssignment)
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        Duplicate_replay_promotes_legacy_catalog_suppressed_group_assignment()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            SeedUser(
                db,
                target,
                "legacy-group-user");

        var group =
            SeedGroup(
                db,
                target,
                "legacy-role-group");

        var sourceObjectId =
            "privilege:active:base:assignment-group:legacy-role-group:legacy-group-user";

        var payload =
            new CompliancePrivilegedAssignmentObservationPayload
            {
                UserSourceKey =
                    ComplianceOperationsSourceKeys.Entra,

                UserSourceObjectId =
                    "legacy-group-user",

                GroupSourceKey =
                    ComplianceOperationsSourceKeys.Entra,

                GroupSourceObjectId =
                    "legacy-role-group",

                SourceAssignmentId =
                    sourceObjectId,

                RoleStableKey =
                    "entra.role.group-directory-role",

                RoleDisplayName =
                    "Group Directory Role",

                AssignmentState =
                    ComplianceOperationsPrivilegedAssignmentStates
                        .Active,

                AssignmentPath =
                    ComplianceOperationsPrivilegedAssignmentPaths
                        .GroupBased,

                ScopeType =
                    "Tenant",

                ScopeObjectId =
                    "/",

                ScopeDisplayName =
                    "Tenant",

                IsPimAssignment =
                    false
            };

        var idempotencyKey =
            "legacy-privileged-group";

        SeedLegacyUnboundPrivilegedObservation(
            db,
            target,
            sourceObjectId,
            idempotencyKey,
            payload);

        await db.SaveChangesAsync();

        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var result =
            await service.AcceptObservationAsync(
                Command(
                    target,
                    sourceObjectId,
                    idempotencyKey,
                    payload));

        Assert.Equal(
            ComplianceOperationsObservationDispositions
                .Duplicate,
            result.Disposition);

        Assert.NotNull(
            result.CanonicalObjectId);

        var assignment =
            Assert.Single(
                await db
                    .Set<CompliancePrivilegedAssignment>()
                    .ToArrayAsync());

        Assert.Equal(
            user.Id,
            assignment.ComplianceUserId);

        Assert.Equal(
            group.Id,
            assignment.ComplianceGroupId);

        Assert.Equal(
            ComplianceOperationsPrivilegedAssignmentPaths
                .GroupBased,
            assignment.AssignmentPath);

        var binding =
            await db
                .Set<ComplianceSourceBinding>()
                .SingleAsync(
                    value =>
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .PrivilegedAssignment &&
                        value.SourceObjectId ==
                            sourceObjectId);

        Assert.Equal(
            ComplianceOperationsSourceBindingStates.Bound,
            binding.BindingState);

        Assert.Equal(
            "AuthoritativeSource",
            binding.MatchMethod);
    }

    private static ComplianceUser SeedUser(
        TenantDbContext db,
        Guid target,
        string sourceObjectId)
    {
        var user =
            new ComplianceUser
            {
                TargetOrganizationId =
                    target,

                DisplayName =
                    sourceObjectId,

                UserPrincipalName =
                    $"{sourceObjectId}@example.test"
            };

        db.Set<ComplianceUser>()
            .Add(
                user);

        db.Set<ComplianceSourceBinding>()
            .Add(
                new ComplianceSourceBinding
                {
                    TargetOrganizationId =
                        target,

                    SourceKey =
                        ComplianceOperationsSourceKeys
                            .Entra,

                    SourceAuthorityKey =
                        Authority,

                    ObjectKind =
                        ComplianceOperationsSourceObjectKinds
                            .User,

                    SourceObjectId =
                        sourceObjectId,

                    CanonicalObjectId =
                        user.Id,

                    BindingState =
                        ComplianceOperationsSourceBindingStates
                            .Bound,

                    MatchMethod =
                        "AuthoritativeSource"
                });

        return user;
    }

    private static ComplianceGroup SeedGroup(
        TenantDbContext db,
        Guid target,
        string sourceObjectId)
    {
        var group =
            new ComplianceGroup
            {
                TargetOrganizationId =
                    target,

                DisplayName =
                    sourceObjectId
            };

        db.Set<ComplianceGroup>()
            .Add(
                group);

        db.Set<ComplianceSourceBinding>()
            .Add(
                new ComplianceSourceBinding
                {
                    TargetOrganizationId =
                        target,

                    SourceKey =
                        ComplianceOperationsSourceKeys
                            .Entra,

                    SourceAuthorityKey =
                        Authority,

                    ObjectKind =
                        ComplianceOperationsSourceObjectKinds
                            .Group,

                    SourceObjectId =
                        sourceObjectId,

                    CanonicalObjectId =
                        group.Id,

                    BindingState =
                        ComplianceOperationsSourceBindingStates
                            .Bound,

                    MatchMethod =
                        "AuthoritativeSource"
                });

        return group;
    }

    private static void
        SeedLegacyUnboundPrivilegedObservation(
            TenantDbContext db,
            Guid target,
            string sourceObjectId,
            string idempotencyKey,
            CompliancePrivilegedAssignmentObservationPayload payload)
    {
        var binding =
            new ComplianceSourceBinding
            {
                TargetOrganizationId =
                    target,

                SourceKey =
                    ComplianceOperationsSourceKeys
                        .Entra,

                SourceAuthorityKey =
                    Authority,

                ObjectKind =
                    ComplianceOperationsSourceObjectKinds
                        .PrivilegedAssignment,

                SourceObjectId =
                    sourceObjectId,

                CanonicalObjectId =
                    null,

                BindingState =
                    ComplianceOperationsSourceBindingStates
                        .Unbound,

                MatchMethod =
                    "PrivilegeCatalogNotEnabled",

                LastContentFingerprint =
                    "legacy-fingerprint"
            };

        db.Set<ComplianceSourceBinding>()
            .Add(
                binding);

        db.Set<ComplianceSourceObservation>()
            .Add(
                new ComplianceSourceObservation
                {
                    TargetOrganizationId =
                        target,

                    SourceBindingId =
                        binding.Id,

                    SourceKey =
                        ComplianceOperationsSourceKeys
                            .Entra,

                    SourceAuthorityKey =
                        Authority,

                    ObjectKind =
                        ComplianceOperationsSourceObjectKinds
                            .PrivilegedAssignment,

                    SourceObjectId =
                        sourceObjectId,

                    IdempotencyKey =
                        idempotencyKey,

                    ContentFingerprint =
                        "legacy-fingerprint",

                    NormalizedPayloadJson =
                        JsonSerializer.Serialize(
                            payload),

                    TechnicalMetadataJson =
                        "{}",

                    ObservedAtUtc =
                        DateTime.UtcNow.AddMinutes(
                            -5),

                    IngestedAtUtc =
                        DateTime.UtcNow.AddMinutes(
                            -5),

                    IsDeleted =
                        false
                });
    }

    private static AcceptComplianceSourceObservationCommand
        Command(
            Guid target,
            string sourceObjectId,
            string idempotencyKey,
            CompliancePrivilegedAssignmentObservationPayload payload) =>
        new(
            target,
            ComplianceOperationsSourceKeys.Entra,
            Authority,
            ComplianceOperationsSourceObjectKinds
                .PrivilegedAssignment,
            sourceObjectId,
            idempotencyKey,
            JsonSerializer.Serialize(
                payload),
            TechnicalMetadataJson:
                "{}",
            ObservedAtUtc:
                DateTime.UtcNow,
            IsDeleted:
                false);

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240-r33-legacy-privileged-" +
                    Guid.NewGuid()
                        .ToString(
                            "N"))
                .Options;

        return new TenantDbContext(
            options);
    }
}