using System.Globalization;
using System.Text.RegularExpressions;

namespace Arty.Api.Data.Tenant.Frameworks.Reconciliation;

public static class CmmcFrameworkWorkbookValidator
{
    private static readonly Regex ControlIdPattern =
        new(
            "^[A-Z]{2}\\.L2-3\\.\\d+\\.\\d+$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly Regex ControlNumberPattern =
        new(
            "^3\\.\\d+\\.\\d+$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly Regex ObjectiveSuffixPattern =
        new(
            "^\\[[a-z]\\]$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly Regex ObjectiveIdPattern =
        new(
            "^[A-Z]{2}\\.L2-3\\.\\d+\\.\\d+\\[[a-z]\\]$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    public static CmmcWorkbookValidationResult Validate(
        CmmcFrameworkWorkbook workbook,
        bool sourceAlignmentValidated = false)
    {
        ArgumentNullException.ThrowIfNull(
            workbook);

        var issues =
            new List<
                CmmcWorkbookValidationIssue>();

        ValidateMetadata(
            workbook,
            issues);

        ValidateCounts(
            workbook,
            issues);

        ValidateDomains(
            workbook,
            issues);

        ValidateControls(
            workbook,
            issues);

        ValidateObjectives(
            workbook,
            issues);

        ValidateAssociations(
            workbook,
            issues);

        ValidateDeclaredValidation(
            workbook,
            issues);

        ValidateSourceProvenance(
            workbook,
            issues);

        if (!sourceAlignmentValidated)
        {
            Warning(
                issues,
                "cmmc.reconciliation.source_alignment_required",
                "Discussion, Further Discussion, and official page/source associations must be validated against authoritative source content by Full Control ID before activation.");
        }

        var structurallyValid =
            !issues.Any(
                x =>
                    string.Equals(
                        x.Severity,
                        "Error",
                        StringComparison.Ordinal));

        return new CmmcWorkbookValidationResult(
            issues,
            structurallyValid,
            sourceAlignmentValidated,
            structurallyValid &&
                sourceAlignmentValidated);
    }

    private static void ValidateMetadata(
        CmmcFrameworkWorkbook workbook,
        ICollection<CmmcWorkbookValidationIssue> issues)
    {
        Equal(
            issues,
            "cmmc.framework.name",
            CmmcFrameworkWorkbookConstants.FrameworkName,
            workbook.Metadata.FrameworkName,
            "Framework Name");

        Equal(
            issues,
            "cmmc.framework.level",
            CmmcFrameworkWorkbookConstants.Level,
            workbook.Metadata.Level,
            "Level");

        Equal(
            issues,
            "cmmc.framework.level_code",
            CmmcFrameworkWorkbookConstants.LevelCode,
            workbook.Metadata.LevelCode,
            "Level Code");

        Equal(
            issues,
            "cmmc.framework.revision",
            CmmcFrameworkWorkbookConstants.Revision,
            workbook.Metadata.Revision,
            "Revision");

        Equal(
            issues,
            "cmmc.framework.revision_label",
            CmmcFrameworkWorkbookConstants.RevisionLabel,
            workbook.Metadata.RevisionLabel,
            "Revision Label");

        if (!workbook.Metadata.SupportsScoring)
        {
            Error(
                issues,
                "cmmc.framework.scoring_required",
                "CMMC Level 2 Rev 2 must declare scoring support.");
        }

        if (
            workbook.Metadata.ExpectedDomains.HasValue &&
            workbook.Metadata.ExpectedDomains.Value !=
                CmmcFrameworkWorkbookConstants.ExpectedDomainCount)
        {
            Error(
                issues,
                "cmmc.framework.expected_domain_count",
                "Framework metadata must expect exactly 14 domains.");
        }

        if (
            workbook.Metadata.ExpectedControls.HasValue &&
            workbook.Metadata.ExpectedControls.Value !=
                CmmcFrameworkWorkbookConstants.ExpectedControlCount)
        {
            Error(
                issues,
                "cmmc.framework.expected_control_count",
                "Framework metadata must expect exactly 110 controls.");
        }

        if (
            workbook.Metadata.ExpectedObjectives.HasValue &&
            workbook.Metadata.ExpectedObjectives.Value !=
                CmmcFrameworkWorkbookConstants.ExpectedObjectiveCount)
        {
            Error(
                issues,
                "cmmc.framework.expected_objective_count",
                "Framework metadata must expect exactly 320 objectives.");
        }
    }

    private static void ValidateCounts(
        CmmcFrameworkWorkbook workbook,
        ICollection<CmmcWorkbookValidationIssue> issues)
    {
        Count(
            issues,
            "cmmc.domains.count",
            CmmcFrameworkWorkbookConstants.ExpectedDomainCount,
            workbook.Domains.Count,
            "Domains");

        Count(
            issues,
            "cmmc.controls.count",
            CmmcFrameworkWorkbookConstants.ExpectedControlCount,
            workbook.Controls.Count,
            "Controls");

        Count(
            issues,
            "cmmc.objectives.count",
            CmmcFrameworkWorkbookConstants.ExpectedObjectiveCount,
            workbook.Objectives.Count,
            "Objectives");
    }

    private static void ValidateDomains(
        CmmcFrameworkWorkbook workbook,
        ICollection<CmmcWorkbookValidationIssue> issues)
    {
        Duplicate(
            issues,
            "cmmc.domains.duplicate",
            workbook.Domains
                .Select(
                    x =>
                        x.Abbreviation),
            "Domain abbreviation");

        foreach (var domain in workbook.Domains)
        {
            ValidateWorkbookScope(
                issues,
                domain.Framework,
                domain.LevelCode,
                domain.RevisionLabel,
                $"Domain '{domain.Abbreviation}'");

            if (
                !CmmcFrameworkWorkbookConstants
                    .ExpectedDomains
                    .TryGetValue(
                        domain.Abbreviation,
                        out var expectedName))
            {
                Error(
                    issues,
                    "cmmc.domain.unknown",
                    $"Unknown CMMC Level 2 domain '{domain.Abbreviation}'.");

                continue;
            }

            if (
                !string.Equals(
                    expectedName,
                    domain.Name,
                    StringComparison.Ordinal))
            {
                Error(
                    issues,
                    "cmmc.domain.name_mismatch",
                    $"Domain '{domain.Abbreviation}' must be named '{expectedName}', not '{domain.Name}'.");
            }

            if (domain.DisplayOrder <= 0)
            {
                Error(
                    issues,
                    "cmmc.domain.display_order_invalid",
                    $"Domain '{domain.Abbreviation}' has invalid Display Order.");
            }
        }

        foreach (
            var expected
            in CmmcFrameworkWorkbookConstants
                .ExpectedDomains)
        {
            if (
                !workbook.Domains.Any(
                    x =>
                        string.Equals(
                            x.Abbreviation,
                            expected.Key,
                            StringComparison.Ordinal)))
            {
                Error(
                    issues,
                    "cmmc.domain.missing",
                    $"Required CMMC domain '{expected.Key}' is missing.");
            }
        }
    }

    private static void ValidateControls(
        CmmcFrameworkWorkbook workbook,
        ICollection<CmmcWorkbookValidationIssue> issues)
    {
        Duplicate(
            issues,
            "cmmc.controls.duplicate",
            workbook.Controls
                .Select(
                    x =>
                        x.FullControlId),
            "Full Control ID");

        var domains =
            workbook.Domains.ToDictionary(
                x => x.Abbreviation,
                StringComparer.Ordinal);

        foreach (var control in workbook.Controls)
        {
            ValidateWorkbookScope(
                issues,
                control.Framework,
                control.LevelCode,
                control.RevisionLabel,
                $"Control '{control.FullControlId}'");

            if (
                !ControlNumberPattern.IsMatch(
                    control.ControlNumber))
            {
                Error(
                    issues,
                    "cmmc.control.number_invalid",
                    $"Control '{control.FullControlId}' has invalid Control Number '{control.ControlNumber}'.");
            }

            if (
                !ControlIdPattern.IsMatch(
                    control.FullControlId))
            {
                Error(
                    issues,
                    "cmmc.control.id_invalid",
                    $"Full Control ID '{control.FullControlId}' is invalid.");
            }

            var expectedFullId =
                $"{control.DomainAbbreviation}.L2-{control.ControlNumber}";

            if (
                !string.Equals(
                    expectedFullId,
                    control.FullControlId,
                    StringComparison.Ordinal))
            {
                Error(
                    issues,
                    "cmmc.control.semantic_id_mismatch",
                    $"Control '{control.FullControlId}' does not match Domain '{control.DomainAbbreviation}' and Control Number '{control.ControlNumber}'.");
            }

            if (
                !domains.TryGetValue(
                    control.DomainAbbreviation,
                    out var domain))
            {
                Error(
                    issues,
                    "cmmc.control.orphan_domain",
                    $"Control '{control.FullControlId}' references unknown Domain '{control.DomainAbbreviation}'.");
            }
            else if (
                !string.Equals(
                    domain.Name,
                    control.DomainName,
                    StringComparison.Ordinal))
            {
                Error(
                    issues,
                    "cmmc.control.domain_name_mismatch",
                    $"Control '{control.FullControlId}' Domain Name does not match the canonical Domain.");
            }

            RequiredText(
                issues,
                "cmmc.control.title_required",
                control.ControlTitle,
                $"Control '{control.FullControlId}' title");

            RequiredText(
                issues,
                "cmmc.control.statement_required",
                control.ControlStatement,
                $"Control '{control.FullControlId}' requirement statement");

            RequiredText(
                issues,
                "cmmc.control.discussion_required",
                control.Discussion,
                $"Control '{control.FullControlId}' Discussion");

            RequiredText(
                issues,
                "cmmc.control.further_discussion_required",
                control.FurtherDiscussion,
                $"Control '{control.FullControlId}' Further Discussion");

            RequiredText(
                issues,
                "cmmc.control.official_source_document_required",
                control.OfficialSourceDocument,
                $"Control '{control.FullControlId}' Official Source Document");

            RequiredText(
                issues,
                "cmmc.control.official_source_url_required",
                control.OfficialSourceUrl,
                $"Control '{control.FullControlId}' Official Source URL");

            RequiredText(
                issues,
                "cmmc.control.official_pages_required",
                control.OfficialGuideControlPages,
                $"Control '{control.FullControlId}' Official Guide Control Page(s)");

            ValidatePointSource(
                control,
                issues);

            if (control.DisplayOrder <= 0)
            {
                Error(
                    issues,
                    "cmmc.control.display_order_invalid",
                    $"Control '{control.FullControlId}' has invalid Display Order.");
            }
        }
    }

    private static void ValidateObjectives(
        CmmcFrameworkWorkbook workbook,
        ICollection<CmmcWorkbookValidationIssue> issues)
    {
        Duplicate(
            issues,
            "cmmc.objectives.duplicate",
            workbook.Objectives
                .Select(
                    x =>
                        x.FullObjectiveId),
            "Full Objective ID");

        /*
         * Duplicate semantic IDs are validated separately.
         * Relationship validation must remain deterministic and
         * fail closed without throwing merely because an already-
         * invalid workbook contains duplicate Control rows.
         */
        var controls =
            workbook.Controls
                .GroupBy(
                    x =>
                        x.FullControlId,
                    StringComparer.Ordinal)
                .ToDictionary(
                    x =>
                        x.Key,
                    x =>
                        x.First(),
                    StringComparer.Ordinal);

        var domains =
            workbook.Domains
                .Select(
                    x =>
                        x.Abbreviation)
                .ToHashSet(
                    StringComparer.Ordinal);

        foreach (var objective in workbook.Objectives)
        {
            ValidateWorkbookScope(
                issues,
                objective.Framework,
                objective.LevelCode,
                objective.RevisionLabel,
                $"Objective '{objective.FullObjectiveId}'");

            if (
                !ObjectiveSuffixPattern.IsMatch(
                    objective.ObjectiveSuffix))
            {
                Error(
                    issues,
                    "cmmc.objective.suffix_invalid",
                    $"Objective '{objective.FullObjectiveId}' has invalid suffix '{objective.ObjectiveSuffix}'.");
            }

            if (
                !ObjectiveIdPattern.IsMatch(
                    objective.FullObjectiveId))
            {
                Error(
                    issues,
                    "cmmc.objective.id_invalid",
                    $"Full Objective ID '{objective.FullObjectiveId}' is invalid.");
            }

            if (
                !controls.TryGetValue(
                    objective.ParentFullControlId,
                    out var parent))
            {
                Error(
                    issues,
                    "cmmc.objective.orphan_control",
                    $"Objective '{objective.FullObjectiveId}' references unknown parent Control '{objective.ParentFullControlId}'.");
            }
            else
            {
                if (
                    !string.Equals(
                        parent.DomainAbbreviation,
                        objective.DomainAbbreviation,
                        StringComparison.Ordinal))
                {
                    Error(
                        issues,
                        "cmmc.objective.domain_mismatch",
                        $"Objective '{objective.FullObjectiveId}' does not match its parent Control Domain.");
                }

                if (
                    !string.Equals(
                        parent.ControlNumber,
                        objective.ControlNumber,
                        StringComparison.Ordinal))
                {
                    Error(
                        issues,
                        "cmmc.objective.control_number_mismatch",
                        $"Objective '{objective.FullObjectiveId}' does not match its parent Control Number.");
                }
            }

            if (
                !domains.Contains(
                    objective.DomainAbbreviation))
            {
                Error(
                    issues,
                    "cmmc.objective.orphan_domain",
                    $"Objective '{objective.FullObjectiveId}' references unknown Domain '{objective.DomainAbbreviation}'.");
            }

            var expectedObjectiveId =
                objective.ParentFullControlId +
                objective.ObjectiveSuffix;

            if (
                !string.Equals(
                    expectedObjectiveId,
                    objective.FullObjectiveId,
                    StringComparison.Ordinal))
            {
                Error(
                    issues,
                    "cmmc.objective.semantic_id_mismatch",
                    $"Objective '{objective.FullObjectiveId}' does not match parent Control '{objective.ParentFullControlId}' and suffix '{objective.ObjectiveSuffix}'.");
            }

            RequiredText(
                issues,
                "cmmc.objective.statement_required",
                objective.ObjectiveStatement,
                $"Objective '{objective.FullObjectiveId}' statement");

            RequiredText(
                issues,
                "cmmc.objective.official_text_required",
                objective.OfficialObjectiveText,
                $"Objective '{objective.FullObjectiveId}' Official Objective Text");

            RequiredText(
                issues,
                "cmmc.objective.official_page_required",
                objective.OfficialGuidePage,
                $"Objective '{objective.FullObjectiveId}' Official Guide Page");

            RequiredText(
                issues,
                "cmmc.objective.official_source_document_required",
                objective.OfficialSourceDocument,
                $"Objective '{objective.FullObjectiveId}' Official Source Document");

            RequiredText(
                issues,
                "cmmc.objective.official_source_url_required",
                objective.OfficialSourceUrl,
                $"Objective '{objective.FullObjectiveId}' Official Source URL");

            if (objective.DisplayOrder <= 0)
            {
                Error(
                    issues,
                    "cmmc.objective.display_order_invalid",
                    $"Objective '{objective.FullObjectiveId}' has invalid Display Order.");
            }
        }

        var objectiveCountByControl =
            workbook.Objectives
                .GroupBy(
                    x =>
                        x.ParentFullControlId,
                    StringComparer.Ordinal)
                .ToDictionary(
                    x => x.Key,
                    x => x.Count(),
                    StringComparer.Ordinal);

        foreach (var control in workbook.Controls)
        {
            if (
                !objectiveCountByControl.ContainsKey(
                    control.FullControlId))
            {
                Error(
                    issues,
                    "cmmc.control.objectives_missing",
                    $"Control '{control.FullControlId}' does not contain any Assessment Objectives.");
            }
        }
    }

    private static void ValidateAssociations(
        CmmcFrameworkWorkbook workbook,
        ICollection<CmmcWorkbookValidationIssue> issues)
    {
        var knownNodes =
            workbook.Controls
                .Select(
                    x =>
                        x.FullControlId)
                .Concat(
                    workbook.Objectives
                        .Select(
                            x =>
                                x.FullObjectiveId))
                .ToHashSet(
                    StringComparer.Ordinal);

        foreach (var association in workbook.Associations)
        {
            ValidateWorkbookScope(
                issues,
                association.Framework,
                association.LevelCode,
                association.RevisionLabel,
                "Association");

            if (
                !string.IsNullOrWhiteSpace(
                    association.FromFullNodeId) &&
                !knownNodes.Contains(
                    association.FromFullNodeId))
            {
                Error(
                    issues,
                    "cmmc.association.source_unknown",
                    $"Association source node '{association.FromFullNodeId}' is not present in the workbook.");
            }

            if (
                !string.IsNullOrWhiteSpace(
                    association.ToFullNodeId) &&
                string.IsNullOrWhiteSpace(
                    association.TargetFramework) &&
                !knownNodes.Contains(
                    association.ToFullNodeId))
            {
                Error(
                    issues,
                    "cmmc.association.target_unknown",
                    $"Association target node '{association.ToFullNodeId}' is not present in the workbook.");
            }
        }
    }

    private static void ValidateDeclaredValidation(
        CmmcFrameworkWorkbook workbook,
        ICollection<CmmcWorkbookValidationIssue> issues)
    {
        ValidateDeclaredCount(
            workbook,
            issues,
            "Domains",
            CmmcFrameworkWorkbookConstants.ExpectedDomainCount);

        ValidateDeclaredCount(
            workbook,
            issues,
            "Controls",
            CmmcFrameworkWorkbookConstants.ExpectedControlCount);

        ValidateDeclaredCount(
            workbook,
            issues,
            "Objectives",
            CmmcFrameworkWorkbookConstants.ExpectedObjectiveCount);
    }

    private static void ValidateDeclaredCount(
        CmmcFrameworkWorkbook workbook,
        ICollection<CmmcWorkbookValidationIssue> issues,
        string item,
        int expected)
    {
        var row =
            workbook.DeclaredValidation
                .FirstOrDefault(
                    x =>
                        string.Equals(
                            x.Item,
                            item,
                            StringComparison.OrdinalIgnoreCase));

        if (row is null)
        {
            Error(
                issues,
                "cmmc.import_validation.row_missing",
                $"Import_Validation does not contain '{item}'.");

            return;
        }

        if (
            !int.TryParse(
                row.Expected,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var declaredExpected) ||
            !int.TryParse(
                row.Actual,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var declaredActual) ||
            declaredExpected != expected ||
            declaredActual != expected ||
            !string.Equals(
                row.Status,
                "PASS",
                StringComparison.OrdinalIgnoreCase))
        {
            Error(
                issues,
                "cmmc.import_validation.count_mismatch",
                $"Import_Validation row '{item}' must report {expected}/{expected} PASS.");
        }
    }

    private static void ValidateSourceProvenance(
        CmmcFrameworkWorkbook workbook,
        ICollection<CmmcWorkbookValidationIssue> issues)
    {
        var sourceDocument =
            Provenance(
                workbook,
                "Source Document");

        if (
            sourceDocument is null ||
            !string.Equals(
                sourceDocument.Value,
                CmmcFrameworkWorkbookConstants
                    .OfficialAssessmentGuide,
                StringComparison.Ordinal) ||
            sourceDocument.CountOrStatus is null ||
            !sourceDocument.CountOrStatus.Contains(
                CmmcFrameworkWorkbookConstants
                    .OfficialAssessmentGuideVersion,
                StringComparison.Ordinal))
        {
            Error(
                issues,
                "cmmc.provenance.source_document_invalid",
                "Source provenance must identify CMMC Assessment Guide - Level 2 Version 2.13.");
        }

        var publication =
            Provenance(
                workbook,
                "Publication Date");

        if (
            publication is null ||
            !string.Equals(
                publication.Value,
                CmmcFrameworkWorkbookConstants
                    .OfficialAssessmentGuidePublication,
                StringComparison.Ordinal))
        {
            Error(
                issues,
                "cmmc.provenance.publication_invalid",
                "Source provenance must identify the September 2024 publication.");
        }

        var sourceUrl =
            Provenance(
                workbook,
                "Official Source URL");

        if (
            sourceUrl is null ||
            string.IsNullOrWhiteSpace(
                sourceUrl.Value))
        {
            Error(
                issues,
                "cmmc.provenance.official_url_missing",
                "Source provenance must include the official source URL.");
        }
    }

    private static CmmcWorkbookSourceProvenanceEntry?
        Provenance(
            CmmcFrameworkWorkbook workbook,
            string item)
    {
        return workbook.SourceProvenance
            .FirstOrDefault(
                x =>
                    string.Equals(
                        x.Item,
                        item,
                        StringComparison.OrdinalIgnoreCase));
    }

    private static void ValidatePointSource(
        CmmcWorkbookControl control,
        ICollection<CmmcWorkbookValidationIssue> issues)
    {
        var points =
            control.Points?
                .Replace(
                    " ",
                    string.Empty,
                    StringComparison.Ordinal)
                .Trim();

        if (
            string.Equals(
                control.FullControlId,
                CmmcFrameworkWorkbookConstants
                    .SystemSecurityPlanControlId,
                StringComparison.Ordinal))
        {
            if (
                !string.IsNullOrWhiteSpace(
                    points))
            {
                Warning(
                    issues,
                    "cmmc.scoring.ssp_gate_points_ignored",
                    $"{control.FullControlId} is governed by the CMMC SSP completion gate; workbook Points must not become an ordinary scoring rule.");
            }

            return;
        }

        if (
            string.Equals(
                control.FullControlId,
                CmmcFrameworkWorkbookConstants
                    .MfaControlId,
                StringComparison.Ordinal) ||
            string.Equals(
                control.FullControlId,
                CmmcFrameworkWorkbookConstants
                    .EncryptionControlId,
                StringComparison.Ordinal))
        {
            if (
                string.Equals(
                    points,
                    "3/5",
                    StringComparison.Ordinal) ||
                string.Equals(
                    points,
                    "5",
                    StringComparison.Ordinal))
            {
                Warning(
                    issues,
                    "cmmc.scoring.special_points_provenance_only",
                    $"{control.FullControlId} workbook Points are import provenance only. Production special scoring is resolved by the governed CMMC scoring policy.");

                return;
            }

            Error(
                issues,
                "cmmc.scoring.special_points_invalid",
                $"{control.FullControlId} contains unexpected workbook scoring provenance '{control.Points}'.");

            return;
        }

        if (
            !int.TryParse(
                points,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var value) ||
            value is not (
                1 or
                3 or
                5))
        {
            Error(
                issues,
                "cmmc.scoring.standard_points_invalid",
                $"Control '{control.FullControlId}' must contain a standard workbook point value of 1, 3, or 5.");
        }
    }

    private static void ValidateWorkbookScope(
        ICollection<CmmcWorkbookValidationIssue> issues,
        string framework,
        string levelCode,
        string revisionLabel,
        string subject)
    {
        if (
            !string.Equals(
                framework,
                CmmcFrameworkWorkbookConstants.FrameworkName,
                StringComparison.Ordinal) ||
            !string.Equals(
                levelCode,
                CmmcFrameworkWorkbookConstants.LevelCode,
                StringComparison.Ordinal) ||
            !string.Equals(
                revisionLabel,
                CmmcFrameworkWorkbookConstants.RevisionLabel,
                StringComparison.Ordinal))
        {
            Error(
                issues,
                "cmmc.scope.mismatch",
                $"{subject} is outside the required CMMC L2 Rev 2 scope.");
        }
    }

    private static void Equal(
        ICollection<CmmcWorkbookValidationIssue> issues,
        string code,
        string expected,
        string actual,
        string label)
    {
        if (
            !string.Equals(
                expected,
                actual?.Trim(),
                StringComparison.Ordinal))
        {
            Error(
                issues,
                code,
                $"{label} must be '{expected}', not '{actual}'.");
        }
    }

    private static void Count(
        ICollection<CmmcWorkbookValidationIssue> issues,
        string code,
        int expected,
        int actual,
        string label)
    {
        if (actual != expected)
        {
            Error(
                issues,
                code,
                $"{label} count is {actual}; expected {expected}.");
        }
    }

    private static void Duplicate(
        ICollection<CmmcWorkbookValidationIssue> issues,
        string code,
        IEnumerable<string> values,
        string label)
    {
        var duplicate =
            values
                .GroupBy(
                    x => x,
                    StringComparer.Ordinal)
                .FirstOrDefault(
                    x =>
                        x.Count() > 1);

        if (duplicate is not null)
        {
            Error(
                issues,
                code,
                $"{label} '{duplicate.Key}' occurs more than once.");
        }
    }

    private static void RequiredText(
        ICollection<CmmcWorkbookValidationIssue> issues,
        string code,
        string? value,
        string label)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            Error(
                issues,
                code,
                $"{label} is required.");
        }
    }

    private static void Error(
        ICollection<CmmcWorkbookValidationIssue> issues,
        string code,
        string message)
    {
        issues.Add(
            new CmmcWorkbookValidationIssue(
                "Error",
                code,
                message));
    }

    private static void Warning(
        ICollection<CmmcWorkbookValidationIssue> issues,
        string code,
        string message)
    {
        issues.Add(
            new CmmcWorkbookValidationIssue(
                "Warning",
                code,
                message));
    }
}
