using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Findings;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsUnauthorizedSoftwareAutomationTests
{
    [Fact]
    public void Condition_key_is_stable_per_installation()
    {
        var id =
            Guid.NewGuid();

        Assert.Equal(
            "software.unauthorized-installation:" +
            id.ToString("N"),
            ComplianceOperationsUnauthorizedSoftwareRules
                .BuildConditionKey(
                    id));
    }

    [Fact]
    public async Task
        Product_unauthorized_creates_condition_Finding_links_and_change()
    {
        await using var db =
            CreateDb();

        var graph =
            AddGraph(
                db,
                Guid.NewGuid(),
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Authorized);

        await db.SaveChangesAsync();

        var result =
            await Service()
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    graph.Target,
                    Rules(
                        versionLevel:
                            true),
                    Responsibilities(),
                    Now,
                    default);

        await db.SaveChangesAsync();

        Assert.Equal(
            1,
            result.Activated);

        Assert.Equal(
            1,
            result.FindingsCreated);

        Assert.Equal(
            1,
            result.ChangesQueued);

        var condition =
            Assert.Single(
                await db
                    .Set<ComplianceAutomationCondition>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsAutomationRuleKeys
                .SoftwareUnauthorizedInstallation,
            condition.RuleKey);

        Assert.Equal(
            ComplianceOperationsAutomationSubjectKinds
                .SoftwareInstallation,
            condition.SubjectKind);

        Assert.True(
            condition.FindingId.HasValue);

        var finding =
            Assert.Single(
                await db
                    .Set<AssessmentFinding>()
                    .ToArrayAsync());

        Assert.Null(
            finding.AssessmentId);

        var links =
            await db
                .Set<AssessmentFindingLink>()
                .ToArrayAsync();

        Assert.Equal(
            4,
            links.Length);

        Assert.Contains(
            links,
            value =>
                value.LinkType ==
                    ComplianceOperationsAutomationFindingContracts
                        .SoftwareInstallationLinkType &&
                value.TargetId ==
                    graph.Installation.Id);

        Assert.Contains(
            links,
            value =>
                value.LinkType ==
                    ComplianceOperationsAutomationFindingContracts
                        .DeviceLinkType &&
                value.TargetId ==
                    graph.Device.Id);

        Assert.Contains(
            links,
            value =>
                value.LinkType ==
                    ComplianceOperationsAutomationFindingContracts
                        .SoftwareProductLinkType &&
                value.TargetId ==
                    graph.Product.Id);

        Assert.Contains(
            links,
            value =>
                value.LinkType ==
                    ComplianceOperationsAutomationFindingContracts
                        .SoftwareVersionLinkType &&
                value.TargetId ==
                    graph.Version.Id);

        var change =
            Assert.Single(
                await db
                    .Set<ComplianceNormalizedChange>()
                    .ToArrayAsync());

        Assert.Equal(
            "software.unauthorized-detected",
            change.ChangeType);

        Assert.Equal(
            condition.Id,
            change.AutomationConditionId);

        Assert.Null(
            change.SoftwareGovernanceHistoryId);
    }

    [Fact]
    public async Task
        Version_unauthorized_requires_version_level_governance()
    {
        await using var db =
            CreateDb();

        var graph =
            AddGraph(
                db,
                Guid.NewGuid(),
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Authorized,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized);

        await db.SaveChangesAsync();

        var service =
            Service();

        var disabled =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    graph.Target,
                    Rules(
                        versionLevel:
                            false),
                    Responsibilities(),
                    Now,
                    default);

        Assert.Equal(
            0,
            disabled.Activated);

        Assert.Empty(
            await db
                .Set<ComplianceAutomationCondition>()
                .ToArrayAsync());

        var enabled =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    graph.Target,
                    Rules(
                        versionLevel:
                            true),
                    Responsibilities(),
                    Now.AddMinutes(1),
                    default);

        Assert.Equal(
            1,
            enabled.Activated);
    }

    [Fact]
    public async Task
        Product_unauthorized_remains_effective_when_version_is_exception()
    {
        await using var db =
            CreateDb();

        var graph =
            AddGraph(
                db,
                Guid.NewGuid(),
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Exception);

        await db.SaveChangesAsync();

        var result =
            await Service()
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    graph.Target,
                    Rules(
                        versionLevel:
                            true),
                    Responsibilities(),
                    Now,
                    default);

        Assert.Equal(
            1,
            result.Activated);
    }

    [Fact]
    public async Task
        Authorization_resolves_condition_without_deleting_Finding()
    {
        await using var db =
            CreateDb();

        var graph =
            AddGraph(
                db,
                Guid.NewGuid(),
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .ReviewRequired);

        await db.SaveChangesAsync();

        var service =
            Service();

        await service
            .EvaluateTargetWithConfigurationAsync(
                db,
                graph.Target,
                Rules(),
                Responsibilities(),
                Now,
                default);

        await db.SaveChangesAsync();

        var firstFinding =
            Assert.Single(
                await db
                    .Set<AssessmentFinding>()
                    .ToArrayAsync());

        graph.Product.GovernanceStatus =
            ComplianceOperationsSoftwareGovernanceStatuses
                .Authorized;

        await service
            .EvaluateTargetWithConfigurationAsync(
                db,
                graph.Target,
                Rules(),
                Responsibilities(),
                Now.AddMinutes(1),
                default);

        await db.SaveChangesAsync();

        var condition =
            Assert.Single(
                await db
                    .Set<ComplianceAutomationCondition>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsAutomationConditionStates
                .Resolved,
            condition.State);

        Assert.Equal(
            firstFinding.Id,
            condition.FindingId);

        Assert.Single(
            await db
                .Set<AssessmentFinding>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        Noncurrent_installation_resolves_active_condition()
    {
        await using var db =
            CreateDb();

        var graph =
            AddGraph(
                db,
                Guid.NewGuid(),
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .ReviewRequired);

        await db.SaveChangesAsync();

        var service =
            Service();

        await service
            .EvaluateTargetWithConfigurationAsync(
                db,
                graph.Target,
                Rules(),
                Responsibilities(),
                Now,
                default);

        await db.SaveChangesAsync();

        graph.Installation.IsCurrent =
            false;

        var result =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    graph.Target,
                    Rules(),
                    Responsibilities(),
                    Now.AddMinutes(1),
                    default);

        Assert.Equal(
            1,
            result.Resolved);
    }

    [Fact]
    public async Task
        Deleted_device_resolves_active_condition()
    {
        await using var db =
            CreateDb();

        var graph =
            AddGraph(
                db,
                Guid.NewGuid(),
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .ReviewRequired);

        await db.SaveChangesAsync();

        var service =
            Service();

        await service
            .EvaluateTargetWithConfigurationAsync(
                db,
                graph.Target,
                Rules(),
                Responsibilities(),
                Now,
                default);

        await db.SaveChangesAsync();

        graph.Device.IsDeleted =
            true;

        var result =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    graph.Target,
                    Rules(),
                    Responsibilities(),
                    Now.AddMinutes(1),
                    default);

        Assert.Equal(
            1,
            result.Resolved);
    }

    [Fact]
    public async Task
        Deleted_product_resolves_active_condition()
    {
        await using var db =
            CreateDb();

        var graph =
            AddGraph(
                db,
                Guid.NewGuid(),
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .ReviewRequired);

        await db.SaveChangesAsync();

        var service =
            Service();

        await service
            .EvaluateTargetWithConfigurationAsync(
                db,
                graph.Target,
                Rules(),
                Responsibilities(),
                Now,
                default);

        await db.SaveChangesAsync();

        graph.Product.IsDeleted =
            true;

        var result =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    graph.Target,
                    Rules(),
                    Responsibilities(),
                    Now.AddMinutes(1),
                    default);

        Assert.Equal(
            1,
            result.Resolved);
    }

    [Fact]
    public async Task
        Repeated_active_evaluation_is_idempotent()
    {
        await using var db =
            CreateDb();

        var graph =
            AddGraph(
                db,
                Guid.NewGuid(),
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .ReviewRequired);

        await db.SaveChangesAsync();

        var service =
            Service();

        await service
            .EvaluateTargetWithConfigurationAsync(
                db,
                graph.Target,
                Rules(),
                Responsibilities(),
                Now,
                default);

        await db.SaveChangesAsync();

        var result =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    graph.Target,
                    Rules(),
                    Responsibilities(),
                    Now.AddMinutes(1),
                    default);

        await db.SaveChangesAsync();

        Assert.Equal(
            0,
            result.Activated);

        Assert.Equal(
            0,
            result.FindingsCreated);

        Assert.Equal(
            0,
            result.ChangesQueued);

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
                .Set<ComplianceNormalizedChange>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        Evidence_update_retains_same_active_Finding()
    {
        await using var db =
            CreateDb();

        var graph =
            AddGraph(
                db,
                Guid.NewGuid(),
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .ReviewRequired);

        graph.Product.GovernanceReason =
            "Initial reason.";

        await db.SaveChangesAsync();

        var service =
            Service();

        await service
            .EvaluateTargetWithConfigurationAsync(
                db,
                graph.Target,
                Rules(),
                Responsibilities(),
                Now,
                default);

        await db.SaveChangesAsync();

        var condition =
            Assert.Single(
                await db
                    .Set<ComplianceAutomationCondition>()
                    .ToArrayAsync());

        var findingId =
            condition.FindingId;

        graph.Product.GovernanceReason =
            "Updated reason.";

        var result =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    graph.Target,
                    Rules(),
                    Responsibilities(),
                    Now.AddMinutes(1),
                    default);

        await db.SaveChangesAsync();

        Assert.Equal(
            1,
            result.EvidenceUpdated);

        Assert.Equal(
            findingId,
            condition.FindingId);

        Assert.Single(
            await db
                .Set<AssessmentFinding>()
                .ToArrayAsync());

        Assert.Single(
            await db
                .Set<ComplianceNormalizedChange>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        Recurrence_creates_new_Finding_and_preserves_prior_Finding()
    {
        await using var db =
            CreateDb();

        var graph =
            AddGraph(
                db,
                Guid.NewGuid(),
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .ReviewRequired);

        await db.SaveChangesAsync();

        var service =
            Service();

        await service
            .EvaluateTargetWithConfigurationAsync(
                db,
                graph.Target,
                Rules(),
                Responsibilities(),
                Now,
                default);

        await db.SaveChangesAsync();

        var condition =
            Assert.Single(
                await db
                    .Set<ComplianceAutomationCondition>()
                    .ToArrayAsync());

        var firstFinding =
            condition.FindingId;

        graph.Product.GovernanceStatus =
            ComplianceOperationsSoftwareGovernanceStatuses
                .Authorized;

        await service
            .EvaluateTargetWithConfigurationAsync(
                db,
                graph.Target,
                Rules(),
                Responsibilities(),
                Now.AddMinutes(1),
                default);

        await db.SaveChangesAsync();

        graph.Product.GovernanceStatus =
            ComplianceOperationsSoftwareGovernanceStatuses
                .Unauthorized;

        var recurrence =
            await service
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    graph.Target,
                    Rules(),
                    Responsibilities(),
                    Now.AddMinutes(2),
                    default);

        await db.SaveChangesAsync();

        Assert.Equal(
            1,
            recurrence.Activated);

        Assert.Equal(
            1,
            recurrence.FindingsCreated);

        Assert.NotEqual(
            firstFinding,
            condition.FindingId);

        Assert.Equal(
            2,
            (
                await db
                    .Set<AssessmentFinding>()
                    .ToArrayAsync()
            ).Length);

        Assert.Equal(
            2,
            (
                await db
                    .Set<ComplianceNormalizedChange>()
                    .Where(
                        value =>
                            value.ChangeType ==
                                "software.unauthorized-detected")
                    .ToArrayAsync()
            ).Length);
    }

    [Fact]
    public async Task
        Software_responsibility_is_applied_to_Finding()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assignedUser =
            Guid.NewGuid();

        AddGraph(
            db,
            target,
            ComplianceOperationsSoftwareGovernanceStatuses
                .Unauthorized,
            ComplianceOperationsSoftwareGovernanceStatuses
                .ReviewRequired);

        await db.SaveChangesAsync();

        await Service()
            .EvaluateTargetWithConfigurationAsync(
                db,
                target,
                Rules(),
                Responsibilities(
                    target,
                    assignedUser),
                Now,
                default);

        await db.SaveChangesAsync();

        var finding =
            Assert.Single(
                await db
                    .Set<AssessmentFinding>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceSettingsPrincipalKinds
                .User,
            finding.AssignedPrincipalKind);

        Assert.Equal(
            target,
            finding.AssignedPrincipalOrganizationId);

        Assert.Equal(
            assignedUser,
            finding.AssignedPrincipalId);
    }

    [Fact]
    public async Task
        Target_evaluation_does_not_cross_organization_boundary()
    {
        await using var db =
            CreateDb();

        var first =
            AddGraph(
                db,
                Guid.NewGuid(),
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .ReviewRequired);

        AddGraph(
            db,
            Guid.NewGuid(),
            ComplianceOperationsSoftwareGovernanceStatuses
                .Unauthorized,
            ComplianceOperationsSoftwareGovernanceStatuses
                .ReviewRequired);

        await db.SaveChangesAsync();

        var result =
            await Service()
                .EvaluateTargetWithConfigurationAsync(
                    db,
                    first.Target,
                    Rules(),
                    Responsibilities(),
                    Now,
                    default);

        await db.SaveChangesAsync();

        Assert.Equal(
            1,
            result.Examined);

        Assert.Single(
            await db
                .Set<ComplianceAutomationCondition>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        Current_installation_with_missing_version_fails_closed()
    {
        await using var db =
            CreateDb();

        var graph =
            AddGraph(
                db,
                Guid.NewGuid(),
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Authorized,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized);

        graph.Installation.ComplianceSoftwareVersionId =
            Guid.NewGuid();

        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    Service()
                        .EvaluateTargetWithConfigurationAsync(
                            db,
                            graph.Target,
                            Rules(
                                versionLevel:
                                    true),
                            Responsibilities(),
                            Now,
                            default));
    }

    private static readonly DateTime Now =
        new(
            2026,
            9,
            17,
            20,
            0,
            0,
            DateTimeKind.Utc);

    private static
        ComplianceOperationsUnauthorizedSoftwareAutomationService
        Service()
    {
        var next =
            0;

        var findingService =
            new ComplianceOperationsAutomationFindingService(
                (_, _) =>
                {
                    next++;

                    return Task.FromResult(
                        $"F-{next:D6}");
                });

        return new(
            findingService);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static ComplianceSoftwareRulesConfiguration
        Rules(
            bool versionLevel = false) =>
        new()
        {
            ReviewNewProducts =
                true,

            VersionLevelApprovalEnabled =
                versionLevel,

            AllowExceptions =
                true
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
                            .SoftwareResponsibilityArea,

                    PrimaryReviewer =
                        organizationId.HasValue &&
                        assignedUserId.HasValue
                            ? new ComplianceSettingsPrincipalReference
                            {
                                Kind =
                                    ComplianceSettingsPrincipalKinds
                                        .User,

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

    private static Graph AddGraph(
        TenantDbContext db,
        Guid target,
        string productStatus,
        string versionStatus)
    {
        var device =
            new ComplianceDevice
            {
                TargetOrganizationId =
                    target,

                DisplayName =
                    "DEVICE-01",

                OperatingSystem =
                    "Windows",

                IsDeleted =
                    false,

                FirstObservedAtUtc =
                    Now.AddDays(-5),

                LastObservedAtUtc =
                    Now,

                AggregateFingerprint =
                    "device"
            };

        var product =
            new ComplianceSoftwareProduct
            {
                TargetOrganizationId =
                    target,

                NormalizedKey =
                    "publisher|product",

                DisplayName =
                    "Example Software",

                Publisher =
                    "Example",

                GovernanceStatus =
                    productStatus,

                FirstObservedAtUtc =
                    Now.AddDays(-5),

                LastObservedAtUtc =
                    Now,

                IsDeleted =
                    false,

                AggregateFingerprint =
                    "product"
            };

        var version =
            new ComplianceSoftwareVersion
            {
                TargetOrganizationId =
                    target,

                ComplianceSoftwareProductId =
                    product.Id,

                NormalizedVersion =
                    "1.0",

                DisplayVersion =
                    "1.0",

                GovernanceStatus =
                    versionStatus,

                FirstObservedAtUtc =
                    Now.AddDays(-5),

                LastObservedAtUtc =
                    Now,

                IsDeleted =
                    false,

                AggregateFingerprint =
                    "version"
            };

        var installation =
            new ComplianceSoftwareInstallation
            {
                TargetOrganizationId =
                    target,

                ComplianceDeviceId =
                    device.Id,

                ComplianceSoftwareProductId =
                    product.Id,

                ComplianceSoftwareVersionId =
                    version.Id,

                SourceKey =
                    ComplianceOperationsSourceKeys
                        .Intune,

                SourceAuthorityKey =
                    "tenant",

                SourceInstallationKey =
                    Guid.NewGuid()
                        .ToString("N"),

                FirstObservedAtUtc =
                    Now.AddDays(-2),

                LastObservedAtUtc =
                    Now,

                IsCurrent =
                    true,

                ContentFingerprint =
                    "installation"
            };

        db.AddRange(
            device,
            product,
            version,
            installation);

        return new(
            target,
            device,
            product,
            version,
            installation);
    }

    private sealed record Graph(
        Guid Target,
        ComplianceDevice Device,
        ComplianceSoftwareProduct Product,
        ComplianceSoftwareVersion Version,
        ComplianceSoftwareInstallation Installation);
}