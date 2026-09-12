using Arty.Api.Data.Tenant.Frameworks;
using Arty.Api.Data.Tenant.Frameworks.Reconciliation;

namespace Arty.Api.Tests.Frameworks;

public sealed class CmmcFrameworkReconciliationPlannerTests
{
    [Fact]
    public void Plan_PreservesExistingCanonicalCmmcFrameworkId_AndDoesNotCreateDuplicateLogicalFramework()
    {
        var workbook =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var baseline =
            CmmcFrameworkReconciliationTestData
                .CurrentLevel2();

        var validation =
            CmmcFrameworkWorkbookValidator
                .Validate(
                    workbook);

        var plan =
            CmmcFrameworkReconciliationPlanner
                .Create(
                    workbook,
                    validation,
                    baseline);

        var expectedFrameworkId =
            BuiltInCmmcFrameworkCatalog
                .DeterministicGuid(
                    $"framework:{baseline.Key}");

        Assert.Equal(
            expectedFrameworkId,
            plan.CanonicalFrameworkId);

        Assert.True(
            plan.FrameworkIdentityPreserved);

        Assert.False(
            plan.CreatesDuplicateLogicalFramework);

        Assert.Equal(
            "CMMC-L2-R2",
            plan.FrameworkCode);

        Assert.Equal(
            baseline.Key,
            plan.FrameworkKey);
    }

    [Fact]
    public void Plan_MatchesCurrentCanonicalHierarchyBySemanticIdentity()
    {
        var workbook =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var validation =
            CmmcFrameworkWorkbookValidator
                .Validate(
                    workbook);

        var plan =
            CmmcFrameworkReconciliationPlanner
                .Create(
                    workbook,
                    validation,
                    CmmcFrameworkReconciliationTestData
                        .CurrentLevel2());

        Assert.Equal(
            14,
            plan.Domains.Existing);

        Assert.Equal(
            14,
            plan.Domains.Incoming);

        Assert.Equal(
            14,
            plan.Domains.Matched);

        Assert.Equal(
            0,
            plan.Domains.Create);

        Assert.Equal(
            0,
            plan.Domains.Missing);

        Assert.Equal(
            110,
            plan.Controls.Existing);

        Assert.Equal(
            110,
            plan.Controls.Incoming);

        Assert.Equal(
            110,
            plan.Controls.Matched);

        Assert.Equal(
            0,
            plan.Controls.Create);

        Assert.Equal(
            0,
            plan.Controls.Missing);

        Assert.Equal(
            320,
            plan.Objectives.Existing);

        Assert.Equal(
            320,
            plan.Objectives.Incoming);

        Assert.Equal(
            320,
            plan.Objectives.Matched);

        Assert.Equal(
            0,
            plan.Objectives.Create);

        Assert.Equal(
            0,
            plan.Objectives.Missing);

        Assert.False(
            plan.SafeToStage);

        Assert.Equal(
            "REQUIRES REVIEW",
            plan.Status);
    }

    [Fact]
    public void Report_DoesNotFabricateRuntimeDependencyCounts()
    {
        var workbook =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var validation =
            CmmcFrameworkWorkbookValidator
                .Validate(
                    workbook);

        var plan =
            CmmcFrameworkReconciliationPlanner
                .Create(
                    workbook,
                    validation,
                    CmmcFrameworkReconciliationTestData
                        .CurrentLevel2());

        var report =
            CmmcFrameworkReconciliationPlanner
                .BuildReport(
                    plan);

        Assert.Contains(
            "Framework identity preserved : YES",
            report,
            StringComparison.Ordinal);

        Assert.Contains(
            "Duplicate logical Framework   : NO",
            report,
            StringComparison.Ordinal);

        Assert.Contains(
            "PENDING TENANT-DATABASE IMPACT PROJECTION",
            report,
            StringComparison.Ordinal);

        Assert.Contains(
            "REQUIRES REVIEW",
            report,
            StringComparison.Ordinal);
    }
}
