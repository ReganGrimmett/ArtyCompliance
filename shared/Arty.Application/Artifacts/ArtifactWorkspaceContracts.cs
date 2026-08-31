namespace Arty.Application.Artifacts;

public static class ArtifactOwnershipKinds
{
    public const string Organization =
        "Organization";

    public const string Provider =
        "Provider";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Organization,
                Provider
            },
            StringComparer.Ordinal);
}

public static class ArtifactAccessClassifications
{
    public const string Standard =
        "Standard";

    public const string Restricted =
        "Restricted";

    public const string ProviderProprietary =
        "ProviderProprietary";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Standard,
                Restricted,
                ProviderProprietary
            },
            StringComparer.Ordinal);
}

public static class ArtifactAssociationTypes
{
    public const string AssessmentEvidence =
        "AssessmentEvidence";

    public const string RequirementSatisfaction =
        "RequirementSatisfaction";

    public const string EvidenceRequestResponse =
        "EvidenceRequestResponse";

    public const string ProviderDelivered =
        "ProviderDelivered";
}

public static class ArtifactEvidenceRequestStatuses
{
    public const string Open =
        "Open";

    public const string Assigned =
        "Assigned";

    public const string InProgress =
        "In Progress";

    public const string EvidenceSubmitted =
        "Evidence Submitted";

    public const string UnderReview =
        "Under Review";

    public const string UpdateRequested =
        "Update Requested";

    public const string Accepted =
        "Accepted";

    public const string Cancelled =
        "Cancelled";

    public const string NotApplicable =
        "Not Applicable";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Open,
                Assigned,
                InProgress,
                EvidenceSubmitted,
                UnderReview,
                UpdateRequested,
                Accepted,
                Cancelled,
                NotApplicable
            },
            StringComparer.Ordinal);
}

public static class ArtifactEvidenceRequestPriorities
{
    public const string Low =
        "Low";

    public const string Normal =
        "Normal";

    public const string High =
        "High";

    public const string Urgent =
        "Urgent";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Low,
                Normal,
                High,
                Urgent
            },
            StringComparer.Ordinal);
}

public static class ArtifactEvidenceRequestTransitions
{
    private static readonly
        IReadOnlyDictionary<
            string,
            IReadOnlySet<string>>
        Allowed =
            new Dictionary<
                string,
                IReadOnlySet<string>>(
                StringComparer.Ordinal)
            {
                [ArtifactEvidenceRequestStatuses.Open] =
                    Set(
                        ArtifactEvidenceRequestStatuses.Assigned,
                        ArtifactEvidenceRequestStatuses.InProgress,
                        ArtifactEvidenceRequestStatuses.Cancelled,
                        ArtifactEvidenceRequestStatuses.NotApplicable),

                [ArtifactEvidenceRequestStatuses.Assigned] =
                    Set(
                        ArtifactEvidenceRequestStatuses.InProgress,
                        ArtifactEvidenceRequestStatuses.Cancelled,
                        ArtifactEvidenceRequestStatuses.NotApplicable),

                [ArtifactEvidenceRequestStatuses.InProgress] =
                    Set(
                        ArtifactEvidenceRequestStatuses.EvidenceSubmitted,
                        ArtifactEvidenceRequestStatuses.Cancelled,
                        ArtifactEvidenceRequestStatuses.NotApplicable),

                [ArtifactEvidenceRequestStatuses.EvidenceSubmitted] =
                    Set(
                        ArtifactEvidenceRequestStatuses.UnderReview),

                [ArtifactEvidenceRequestStatuses.UnderReview] =
                    Set(
                        ArtifactEvidenceRequestStatuses.Accepted,
                        ArtifactEvidenceRequestStatuses.UpdateRequested,
                        ArtifactEvidenceRequestStatuses.NotApplicable),

                [ArtifactEvidenceRequestStatuses.UpdateRequested] =
                    Set(
                        ArtifactEvidenceRequestStatuses.InProgress,
                        ArtifactEvidenceRequestStatuses.Cancelled),

                [ArtifactEvidenceRequestStatuses.Accepted] =
                    Set(),

                [ArtifactEvidenceRequestStatuses.Cancelled] =
                    Set(),

                [ArtifactEvidenceRequestStatuses.NotApplicable] =
                    Set()
            };

    public static bool CanTransition(
        string fromStatus,
        string toStatus)
    {
        if (
            string.Equals(
                fromStatus,
                toStatus,
                StringComparison.Ordinal))
        {
            return ArtifactEvidenceRequestStatuses
                .All
                .Contains(
                    fromStatus);
        }

        return
            Allowed.TryGetValue(
                fromStatus,
                out var targets) &&
            targets.Contains(
                toStatus);
    }

    private static IReadOnlySet<string> Set(
        params string[] values) =>
        new HashSet<string>(
            values,
            StringComparer.Ordinal);
}

public static class ArtifactReviewScopes
{
    public const string Preparation =
        "Preparation";

    public const string FormalC3Pao =
        "FormalC3PAO";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Preparation,
                FormalC3Pao
            },
            StringComparer.Ordinal);
}

public static class ArtifactReviewStates
{
    public const string NotReviewed =
        "Not Reviewed";

    public const string UnderReview =
        "Under Review";

    public const string Accepted =
        "Accepted";

    public const string UpdateRequested =
        "Update Requested";

    public const string NotApplicable =
        "Not Applicable";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                NotReviewed,
                UnderReview,
                Accepted,
                UpdateRequested,
                NotApplicable
            },
            StringComparer.Ordinal);
}

public static class ArtifactCollectionStates
{
    public const string Queued =
        "Queued";

    public const string Running =
        "Running";

    public const string Succeeded =
        "Succeeded";

    public const string Failed =
        "Failed";

    public const string Cancelled =
        "Cancelled";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Queued,
                Running,
                Succeeded,
                Failed,
                Cancelled
            },
            StringComparer.Ordinal);
}

public static class ArtifactEvidencePackageTypes
{
    public const string Preparation =
        "Preparation";

    public const string FinalAssessment =
        "FinalAssessment";

    public const string Closure =
        "Closure";

    public const string Internal =
        "Internal";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Preparation,
                FinalAssessment,
                Closure,
                Internal
            },
            StringComparer.Ordinal);
}

public static class ArtifactEvidencePackageStates
{
    public const string Draft =
        "Draft";

    public const string Finalized =
        "Finalized";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Draft,
                Finalized
            },
            StringComparer.Ordinal);
}