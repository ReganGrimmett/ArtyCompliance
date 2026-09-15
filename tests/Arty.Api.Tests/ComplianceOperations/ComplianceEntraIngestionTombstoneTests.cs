using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceEntraIngestionTombstoneTests
{
    private const string Authority =
        "11111111-2222-3333-4444-555555555555";

    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task
        Group_membership_tombstone_marks_canonical_relationship_not_current()
    {
        await using var db =
            CreateDb();

        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var target =
            Guid.NewGuid();

        await SeedUserAsync(
            service,
            target,
            "user-1");

        await SeedGroupAsync(
            service,
            target,
            "group-1");

        var relationshipId =
            "group:group-1:member:user:user-1";

        var payload =
            new ComplianceGroupMembershipObservationPayload
            {
                GroupSourceKey =
                    ComplianceOperationsSourceKeys
                        .Entra,

                GroupSourceObjectId =
                    "group-1",

                MemberKind =
                    ComplianceOperationsPrincipalKinds
                        .User,

                MemberSourceKey =
                    ComplianceOperationsSourceKeys
                        .Entra,

                MemberSourceObjectId =
                    "user-1",

                MembershipType =
                    "Direct",

                SourceRelationshipId =
                    relationshipId
            };

        var accepted =
            await service.AcceptObservationAsync(
                Observation(
                    target,
                    ComplianceOperationsSourceObjectKinds
                        .GroupMembership,
                    relationshipId,
                    "membership-current",
                    payload));

        Assert.NotNull(
            accepted.CanonicalObjectId);

        var current =
            Assert.Single(
                await db
                    .Set<ComplianceGroupMembership>()
                    .ToArrayAsync());

        Assert.True(
            current.IsCurrent);

        var deleted =
            await service.AcceptObservationAsync(
                Tombstone(
                    target,
                    ComplianceOperationsSourceObjectKinds
                        .GroupMembership,
                    relationshipId,
                    "membership-deleted"));

        Assert.Equal(
            ComplianceOperationsObservationDispositions
                .Deleted,
            deleted.Disposition);

        var persisted =
            Assert.Single(
                await db
                    .Set<ComplianceGroupMembership>()
                    .ToArrayAsync());

        Assert.False(
            persisted.IsCurrent);

        Assert.Equal(
            accepted.CanonicalObjectId,
            deleted.CanonicalObjectId);

        var observations =
            await db
                .Set<ComplianceSourceObservation>()
                .Where(
                    value =>
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .GroupMembership)
                .OrderBy(
                    value =>
                        value.IngestedAtUtc)
                .ToArrayAsync();

        Assert.Equal(
            2,
            observations.Length);

        Assert.False(
            observations[0].IsDeleted);

        Assert.True(
            observations[1].IsDeleted);
    }

    [Fact]
    public async Task
        Group_owner_tombstone_marks_canonical_relationship_not_current()
    {
        await using var db =
            CreateDb();

        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var target =
            Guid.NewGuid();

        await SeedUserAsync(
            service,
            target,
            "owner-1");

        await SeedGroupAsync(
            service,
            target,
            "group-1");

        var relationshipId =
            "group:group-1:owner:user:owner-1";

        var payload =
            new ComplianceGroupOwnerObservationPayload
            {
                GroupSourceKey =
                    ComplianceOperationsSourceKeys
                        .Entra,

                GroupSourceObjectId =
                    "group-1",

                UserSourceKey =
                    ComplianceOperationsSourceKeys
                        .Entra,

                UserSourceObjectId =
                    "owner-1",

                SourceRelationshipId =
                    relationshipId
            };

        var accepted =
            await service.AcceptObservationAsync(
                Observation(
                    target,
                    ComplianceOperationsSourceObjectKinds
                        .GroupOwner,
                    relationshipId,
                    "owner-current",
                    payload));

        Assert.NotNull(
            accepted.CanonicalObjectId);

        var current =
            Assert.Single(
                await db
                    .Set<ComplianceGroupOwner>()
                    .ToArrayAsync());

        Assert.True(
            current.IsCurrent);

        var deleted =
            await service.AcceptObservationAsync(
                Tombstone(
                    target,
                    ComplianceOperationsSourceObjectKinds
                        .GroupOwner,
                    relationshipId,
                    "owner-deleted"));

        Assert.Equal(
            ComplianceOperationsObservationDispositions
                .Deleted,
            deleted.Disposition);

        var persisted =
            Assert.Single(
                await db
                    .Set<ComplianceGroupOwner>()
                    .ToArrayAsync());

        Assert.False(
            persisted.IsCurrent);

        Assert.Equal(
            accepted.CanonicalObjectId,
            deleted.CanonicalObjectId);

        Assert.Equal(
            2,
            await db
                .Set<ComplianceSourceObservation>()
                .CountAsync(
                    value =>
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .GroupOwner));
    }

    [Fact]
    public async Task
        Privileged_assignment_tombstone_marks_assignment_not_current_and_versions_it()
    {
        await using var db =
            CreateDb();

        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var target =
            Guid.NewGuid();

        await SeedUserAsync(
            service,
            target,
            "admin-1");

        var assignmentId =
            "privilege:active:assignment-1:direct:admin-1";

        var payload =
            new CompliancePrivilegedAssignmentObservationPayload
            {
                UserSourceKey =
                    ComplianceOperationsSourceKeys
                        .Entra,

                UserSourceObjectId =
                    "admin-1",

                SourceAssignmentId =
                    assignmentId,

                RoleStableKey =
                    "entra.global-administrator",

                RoleDisplayName =
                    "Global Administrator",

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
                    false,

                AssignmentDateUtc =
                    DateTime.UtcNow.AddDays(
                        -10)
            };

        var accepted =
            await service.AcceptObservationAsync(
                Observation(
                    target,
                    ComplianceOperationsSourceObjectKinds
                        .PrivilegedAssignment,
                    assignmentId,
                    "privilege-current",
                    payload));

        Assert.NotNull(
            accepted.CanonicalObjectId);

        var current =
            Assert.Single(
                await db
                    .Set<CompliancePrivilegedAssignment>()
                    .ToArrayAsync());

        Assert.True(
            current.IsCurrent);

        Assert.Equal(
            1,
            current.Version);

        var originalToken =
            current.ConcurrencyToken;

        var deleted =
            await service.AcceptObservationAsync(
                Tombstone(
                    target,
                    ComplianceOperationsSourceObjectKinds
                        .PrivilegedAssignment,
                    assignmentId,
                    "privilege-deleted"));

        Assert.Equal(
            ComplianceOperationsObservationDispositions
                .Deleted,
            deleted.Disposition);

        var persisted =
            Assert.Single(
                await db
                    .Set<CompliancePrivilegedAssignment>()
                    .ToArrayAsync());

        Assert.False(
            persisted.IsCurrent);

        Assert.Equal(
            2,
            persisted.Version);

        Assert.NotEqual(
            originalToken,
            persisted.ConcurrencyToken);

        Assert.Equal(
            accepted.CanonicalObjectId,
            deleted.CanonicalObjectId);

        var latest =
            await db
                .Set<ComplianceSourceObservation>()
                .Where(
                    value =>
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .PrivilegedAssignment)
                .OrderByDescending(
                    value =>
                        value.IngestedAtUtc)
                .FirstAsync();

        Assert.True(
            latest.IsDeleted);
    }

    private static async Task SeedUserAsync(
        ComplianceOperationsInventoryIngestionTenantService
            service,
        Guid target,
        string sourceObjectId)
    {
        var payload =
            new ComplianceUserObservationPayload
            {
                DisplayName =
                    sourceObjectId,

                UserPrincipalName =
                    $"{sourceObjectId}@example.test",

                UserType =
                    "Member",

                Status =
                    "Enabled"
            };

        _ =
            await service.AcceptObservationAsync(
                Observation(
                    target,
                    ComplianceOperationsSourceObjectKinds
                        .User,
                    sourceObjectId,
                    $"seed-user:{sourceObjectId}",
                    payload));
    }

    private static async Task SeedGroupAsync(
        ComplianceOperationsInventoryIngestionTenantService
            service,
        Guid target,
        string sourceObjectId)
    {
        var payload =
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
            };

        _ =
            await service.AcceptObservationAsync(
                Observation(
                    target,
                    ComplianceOperationsSourceObjectKinds
                        .Group,
                    sourceObjectId,
                    $"seed-group:{sourceObjectId}",
                    payload));
    }

    private static AcceptComplianceSourceObservationCommand
        Observation(
            Guid target,
            string objectKind,
            string sourceObjectId,
            string idempotencyKey,
            object payload)
    {
        return new(
            target,
            ComplianceOperationsSourceKeys
                .Entra,
            Authority,
            objectKind,
            sourceObjectId,
            idempotencyKey,
            JsonSerializer.Serialize(
                payload,
                payload.GetType(),
                JsonOptions),
            TechnicalMetadataJson:
                """
                {
                  "collector": "ComplianceEntraIngestionTombstoneTests"
                }
                """,
            ObservedAtUtc:
                DateTime.UtcNow,
            IsDeleted:
                false);
    }

    private static AcceptComplianceSourceObservationCommand
        Tombstone(
            Guid target,
            string objectKind,
            string sourceObjectId,
            string idempotencyKey)
    {
        return new(
            target,
            ComplianceOperationsSourceKeys
                .Entra,
            Authority,
            objectKind,
            sourceObjectId,
            idempotencyKey,
            "{}",
            TechnicalMetadataJson:
                """
                {
                  "collector": "ComplianceEntraIngestionTombstoneTests",
                  "graphChange": "Removed"
                }
                """,
            ObservedAtUtc:
                DateTime.UtcNow,
            IsDeleted:
                true);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240dg3c-tombstones-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }
}