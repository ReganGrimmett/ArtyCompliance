using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsClassificationGovernanceServiceTests
{
    [Fact]
    public async Task
        User_classification_persists_current_state_history_and_change_lineage()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target);

        db.Add(user);

        await db.SaveChangesAsync();

        var originalToken =
            user.ConcurrencyToken;

        var service =
            Service(
                DirectContext(
                    target));

        var result =
            await service.SetUserClassificationAsync(
                db,
                target,
                user.Id,
                new(
                    originalToken,
                    ComplianceUserClassificationKeys.Cui,
                    "Confirmed CUI boundary."));

        Assert.Equal(
            ComplianceUserClassificationKeys.Cui,
            user.ClassificationKey);

        Assert.Equal(
            2,
            user.Version);

        Assert.NotEqual(
            originalToken,
            user.ConcurrencyToken);

        var history =
            Assert.Single(
                await db
                    .Set<ComplianceUserClassificationHistory>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceUserClassificationKeys.Unclassified,
            history.PreviousClassificationKey);

        Assert.Equal(
            ComplianceUserClassificationKeys.Cui,
            history.ClassificationKey);

        Assert.Equal(
            target,
            history.ActorOrganizationId);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            history.AccessPath);

        Assert.Null(
            history.ChangeReviewId);

        var change =
            Assert.Single(
                await db
                    .Set<ComplianceNormalizedChange>()
                    .ToArrayAsync());

        Assert.Equal(
            history.Id,
            change.UserClassificationHistoryId);

        Assert.Null(
            change.DeviceClassificationHistoryId);

        Assert.Equal(
            ComplianceOperationsClassificationChangeContracts
                .UserChangeType,
            change.ChangeType);

        Assert.Equal(
            history.Id,
            result.ClassificationHistoryId);

        Assert.Equal(
            change.Id,
            result.NormalizedChangeId);
    }

    [Fact]
    public async Task
        Device_classification_persists_current_state_history_and_change_lineage()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var device =
            Device(
                target);

        db.Add(device);

        await db.SaveChangesAsync();

        var originalToken =
            device.ConcurrencyToken;

        var service =
            Service(
                DirectContext(
                    target));

        var result =
            await service.SetDeviceClassificationAsync(
                db,
                target,
                device.Id,
                new(
                    originalToken,
                    ComplianceDeviceClassificationKeys.Gfe,
                    "Government furnished device."));

        Assert.Equal(
            ComplianceDeviceClassificationKeys.Gfe,
            device.ClassificationKey);

        Assert.Equal(
            2,
            device.Version);

        Assert.NotEqual(
            originalToken,
            device.ConcurrencyToken);

        var history =
            Assert.Single(
                await db
                    .Set<ComplianceDeviceClassificationHistory>()
                    .ToArrayAsync());

        var change =
            Assert.Single(
                await db
                    .Set<ComplianceNormalizedChange>()
                    .ToArrayAsync());

        Assert.Equal(
            history.Id,
            change.DeviceClassificationHistoryId);

        Assert.Null(
            change.UserClassificationHistoryId);

        Assert.Equal(
            ComplianceOperationsClassificationChangeContracts
                .DeviceChangeType,
            change.ChangeType);

        Assert.Equal(
            history.Id,
            result.ClassificationHistoryId);
    }

    [Fact]
    public async Task
        Entering_user_out_of_scope_requires_justification()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target);

        db.Add(user);

        await db.SaveChangesAsync();

        var error =
            await Assert.ThrowsAsync<
                ComplianceOperationsClassificationGovernanceException>(
                    () =>
                        Service(
                                DirectContext(
                                    target))
                            .SetUserClassificationAsync(
                                db,
                                target,
                                user.Id,
                                new(
                                    user.ConcurrencyToken,
                                    ComplianceUserClassificationKeys
                                        .OutOfScope,
                                    null)));

        Assert.Equal(
            422,
            error.StatusCode);

        Assert.Equal(
            "classification.oos.reason-required",
            error.Code);

        Assert.Empty(
            db.Set<ComplianceUserClassificationHistory>());

        Assert.Empty(
            db.Set<ComplianceNormalizedChange>());
    }

    [Fact]
    public async Task
        Leaving_device_out_of_scope_requires_justification()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var device =
            Device(
                target);

        device.ClassificationKey =
            ComplianceDeviceClassificationKeys
                .OutOfScope;

        db.Add(device);

        await db.SaveChangesAsync();

        var error =
            await Assert.ThrowsAsync<
                ComplianceOperationsClassificationGovernanceException>(
                    () =>
                        Service(
                                DirectContext(
                                    target))
                            .SetDeviceClassificationAsync(
                                db,
                                target,
                                device.Id,
                                new(
                                    device.ConcurrencyToken,
                                    ComplianceDeviceClassificationKeys.Cui,
                                    "   ")));

        Assert.Equal(
            422,
            error.StatusCode);

        Assert.Equal(
            "classification.oos.reason-required",
            error.Code);
    }

    [Fact]
    public async Task
        Invalid_user_classification_is_rejected()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target);

        db.Add(user);

        await db.SaveChangesAsync();

        var error =
            await Assert.ThrowsAsync<
                ComplianceOperationsClassificationGovernanceException>(
                    () =>
                        Service(
                                DirectContext(
                                    target))
                            .SetUserClassificationAsync(
                                db,
                                target,
                                user.Id,
                                new(
                                    user.ConcurrencyToken,
                                    "SA",
                                    null)));

        Assert.Equal(
            422,
            error.StatusCode);

        Assert.Equal(
            "classification.user.key-invalid",
            error.Code);
    }

    [Fact]
    public async Task
        Invalid_device_classification_is_rejected()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var device =
            Device(
                target);

        db.Add(device);

        await db.SaveChangesAsync();

        var error =
            await Assert.ThrowsAsync<
                ComplianceOperationsClassificationGovernanceException>(
                    () =>
                        Service(
                                DirectContext(
                                    target))
                            .SetDeviceClassificationAsync(
                                db,
                                target,
                                device.Id,
                                new(
                                    device.ConcurrencyToken,
                                    "Unknown",
                                    null)));

        Assert.Equal(
            422,
            error.StatusCode);

        Assert.Equal(
            "classification.device.key-invalid",
            error.Code);
    }

    [Fact]
    public async Task
        User_concurrency_token_is_required_and_must_match()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target);

        db.Add(user);

        await db.SaveChangesAsync();

        var error =
            await Assert.ThrowsAsync<
                ComplianceOperationsClassificationGovernanceException>(
                    () =>
                        Service(
                                DirectContext(
                                    target))
                            .SetUserClassificationAsync(
                                db,
                                target,
                                user.Id,
                                new(
                                    Guid.NewGuid(),
                                    ComplianceUserClassificationKeys.Cui,
                                    null)));

        Assert.Equal(
            409,
            error.StatusCode);

        Assert.Equal(
            "classification.concurrency.conflict",
            error.Code);
    }

    [Fact]
    public async Task
        Device_concurrency_token_is_required_and_must_match()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var device =
            Device(
                target);

        db.Add(device);

        await db.SaveChangesAsync();

        var error =
            await Assert.ThrowsAsync<
                ComplianceOperationsClassificationGovernanceException>(
                    () =>
                        Service(
                                DirectContext(
                                    target))
                            .SetDeviceClassificationAsync(
                                db,
                                target,
                                device.Id,
                                new(
                                    Guid.Empty,
                                    ComplianceDeviceClassificationKeys.Cui,
                                    null)));

        Assert.Equal(
            409,
            error.StatusCode);
    }

    [Fact]
    public async Task
        Unchanged_classification_does_not_create_history()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target);

        db.Add(user);

        await db.SaveChangesAsync();

        var error =
            await Assert.ThrowsAsync<
                ComplianceOperationsClassificationGovernanceException>(
                    () =>
                        Service(
                                DirectContext(
                                    target))
                            .SetUserClassificationAsync(
                                db,
                                target,
                                user.Id,
                                new(
                                    user.ConcurrencyToken,
                                    ComplianceUserClassificationKeys
                                        .Unclassified,
                                    null)));

        Assert.Equal(
            409,
            error.StatusCode);

        Assert.Equal(
            "classification.user.unchanged",
            error.Code);

        Assert.Empty(
            db.Set<ComplianceUserClassificationHistory>());
    }

    [Fact]
    public async Task
        Provider_delegated_assessor_preserves_actor_and_grant_provenance()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            Guid.NewGuid();

        var grant =
            Guid.NewGuid();

        var user =
            User(
                target);

        db.Add(user);

        await db.SaveChangesAsync();

        var current =
            Context(
                target,
                actor,
                AccessPath.ProviderDelegated,
                AccessDesignation.Assessor,
                grant);

        await Service(current)
            .SetUserClassificationAsync(
                db,
                target,
                user.Id,
                new(
                    user.ConcurrencyToken,
                    ComplianceUserClassificationKeys.Spa,
                    null));

        var history =
            Assert.Single(
                db.Set<ComplianceUserClassificationHistory>());

        Assert.Equal(
            actor,
            history.ActorOrganizationId);

        Assert.Equal(
            grant,
            history.AccessGrantId);

        Assert.Equal(
            AccessPath.ProviderDelegated.ToString(),
            history.AccessPath);

        Assert.Equal(
            AccessDesignation.Assessor.ToString(),
            history.Designation);
    }

    [Fact]
    public async Task
        External_assessor_is_fail_closed_even_with_all_permissions()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target);

        db.Add(user);

        await db.SaveChangesAsync();

        var current =
            new ActiveSecurityContext(
                Guid.NewGuid(),
                target,
                null,
                null,
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                Guid.NewGuid(),
                ArtyPermissions.All
                    .ToHashSet(
                        StringComparer.Ordinal));

        Assert.False(
            ComplianceOperationsTargetPolicy.Matches(
                current,
                new ComplianceOperationsTarget(
                    ComplianceOperationsTarget.Organization,
                    target)));

        var error =
            await Assert.ThrowsAsync<
                ComplianceOperationsClassificationGovernanceException>(
                    () =>
                        Service(current)
                            .SetUserClassificationAsync(
                                db,
                                target,
                                user.Id,
                                new(
                                    user.ConcurrencyToken,
                                    ComplianceUserClassificationKeys.Cui,
                                    null)));

        Assert.Equal(
            403,
            error.StatusCode);

        Assert.Equal(
            "classification.security.target-denied",
            error.Code);
    }

    [Fact]
    public async Task
        Deleted_user_is_not_mutable()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target);

        user.IsDeleted =
            true;

        db.Add(user);

        await db.SaveChangesAsync();

        var error =
            await Assert.ThrowsAsync<
                ComplianceOperationsClassificationGovernanceException>(
                    () =>
                        Service(
                                DirectContext(
                                    target))
                            .SetUserClassificationAsync(
                                db,
                                target,
                                user.Id,
                                new(
                                    user.ConcurrencyToken,
                                    ComplianceUserClassificationKeys.Cui,
                                    null)));

        Assert.Equal(
            404,
            error.StatusCode);
    }

    [Fact]
    public async Task
        Classification_reason_is_bounded()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target);

        db.Add(user);

        await db.SaveChangesAsync();

        var error =
            await Assert.ThrowsAsync<
                ComplianceOperationsClassificationGovernanceException>(
                    () =>
                        Service(
                                DirectContext(
                                    target))
                            .SetUserClassificationAsync(
                                db,
                                target,
                                user.Id,
                                new(
                                    user.ConcurrencyToken,
                                    ComplianceUserClassificationKeys.Cui,
                                    new string(
                                        'x',
                                        ComplianceOperationsClassificationChangeContracts
                                            .MaximumReasonLength +
                                        1))));

        Assert.Equal(
            422,
            error.StatusCode);

        Assert.Equal(
            "classification.reason.too-long",
            error.Code);
    }

    [Fact]
    public async Task
        Out_of_scope_change_with_reason_is_persisted()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var device =
            Device(
                target);

        db.Add(device);

        await db.SaveChangesAsync();

        await Service(
                DirectContext(
                    target))
            .SetDeviceClassificationAsync(
                db,
                target,
                device.Id,
                new(
                    device.ConcurrencyToken,
                    ComplianceDeviceClassificationKeys
                        .OutOfScope,
                    "Removed from the governed assessment boundary."));

        var history =
            Assert.Single(
                db.Set<ComplianceDeviceClassificationHistory>());

        Assert.Equal(
            "Removed from the governed assessment boundary.",
            history.Reason);
    }

    private static
        ComplianceOperationsClassificationGovernanceService
        Service(
            ActiveSecurityContext current) =>
        new(
            new CurrentSecurityContext(
                current));

    private static ActiveSecurityContext
        DirectContext(
            Guid target) =>
        Context(
            target,
            target,
            AccessPath.DirectMember,
            null,
            null);

    private static ActiveSecurityContext Context(
        Guid target,
        Guid? actor,
        AccessPath accessPath,
        AccessDesignation? designation,
        Guid? accessGrantId)
    {
        return new(
            Guid.NewGuid(),
            target,
            actor,
            null,
            accessPath,
            designation,
            accessGrantId,
            new HashSet<string>(
                new[]
                {
                    P.Workspace.View,
                    P.Users.View,
                    P.Users.Classify,
                    P.Devices.View,
                    P.Devices.Classify
                },
                StringComparer.Ordinal));
    }

    private static ComplianceUser User(
        Guid target)
    {
        var now =
            DateTime.UtcNow;

        return new()
        {
            Id =
                Guid.NewGuid(),

            TargetOrganizationId =
                target,

            DisplayName =
                "Classification Test User",

            UserType =
                "Member",

            Status =
                "Enabled",

            ClassificationKey =
                ComplianceUserClassificationKeys
                    .Unclassified,

            Version =
                1,

            ConcurrencyToken =
                Guid.NewGuid(),

            FirstObservedAtUtc =
                now,

            LastObservedAtUtc =
                now,

            IsDeleted =
                false,

            CreatedAtUtc =
                now,

            UpdatedAtUtc =
                now
        };
    }

    private static ComplianceDevice Device(
        Guid target)
    {
        var now =
            DateTime.UtcNow;

        return new()
        {
            Id =
                Guid.NewGuid(),

            TargetOrganizationId =
                target,

            DisplayName =
                "Classification Test Device",

            ClassificationKey =
                ComplianceDeviceClassificationKeys
                    .Unclassified,

            Version =
                1,

            ConcurrencyToken =
                Guid.NewGuid(),

            FirstObservedAtUtc =
                now,

            LastObservedAtUtc =
                now,

            IsDeleted =
                false,

            CreatedAtUtc =
                now,

            UpdatedAtUtc =
                now
        };
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240obr32fc2-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private sealed class CurrentSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext
            _current;

        public CurrentSecurityContext(
            ActiveSecurityContext current)
        {
            _current =
                current;
        }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken =
                    default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            return Task.FromResult<
                ActiveSecurityContext?>(
                    _current);
        }
    }
}