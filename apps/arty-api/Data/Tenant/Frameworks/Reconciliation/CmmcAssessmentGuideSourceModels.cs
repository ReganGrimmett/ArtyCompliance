namespace Arty.Api.Data.Tenant.Frameworks.Reconciliation;

public sealed record CmmcAssessmentGuidePage(
    int PdfPageNumber,
    string Text);

public sealed record CmmcAuthoritativeGuideObjective(
    string FullObjectiveId,
    string ObjectiveSuffix,
    string ObjectiveText,
    int GuidePage);

public sealed record CmmcAuthoritativeGuideControl(
    string FullControlId,
    string ControlTitle,
    string RequirementStatement,
    string Discussion,
    string FurtherDiscussion,
    int StartGuidePage,
    int EndGuidePage,
    int ObjectiveGuidePage,
    int DiscussionGuidePage,
    int FurtherDiscussionStartGuidePage,
    int FurtherDiscussionEndGuidePage,
    IReadOnlyList<CmmcAuthoritativeGuideObjective>
        Objectives);

public sealed record CmmcAuthoritativeGuideManifest(
    string SourceDocument,
    string Version,
    string Publication,
    string OfficialSourceUrl,
    string SourceSha256,
    int PdfToGuidePageOffset,
    IReadOnlyList<CmmcAuthoritativeGuideControl>
        Controls)
{
    public int ObjectiveCount =>
        Controls.Sum(
            x =>
                x.Objectives.Count);
}

public sealed record CmmcSourceAlignmentIssue(
    string Severity,
    string Code,
    string NodeId,
    string Field,
    string Message,
    decimal? Similarity = null);

public sealed record CmmcSourceAlignmentResult(
    IReadOnlyList<CmmcSourceAlignmentIssue> Issues)
{
    public IReadOnlyList<CmmcSourceAlignmentIssue>
        Errors =>
            Issues
                .Where(
                    x =>
                        string.Equals(
                            x.Severity,
                            "Error",
                            StringComparison.Ordinal))
                .ToArray();

    public IReadOnlyList<CmmcSourceAlignmentIssue>
        Warnings =>
            Issues
                .Where(
                    x =>
                        string.Equals(
                            x.Severity,
                            "Warning",
                            StringComparison.Ordinal))
                .ToArray();

    public bool IsAligned =>
        Errors.Count == 0;
}
