using System.Text;
using System.Text.RegularExpressions;

namespace Arty.Api.Data.Tenant.Frameworks.Reconciliation;

public static class
    CmmcAuthoritativeSourceAlignmentValidator
{
    private const decimal RequirementSimilarityMinimum =
        0.95m;

    private const decimal DiscussionSimilarityMinimum =
        0.90m;

    private const decimal ObjectiveSimilarityMinimum =
        0.95m;

    private static readonly Regex TokenPattern =
        new(
            @"[\p{L}\p{N}]+",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly Regex PageNumberPattern =
        new(
            @"\d+",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    public static CmmcSourceAlignmentResult Validate(
        CmmcFrameworkWorkbook workbook,
        CmmcAuthoritativeGuideManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(
            workbook);

        ArgumentNullException.ThrowIfNull(
            manifest);

        var issues =
            new List<CmmcSourceAlignmentIssue>();

        ValidateManifestIdentity(
            manifest,
            issues);

        var duplicateControl =
            manifest.Controls
                .GroupBy(
                    x =>
                        x.FullControlId,
                    StringComparer.Ordinal)
                .FirstOrDefault(
                    x =>
                        x.Count() > 1);

        if (duplicateControl is not null)
        {
            Error(
                issues,
                "cmmc.source.control_duplicate",
                duplicateControl.Key,
                "FullControlId",
                "The authoritative source manifest contains a duplicate Control ID.");

            return new CmmcSourceAlignmentResult(
                issues);
        }

        var sourceControls =
            manifest.Controls
                .ToDictionary(
                    x =>
                        x.FullControlId,
                    StringComparer.Ordinal);

        var workbookControlIds =
            workbook.Controls
                .Select(
                    x =>
                        x.FullControlId)
                .ToHashSet(
                    StringComparer.Ordinal);

        foreach (
            var extra
            in sourceControls.Keys.Except(
                workbookControlIds,
                StringComparer.Ordinal))
        {
            Error(
                issues,
                "cmmc.source.control_unknown",
                extra,
                "FullControlId",
                "The authoritative source contains a Control not present in the incoming workbook.");
        }

        foreach (
            var control
            in workbook.Controls)
        {
            if (
                !sourceControls.TryGetValue(
                    control.FullControlId,
                    out var source))
            {
                Error(
                    issues,
                    "cmmc.source.control_missing",
                    control.FullControlId,
                    "FullControlId",
                    "The authoritative source does not contain this Control.");

                continue;
            }

            ValidateText(
                issues,
                control.FullControlId,
                "Control Statement",
                control.ControlStatement,
                source.RequirementStatement,
                RequirementSimilarityMinimum,
                "cmmc.source.requirement_mismatch");

            ValidateText(
                issues,
                control.FullControlId,
                "Discussion",
                control.Discussion,
                source.Discussion,
                DiscussionSimilarityMinimum,
                "cmmc.source.discussion_mismatch");

            ValidateText(
                issues,
                control.FullControlId,
                "Further Discussion",
                control.FurtherDiscussion,
                source.FurtherDiscussion,
                DiscussionSimilarityMinimum,
                "cmmc.source.further_discussion_mismatch");

            ValidatePageRange(
                issues,
                control.FullControlId,
                "Official Guide Control Page(s)",
                control.OfficialGuideControlPages,
                source.StartGuidePage,
                source.EndGuidePage,
                "cmmc.source.control_pages_mismatch");

            ValidateSinglePage(
                issues,
                control.FullControlId,
                "Official Objective Page",
                control.OfficialObjectivePage,
                source.ObjectiveGuidePage,
                "cmmc.source.objective_page_mismatch");

            ValidateSinglePage(
                issues,
                control.FullControlId,
                "Official Discussion Page",
                control.OfficialDiscussionPage,
                source.DiscussionGuidePage,
                "cmmc.source.discussion_page_mismatch");

            ValidatePageRange(
                issues,
                control.FullControlId,
                "Official Further Discussion Page(s)",
                control.OfficialFurtherDiscussionPages,
                source.FurtherDiscussionStartGuidePage,
                source.FurtherDiscussionEndGuidePage,
                "cmmc.source.further_discussion_pages_mismatch");

            ValidateOfficialSourceMetadata(
                control,
                issues);
        }

        ValidateObjectives(
            workbook,
            manifest,
            issues);

        return new CmmcSourceAlignmentResult(
            issues);
    }

    public static string BuildReport(
        CmmcSourceAlignmentResult result)
    {
        ArgumentNullException.ThrowIfNull(
            result);

        var builder =
            new StringBuilder();

        builder.AppendLine(
            "CMMC AUTHORITATIVE SOURCE ALIGNMENT");

        builder.AppendLine();

        builder.AppendLine(
            $"Status: {(result.IsAligned ? "PASS" : "REQUIRES REVIEW")}");

        builder.AppendLine(
            $"Errors: {result.Errors.Count}");

        builder.AppendLine(
            $"Warnings: {result.Warnings.Count}");

        if (result.Issues.Count > 0)
        {
            builder.AppendLine();

            foreach (
                var issue
                in result.Issues)
            {
                var similarity =
                    issue.Similarity.HasValue
                        ? $" similarity={issue.Similarity.Value:0.000}"
                        : string.Empty;

                builder.AppendLine(
                    $"[{issue.Severity}] {issue.Code} | {issue.NodeId} | {issue.Field}{similarity}");

                builder.AppendLine(
                    $"  {issue.Message}");
            }
        }

        return builder.ToString();
    }

    private static void ValidateObjectives(
        CmmcFrameworkWorkbook workbook,
        CmmcAuthoritativeGuideManifest manifest,
        ICollection<CmmcSourceAlignmentIssue> issues)
    {
        var sourceObjectives =
            manifest.Controls
                .SelectMany(
                    x =>
                        x.Objectives)
                .GroupBy(
                    x =>
                        x.FullObjectiveId,
                    StringComparer.Ordinal)
                .ToDictionary(
                    x =>
                        x.Key,
                    x =>
                        x.ToArray(),
                    StringComparer.Ordinal);

        foreach (
            var objective
            in workbook.Objectives)
        {
            if (
                !sourceObjectives.TryGetValue(
                    objective.FullObjectiveId,
                    out var matches))
            {
                Error(
                    issues,
                    "cmmc.source.objective_missing",
                    objective.FullObjectiveId,
                    "FullObjectiveId",
                    "The authoritative guide does not contain this Objective.");

                continue;
            }

            if (matches.Length != 1)
            {
                Error(
                    issues,
                    "cmmc.source.objective_ambiguous",
                    objective.FullObjectiveId,
                    "FullObjectiveId",
                    "The authoritative guide contains an ambiguous Objective identity.");

                continue;
            }

            var source =
                matches[0];

            ValidateText(
                issues,
                objective.FullObjectiveId,
                "Objective Statement",
                objective.ObjectiveStatement,
                source.ObjectiveText,
                ObjectiveSimilarityMinimum,
                "cmmc.source.objective_statement_mismatch");

            if (
                !string.IsNullOrWhiteSpace(
                    objective.OfficialObjectiveText))
            {
                ValidateText(
                    issues,
                    objective.FullObjectiveId,
                    "Official Objective Text",
                    objective.OfficialObjectiveText,
                    source.ObjectiveText,
                    ObjectiveSimilarityMinimum,
                    "cmmc.source.official_objective_text_mismatch");
            }

            ValidateSinglePage(
                issues,
                objective.FullObjectiveId,
                "Official Guide Page",
                objective.OfficialGuidePage,
                source.GuidePage,
                "cmmc.source.objective_source_page_mismatch");

            ValidateObjectiveSourceMetadata(
                objective,
                issues);
        }

        var workbookObjectiveIds =
            workbook.Objectives
                .Select(
                    x =>
                        x.FullObjectiveId)
                .ToHashSet(
                    StringComparer.Ordinal);

        foreach (
            var sourceObjective
            in sourceObjectives.Keys)
        {
            if (
                !workbookObjectiveIds.Contains(
                    sourceObjective))
            {
                Error(
                    issues,
                    "cmmc.source.objective_unknown",
                    sourceObjective,
                    "FullObjectiveId",
                    "The authoritative guide contains an Objective not present in the workbook.");
            }
        }
    }

    private static void ValidateManifestIdentity(
        CmmcAuthoritativeGuideManifest manifest,
        ICollection<CmmcSourceAlignmentIssue> issues)
    {
        if (
            !string.Equals(
                manifest.SourceDocument,
                CmmcFrameworkWorkbookConstants
                    .OfficialAssessmentGuide,
                StringComparison.Ordinal) ||
            !string.Equals(
                manifest.Version,
                CmmcFrameworkWorkbookConstants
                    .OfficialAssessmentGuideVersion,
                StringComparison.Ordinal) ||
            !string.Equals(
                manifest.Publication,
                CmmcFrameworkWorkbookConstants
                    .OfficialAssessmentGuidePublication,
                StringComparison.Ordinal))
        {
            Error(
                issues,
                "cmmc.source.guide_identity_invalid",
                "CMMC-L2-R2",
                "Source",
                "The authoritative source manifest does not identify the required CMMC Assessment Guide Level 2 Version 2.13 September 2024.");
        }

        if (
            manifest.Controls.Count !=
            CmmcFrameworkWorkbookConstants
                .ExpectedControlCount)
        {
            Error(
                issues,
                "cmmc.source.control_count",
                "CMMC-L2-R2",
                "Controls",
                $"The authoritative guide contains {manifest.Controls.Count} Controls; expected 110.");
        }

        if (
            manifest.ObjectiveCount !=
            CmmcFrameworkWorkbookConstants
                .ExpectedObjectiveCount)
        {
            Error(
                issues,
                "cmmc.source.objective_count",
                "CMMC-L2-R2",
                "Objectives",
                $"The authoritative guide contains {manifest.ObjectiveCount} Objectives; expected 320.");
        }

        if (
            string.IsNullOrWhiteSpace(
                manifest.SourceSha256) ||
            manifest.SourceSha256.Length != 64)
        {
            Error(
                issues,
                "cmmc.source.sha256_invalid",
                "CMMC-L2-R2",
                "SourceSha256",
                "The authoritative source must be bound to a SHA-256 fingerprint.");
        }
    }

    private static void ValidateOfficialSourceMetadata(
        CmmcWorkbookControl control,
        ICollection<CmmcSourceAlignmentIssue> issues)
    {
        if (
            string.IsNullOrWhiteSpace(
                control.OfficialSourceDocument) ||
            !control.OfficialSourceDocument.Contains(
                "CMMC Assessment Guide",
                StringComparison.OrdinalIgnoreCase) ||
            !control.OfficialSourceDocument.Contains(
                "2.13",
                StringComparison.OrdinalIgnoreCase))
        {
            Error(
                issues,
                "cmmc.source.control_document_invalid",
                control.FullControlId,
                "Official Source Document",
                "Control source provenance must identify CMMC Assessment Guide Level 2 Version 2.13.");
        }

        ValidateOfficialUrl(
            control.FullControlId,
            "Official Source URL",
            control.OfficialSourceUrl,
            issues);
    }

    private static void ValidateObjectiveSourceMetadata(
        CmmcWorkbookObjective objective,
        ICollection<CmmcSourceAlignmentIssue> issues)
    {
        if (
            string.IsNullOrWhiteSpace(
                objective.OfficialSourceDocument) ||
            !objective.OfficialSourceDocument.Contains(
                "CMMC Assessment Guide",
                StringComparison.OrdinalIgnoreCase) ||
            !objective.OfficialSourceDocument.Contains(
                "2.13",
                StringComparison.OrdinalIgnoreCase))
        {
            Error(
                issues,
                "cmmc.source.objective_document_invalid",
                objective.FullObjectiveId,
                "Official Source Document",
                "Objective source provenance must identify CMMC Assessment Guide Level 2 Version 2.13.");
        }

        ValidateOfficialUrl(
            objective.FullObjectiveId,
            "Official Source URL",
            objective.OfficialSourceUrl,
            issues);
    }

    private static void ValidateOfficialUrl(
        string nodeId,
        string field,
        string? value,
        ICollection<CmmcSourceAlignmentIssue> issues)
    {
        if (
            string.IsNullOrWhiteSpace(
                value) ||
            !Uri.TryCreate(
                value,
                UriKind.Absolute,
                out var uri) ||
            !string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase) ||
            !uri.Host.EndsWith(
                "defense.gov",
                StringComparison.OrdinalIgnoreCase))
        {
            Error(
                issues,
                "cmmc.source.official_url_invalid",
                nodeId,
                field,
                "Official source URL must be an HTTPS defense.gov resource.");
        }
    }

    private static void ValidateText(
        ICollection<CmmcSourceAlignmentIssue> issues,
        string nodeId,
        string field,
        string? incoming,
        string authoritative,
        decimal minimumSimilarity,
        string code)
    {
        if (
            string.IsNullOrWhiteSpace(
                incoming))
        {
            Error(
                issues,
                code,
                nodeId,
                field,
                $"Workbook {field} is empty.");

            return;
        }

        var similarity =
            Similarity(
                incoming,
                authoritative);

        if (
            similarity <
            minimumSimilarity)
        {
            issues.Add(
                new CmmcSourceAlignmentIssue(
                    "Error",
                    code,
                    nodeId,
                    field,
                    $"Workbook {field} does not align with the authoritative Assessment Guide text.",
                    similarity));
        }
    }

    private static void ValidateSinglePage(
        ICollection<CmmcSourceAlignmentIssue> issues,
        string nodeId,
        string field,
        string? incoming,
        int expected,
        string code)
    {
        var pages =
            ParsePages(
                incoming);

        if (
            pages.Length != 1 ||
            pages[0] != expected)
        {
            Error(
                issues,
                code,
                nodeId,
                field,
                $"Workbook page reference '{incoming}' does not match authoritative guide page {expected}.");
        }
    }

    private static void ValidatePageRange(
        ICollection<CmmcSourceAlignmentIssue> issues,
        string nodeId,
        string field,
        string? incoming,
        int expectedStart,
        int expectedEnd,
        string code)
    {
        var pages =
            ParsePages(
                incoming);

        if (pages.Length == 0)
        {
            Error(
                issues,
                code,
                nodeId,
                field,
                $"Workbook page reference '{incoming}' is invalid.");

            return;
        }

        var actualStart =
            pages.Min();

        var actualEnd =
            pages.Max();

        if (
            actualStart != expectedStart ||
            actualEnd != expectedEnd)
        {
            Error(
                issues,
                code,
                nodeId,
                field,
                $"Workbook page reference '{incoming}' does not match authoritative guide pages {expectedStart}-{expectedEnd}.");
        }
    }

    private static int[] ParsePages(
        string? value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            return Array.Empty<int>();
        }

        return PageNumberPattern
            .Matches(
                value)
            .Select(
                x =>
                    int.Parse(
                        x.Value,
                        System.Globalization
                            .CultureInfo
                            .InvariantCulture))
            .ToArray();
    }

    private static decimal Similarity(
        string left,
        string right)
    {
        var leftTokens =
            Tokens(
                left);

        var rightTokens =
            Tokens(
                right);

        if (
            leftTokens.Count == 0 ||
            rightTokens.Count == 0)
        {
            return 0m;
        }

        var leftCounts =
            leftTokens
                .GroupBy(
                    x => x,
                    StringComparer.Ordinal)
                .ToDictionary(
                    x => x.Key,
                    x => x.Count(),
                    StringComparer.Ordinal);

        var rightCounts =
            rightTokens
                .GroupBy(
                    x => x,
                    StringComparer.Ordinal)
                .ToDictionary(
                    x => x.Key,
                    x => x.Count(),
                    StringComparer.Ordinal);

        var overlap =
            0;

        foreach (
            var value
            in leftCounts)
        {
            if (
                rightCounts.TryGetValue(
                    value.Key,
                    out var rightCount))
            {
                overlap +=
                    Math.Min(
                        value.Value,
                        rightCount);
            }
        }

        return
            (
                2m *
                overlap
            ) /
            (
                leftTokens.Count +
                rightTokens.Count
            );
    }

    private static IReadOnlyList<string>
        Tokens(
            string value)
    {
        var normalized =
            value
                .Normalize(
                    NormalizationForm.FormKC)
                .Replace(
                    '\u2018',
                    '\'')
                .Replace(
                    '\u2019',
                    '\'')
                .Replace(
                    '\u201C',
                    '"')
                .Replace(
                    '\u201D',
                    '"')
                .Replace(
                    '\u2013',
                    '-')
                .Replace(
                    '\u2014',
                    '-')
                .ToLowerInvariant();

        return TokenPattern
            .Matches(
                normalized)
            .Select(
                x =>
                    x.Value)
            .ToArray();
    }

    private static void Error(
        ICollection<CmmcSourceAlignmentIssue> issues,
        string code,
        string nodeId,
        string field,
        string message)
    {
        issues.Add(
            new CmmcSourceAlignmentIssue(
                "Error",
                code,
                nodeId,
                field,
                message));
    }
}
