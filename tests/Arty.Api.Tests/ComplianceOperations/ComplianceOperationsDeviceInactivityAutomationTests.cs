using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Findings;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsDeviceInactivityAutomationTests
{
    [Fact]
    public void Condition_key_is_scoped_to_device_and_threshold()
    {
        var deviceId =
            Guid.Parse(
                "11111111-2222-3333-4444-555555555555");

        Assert.Equal(
            "device.inactive:" +
            deviceId.ToString("N") +
            ":days:30",
            ComplianceOperationsDeviceInactivityRules
                .BuildConditionKey(
                    deviceId,
                    30));

        Assert.NotEqual(
            ComplianceOperationsDeviceInactivityRules
                .BuildConditionKey(
                    deviceId,
                    30),
            ComplianceOperationsDeviceInactivityRules
                .BuildConditionKey(
                    deviceId,
                    60));
    }

    [Fact]
    public void Effective_activity_prefers_Intune_last_check_in()
    {
        var observed =
            Utc(
                2026,
                9,
                17);

        var checkIn =
            Utc(
                2026,
                7,
                1);

        var device =
            new ComplianceDevice
            {
                LastObservedAtUtc =
                    observed,

                IntuneLastCheckInAtUtc =
                    checkIn
            };

        Assert.Equal(
            checkIn,
            ComplianceOperationsDeviceInactivityRules
                .ResolveActivityAtUtc(
                    device));

        Assert.Equal(
            ComplianceOperationsDeviceInactivityRules
                .IntuneActivityBasis,
            ComplianceOperationsDeviceInactivityRules
                .ResolveActivityBasis(
                    device));
    }

    [Fact]
    public async Task Breach_creates_one_condition_Finding_link_and_assignment()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assignedUser =
            Guid.NewGuid();

        var now =
            Utc(
                2026,
                9,
                17);

        var device =
            Device(
                target,
                now.AddDays(-45));

        db.Add(device);

        await db.SaveChangesAsync();

        var result =
            await Service()
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    target,
                    Rules(30),
                    Responsibilities(
                        target,
                        assignedUser),
                    now);

        await db.SaveChangesAsync();

        Assert.Equal(1, result.Activated);
        Assert.Equal(1, result.FindingsCreated);
        Assert.Equal(1, result.DeviceLinksCreated);
        Assert.Equal(1, result.AssignmentsUpdated);

        var condition =
            Assert.Single(
                await db
                    .Set<ComplianceAutomationCondition>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsAutomationConditionStates.Active,
            condition.State);

        Assert.Equal(
            ComplianceOperationsAutomationRuleKeys.DeviceInactive,
            condition.RuleKey);

        var finding =
            Assert.Single(
                await db
                    .Set<AssessmentFinding>()
                    .ToArrayAsync());

        Assert.Equal(
            finding.Id,
            condition.FindingId);

        Assert.Null(
            finding.AssessmentId);

        Assert.Equal(
            ComplianceOperationsAutomationFindingContracts.SourceType,
            finding.SourceType);

        Assert.Equal(
            ComplianceSettingsPrincipalKinds.User,
            finding.AssignedPrincipalKind);

        Assert.Equal(
            target,
            finding.AssignedPrincipalOrganizationId);

        Assert.Equal(
            assignedUser,
            finding.AssignedPrincipalId);

        var link =
            Assert.Single(
                await db
                    .Set<AssessmentFindingLink>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsAutomationFindingContracts.DeviceLinkType,
            link.LinkType);

        Assert.Equal(
            device.Id,
            link.TargetId);

        Assert.Null(
            link.CreatedByUserId);
    }

    [Fact]
    public async Task Repeated_active_evaluation_is_idempotent()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var now =
            Utc(
                2026,
                9,
                17);

        db.Add(
            Device(
                target,
                now.AddDays(-45)));

        await db.SaveChangesAsync();

        var service =
            Service();

        _ =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    target,
                    Rules(30),
                    Responsibilities(),
                    now);

        await db.SaveChangesAsync();

        var second =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    target,
                    Rules(30),
                    Responsibilities(),
                    now.AddMinutes(5));

        await db.SaveChangesAsync();

        Assert.Equal(0, second.Activated);
        Assert.Equal(0, second.FindingsCreated);
        Assert.Equal(0, second.DeviceLinksCreated);

        Assert.Single(
            await db
                .Set<ComplianceAutomationCondition>()
                .ToArrayAsync());

        Assert.Single(
            await db
                .Set<AssessmentFinding>()
                .ToArrayAsync());

        Assert.Single(
            await db
                .Set<AssessmentFindingLink>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task Recent_Intune_check_in_does_not_breach()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var now =
            Utc(
                2026,
                9,
                17);

        db.Add(
            Device(
                target,
                now.AddDays(-5)));

        await db.SaveChangesAsync();

        var result =
            await Service()
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    target,
                    Rules(30),
                    Responsibilities(),
                    now);

        await db.SaveChangesAsync();

        Assert.Equal(0, result.Activated);

        Assert.Empty(
            await db
                .Set<ComplianceAutomationCondition>()
                .ToArrayAsync());

        Assert.Empty(
            await db
                .Set<AssessmentFinding>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task No_longer_detected_device_can_breach_threshold()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var now =
            Utc(
                2026,
                9,
                17);

        var device =
            Device(
                target,
                now.AddDays(-45));

        device.IntuneLastCheckInAtUtc =
            null;

        device.LastObservedAtUtc =
            now.AddDays(-45);

        device.IsDeleted =
            true;

        db.Add(device);

        await db.SaveChangesAsync();

        var result =
            await Service()
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    target,
                    Rules(30),
                    Responsibilities(),
                    now);

        await db.SaveChangesAsync();

        Assert.Equal(1, result.Activated);
        Assert.Equal(1, result.FindingsCreated);

        Assert.Equal(
            ComplianceOperationsAutomationConditionStates.Active,
            Assert.Single(
                    await db
                        .Set<ComplianceAutomationCondition>()
                        .ToArrayAsync())
                .State);
    }

    [Fact]
    public async Task Excluding_device_resolves_active_condition()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var now =
            Utc(
                2026,
                9,
                17);

        var device =
            Device(
                target,
                now.AddDays(-45));

        db.Add(device);

        await db.SaveChangesAsync();

        var service =
            Service();

        _ =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    target,
                    Rules(30),
                    Responsibilities(),
                    now);

        await db.SaveChangesAsync();

        var excluded =
            Rules(30);

        excluded.ExcludedCanonicalDeviceIds =
        [
            device.Id
        ];

        var result =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    target,
                    excluded,
                    Responsibilities(),
                    now.AddMinutes(1));

        await db.SaveChangesAsync();

        Assert.Equal(1, result.Resolved);

        Assert.Equal(
            ComplianceOperationsAutomationConditionStates.Resolved,
            Assert.Single(
                    await db
                        .Set<ComplianceAutomationCondition>()
                        .ToArrayAsync())
                .State);
    }

    [Fact]
    public async Task Disabling_review_resolves_active_condition()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var now =
            Utc(
                2026,
                9,
                17);

        db.Add(
            Device(
                target,
                now.AddDays(-45)));

        await db.SaveChangesAsync();

        var service =
            Service();

        _ =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    target,
                    Rules(30),
                    Responsibilities(),
                    now);

        await db.SaveChangesAsync();

        var disabled =
            Rules(30);

        disabled.RequireReview =
            false;

        var result =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    target,
                    disabled,
                    Responsibilities(),
                    now.AddMinutes(1));

        await db.SaveChangesAsync();

        Assert.Equal(1, result.Resolved);

        Assert.Equal(
            ComplianceOperationsAutomationConditionStates.Resolved,
            Assert.Single(
                    await db
                        .Set<ComplianceAutomationCondition>()
                        .ToArrayAsync())
                .State);
    }

    [Fact]
    public async Task Threshold_change_resolves_previous_condition_and_creates_new_generation()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var now =
            Utc(
                2026,
                9,
                17);

        var device =
            Device(
                target,
                now.AddDays(-90));

        db.Add(device);

        await db.SaveChangesAsync();

        var service =
            Service();

        _ =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    target,
                    Rules(30),
                    Responsibilities(),
                    now);

        await db.SaveChangesAsync();

        var second =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    target,
                    Rules(60),
                    Responsibilities(),
                    now.AddMinutes(1));

        await db.SaveChangesAsync();

        Assert.Equal(1, second.Activated);
        Assert.Equal(1, second.Resolved);

        var conditions =
            await db
                .Set<ComplianceAutomationCondition>()
                .OrderBy(
                    value =>
                        value.CreatedAtUtc)
                .ToArrayAsync();

        Assert.Equal(
            2,
            conditions.Length);

        Assert.Contains(
            conditions,
            value =>
                value.State ==
                ComplianceOperationsAutomationConditionStates.Resolved);

        Assert.Contains(
            conditions,
            value =>
                value.State ==
                ComplianceOperationsAutomationConditionStates.Active);
    }

    [Fact]
    public void Settings_mutations_have_atomic_inactivity_and_responsibility_reevaluation()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsSettingsTenantService.cs");

        Assert.Equal(
            2,
            Regex.Matches(
                    source,
                    @"await\s+ReevaluateDeviceInactivityBeforeSettingsPersistenceAsync\(")
                .Count);

        var helperStart =
            source.IndexOf(
                "STEP240GDB_DEVICE_INACTIVITY_SETTINGS_REEVALUATION",
                StringComparison.Ordinal);

        var coverageStart =
            source.IndexOf(
                "STEP240GCHB_DEVICE_COVERAGE_SETTINGS_REEVALUATION",
                helperStart,
                StringComparison.Ordinal);

        Assert.True(
            helperStart >= 0);

        Assert.True(
            coverageStart > helperStart);

        var helper =
            source.Substring(
                helperStart,
                coverageStart - helperStart);

        Assert.DoesNotContain(
            "SaveChangesAsync",
            helper,
            StringComparison.Ordinal);

        Assert.Contains(
            ".InactivityRules",
            helper,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Responsibilities",
            helper,
            StringComparison.Ordinal);

        Assert.Contains(
            "EvaluateTargetWithConfigurationAsync",
            helper,
            StringComparison.Ordinal);
    }

    private static
        ComplianceOperationsDeviceInactivityAutomationService
        Service()
    {
        var next =
            0;

        var findingService =
            new ComplianceOperationsAutomationFindingService(
                (
                    _,
                    _) =>
                {
                    next++;

                    return Task.FromResult(
                        $"F-{next:D6}");
                });

        return new(
            findingService);
    }

    private static ComplianceDevice Device(
        Guid targetOrganizationId,
        DateTime lastCheckInAtUtc) =>
        new()
        {
            TargetOrganizationId =
                targetOrganizationId,

            DisplayName =
                "TEST-DEVICE",

            HostName =
                "TEST-DEVICE",

            OperatingSystem =
                "Windows",

            ClassificationKey =
                "Managed",

            IsDeleted =
                false,

            FirstObservedAtUtc =
                lastCheckInAtUtc.AddDays(-5),

            LastObservedAtUtc =
                lastCheckInAtUtc.AddDays(30),

            IntuneLastCheckInAtUtc =
                lastCheckInAtUtc,

            AggregateFingerprint =
                "test",

            CreatedAtUtc =
                lastCheckInAtUtc,

            UpdatedAtUtc =
                lastCheckInAtUtc
        };

    private static ComplianceInactivityRulesConfiguration
        Rules(
            int inactiveDays) =>
        new()
        {
            DeviceInactiveDays =
                inactiveDays,

            RequireReview =
                true,

            ExcludedCanonicalUserIds =
                [],

            ExcludedCanonicalDeviceIds =
                []
        };

    private static ComplianceResponsibilitiesConfiguration
        Responsibilities(
            Guid? organizationId = null,
            Guid? assignedUserId = null) =>
        new()
        {
            Areas =
            [
                new ComplianceOperationalResponsibility
                {
                    OperationalArea =
                        ComplianceOperationsAutomationFindingContracts
                            .DeviceResponsibilityArea,

                    PrimaryReviewer =
                        organizationId.HasValue &&
                        assignedUserId.HasValue
                            ? new ComplianceSettingsPrincipalReference
                            {
                                Kind =
                                    ComplianceSettingsPrincipalKinds.User,

                                OrganizationId =
                                    organizationId.Value,

                                Id =
                                    assignedUserId.Value
                            }
                            : null,

                    BackupReviewer =
                        null,

                    ReviewerRoles =
                        [],

                    EscalationManager =
                        null,

                    EscalationRoles =
                        []
                }
            ]
        };

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240gd-inactivity-" +
                    Guid.NewGuid().ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static DateTime Utc(
        int year,
        int month,
        int day) =>
        new(
            year,
            month,
            day,
            12,
            0,
            0,
            DateTimeKind.Utc);

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "shared")))
            {
                return File.ReadAllText(
                    Path.Combine(
                        new[]
                        {
                            directory.FullName
                        }
                        .Concat(segments)
                        .ToArray()));
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}