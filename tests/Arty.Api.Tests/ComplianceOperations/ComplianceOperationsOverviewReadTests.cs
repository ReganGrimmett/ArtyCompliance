using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Services.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Arty.Application.Findings;
using Arty.Application.Poam;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsOverviewReadTests
{
    private static readonly DateTime Now =
        new(
            2026,
            9,
            19,
            18,
            0,
            0,
            DateTimeKind.Utc);

    [Fact]
    public async Task
        Full_projection_composes_inventory_findings_poam_and_deferred_vulnerability()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var automatedFinding =
            new AssessmentFinding
            {
                AssessmentId =
                    null,

                ReferenceCode =
                    "F-HH-001",

                FindingTypeKey =
                    "Operational",

                Title =
                    "Automated device finding",

                Statement =
                    "Automated finding.",

                LifecycleState =
                    FindingLifecycleStates.Open,

                SourceType =
                    ComplianceOperationsAutomationFindingContracts
                        .SourceType,

                AssignedPrincipalKind =
                    "User",

                AssignedPrincipalOrganizationId =
                    target,

                AssignedPrincipalId =
                    Guid.NewGuid(),

                CreatedAtUtc =
                    Now.AddDays(-2)
            };

        var closedFinding =
            new AssessmentFinding
            {
                AssessmentId =
                    Guid.NewGuid(),

                ReferenceCode =
                    "F-HH-002",

                FindingTypeKey =
                    "Assessment",

                Title =
                    "Closed assessment finding",

                Statement =
                    "Closed finding.",

                LifecycleState =
                    FindingLifecycleStates.Closed,

                SourceType =
                    "Manual",

                CreatedAtUtc =
                    Now.AddDays(-5)
            };

        var archivedFinding =
            new AssessmentFinding
            {
                AssessmentId =
                    null,

                ReferenceCode =
                    "F-HH-003",

                FindingTypeKey =
                    "Operational",

                Title =
                    "Archived finding",

                Statement =
                    "Archived finding.",

                LifecycleState =
                    FindingLifecycleStates.Open,

                SourceType =
                    ComplianceOperationsAutomationFindingContracts
                        .SourceType,

                IsArchived =
                    true,

                CreatedAtUtc =
                    Now.AddDays(-6)
            };

        db.Set<AssessmentFinding>()
            .AddRange(
                automatedFinding,
                closedFinding,
                archivedFinding);

        var plan =
            new AssessmentPoamPlan
            {
                AssessmentId =
                    Guid.NewGuid(),

                PlanKey =
                    "P-HH-001",

                Title =
                    "Overview POA&M",

                Status =
                    PoamPlanStates.Draft
            };

        db.Set<AssessmentPoamPlan>()
            .Add(
                plan);

        var futureCompletion =
            Now.AddDays(5);

        db.Set<AssessmentPoamItem>()
            .AddRange(
                new AssessmentPoamItem
                {
                    PlanId =
                        plan.Id,

                    Status =
                        PoamItemStates.Open,

                    TargetCompletionDateUtc =
                        Now.AddDays(-1)
                },
                new AssessmentPoamItem
                {
                    PlanId =
                        plan.Id,

                    Status =
                        PoamItemStates.Open,

                    TargetCompletionDateUtc =
                        futureCompletion
                },
                new AssessmentPoamItem
                {
                    PlanId =
                        plan.Id,

                    Status =
                        PoamItemStates.Closed,

                    TargetCompletionDateUtc =
                        Now.AddDays(-3)
                });

        db.Set<ComplianceChangeReview>()
            .Add(
                new ComplianceChangeReview
                {
                    TargetOrganizationId =
                        target,

                    FriendlyNumber =
                        "CR-HH-001",

                    NormalizedChangeId =
                        Guid.NewGuid(),

                    ChangeType =
                        "users.profile-changed",

                    CategoryKey =
                        ComplianceOperationsChangeCategories
                            .Users,

                    SubjectObjectKind =
                        "User",

                    SubjectObjectId =
                        Guid.NewGuid(),

                    Title =
                        "User profile change",

                    SourceKey =
                        ComplianceOperationsSourceKeys
                            .Entra,

                    SourceAuthorityKey =
                        "tenant",

                    Status =
                        ComplianceOperationsChangeReviewStatuses
                            .Pending,

                    DetectedAtUtc =
                        Now.AddHours(-3)
                });

        await db.SaveChangesAsync();

        var result =
            await new
                    ComplianceOperationsOverviewTenantReadService()
                .ProjectAsync(
                    db,
                    target,
                    FullPermissions(),
                    Now);

        Assert.Equal(
            Now,
            result.EvaluatedAtUtc);

        Assert.NotNull(
            result.Inventory);

        Assert.NotNull(
            result.Inventory.Users);

        Assert.Equal(
            0,
            result.Assets.TotalUsers);

        Assert.NotNull(
            result.Findings);

        Assert.Equal(
            1,
            result.Findings!.ActiveCount);

        Assert.Equal(
            1,
            result.Findings.ClosedCount);

        Assert.Equal(
            1,
            result.Findings.AutomatedActiveCount);

        Assert.Equal(
            1,
            result.Findings.AssignedActiveCount);

        Assert.NotNull(
            result.Poam);

        Assert.Equal(
            1,
            result.Poam!.ActivePlanCount);

        Assert.Equal(
            2,
            result.Poam.ActiveItemCount);

        Assert.Equal(
            1,
            result.Poam.OverdueItemCount);

        Assert.Equal(
            1,
            result.Poam.ClosedItemCount);

        Assert.Equal(
            futureCompletion,
            result.Poam.NextTargetCompletionAtUtc);

        Assert.NotNull(
            result.ChangeReviewAlert);

        Assert.Equal(
            1,
            result.ChangeReviewAlert!.PendingCount);

        Assert.True(
            result.ChangeReviewAlert.CanApprove);

        Assert.True(
            result.ChangeReviewAlert.CanDecline);

        Assert.True(
            result.ChangeReviewAlert.CanBulkApprove);

        Assert.NotNull(
            result.Vulnerability);

        Assert.False(
            result.Vulnerability!.IsAvailable);

        Assert.Equal(
            ComplianceOperationsOverviewVulnerabilityStates
                .Deferred,
            result.Vulnerability.State);

        Assert.True(
            result.Capabilities.CanViewFindings);

        Assert.True(
            result.Capabilities.CanViewPoam);

        Assert.True(
            result.Capabilities.CanViewVulnerability);
    }

    [Fact]
    public async Task
        Finding_summary_is_hidden_without_finding_view()
    {
        await using var db =
            CreateDb();

        var result =
            await Service()
                .ProjectAsync(
                    db,
                    Guid.NewGuid(),
                    BasePermissions(),
                    Now);

        Assert.Null(
            result.Findings);

        Assert.False(
            result.Capabilities.CanViewFindings);
    }

    [Fact]
    public async Task
        Poam_summary_is_hidden_without_poam_view()
    {
        await using var db =
            CreateDb();

        var result =
            await Service()
                .ProjectAsync(
                    db,
                    Guid.NewGuid(),
                    BasePermissions(),
                    Now);

        Assert.Null(
            result.Poam);

        Assert.False(
            result.Capabilities.CanViewPoam);
    }

    [Fact]
    public async Task
        Vulnerability_summary_is_hidden_without_shell_permission()
    {
        await using var db =
            CreateDb();

        var result =
            await Service()
                .ProjectAsync(
                    db,
                    Guid.NewGuid(),
                    BasePermissions(),
                    Now);

        Assert.Null(
            result.Vulnerability);

        Assert.False(
            result.Capabilities.CanViewVulnerability);
    }

    [Fact]
    public void
        Vulnerability_contract_contains_no_fabricated_metric_fields()
    {
        var names =
            typeof(
                    ComplianceOperationsOverviewVulnerabilitySummary)
                .GetProperties()
                .Select(
                    value =>
                        value.Name)
                .ToArray();

        Assert.Equal(
            new[]
            {
                "IsAvailable",
                "State",
                "Message"
            },
            names);

        Assert.DoesNotContain(
            names,
            value =>
                value.Contains(
                    "Count",
                    StringComparison.OrdinalIgnoreCase));

        Assert.DoesNotContain(
            names,
            value =>
                value.Contains(
                    "Total",
                    StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task
        Change_review_alert_exposes_only_granted_action_capabilities()
    {
        await using var db =
            CreateDb();

        var permissions =
            new[]
            {
                P.Workspace.View,
                P.Inventory.ViewOverview,
                P.Users.View,
                P.ChangeReviews.View,
                P.ChangeReviews.Decline
            };

        var result =
            await Service()
                .ProjectAsync(
                    db,
                    Guid.NewGuid(),
                    permissions,
                    Now);

        Assert.NotNull(
            result.ChangeReviewAlert);

        Assert.False(
            result.ChangeReviewAlert!.CanApprove);

        Assert.True(
            result.ChangeReviewAlert.CanDecline);

        Assert.False(
            result.ChangeReviewAlert.CanBulkApprove);

        Assert.False(
            result.Capabilities.CanApproveChanges);

        Assert.True(
            result.Capabilities.CanDeclineChanges);

        Assert.False(
            result.Capabilities.CanBulkApproveChanges);
    }

    [Fact]
    public async Task
        Projection_fails_closed_without_inventory_overview_permission()
    {
        await using var db =
            CreateDb();

        await Assert.ThrowsAsync<
            UnauthorizedAccessException>(
                () =>
                    Service()
                        .ProjectAsync(
                            db,
                            Guid.NewGuid(),
                            new[]
                            {
                                P.Workspace.View,
                                ArtyPermissions.Finding.View,
                                ArtyPermissions.Poam.View
                            },
                            Now));
    }

    private static string[]
        BasePermissions() =>
    [
        P.Workspace.View,
        P.Inventory.ViewOverview
    ];

    private static string[]
        FullPermissions() =>
    [
        P.Workspace.View,
        P.Inventory.ViewOverview,
        P.Users.View,
        P.ChangeReviews.View,
        P.ChangeReviews.Approve,
        P.ChangeReviews.Decline,
        P.ChangeReviews.BulkApprove,
        P.Vulnerability.ViewShell,
        ArtyPermissions.Finding.View,
        ArtyPermissions.Poam.View
    ];

    private static
        ComplianceOperationsOverviewTenantReadService
        Service() =>
        new();

    private static TenantDbContext
        CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240hh-overview-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }
}