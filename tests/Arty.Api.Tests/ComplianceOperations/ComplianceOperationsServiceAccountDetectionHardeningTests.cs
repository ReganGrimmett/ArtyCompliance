using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsServiceAccountDetectionHardeningTests
{
    [Fact]
    public async Task
        Configured_name_pattern_creates_possible_profile()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            AddUser(
                db,
                target,
                "robot-prod",
                "robot-prod@example.invalid");

        await db.SaveChangesAsync();

        var service =
            new ComplianceOperationsServiceAccountDetectionService();

        var changed =
            await service.EvaluateUserAsync(
                db,
                target,
                user.Id,
                Rules(
                    threshold:
                        2,
                    patterns:
                    [
                        "^robot-"
                    ]),
                suppliedSignals:
                    null,
                replacingUserBindingId:
                    null,
                DateTime.UtcNow);

        Assert.True(
            changed);

        await db.SaveChangesAsync();

        var profile =
            Assert.Single(
                await db
                    .Set<ComplianceServiceAccountProfile>()
                    .ToArrayAsync());

        Assert.True(
            profile.IsActive);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Possible,
            profile.DetectionStatus);

        Assert.Contains(
            "name-pattern",
            profile.CandidateSignalsJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task
        Pattern_change_deactivates_and_reactivates_same_profile()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            AddUser(
                db,
                target,
                "svc-reporting",
                "svc-reporting@example.invalid");

        await db.SaveChangesAsync();

        var service =
            new ComplianceOperationsServiceAccountDetectionService();

        await service.EvaluateUserAsync(
            db,
            target,
            user.Id,
            Rules(
                patterns:
                [
                    "svc"
                ]),
            null,
            null,
            DateTime.UtcNow);

        await db.SaveChangesAsync();

        var profile =
            Assert.Single(
                await db
                    .Set<ComplianceServiceAccountProfile>()
                    .ToArrayAsync());

        var profileId =
            profile.Id;

        Assert.True(
            profile.IsActive);

        await service.EvaluateUserAsync(
            db,
            target,
            user.Id,
            Rules(
                patterns:
                [
                    "^never-match$"
                ]),
            null,
            null,
            DateTime.UtcNow);

        await db.SaveChangesAsync();

        Assert.False(
            profile.IsActive);

        Assert.Equal(
            "[]",
            profile.CandidateSignalsJson);

        await service.EvaluateUserAsync(
            db,
            target,
            user.Id,
            Rules(
                patterns:
                [
                    "svc"
                ]),
            null,
            null,
            DateTime.UtcNow);

        await db.SaveChangesAsync();

        Assert.True(
            profile.IsActive);

        Assert.Equal(
            profileId,
            profile.Id);
    }

    [Fact]
    public async Task
        Threshold_change_recalculates_possible_and_likely()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            AddUser(
                db,
                target,
                "svc-automation",
                "svc-automation@example.invalid");

        await db.SaveChangesAsync();

        var service =
            new ComplianceOperationsServiceAccountDetectionService();

        await service.EvaluateUserAsync(
            db,
            target,
            user.Id,
            Rules(
                threshold:
                    2),
            null,
            null,
            DateTime.UtcNow);

        await db.SaveChangesAsync();

        var profile =
            Assert.Single(
                await db
                    .Set<ComplianceServiceAccountProfile>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Possible,
            profile.DetectionStatus);

        await service.EvaluateUserAsync(
            db,
            target,
            user.Id,
            Rules(
                threshold:
                    1),
            null,
            null,
            DateTime.UtcNow);

        await db.SaveChangesAsync();

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Likely,
            profile.DetectionStatus);
    }

    [Fact]
    public async Task
        Disabling_name_signal_deactivates_automatic_profile()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            AddUser(
                db,
                target,
                "svc-disabled-signal",
                null);

        await db.SaveChangesAsync();

        var service =
            new ComplianceOperationsServiceAccountDetectionService();

        await service.EvaluateUserAsync(
            db,
            target,
            user.Id,
            Rules(),
            null,
            null,
            DateTime.UtcNow);

        await db.SaveChangesAsync();

        var profile =
            Assert.Single(
                await db
                    .Set<ComplianceServiceAccountProfile>()
                    .ToArrayAsync());

        var rules =
            Rules();

        rules.EnabledSignalKeys =
        [
            "sign-in-pattern"
        ];

        rules.NamePatterns =
            [];

        rules.CandidateThreshold =
            1;

        await service.EvaluateUserAsync(
            db,
            target,
            user.Id,
            rules,
            null,
            null,
            DateTime.UtcNow);

        await db.SaveChangesAsync();

        Assert.False(
            profile.IsActive);
    }

    [Fact]
    public async Task
        Exclusion_deactivates_existing_automatic_profile()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            AddUser(
                db,
                target,
                "svc-excluded",
                null);

        await db.SaveChangesAsync();

        var service =
            new ComplianceOperationsServiceAccountDetectionService();

        await service.EvaluateUserAsync(
            db,
            target,
            user.Id,
            Rules(),
            null,
            null,
            DateTime.UtcNow);

        await db.SaveChangesAsync();

        var profile =
            Assert.Single(
                await db
                    .Set<ComplianceServiceAccountProfile>()
                    .ToArrayAsync());

        var excluded =
            Rules();

        excluded.ExcludedCanonicalUserIds =
        [
            user.Id
        ];

        await service.EvaluateUserAsync(
            db,
            target,
            user.Id,
            excluded,
            null,
            null,
            DateTime.UtcNow);

        await db.SaveChangesAsync();

        Assert.False(
            profile.IsActive);
    }

    [Fact]
    public async Task
        Confirmed_decision_stays_active_when_signals_disappear()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            AddUser(
                db,
                target,
                "ordinary-human-name",
                null);

        var profile =
            AddProfile(
                db,
                target,
                user.Id,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Confirmed,
                ComplianceOperationsServiceAccountSubtypes
                    .Automation);

        await db.SaveChangesAsync();

        var service =
            new ComplianceOperationsServiceAccountDetectionService();

        await service.EvaluateUserAsync(
            db,
            target,
            user.Id,
            Rules(
                patterns:
                [
                    "^never$"
                ]),
            null,
            null,
            DateTime.UtcNow);

        await db.SaveChangesAsync();

        Assert.True(
            profile.IsActive);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Confirmed,
            profile.DetectionStatus);

        Assert.Equal(
            ComplianceOperationsServiceAccountSubtypes
                .Automation,
            profile.Subtype);

        Assert.Equal(
            "[]",
            profile.CandidateSignalsJson);
    }

    [Fact]
    public async Task
        Not_service_account_decision_remains_sticky()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            AddUser(
                db,
                target,
                "svc-human",
                null);

        var profile =
            AddProfile(
                db,
                target,
                user.Id,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .NotServiceAccount,
                subtype:
                    null);

        await db.SaveChangesAsync();

        var service =
            new ComplianceOperationsServiceAccountDetectionService();

        await service.EvaluateUserAsync(
            db,
            target,
            user.Id,
            Rules(),
            null,
            null,
            DateTime.UtcNow);

        await db.SaveChangesAsync();

        Assert.False(
            profile.IsActive);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .NotServiceAccount,
            profile.DetectionStatus);
    }

    [Fact]
    public async Task
        Current_privileged_assignment_is_recomputed_as_signal()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            AddUser(
                db,
                target,
                "ordinary-user",
                null);

        db.Set<CompliancePrivilegedAssignment>()
            .Add(
                new CompliancePrivilegedAssignment
                {
                    TargetOrganizationId =
                        target,

                    ComplianceUserId =
                        user.Id,

                    SourceKey =
                        ComplianceOperationsSourceKeys.Entra,

                    SourceAuthorityKey =
                        "tenant",

                    SourceAssignmentId =
                        "assignment-1",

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

                    IsCurrent =
                        true,

                    ContentFingerprint =
                        new string(
                            'a',
                            64),

                    Version =
                        1,

                    ConcurrencyToken =
                        Guid.NewGuid()
                });

        await db.SaveChangesAsync();

        var rules =
            Rules();

        rules.EnabledSignalKeys =
        [
            "privileged-assignment"
        ];

        rules.NamePatterns =
            [];

        rules.CandidateThreshold =
            1;

        var service =
            new ComplianceOperationsServiceAccountDetectionService();

        await service.EvaluateUserAsync(
            db,
            target,
            user.Id,
            rules,
            null,
            null,
            DateTime.UtcNow);

        await db.SaveChangesAsync();

        var profile =
            Assert.Single(
                await db
                    .Set<ComplianceServiceAccountProfile>()
                    .ToArrayAsync());

        Assert.True(
            profile.IsActive);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Likely,
            profile.DetectionStatus);

        Assert.Contains(
            "privileged-assignment",
            profile.CandidateSignalsJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Invalid_configured_name_pattern_is_rejected()
    {
        var rules =
            Rules();

        rules.NamePatterns =
        [
            "["
        ];

        var json =
            JsonSerializer.SerializeToElement(
                rules,
                ComplianceOperationsSettingsDefaults
                    .JsonOptions);

        var exception =
            Assert.Throws<
                ComplianceOperationsSettingsValidationException>(
                    () =>
                        ComplianceOperationsSettingsSchema
                            .Normalize(
                                ComplianceOperationsSettingsSectionKeys
                                    .ServiceAccountRules,
                                json));

        Assert.Equal(
            "compliance.settings.service_accounts.name_pattern_invalid",
            exception.Code);
    }

    [Fact]
    public void Enabled_name_signal_requires_pattern()
    {
        var rules =
            Rules();

        rules.NamePatterns =
            [];

        var json =
            JsonSerializer.SerializeToElement(
                rules,
                ComplianceOperationsSettingsDefaults
                    .JsonOptions);

        var exception =
            Assert.Throws<
                ComplianceOperationsSettingsValidationException>(
                    () =>
                        ComplianceOperationsSettingsSchema
                            .Normalize(
                                ComplianceOperationsSettingsSectionKeys
                                    .ServiceAccountRules,
                                json));

        Assert.Equal(
            "compliance.settings.service_accounts.name_pattern_required",
            exception.Code);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    $"step240gef1-{Guid.NewGuid():N}")
                .Options;

        return new TenantDbContext(
            options);
    }

    private static ComplianceUser AddUser(
        TenantDbContext db,
        Guid targetOrganizationId,
        string displayName,
        string? upn)
    {
        var user =
            new ComplianceUser
            {
                TargetOrganizationId =
                    targetOrganizationId,

                DisplayName =
                    displayName,

                UserPrincipalName =
                    upn,

                UserType =
                    "Member",

                Status =
                    "Enabled",

                ClassificationKey =
                    "Unclassified",

                AggregateFingerprint =
                    new string(
                        'b',
                        64),

                Version =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedAtUtc =
                    DateTime.UtcNow,

                UpdatedAtUtc =
                    DateTime.UtcNow
            };

        db.Set<ComplianceUser>()
            .Add(
                user);

        return user;
    }

    private static ComplianceServiceAccountProfile AddProfile(
        TenantDbContext db,
        Guid targetOrganizationId,
        Guid userId,
        string detectionStatus,
        string? subtype)
    {
        var profile =
            new ComplianceServiceAccountProfile
            {
                TargetOrganizationId =
                    targetOrganizationId,

                ComplianceUserId =
                    userId,

                DetectionStatus =
                    detectionStatus,

                CandidateSignalsJson =
                    "[]",

                IsActive =
                    true,

                Subtype =
                    subtype,

                CreatedAtUtc =
                    DateTime.UtcNow,

                UpdatedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<ComplianceServiceAccountProfile>()
            .Add(
                profile);

        return profile;
    }

    private static ComplianceServiceAccountRulesConfiguration Rules(
        int threshold = 2,
        IReadOnlyList<string>? patterns = null) =>
        new()
        {
            EnabledSignalKeys =
                ComplianceOperationsSettingsDefaults
                    .ServiceAccountSignalKeys
                    .ToList(),

            NamePatterns =
                patterns?.ToList() ??
                ComplianceOperationsSettingsDefaults
                    .DefaultServiceAccountNamePatterns
                    .ToList(),

            CandidateThreshold =
                threshold,

            ExcludedCanonicalUserIds =
                []
        };
}