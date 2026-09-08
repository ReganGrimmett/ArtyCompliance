namespace Arty.Api.Data.Tenant.RichText;

public static class
    GovernedRichTextReferenceTargetTypes
{
    public const string Document =
        "Document";

    public const string DocumentSection =
        "DocumentSection";

    public const string Artifact =
        "Artifact";

    public const string ArtifactVersion =
        "ArtifactVersion";

    public const string Evidence =
        "Evidence";

    public const string FrameworkRequirement =
        "FrameworkRequirement";

    public const string Objective =
        "Objective";

    public const string Assessment =
        "Assessment";

    public const string Finding =
        "Finding";

    public const string Poam =
        "Poam";

    public const string Task =
        "Task";

    public static IReadOnlyList<string>
        Ordered { get; } =
            new[]
            {
                Document,
                DocumentSection,
                Artifact,
                ArtifactVersion,
                Evidence,
                FrameworkRequirement,
                Objective,
                Assessment,
                Finding,
                Poam,
                Task
            };

    public static bool IsDefined(
        string? value) =>
        !string.IsNullOrWhiteSpace(
            value) &&
        Ordered.Contains(
            value,
            StringComparer.Ordinal);
}

public sealed record
    GovernedRichTextReferenceSearchRequest(
        string? Search,
        IReadOnlyList<string>? TargetTypes,
        Guid? CurrentAssessmentId,
        int Take = 20);

public sealed record
    GovernedRichTextReferenceResolveRequest(
        string TargetObjectType,
        Guid TargetObjectId,
        Guid? TargetVersionId,
        string? TargetSectionId,
        string? DisplayLabel,
        Guid? CurrentAssessmentId = null);

public sealed record
    GovernedRichTextReferenceTargetResult(
        string TargetObjectType,
        Guid TargetObjectId,
        Guid? TargetVersionId,
        string? TargetSectionId,
        string DisplayLabel,
        string? SecondaryLabel,
        Guid? AssessmentId,
        string? Status,
        DateTime? UpdatedAtUtc);

public sealed class
    GovernedRichTextReferenceTenantException
    : Exception
{
    public GovernedRichTextReferenceTenantException(
        int statusCode,
        string code,
        string message,
        Exception? innerException = null)
        : base(
            message,
            innerException)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}
