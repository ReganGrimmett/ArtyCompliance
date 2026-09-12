using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Arty.Api.Data.Tenant.Frameworks.Reconciliation;

public static class CmmcAssessmentGuideSourceExtractor
{
    private const string FirstControlId =
        "AC.L2-3.1.1";

    private const int FirstControlGuidePage =
        14;

    private static readonly Regex AssessmentObjectivesHeading =
        new(
            @"(?im)^\s*ASSESSMENT OBJECTIVES\b[^\r\n]*",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly Regex DetermineIfHeading =
        new(
            @"(?im)^\s*Determine if:\s*$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly Regex AssessmentMethodsHeading =
        new(
            @"(?im)^\s*POTENTIAL ASSESSMENT METHODS AND OBJECTS\b[^\r\n]*",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly Regex DiscussionHeading =
        new(
            @"(?im)^\s*DISCUSSION\b[^\r\n]*",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly Regex FurtherDiscussionHeading =
        new(
            @"(?im)^\s*FURTHER DISCUSSION(?:\d{1,3})?\b[^\r\n]*",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly Regex FurtherDiscussionEnd =
        new(
            @"(?im)^\s*(?:EXAMPLE(?:\s+\d+)?|POTENTIAL ASSESSMENT CONSIDERATIONS|KEY REFERENCES?)\s*$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly Regex KeyReferencesHeading =
        new(
            @"(?im)^\s*KEY REFERENCES?\s*$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));
    private static readonly Regex ObjectiveEntryPattern =
        new(
            @"(?ms)^\s*(?<suffix>\[[a-z]\])\s+(?<text>.*?)(?=^\s*\[[a-z]\]\s+|\z)",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly Regex GuideHeaderFooter =
        new(
            @"(?im)^\s*CMMC Assessment Guide\s*[–—-]\s*Level 2\s*\|\s*Version 2\.13\s+\d+\s*$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly Regex FootnoteLine =
        new(
            @"(?im)^\s*\d+\s+NIST SP 800-(?:171|171A)[^\r\n]*$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly Regex BlankLines =
        new(
            @"(?:\r?\n){3,}",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    public static CmmcAuthoritativeGuideManifest Extract(
        IReadOnlyList<CmmcAssessmentGuidePage> pages,
        CmmcFrameworkWorkbook workbook,
        string sourceSha256,
        string officialSourceUrl)
    {
        ArgumentNullException.ThrowIfNull(
            pages);

        ArgumentNullException.ThrowIfNull(
            workbook);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            sourceSha256);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            officialSourceUrl);

        ValidateGuideIdentity(
            pages);

        var orderedControls =
            workbook.Controls
                .OrderBy(
                    control =>
                        ParseControlSequence(
                            control))
                .ToArray();

        if (orderedControls.Length == 0)
        {
            throw SourceError(
                "cmmc.guide.controls_missing",
                "No incoming Controls were available for Assessment Guide reconciliation.");
        }

        var starts =
            orderedControls
                .Select(
                    control =>
                        new ControlStart(
                            control,
                            FindControlStartPage(
                                pages,
                                control.FullControlId)))
                .ToArray();

        ValidateControlStartOrder(
            starts);

        var first =
            starts.SingleOrDefault(
                x =>
                    string.Equals(
                        x.Control.FullControlId,
                        FirstControlId,
                        StringComparison.Ordinal))
            ?? throw SourceError(
                "cmmc.guide.first_control_missing",
                $"The official guide extraction could not resolve '{FirstControlId}'.");

        var pdfToGuidePageOffset =
            first.PdfPageNumber -
            FirstControlGuidePage;

        if (
            pdfToGuidePageOffset <= 0 ||
            pdfToGuidePageOffset > 20)
        {
            throw SourceError(
                "cmmc.guide.page_offset_invalid",
                $"Unexpected PDF-to-guide page offset '{pdfToGuidePageOffset}'.");
        }

        var objectivesByControl =
            workbook.Objectives
                .GroupBy(
                    x =>
                        x.ParentFullControlId,
                    StringComparer.Ordinal)
                .ToDictionary(
                    x =>
                        x.Key,
                    x =>
                        x.OrderBy(
                                value =>
                                    value.DisplayOrder)
                            .ToArray(),
                    StringComparer.Ordinal);

        var authoritativeControls =
            new List<CmmcAuthoritativeGuideControl>(
                starts.Length);

        for (
            var index = 0;
            index < starts.Length;
            index++)
        {
            var current =
                starts[index];

            var nextPdfPage =
                index + 1 < starts.Length
                    ? starts[index + 1]
                        .PdfPageNumber
                    : FindFinalControlEndPdfPage(
                            pages,
                            current.PdfPageNumber,
                            current.Control.FullControlId) +
                        1;

            var sectionPages =
                pages
                    .Where(
                        page =>
                            page.PdfPageNumber >=
                                current.PdfPageNumber &&
                            page.PdfPageNumber <
                                nextPdfPage)
                    .OrderBy(
                        page =>
                            page.PdfPageNumber)
                    .ToArray();

            if (sectionPages.Length == 0)
            {
                throw SourceError(
                    "cmmc.guide.section_missing",
                    $"No official Assessment Guide section was resolved for '{current.Control.FullControlId}'.");
            }

            if (
                !objectivesByControl.TryGetValue(
                    current.Control.FullControlId,
                    out var expectedObjectives))
            {
                throw SourceError(
                    "cmmc.guide.objectives_missing",
                    $"No incoming Objective set exists for '{current.Control.FullControlId}'.");
            }

            authoritativeControls.Add(
                ExtractControl(
                    current.Control,
                    expectedObjectives,
                    sectionPages,
                    current.PdfPageNumber,
                    nextPdfPage - 1,
                    pdfToGuidePageOffset));
        }

        if (
            authoritativeControls.Count !=
            workbook.Controls.Count)
        {
            throw SourceError(
                "cmmc.guide.control_count_mismatch",
                $"The official guide produced {authoritativeControls.Count} Controls; expected {workbook.Controls.Count}.");
        }

        var objectiveCount =
            authoritativeControls.Sum(
                x =>
                    x.Objectives.Count);

        if (
            objectiveCount !=
            workbook.Objectives.Count)
        {
            throw SourceError(
                "cmmc.guide.objective_count_mismatch",
                $"The official guide produced {objectiveCount} Objectives; expected {workbook.Objectives.Count}.");
        }

        return new CmmcAuthoritativeGuideManifest(
            CmmcFrameworkWorkbookConstants
                .OfficialAssessmentGuide,
            CmmcFrameworkWorkbookConstants
                .OfficialAssessmentGuideVersion,
            CmmcFrameworkWorkbookConstants
                .OfficialAssessmentGuidePublication,
            officialSourceUrl,
            sourceSha256,
            pdfToGuidePageOffset,
            authoritativeControls);
    }

    private static CmmcAuthoritativeGuideControl
        ExtractControl(
            CmmcWorkbookControl control,
            IReadOnlyList<CmmcWorkbookObjective>
                expectedObjectives,
            IReadOnlyList<CmmcAssessmentGuidePage>
                sectionPages,
            int startPdfPage,
            int endPdfPage,
            int pageOffset)
    {
        var sectionText =
            CleanSection(
                sectionPages,
                control.FullControlId);

        var requirement =
            ExtractBefore(
                sectionText,
                AssessmentObjectivesHeading,
                control.FullControlId,
                "Requirement");
        requirement =
            RemoveCanonicalDomainHeading(
                requirement,
                control);

        var objectiveBlock =
            ExtractObjectiveBlock(
                sectionText,
                control.FullControlId);

        var discussion =
            ExtractBetween(
                sectionText,
                DiscussionHeading,
                FurtherDiscussionHeading,
                control.FullControlId,
                "Discussion");

        var furtherDiscussion =
            ExtractAfterUntil(
                sectionText,
                FurtherDiscussionHeading,
                FurtherDiscussionEnd,
                control.FullControlId,
                "Further Discussion");

        var objectivePage =
            FindHeadingPage(
                sectionPages,
                AssessmentObjectivesHeading,
                pageOffset,
                control.FullControlId,
                "Assessment Objectives");

        var discussionPage =
            FindHeadingPage(
                sectionPages,
                DiscussionHeading,
                pageOffset,
                control.FullControlId,
                "Discussion");

        var furtherDiscussionStartPage =
            FindHeadingPage(
                sectionPages,
                FurtherDiscussionHeading,
                pageOffset,
                control.FullControlId,
                "Further Discussion");

        var furtherDiscussionEndPage =
            FindFurtherDiscussionEndPage(
                sectionPages,
                furtherDiscussionStartPage,
                pageOffset,
                control.FullControlId);

        var parsedObjectives =
            ParseObjectives(
                control.FullControlId,
                objectiveBlock,
                objectivePage);

        var expectedObjectiveIds =
            expectedObjectives
                .Select(
                    x =>
                        x.FullObjectiveId)
                .ToHashSet(
                    StringComparer.Ordinal);

        var parsedObjectiveIds =
            parsedObjectives
                .Select(
                    x =>
                        x.FullObjectiveId)
                .ToHashSet(
                    StringComparer.Ordinal);

        if (
            !expectedObjectiveIds.SetEquals(
                parsedObjectiveIds))
        {
            var missing =
                expectedObjectiveIds
                    .Except(
                        parsedObjectiveIds,
                        StringComparer.Ordinal)
                    .OrderBy(
                        x => x,
                        StringComparer.Ordinal)
                    .ToArray();

            var extra =
                parsedObjectiveIds
                    .Except(
                        expectedObjectiveIds,
                        StringComparer.Ordinal)
                    .OrderBy(
                        x => x,
                        StringComparer.Ordinal)
                    .ToArray();

            throw SourceError(
                "cmmc.guide.objective_identity_mismatch",
                $"Official guide Objective identities for '{control.FullControlId}' do not match the workbook. Missing=[{string.Join(", ", missing)}], Extra=[{string.Join(", ", extra)}].");
        }

        return new CmmcAuthoritativeGuideControl(
            control.FullControlId,
            control.ControlTitle,
            CleanExtractedText(
                requirement),
            CleanExtractedText(
                discussion),
            CleanExtractedText(
                furtherDiscussion),
            startPdfPage -
                pageOffset,
            endPdfPage -
                pageOffset,
            objectivePage,
            discussionPage,
            furtherDiscussionStartPage,
            furtherDiscussionEndPage,
            parsedObjectives);
    }

    private static IReadOnlyList<
            CmmcAuthoritativeGuideObjective>
        ParseObjectives(
            string parentControlId,
            string objectiveBlock,
            int guidePage)
    {
        var matches =
            ObjectiveEntryPattern
                .Matches(
                    objectiveBlock);

        if (matches.Count == 0)
        {
            throw SourceError(
                "cmmc.guide.objective_parse_failed",
                $"Assessment Objectives could not be parsed for '{parentControlId}'.");
        }

        var result =
            new List<CmmcAuthoritativeGuideObjective>(
                matches.Count);

        foreach (
            Match match
            in matches)
        {
            var suffix =
                match.Groups["suffix"]
                    .Value
                    .Trim();

            var text =
                CleanObjectiveText(
                    match.Groups["text"]
                        .Value);

            result.Add(
                new CmmcAuthoritativeGuideObjective(
                    parentControlId +
                        suffix,
                    suffix,
                    text,
                    guidePage));
        }

        var duplicate =
            result
                .GroupBy(
                    x =>
                        x.FullObjectiveId,
                    StringComparer.Ordinal)
                .FirstOrDefault(
                    x =>
                        x.Count() > 1);

        if (duplicate is not null)
        {
            throw SourceError(
                "cmmc.guide.objective_duplicate",
                $"Official guide extraction produced duplicate Objective '{duplicate.Key}'.");
        }

        return result;
    }

    private static string ExtractObjectiveBlock(
        string sectionText,
        string controlId)
    {
        var heading =
            AssessmentObjectivesHeading
                .Match(
                    sectionText);

        if (!heading.Success)
        {
            throw SourceError(
                "cmmc.guide.objective_heading_missing",
                $"Assessment Objectives heading is missing for '{controlId}'.");
        }

        var remaining =
            sectionText[
                (
                    heading.Index +
                    heading.Length
                )..];

        var determine =
            DetermineIfHeading
                .Match(
                    remaining);

        if (!determine.Success)
        {
            throw SourceError(
                "cmmc.guide.determine_if_missing",
                $"'Determine if:' is missing for '{controlId}'.");
        }

        var start =
            determine.Index +
            determine.Length;

        var methods =
            AssessmentMethodsHeading
                .Match(
                    remaining,
                    start);

        if (!methods.Success)
        {
            throw SourceError(
                "cmmc.guide.assessment_methods_heading_missing",
                $"Assessment Methods heading is missing for '{controlId}'.");
        }

        return remaining.Substring(
            start,
            methods.Index - start);
    }

    private static string ExtractBefore(
        string text,
        Regex endHeading,
        string controlId,
        string field)
    {
        var end =
            endHeading.Match(
                text);

        if (!end.Success)
        {
            throw SourceError(
                "cmmc.guide.section_heading_missing",
                $"'{field}' boundary could not be resolved for '{controlId}'.");
        }

        var value =
            text[..end.Index];

        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            throw SourceError(
                "cmmc.guide.section_empty",
                $"'{field}' is empty for '{controlId}'.");
        }

        return value;
    }

    private static string ExtractBetween(
        string text,
        Regex startHeading,
        Regex endHeading,
        string controlId,
        string field)
    {
        var start =
            startHeading.Match(
                text);

        if (!start.Success)
        {
            throw SourceError(
                "cmmc.guide.section_heading_missing",
                $"'{field}' start heading is missing for '{controlId}'.");
        }

        var valueStart =
            start.Index +
            start.Length;

        var end =
            endHeading.Match(
                text,
                valueStart);

        if (!end.Success)
        {
            throw SourceError(
                "cmmc.guide.section_heading_missing",
                $"'{field}' end heading is missing for '{controlId}'.");
        }

        var value =
            text.Substring(
                valueStart,
                end.Index -
                    valueStart);

        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            throw SourceError(
                "cmmc.guide.section_empty",
                $"'{field}' is empty for '{controlId}'.");
        }

        return value;
    }

    private static string ExtractAfterUntil(
        string text,
        Regex startHeading,
        Regex endHeading,
        string controlId,
        string field)
    {
        var start =
            startHeading.Match(
                text);

        if (!start.Success)
        {
            throw SourceError(
                "cmmc.guide.section_heading_missing",
                $"'{field}' start heading is missing for '{controlId}'.");
        }

        var valueStart =
            start.Index +
            start.Length;

        var end =
            endHeading.Match(
                text,
                valueStart);

        var value =
            end.Success
                ? text.Substring(
                    valueStart,
                    end.Index -
                        valueStart)
                : text[
                    valueStart..];

        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            throw SourceError(
                "cmmc.guide.section_empty",
                $"'{field}' is empty for '{controlId}'.");
        }

        return value;
    }

    private static string CleanSection(
        IReadOnlyList<CmmcAssessmentGuidePage>
            pages,
        string controlId)
    {
        var heading =
            ControlHeading(
                controlId);

        var builder =
            new StringBuilder();

        foreach (
            var page
            in pages)
        {
            var text =
                NormalizeLineBreaks(
                    page.Text);

            text =
                heading.Replace(
                    text,
                    string.Empty);

            text =
                GuideHeaderFooter.Replace(
                    text,
                    string.Empty);

            text =
                FootnoteLine.Replace(
                    text,
                    string.Empty);

            builder.AppendLine(
                text.Trim());
        }

        return BlankLines
            .Replace(
                builder.ToString(),
                "\n\n")
            .Trim();
    }

    private static string CleanExtractedText(
        string value)
    {
        var normalized =
            NormalizeLineBreaks(
                value);

        normalized =
            FootnoteLine.Replace(
                normalized,
                string.Empty);

        normalized =
            BlankLines.Replace(
                normalized,
                "\n\n");

        return normalized.Trim();
    }

    private static string CleanObjectiveText(
        string value)
    {
        var result =
            CleanExtractedText(
                value)
                .Trim();

        result =
            Regex.Replace(
                result,
                @"\s*;\s*(?:and\s*)?$",
                string.Empty,
                RegexOptions.IgnoreCase |
                RegexOptions.CultureInvariant,
                TimeSpan.FromMilliseconds(100));

        return result.Trim();
    }

    private static string RemoveCanonicalDomainHeading(
        string value,
        CmmcWorkbookControl control)
    {
        if (
            !CmmcFrameworkWorkbookConstants.ExpectedDomains
                .TryGetValue(
                    control.DomainAbbreviation,
                    out var domainName))
        {
            throw SourceError(
                "cmmc.guide.domain_identity_invalid",
                $"Control '{control.FullControlId}' has unknown Domain '{control.DomainAbbreviation}'.");
        }

        var normalized =
            NormalizeLineBreaks(
                    value)
                .Trim();

        var heading =
            $"{domainName} ({control.DomainAbbreviation})";

        if (
            !normalized.StartsWith(
                heading + "\n",
                StringComparison.Ordinal))
        {
            return normalized;
        }

        var remainder =
            normalized[
                    heading.Length..]
                .TrimStart();

        if (
            string.IsNullOrWhiteSpace(
                remainder))
        {
            throw SourceError(
                "cmmc.guide.requirement_empty",
                $"Control '{control.FullControlId}' contained only a Domain heading and no requirement text.");
        }

        return remainder;
    }
    private static (int Family, int Requirement)
        ParseControlSequence(
            CmmcWorkbookControl control)
    {
        var parts =
            control.ControlNumber.Split(
                '.',
                StringSplitOptions.None);

        if (
            parts.Length != 3 ||
            !string.Equals(
                parts[0],
                "3",
                StringComparison.Ordinal) ||
            !int.TryParse(
                parts[1],
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var family) ||
            !int.TryParse(
                parts[2],
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var requirement) ||
            family is < 1 or > 14 ||
            requirement <= 0)
        {
            throw SourceError(
                "cmmc.guide.control_number_invalid",
                $"Control '{control.FullControlId}' has invalid CMMC Control Number '{control.ControlNumber}'.");
        }

        return (
            family,
            requirement);
    }
    private static int FindControlStartPage(
        IReadOnlyList<CmmcAssessmentGuidePage>
            pages,
        string controlId)
    {
        var heading =
            ControlHeading(
                controlId);

        var page =
            pages
                .Where(
                    x =>
                        x.PdfPageNumber >
                        10)
                .OrderBy(
                    x =>
                        x.PdfPageNumber)
                .FirstOrDefault(
                    x =>
                        heading.IsMatch(
                            NormalizeLineBreaks(
                                x.Text)));

        return page?.PdfPageNumber
            ?? throw SourceError(
                "cmmc.guide.control_heading_missing",
                $"Official Assessment Guide heading for '{controlId}' was not found.");
    }

    private static int FindHeadingPage(
        IReadOnlyList<CmmcAssessmentGuidePage>
            pages,
        Regex heading,
        int pageOffset,
        string controlId,
        string field)
    {
        var page =
            pages
                .OrderBy(
                    x =>
                        x.PdfPageNumber)
                .FirstOrDefault(
                    x =>
                        heading.IsMatch(
                            NormalizeLineBreaks(
                                x.Text)));

        if (page is null)
        {
            throw SourceError(
                "cmmc.guide.field_page_missing",
                $"The official guide page for '{field}' on '{controlId}' could not be resolved.");
        }

        return page.PdfPageNumber -
            pageOffset;
    }

    private static int FindFinalControlEndPdfPage(
        IReadOnlyList<CmmcAssessmentGuidePage> pages,
        int startPdfPage,
        string controlId)
    {
        var page =
            pages
                .Where(
                    value =>
                        value.PdfPageNumber >=
                        startPdfPage)
                .OrderBy(
                    value =>
                        value.PdfPageNumber)
                .FirstOrDefault(
                    value =>
                        KeyReferencesHeading.IsMatch(
                            NormalizeLineBreaks(
                                value.Text)));

        return page?.PdfPageNumber
            ?? throw SourceError(
                "cmmc.guide.final_control_end_missing",
                $"The final KEY REFERENCES boundary for '{controlId}' was not found.");
    }
    private static int FindFurtherDiscussionEndPage(
        IReadOnlyList<CmmcAssessmentGuidePage>
            pages,
        int furtherStartGuidePage,
        int pageOffset,
        string controlId)
    {
        foreach (
            var page
            in pages.OrderBy(
                value =>
                    value.PdfPageNumber))
        {
            var guidePage =
                page.PdfPageNumber -
                pageOffset;

            if (
                guidePage <
                furtherStartGuidePage)
            {
                continue;
            }

            var normalized =
                NormalizeLineBreaks(
                    page.Text);

            var end =
                FurtherDiscussionEnd.Match(
                    normalized);

            if (!end.Success)
            {
                continue;
            }

            if (
                guidePage ==
                furtherStartGuidePage)
            {
                return guidePage;
            }

            var beforeBoundary =
                normalized[
                    ..end.Index];

            beforeBoundary =
                GuideHeaderFooter.Replace(
                    beforeBoundary,
                    string.Empty);

            beforeBoundary =
                FootnoteLine.Replace(
                    beforeBoundary,
                    string.Empty);

            beforeBoundary =
                ControlHeading(
                        controlId)
                    .Replace(
                        beforeBoundary,
                        string.Empty);

            if (
                string.IsNullOrWhiteSpace(
                    beforeBoundary))
            {
                return Math.Max(
                    furtherStartGuidePage,
                    guidePage - 1);
            }

            return guidePage;
        }

        throw SourceError(
            "cmmc.guide.further_discussion_end_missing",
            $"The end boundary for Further Discussion on '{controlId}' was not found.");
    }
    private static void ValidateGuideIdentity(
        IReadOnlyList<CmmcAssessmentGuidePage>
            pages)
    {
        if (pages.Count == 0)
        {
            throw SourceError(
                "cmmc.guide.empty",
                "The Assessment Guide source is empty.");
        }

        var identityText =
            string.Join(
                "\n",
                pages
                    .OrderBy(
                        x =>
                            x.PdfPageNumber)
                    .Take(12)
                    .Select(
                        x =>
                            x.Text));

        if (
            !identityText.Contains(
                "CMMC Assessment Guide",
                StringComparison.OrdinalIgnoreCase) ||
            !identityText.Contains(
                "Level 2",
                StringComparison.OrdinalIgnoreCase) ||
            !identityText.Contains(
                "Version 2.13",
                StringComparison.OrdinalIgnoreCase) ||
            !identityText.Contains(
                "September 2024",
                StringComparison.OrdinalIgnoreCase))
        {
            throw SourceError(
                "cmmc.guide.identity_invalid",
                "The supplied PDF is not the expected CMMC Assessment Guide - Level 2, Version 2.13, September 2024.");
        }
    }

    private static void ValidateControlStartOrder(
        IReadOnlyList<ControlStart> starts)
    {
        var duplicatePage =
            starts
                .GroupBy(
                    x =>
                        x.PdfPageNumber)
                .FirstOrDefault(
                    x =>
                        x.Count() > 1);

        if (duplicatePage is not null)
        {
            throw SourceError(
                "cmmc.guide.control_page_ambiguous",
                $"Multiple Control sections were resolved to PDF page {duplicatePage.Key}.");
        }

        for (
            var index = 1;
            index < starts.Count;
            index++)
        {
            if (
                starts[index]
                    .PdfPageNumber <=
                starts[index - 1]
                    .PdfPageNumber)
            {
                throw SourceError(
                    "cmmc.guide.control_order_invalid",
                    $"Official guide section order is inconsistent between '{starts[index - 1].Control.FullControlId}' and '{starts[index].Control.FullControlId}'.");
            }
        }
    }

    private static Regex ControlHeading(
        string controlId)
    {
        return new Regex(
            $@"(?im)^\s*{Regex.Escape(controlId)}\s*[–—-]\s*[^\r\n]+$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));
    }

    private static string NormalizeLineBreaks(
        string value)
    {
        return value
            .Replace(
                "\r\n",
                "\n",
                StringComparison.Ordinal)
            .Replace(
                '\r',
                '\n');
    }

    private static CmmcWorkbookImportException
        SourceError(
            string code,
            string message)
    {
        return new CmmcWorkbookImportException(
            code,
            message);
    }

    private sealed record ControlStart(
        CmmcWorkbookControl Control,
        int PdfPageNumber);
}
