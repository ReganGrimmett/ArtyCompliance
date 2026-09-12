using Arty.Api.Data.Tenant.Frameworks.Reconciliation;

namespace Arty.Api.Tests.Frameworks;

public sealed class CmmcFrameworkWorkbookValidatorTests
{
    [Fact]
    public void StructurallyValidWorkbook_HasExactRequiredHierarchy()
    {
        var workbook =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var result =
            CmmcFrameworkWorkbookValidator
                .Validate(
                    workbook);

        Assert.True(
            result.IsStructurallyValid,
            ValidationErrors(
                result));

        Assert.False(
            result.CanActivate);

        Assert.Equal(
            14,
            workbook.Domains.Count);

        Assert.Equal(
            110,
            workbook.Controls.Count);

        Assert.Equal(
            320,
            workbook.Objectives.Count);

        Assert.Contains(
            result.Warnings,
            x =>
                x.Code ==
                "cmmc.reconciliation.source_alignment_required");
    }

    [Fact]
    public void DuplicateControl_IsRejected()
    {
        var workbook =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var duplicate =
            workbook.Controls[0];

        var invalid =
            workbook with
            {
                Controls =
                    workbook.Controls
                        .Append(
                            duplicate)
                        .ToArray()
            };

        var result =
            CmmcFrameworkWorkbookValidator
                .Validate(
                    invalid);

        Assert.False(
            result.IsStructurallyValid);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "cmmc.controls.duplicate");
    }

    [Fact]
    public void OrphanObjective_IsRejected()
    {
        var workbook =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var source =
            workbook.Objectives[0];

        var orphan =
            source with
            {
                ParentFullControlId =
                    "AC.L2-3.1.999",

                FullObjectiveId =
                    "AC.L2-3.1.999[a]",

                ControlNumber =
                    "3.1.999"
            };

        var invalid =
            workbook with
            {
                Objectives =
                    workbook.Objectives
                        .Select(
                            (
                                value,
                                index
                            ) =>
                                index == 0
                                    ? orphan
                                    : value)
                        .ToArray()
            };

        var result =
            CmmcFrameworkWorkbookValidator
                .Validate(
                    invalid);

        Assert.False(
            result.IsStructurallyValid);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "cmmc.objective.orphan_control");
    }

    [Fact]
    public void SpecialWorkbookPointValues_AreProvenanceNotProductionPolicy()
    {
        var workbook =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var result =
            CmmcFrameworkWorkbookValidator
                .Validate(
                    workbook);

        var specialWarnings =
            result.Warnings
                .Where(
                    x =>
                        x.Code ==
                        "cmmc.scoring.special_points_provenance_only")
                .ToArray();

        Assert.Equal(
            2,
            specialWarnings.Length);

        Assert.Contains(
            workbook.Controls,
            x =>
                x.FullControlId ==
                    CmmcFrameworkWorkbookConstants
                        .SystemSecurityPlanControlId &&
                string.IsNullOrWhiteSpace(
                    x.Points));

        Assert.DoesNotContain(
            result.Errors,
            x =>
                x.Code ==
                    "cmmc.scoring.standard_points_invalid");
    }

    [Fact]
    public void SourceAlignedValidWorkbook_BecomesActivationEligible()
    {
        var workbook =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var result =
            CmmcFrameworkWorkbookValidator
                .Validate(
                    workbook,
                    sourceAlignmentValidated:
                        true);

        Assert.True(
            result.IsStructurallyValid,
            ValidationErrors(
                result));

        Assert.True(
            result.SourceAlignmentValidated);

        Assert.True(
            result.CanActivate);
    }
    private static string ValidationErrors(
        CmmcWorkbookValidationResult result)
    {
        if (result.Errors.Count == 0)
        {
            return
                "Workbook was reported structurally invalid without validation errors.";
        }

        return string.Join(
            Environment.NewLine,
            result.Errors.Select(
                x =>
                    $"{x.Code}: {x.Message}"));
    }
}
