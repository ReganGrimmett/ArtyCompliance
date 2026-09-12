namespace Arty.Api.Data.Tenant.Frameworks.Reconciliation;

public static class CmmcFrameworkWorkbookConstants
{
    public const string FrameworkName =
        "CMMC";

    public const string Level =
        "2";

    public const string LevelCode =
        "L2";

    public const string Revision =
        "2";

    public const string RevisionLabel =
        "Rev 2";

    public const string FrameworkCode =
        "CMMC-L2-R2";

    public const int ExpectedDomainCount =
        14;

    public const int ExpectedControlCount =
        110;

    public const int ExpectedObjectiveCount =
        320;

    public const string MfaControlId =
        "IA.L2-3.5.3";

    public const string EncryptionControlId =
        "SC.L2-3.13.11";

    public const string SystemSecurityPlanControlId =
        "CA.L2-3.12.4";

    public const string OfficialAssessmentGuide =
        "CMMC Assessment Guide - Level 2";

    public const string OfficialAssessmentGuideVersion =
        "2.13";

    public const string OfficialAssessmentGuidePublication =
        "September 2024";

    public static IReadOnlyDictionary<string, string>
        ExpectedDomains { get; } =
            new Dictionary<string, string>(
                StringComparer.Ordinal)
            {
                ["AC"] = "Access Control",
                ["AT"] = "Awareness and Training",
                ["AU"] = "Audit and Accountability",
                ["CA"] = "Security Assessment",
                ["CM"] = "Configuration Management",
                ["IA"] = "Identification and Authentication",
                ["IR"] = "Incident Response",
                ["MA"] = "Maintenance",
                ["MP"] = "Media Protection",
                ["PS"] = "Personnel Security",
                ["PE"] = "Physical Protection",
                ["RA"] = "Risk Assessment",
                ["SC"] = "System and Communications Protection",
                ["SI"] = "System and Information Integrity"
            };

    public static IReadOnlyList<string>
        RequiredSheets { get; } =
            new[]
            {
                "README",
                "Framework",
                "Domains",
                "Controls",
                "Objectives",
                "Associations",
                "Import_Validation",
                "Example",
                "Source_Provenance"
            };
}

public sealed record CmmcFrameworkWorkbookMetadata(
    string FrameworkName,
    string Level,
    string LevelCode,
    string Revision,
    string RevisionLabel,
    string? Description,
    string? AuthoritySource,
    string? EffectiveDate,
    string Status,
    int? ExpectedDomains,
    int? ExpectedControls,
    int? ExpectedObjectives,
    bool SupportsScoring,
    string? ScoringMethod,
    string? ImportNotes);

public sealed record CmmcWorkbookDomain(
    string Framework,
    string LevelCode,
    string RevisionLabel,
    string Abbreviation,
    string Name,
    int DisplayOrder,
    string? Description,
    string? SourceReference,
    string? Tags,
    string? Notes);

public sealed record CmmcWorkbookControl(
    string Framework,
    string LevelCode,
    string RevisionLabel,
    string DomainAbbreviation,
    string DomainName,
    string ControlNumber,
    string FullControlId,
    string ControlTitle,
    string ControlStatement,
    string? Points,
    string? Discussion,
    string? FurtherDiscussion,
    string? SourceUrl,
    int DisplayOrder,
    string? Tags,
    string? Notes,
    string? OfficialGuideControlPages,
    string? OfficialObjectivePage,
    string? OfficialDiscussionPage,
    string? OfficialFurtherDiscussionPages,
    string? OfficialSourceDocument,
    string? OfficialSourceUrl);

public sealed record CmmcWorkbookObjective(
    string Framework,
    string LevelCode,
    string RevisionLabel,
    string DomainAbbreviation,
    string ControlNumber,
    string ObjectiveSuffix,
    string ParentFullControlId,
    string FullObjectiveId,
    string ObjectiveStatement,
    string? SourceReference,
    int DisplayOrder,
    string? Tags,
    string? Notes,
    string? OfficialObjectiveText,
    string? OfficialGuidePage,
    string? OfficialSourceDocument,
    string? OfficialSourceUrl);

public sealed record CmmcWorkbookAssociation(
    string Framework,
    string LevelCode,
    string RevisionLabel,
    string? FromFullNodeId,
    string? RelationshipType,
    string? ToFullNodeId,
    string? TargetFramework,
    string? TargetLevelRevision,
    string? ExternalTargetId,
    string? Rationale,
    string? Notes);

public sealed record CmmcWorkbookDeclaredValidation(
    string Item,
    string? Expected,
    string? Actual,
    string? Status);

public sealed record CmmcWorkbookSourceProvenanceEntry(
    string Item,
    string? Value,
    string? CountOrStatus,
    string? Notes);

public sealed record CmmcFrameworkWorkbook(
    CmmcFrameworkWorkbookMetadata Metadata,
    IReadOnlyList<CmmcWorkbookDomain> Domains,
    IReadOnlyList<CmmcWorkbookControl> Controls,
    IReadOnlyList<CmmcWorkbookObjective> Objectives,
    IReadOnlyList<CmmcWorkbookAssociation> Associations,
    IReadOnlyList<CmmcWorkbookDeclaredValidation>
        DeclaredValidation,
    IReadOnlyList<CmmcWorkbookSourceProvenanceEntry>
        SourceProvenance,
    string SourceSha256,
    IReadOnlyList<string> SheetNames);

public sealed record CmmcWorkbookValidationIssue(
    string Severity,
    string Code,
    string Message);

public sealed record CmmcWorkbookValidationResult(
    IReadOnlyList<CmmcWorkbookValidationIssue> Issues,
    bool IsStructurallyValid,
    bool SourceAlignmentValidated,
    bool CanActivate)
{
    public IReadOnlyList<CmmcWorkbookValidationIssue>
        Errors =>
            Issues
                .Where(
                    x =>
                        string.Equals(
                            x.Severity,
                            "Error",
                            StringComparison.Ordinal))
                .ToArray();

    public IReadOnlyList<CmmcWorkbookValidationIssue>
        Warnings =>
            Issues
                .Where(
                    x =>
                        string.Equals(
                            x.Severity,
                            "Warning",
                            StringComparison.Ordinal))
                .ToArray();
}

public sealed record CmmcReconciliationCount(
    int Existing,
    int Incoming,
    int Matched,
    int Create,
    int ContentUpdate,
    int Missing);

public sealed record CmmcFrameworkReconciliationPlan(
    string FrameworkCode,
    string FrameworkKey,
    Guid CanonicalFrameworkId,
    string CurrentReleaseKey,
    Guid CurrentFrameworkVersionId,
    CmmcReconciliationCount Domains,
    CmmcReconciliationCount Controls,
    CmmcReconciliationCount Objectives,
    bool FrameworkIdentityPreserved,
    bool CreatesDuplicateLogicalFramework,
    bool SourceAlignmentValidated,
    bool SafeToStage,
    string Status,
    IReadOnlyList<string> Notes);

public sealed record CmmcAuthoritativeControlContent(
    string FullControlId,
    string Discussion,
    string FurtherDiscussion,
    string? OfficialGuideControlPages,
    string? OfficialObjectivePage,
    string? OfficialDiscussionPage,
    string? OfficialFurtherDiscussionPages,
    string OfficialSourceDocument,
    string OfficialSourceUrl);

public sealed record CmmcBoundControlSourceContent(
    CmmcWorkbookControl Control,
    CmmcAuthoritativeControlContent AuthoritativeContent);

public sealed class CmmcWorkbookImportException
    : Exception
{
    public CmmcWorkbookImportException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}
