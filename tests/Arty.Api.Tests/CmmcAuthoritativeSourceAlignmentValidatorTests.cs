using Arty.Api.Data.Tenant.Frameworks.Reconciliation;

namespace Arty.Api.Tests.Frameworks;

public sealed class
    CmmcAuthoritativeSourceAlignmentValidatorTests
{
    [Fact]
    public void AlignedAuthoritativeSource_Passes()
    {
        var workbook =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var manifest =
            Manifest(
                workbook);

        var result =
            CmmcAuthoritativeSourceAlignmentValidator
                .Validate(
                    workbook,
                    manifest);

        Assert.True(
            result.IsAligned,
            string.Join(
                Environment.NewLine,
                result.Errors.Select(
                    x =>
                        $"{x.Code}: {x.Message}")));
    }

    [Fact]
    public void ShiftedDiscussionRows_AreDetectedByFullControlId()
    {
        var workbook =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var manifest =
            Manifest(
                workbook);

        var first =
            manifest.Controls[0];

        var second =
            manifest.Controls[1];

        var shifted =
            manifest with
            {
                Controls =
                    manifest.Controls
                        .Select(
                            control =>
                                control.FullControlId ==
                                    first.FullControlId
                                    ? control with
                                    {
                                        Discussion =
                                            second.Discussion
                                    }
                                    : control.FullControlId ==
                                        second.FullControlId
                                        ? control with
                                        {
                                            Discussion =
                                                first.Discussion
                                        }
                                        : control)
                        .ToArray()
            };

        var result =
            CmmcAuthoritativeSourceAlignmentValidator
                .Validate(
                    workbook,
                    shifted);

        Assert.False(
            result.IsAligned);

        Assert.Contains(
            result.Errors,
            x =>
                x.NodeId ==
                    first.FullControlId &&
                x.Code ==
                    "cmmc.source.discussion_mismatch");

        Assert.Contains(
            result.Errors,
            x =>
                x.NodeId ==
                    second.FullControlId &&
                x.Code ==
                    "cmmc.source.discussion_mismatch");
    }

    [Fact]
    public void FormattingOnlyWhitespaceDifferences_DoNotFailAlignment()
    {
        var workbook =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var manifest =
            Manifest(
                workbook);

        var first =
            manifest.Controls[0];

        var formattingOnly =
            manifest with
            {
                Controls =
                    manifest.Controls
                        .Select(
                            control =>
                                control.FullControlId ==
                                    first.FullControlId
                                    ? control with
                                    {
                                        Discussion =
                                            "  " +
                                            first.Discussion
                                                .Replace(
                                                    " ",
                                                    "   ",
                                                    StringComparison.Ordinal) +
                                            "  "
                                    }
                                    : control)
                        .ToArray()
            };

        var result =
            CmmcAuthoritativeSourceAlignmentValidator
                .Validate(
                    workbook,
                    formattingOnly);

        Assert.True(
            result.IsAligned);
    }

    [Fact]
    public void IncorrectOfficialPageReference_FailsClosed()
    {
        var workbook =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var manifest =
            Manifest(
                workbook);

        var first =
            manifest.Controls[0];

        var invalid =
            manifest with
            {
                Controls =
                    manifest.Controls
                        .Select(
                            control =>
                                control.FullControlId ==
                                    first.FullControlId
                                    ? control with
                                    {
                                        StartGuidePage =
                                            99
                                    }
                                    : control)
                        .ToArray()
            };

        var result =
            CmmcAuthoritativeSourceAlignmentValidator
                .Validate(
                    workbook,
                    invalid);

        Assert.False(
            result.IsAligned);

        Assert.Contains(
            result.Errors,
            x =>
                x.NodeId ==
                    first.FullControlId &&
                x.Code ==
                    "cmmc.source.control_pages_mismatch");
    }

    [Fact]
    public void MissingAuthoritativeObjective_FailsClosed()
    {
        var workbook =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var manifest =
            Manifest(
                workbook);

        var first =
            manifest.Controls[0];

        var missingObjective =
            first.Objectives[0]
                .FullObjectiveId;

        var invalid =
            manifest with
            {
                Controls =
                    manifest.Controls
                        .Select(
                            control =>
                                control.FullControlId ==
                                    first.FullControlId
                                    ? control with
                                    {
                                        Objectives =
                                            control.Objectives
                                                .Skip(1)
                                                .ToArray()
                                    }
                                    : control)
                        .ToArray()
            };

        var result =
            CmmcAuthoritativeSourceAlignmentValidator
                .Validate(
                    workbook,
                    invalid);

        Assert.False(
            result.IsAligned);

        Assert.Contains(
            result.Errors,
            x =>
                x.NodeId ==
                    missingObjective &&
                x.Code ==
                    "cmmc.source.objective_missing");
    }

    private static CmmcAuthoritativeGuideManifest
        Manifest(
            CmmcFrameworkWorkbook workbook)
    {
        var objectives =
            workbook.Objectives
                .GroupBy(
                    x =>
                        x.ParentFullControlId,
                    StringComparer.Ordinal)
                .ToDictionary(
                    x =>
                        x.Key,
                    x =>
                        x.ToArray(),
                    StringComparer.Ordinal);

        var controls =
            workbook.Controls
                .Select(
                    control =>
                    {
                        var controlPages =
                            PageRange(
                                control
                                    .OfficialGuideControlPages);

                        var objectivePage =
                            SinglePage(
                                control
                                    .OfficialObjectivePage);

                        var discussionPage =
                            SinglePage(
                                control
                                    .OfficialDiscussionPage);

                        var furtherPages =
                            PageRange(
                                control
                                    .OfficialFurtherDiscussionPages);

                        return new CmmcAuthoritativeGuideControl(
                            control.FullControlId,
                            control.ControlTitle,
                            control.ControlStatement,
                            control.Discussion!,
                            control.FurtherDiscussion!,
                            controlPages.Start,
                            controlPages.End,
                            objectivePage,
                            discussionPage,
                            furtherPages.Start,
                            furtherPages.End,
                            objectives[
                                    control.FullControlId]
                                .Select(
                                    objective =>
                                        new CmmcAuthoritativeGuideObjective(
                                            objective.FullObjectiveId,
                                            objective.ObjectiveSuffix,
                                            objective.ObjectiveStatement,
                                            SinglePage(
                                                objective
                                                    .OfficialGuidePage)))
                                .ToArray());
                    })
                .ToArray();

        return new CmmcAuthoritativeGuideManifest(
            "CMMC Assessment Guide - Level 2",
            "2.13",
            "September 2024",
            "https://dodcio.defense.gov/Portals/0/Documents/CMMC/AssessmentGuideL2v2.pdf",
            new string(
                'a',
                64),
            8,
            controls);
    }

    private static (
        int Start,
        int End
    ) PageRange(
        string? value)
    {
        var values =
            System.Text.RegularExpressions.Regex
                .Matches(
                    value ?? string.Empty,
                    @"\d+")
                .Select(
                    x =>
                        int.Parse(
                            x.Value,
                            System.Globalization
                                .CultureInfo
                                .InvariantCulture))
                .ToArray();

        if (values.Length == 0)
        {
            throw new InvalidOperationException(
                $"Invalid test page range '{value}'.");
        }

        return (
            values.Min(),
            values.Max()
        );
    }

    private static int SinglePage(
        string? value)
    {
        return PageRange(
                value)
            .Start;
    }
}
