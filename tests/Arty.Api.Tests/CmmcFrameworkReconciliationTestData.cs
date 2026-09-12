using System.Globalization;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Api.Data.Tenant.Frameworks.Reconciliation;

namespace Arty.Api.Tests.Frameworks;

internal static class CmmcFrameworkReconciliationTestData
{
    internal static CmmcBaselineFramework
        CurrentLevel2()
    {
        return BuiltInCmmcFrameworkCatalog
            .Current
            .Frameworks
            .Single(
                x =>
                    x.Code ==
                    CmmcFrameworkWorkbookConstants
                        .FrameworkCode);
    }

    internal static CmmcFrameworkWorkbook
        ValidWorkbook()
    {
        var baseline =
            CurrentLevel2();

        var domains =
            baseline.Requirements
                .GroupBy(
                    x =>
                        x.FamilyCode,
                    StringComparer.Ordinal)
                .Select(
                    (
                        group,
                        index
                    ) =>
                        new CmmcWorkbookDomain(
                            "CMMC",
                            "L2",
                            "Rev 2",
                            group.Key,
                            group.First()
                                .FamilyName,
                            index + 1,
                            null,
                            null,
                            null,
                            null))
                .ToArray();

        var controls =
            baseline.Requirements
                .Select(
                    (
                        requirement,
                        index
                    ) =>
                        new CmmcWorkbookControl(
                            "CMMC",
                            "L2",
                            "Rev 2",
                            requirement.FamilyCode,
                            requirement.FamilyName,
                            ControlNumber(
                                requirement.Code),
                            requirement.Code,
                            requirement.Title,
                            requirement.Description,
                            WorkbookPoints(
                                requirement),
                            $"Discussion::{requirement.Code}",
                            $"Further Discussion::{requirement.Code}",
                            null,
                            index + 1,
                            null,
                            null,
                            "1-2",
                            "1",
                            "1",
                            "1-2",
                            "CMMC Assessment Guide - Level 2 | Version 2.13 | September 2024",
                            "https://dodcio.defense.gov/Portals/0/Documents/CMMC/AssessmentGuideL2v2.pdf"))
                .ToArray();

        var objectiveOrder =
            0;

        var objectives =
            baseline.Requirements
                .SelectMany(
                    requirement =>
                        requirement.Objectives
                            .Select(
                                objective =>
                                {
                                    objectiveOrder++;

                                    return
                                        new CmmcWorkbookObjective(
                                            "CMMC",
                                            "L2",
                                            "Rev 2",
                                            requirement
                                                .FamilyCode,
                                            ControlNumber(
                                                requirement
                                                    .Code),
                                            ObjectiveSuffix(
                                                objective
                                                    .Code),
                                            requirement.Code,
                                            objective.Code,
                                            objective.Description,
                                            objective
                                                .SourceReference,
                                            objectiveOrder,
                                            null,
                                            null,
                                            objective.Description,
                                            "1",
                                            "CMMC Assessment Guide - Level 2 | Version 2.13 | September 2024",
                                            "https://dodcio.defense.gov/Portals/0/Documents/CMMC/AssessmentGuideL2v2.pdf");
                                }))
                .ToArray();

        return new CmmcFrameworkWorkbook(
            new CmmcFrameworkWorkbookMetadata(
                "CMMC",
                "2",
                "L2",
                "2",
                "Rev 2",
                null,
                null,
                null,
                "Draft",
                14,
                110,
                320,
                true,
                null,
                null),
            domains,
            controls,
            objectives,
            Array.Empty<CmmcWorkbookAssociation>(),
            new[]
            {
                new CmmcWorkbookDeclaredValidation(
                    "Domains",
                    "14",
                    "14",
                    "PASS"),

                new CmmcWorkbookDeclaredValidation(
                    "Controls",
                    "110",
                    "110",
                    "PASS"),

                new CmmcWorkbookDeclaredValidation(
                    "Objectives",
                    "320",
                    "320",
                    "PASS")
            },
            new[]
            {
                new CmmcWorkbookSourceProvenanceEntry(
                    "Source Document",
                    "CMMC Assessment Guide - Level 2",
                    "Version 2.13",
                    null),

                new CmmcWorkbookSourceProvenanceEntry(
                    "Publication Date",
                    "September 2024",
                    null,
                    null),

                new CmmcWorkbookSourceProvenanceEntry(
                    "Official Source URL",
                    "https://dodcio.defense.gov/Portals/0/Documents/CMMC/AssessmentGuideL2v2.pdf",
                    null,
                    null),

                new CmmcWorkbookSourceProvenanceEntry(
                    "Domains",
                    "CMMC L2 Rev 2",
                    "14",
                    null),

                new CmmcWorkbookSourceProvenanceEntry(
                    "Controls",
                    "CMMC L2 Rev 2",
                    "110",
                    null),

                new CmmcWorkbookSourceProvenanceEntry(
                    "Objectives",
                    "CMMC L2 Rev 2",
                    "320",
                    null)
            },
            new string(
                '0',
                64),
            CmmcFrameworkWorkbookConstants
                .RequiredSheets
                .ToArray());
    }

    private static string WorkbookPoints(
        CmmcBaselineRequirement requirement)
    {
        if (
            requirement.Code ==
                CmmcFrameworkWorkbookConstants
                    .SystemSecurityPlanControlId)
        {
            return string.Empty;
        }

        if (
            requirement.Code ==
                CmmcFrameworkWorkbookConstants
                    .MfaControlId ||
            requirement.Code ==
                CmmcFrameworkWorkbookConstants
                    .EncryptionControlId)
        {
            return "3 / 5";
        }

        return requirement
            .NotMetDeduction
            .ToString(
                CultureInfo.InvariantCulture);
    }

    private static string ObjectiveSuffix(
        string fullObjectiveId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            fullObjectiveId);

        var suffixStart =
            fullObjectiveId.LastIndexOf(
                '[');

        if (
            suffixStart <= 0 ||
            suffixStart >=
                fullObjectiveId.Length - 2 ||
            fullObjectiveId[^1] != ']')
        {
            throw new InvalidOperationException(
                $"Invalid baseline Objective ID '{fullObjectiveId}'.");
        }

        return fullObjectiveId[
            suffixStart..];
    }
    private static string ControlNumber(
        string fullControlId)
    {
        var delimiter =
            fullControlId.IndexOf(
                "-",
                StringComparison.Ordinal);

        if (
            delimiter < 0 ||
            delimiter ==
                fullControlId.Length - 1)
        {
            throw new InvalidOperationException(
                $"Invalid baseline Control ID '{fullControlId}'.");
        }

        return fullControlId[
            (delimiter + 1)..];
    }
}
