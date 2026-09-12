using Arty.Api.Data.Tenant.Frameworks.Reconciliation;

namespace Arty.Api.Tests.Frameworks;

public sealed class
    CmmcAssessmentGuideSourceExtractorTests
{
    [Fact]
    public void Extract_ResolvesControlAndObjectivesBySemanticId()
    {
        var workbook =
            MinimalWorkbook();

        var pages =
            GuidePages(
                workbook);

        var manifest =
            CmmcAssessmentGuideSourceExtractor
                .Extract(
                    pages,
                    workbook,
                    new string(
                        'a',
                        64),
                    "https://dodcio.defense.gov/official.pdf");

        Assert.Equal(
            2,
            manifest.Controls.Count);

        Assert.Equal(
            8,
            manifest.ObjectiveCount);

        Assert.Equal(
            "AC.L2-3.1.1",
            manifest.Controls[0]
                .FullControlId);

        Assert.Contains(
            manifest.Controls[0]
                .Objectives,
            x =>
                x.FullObjectiveId ==
                "AC.L2-3.1.1[a]");
    }

    [Fact]
    public void Extract_SeparatesDiscussionAndFurtherDiscussion()
    {
        var workbook =
            MinimalWorkbook();

        var manifest =
            CmmcAssessmentGuideSourceExtractor
                .Extract(
                    GuidePages(
                        workbook),
                    workbook,
                    new string(
                        'b',
                        64),
                    "https://dodcio.defense.gov/official.pdf");

        var control =
            manifest.Controls[0];

        Assert.Contains(
            "authoritative discussion AC.L2-3.1.1",
            control.Discussion,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "authoritative further AC.L2-3.1.1",
            control.Discussion,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "authoritative further AC.L2-3.1.1",
            control.FurtherDiscussion,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Extract_DerivesOfficialGuidePageOffset()
    {
        var workbook =
            MinimalWorkbook();

        var manifest =
            CmmcAssessmentGuideSourceExtractor
                .Extract(
                    GuidePages(
                        workbook),
                    workbook,
                    new string(
                        'c',
                        64),
                    "https://dodcio.defense.gov/official.pdf");

        Assert.Equal(
            8,
            manifest.PdfToGuidePageOffset);

        Assert.Equal(
            14,
            manifest.Controls[0]
                .StartGuidePage);

        Assert.Equal(
            17,
            manifest.Controls[1]
                .StartGuidePage);
    }

    [Fact]
    public void Extract_FailsWhenSemanticObjectiveSetDoesNotMatchGuide()
    {
        var workbook =
            MinimalWorkbook();

        var targetControl =
            workbook.Controls[0];

        var targetObjective =
            workbook.Objectives
                .Where(
                    x =>
                        x.ParentFullControlId ==
                        targetControl.FullControlId)
                .OrderBy(
                    x =>
                        x.DisplayOrder)
                .Last();

        var targetObjectiveLine =
            $"{targetObjective.ObjectiveSuffix} {targetObjective.ObjectiveStatement};";

        var pages =
            GuidePages(
                    workbook)
                .Select(
                    page =>
                        page.PdfPageNumber == 22
                            ? page with
                            {
                                Text =
                                    page.Text.Replace(
                                        targetObjectiveLine,
                                        string.Empty,
                                        StringComparison.Ordinal)
                            }
                            : page)
                .ToArray();

        Assert.DoesNotContain(
            targetObjectiveLine,
            pages.Single(
                    x =>
                        x.PdfPageNumber == 22)
                .Text,
            StringComparison.Ordinal);

        var exception =
            Assert.Throws<
                CmmcWorkbookImportException>(
                    () =>
                        CmmcAssessmentGuideSourceExtractor
                            .Extract(
                                pages,
                                workbook,
                                new string(
                                    'd',
                                    64),
                                "https://dodcio.defense.gov/official.pdf"));

        Assert.Equal(
            "cmmc.guide.objective_identity_mismatch",
            exception.Code);
    }

    [Fact]
    public void Extract_UsesSemanticControlSequenceInsteadOfDisplayOrder()
    {
        var source =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var controlsById =
            source.Controls
                .ToDictionary(
                    x =>
                        x.FullControlId,
                    StringComparer.Ordinal);

        var accessControl =
            controlsById["AC.L2-3.1.1"]
                with
                {
                    DisplayOrder = 1
                };

        var securityAssessment =
            controlsById["CA.L2-3.12.4"]
                with
                {
                    DisplayOrder = 2
                };

        var configurationManagement =
            controlsById["CM.L2-3.4.1"]
                with
                {
                    DisplayOrder = 3
                };

        var controls =
            new[]
            {
                accessControl,
                securityAssessment,
                configurationManagement
            };

        var controlIds =
            controls
                .Select(
                    x =>
                        x.FullControlId)
                .ToHashSet(
                    StringComparer.Ordinal);

        var workbook =
            source with
            {
                Controls =
                    controls,

                Objectives =
                    source.Objectives
                        .Where(
                            x =>
                                controlIds.Contains(
                                    x.ParentFullControlId))
                        .ToArray()
            };

        var pages =
            new[]
            {
                new CmmcAssessmentGuidePage(
                    1,
                    """
                    CMMC Assessment Guide
                    Level 2
                    Version 2.13 | September 2024
                    """),

                new CmmcAssessmentGuidePage(
                    22,
                    Section(
                        accessControl,
                        workbook.Objectives
                            .Where(
                                x =>
                                    x.ParentFullControlId ==
                                    accessControl.FullControlId))),

                new CmmcAssessmentGuidePage(
                    25,
                    Section(
                        configurationManagement,
                        workbook.Objectives
                            .Where(
                                x =>
                                    x.ParentFullControlId ==
                                    configurationManagement.FullControlId))),

                new CmmcAssessmentGuidePage(
                    28,
                    Section(
                        securityAssessment,
                        workbook.Objectives
                            .Where(
                                x =>
                                    x.ParentFullControlId ==
                                    securityAssessment.FullControlId)))
            };

        var manifest =
            CmmcAssessmentGuideSourceExtractor
                .Extract(
                    pages,
                    workbook,
                    new string(
                        'e',
                        64),
                    "https://dodcio.defense.gov/official.pdf");

        Assert.Equal(
            new[]
            {
                "AC.L2-3.1.1",
                "CM.L2-3.4.1",
                "CA.L2-3.12.4"
            },
            manifest.Controls
                .Select(
                    x =>
                        x.FullControlId)
                .ToArray());

        Assert.Equal(
            new[]
            {
                14,
                17,
                20
            },
            manifest.Controls
                .Select(
                    x =>
                        x.StartGuidePage)
                .ToArray());
    }
    [Fact]
    public void Extract_AcceptsNumericFootnoteSuffixOnFurtherDiscussionHeading()
    {
        var workbook =
            MinimalWorkbook();

        var firstControl =
            workbook.Controls[0];

        var pages =
            GuidePages(
                    workbook)
                .Select(
                    page =>
                        page.PdfPageNumber == 22
                            ? page with
                            {
                                Text =
                                    page.Text.Replace(
                                        "FURTHER DISCUSSION",
                                        "FURTHER DISCUSSION196",
                                        StringComparison.Ordinal)
                            }
                            : page)
                .ToArray();

        Assert.Contains(
            "FURTHER DISCUSSION196",
            pages.Single(
                    x =>
                        x.PdfPageNumber == 22)
                .Text,
            StringComparison.Ordinal);

        var manifest =
            CmmcAssessmentGuideSourceExtractor
                .Extract(
                    pages,
                    workbook,
                    new string(
                        'f',
                        64),
                    "https://dodcio.defense.gov/official.pdf");

        var control =
            manifest.Controls.Single(
                x =>
                    x.FullControlId ==
                    firstControl.FullControlId);

        Assert.Contains(
            $"authoritative further {firstControl.FullControlId}",
            control.FurtherDiscussion,
            StringComparison.OrdinalIgnoreCase);
    }
    [Fact]
    public void Extract_RemovesCanonicalDomainHeadingFromRequirement()
    {
        var workbook =
            MinimalWorkbook();

        var first =
            workbook.Controls[0];

        var pages =
            GuidePages(
                    workbook)
                .Select(
                    page =>
                        page.PdfPageNumber == 22
                            ? page with
                            {
                                Text =
                                    "Access Control (AC)" +
                                    Environment.NewLine +
                                    page.Text
                            }
                            : page)
                .ToArray();

        var manifest =
            CmmcAssessmentGuideSourceExtractor
                .Extract(
                    pages,
                    workbook,
                    new string(
                        'g',
                        64),
                    "https://dodcio.defense.gov/official.pdf");

        var control =
            manifest.Controls.Single(
                x =>
                    x.FullControlId ==
                    first.FullControlId);

        Assert.DoesNotContain(
            "Access Control (AC)",
            control.RequirementStatement,
            StringComparison.Ordinal);

        Assert.Contains(
            first.ControlStatement,
            control.RequirementStatement,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Extract_DoesNotTreatInlineExampleAsFurtherDiscussionBoundary()
    {
        var workbook =
            MinimalWorkbook();

        var first =
            workbook.Controls[0];

        var original =
            $"This is authoritative further {first.FullControlId}.";

        var replacement =
            original +
            " For" +
            Environment.NewLine +
            "example, this continuation remains part of Further Discussion.";

        var pages =
            GuidePages(
                    workbook)
                .Select(
                    page =>
                        page.PdfPageNumber == 22
                            ? page with
                            {
                                Text =
                                    page.Text.Replace(
                                        original,
                                        replacement,
                                        StringComparison.Ordinal)
                            }
                            : page)
                .ToArray();

        var manifest =
            CmmcAssessmentGuideSourceExtractor
                .Extract(
                    pages,
                    workbook,
                    new string(
                        'h',
                        64),
                    "https://dodcio.defense.gov/official.pdf");

        var control =
            manifest.Controls.Single(
                x =>
                    x.FullControlId ==
                    first.FullControlId);

        Assert.Contains(
            "example, this continuation remains part of Further Discussion.",
            control.FurtherDiscussion,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Extract_BoundsFinalControlBeforeAppendixPages()
    {
        var workbook =
            MinimalWorkbook();

        var pages =
            GuidePages(
                    workbook)
                .Select(
                    page =>
                        page.PdfPageNumber == 25
                            ? page with
                            {
                                Text =
                                    page.Text +
                                    Environment.NewLine +
                                    "KEY REFERENCES"
                            }
                            : page)
                .Concat(
                    new[]
                    {
                        new CmmcAssessmentGuidePage(
                            26,
                            """
                            CMMC Assessment Guide
                            Level 2
                            Version 2.13 | September 2024
                            Appendix A - Acronyms and Abbreviations
                            """)
                    })
                .ToArray();

        var manifest =
            CmmcAssessmentGuideSourceExtractor
                .Extract(
                    pages,
                    workbook,
                    new string(
                        'i',
                        64),
                    "https://dodcio.defense.gov/official.pdf");

        Assert.Equal(
            17,
            manifest.Controls[1]
                .EndGuidePage);
    }
    private static CmmcFrameworkWorkbook
        MinimalWorkbook()
    {
        var source =
            CmmcFrameworkReconciliationTestData
                .ValidWorkbook();

        var controls =
            source.Controls
                .Take(2)
                .ToArray();

        var controlIds =
            controls
                .Select(
                    x =>
                        x.FullControlId)
                .ToHashSet(
                    StringComparer.Ordinal);

        var objectives =
            source.Objectives
                .Where(
                    x =>
                        controlIds.Contains(
                            x.ParentFullControlId))
                .ToArray();

        return source with
        {
            Controls =
                controls,

            Objectives =
                objectives
        };
    }

    private static CmmcAssessmentGuidePage[]
        GuidePages(
            CmmcFrameworkWorkbook workbook)
    {
        var first =
            workbook.Controls[0];

        var second =
            workbook.Controls[1];

        return new[]
        {
            new CmmcAssessmentGuidePage(
                1,
                """
                CMMC Assessment Guide
                Level 2
                Version 2.13 | September 2024
                """),

            new CmmcAssessmentGuidePage(
                22,
                Section(
                    first,
                    workbook.Objectives
                        .Where(
                            x =>
                                x.ParentFullControlId ==
                                first.FullControlId))),

            new CmmcAssessmentGuidePage(
                25,
                Section(
                    second,
                    workbook.Objectives
                        .Where(
                            x =>
                                x.ParentFullControlId ==
                                second.FullControlId)))
        };
    }

    private static string Section(
        CmmcWorkbookControl control,
        IEnumerable<CmmcWorkbookObjective>
            objectives)
    {
        var objectiveLines =
            objectives.Select(
                objective =>
                    $"{objective.ObjectiveSuffix} {objective.ObjectiveStatement};");

        return string.Join(
            Environment.NewLine,
            new[]
            {
                $"{control.FullControlId} - {control.ControlTitle}",
                control.ControlStatement,
                "ASSESSMENT OBJECTIVES [NIST SP 800-171A]",
                "Determine if:"
            }
            .Concat(
                objectiveLines)
            .Concat(
                new[]
                {
                    "POTENTIAL ASSESSMENT METHODS AND OBJECTS [NIST SP 800-171A]",
                    "Examine sample.",
                    "DISCUSSION [NIST SP 800-171 REV. 2]",
                    $"This is authoritative discussion {control.FullControlId}.",
                    "FURTHER DISCUSSION",
                    $"This is authoritative further {control.FullControlId}.",
                    "Example",
                    "Example content.",
                    "KEY REFERENCES",
                    $"CMMC Assessment Guide - Level 2 | Version 2.13 {control.DisplayOrder}"
                }));
    }
}
