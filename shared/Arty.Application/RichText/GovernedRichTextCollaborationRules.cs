namespace Arty.Application.RichText;

public static class
    GovernedRichTextCollaborationResourceTypes
{
    public const string ArtifactNarrative =
        "ArtifactNarrative";

    public const string AssessmentObjectiveNarrative =
        "AssessmentObjectiveNarrative";

    public static IReadOnlySet<string>
        All { get; } =
            new HashSet<string>(
                new[]
                {
                    ArtifactNarrative,
                    AssessmentObjectiveNarrative
                },
                StringComparer.Ordinal);
}

public static class
    GovernedRichTextCollaborationFieldKeys
{
    public const string ArtifactDescription =
        "Description";

    public const string ArtifactCollectionInstructions =
        "CollectionInstructions";

    public const string ArtifactReviewerGuidance =
        "ReviewerGuidance";

    public const string ObjectiveImplementationStatement =
        "ImplementationStatement";

    public const string ObjectiveSummaryNotes =
        "SummaryNotes";

    public const string ObjectiveC3PaoAssessmentNotes =
        "C3PaoAssessmentNotes";

    public static IReadOnlySet<string>
        ArtifactNarrativeFields { get; } =
            new HashSet<string>(
                new[]
                {
                    ArtifactDescription,
                    ArtifactCollectionInstructions,
                    ArtifactReviewerGuidance
                },
                StringComparer.Ordinal);

    public static IReadOnlySet<string>
        AssessmentObjectiveNarrativeFields { get; } =
            new HashSet<string>(
                new[]
                {
                    ObjectiveImplementationStatement,
                    ObjectiveSummaryNotes,
                    ObjectiveC3PaoAssessmentNotes
                },
                StringComparer.Ordinal);
}

public sealed record
    GovernedRichTextCollaborationResourceIdentity(
        Guid OrganizationId,
        string ResourceType,
        Guid ResourceId,
        Guid? AssessmentId,
        string FieldKey);

public static class
    GovernedRichTextCollaborationRules
{
    public const int MaximumThreadsPerField =
        500;

    public const int MaximumCommentsPerThread =
        500;

    public static
        GovernedRichTextCollaborationResourceIdentity
        ValidateIdentity(
            Guid organizationId,
            string resourceType,
            Guid resourceId,
            Guid? assessmentId,
            string fieldKey)
    {
        if (
            organizationId ==
                Guid.Empty)
        {
            throw new ArgumentException(
                "Collaboration organization identifier is required.",
                nameof(organizationId));
        }

        if (
            resourceId ==
                Guid.Empty)
        {
            throw new ArgumentException(
                "Collaboration resource identifier is required.",
                nameof(resourceId));
        }

        if (
            string.IsNullOrWhiteSpace(
                resourceType) ||
            !GovernedRichTextCollaborationResourceTypes
                .All
                .Contains(
                    resourceType))
        {
            throw new ArgumentException(
                "Collaboration resource type is invalid.",
                nameof(resourceType));
        }

        if (
            string.IsNullOrWhiteSpace(
                fieldKey))
        {
            throw new ArgumentException(
                "Collaboration field key is required.",
                nameof(fieldKey));
        }

        if (
            resourceType.Length >
                GovernedRichTextCollaborationLimits
                    .MaximumResourceTypeLength)
        {
            throw new ArgumentException(
                "Collaboration resource type exceeds its governed length.",
                nameof(resourceType));
        }

        if (
            fieldKey.Length >
                GovernedRichTextCollaborationLimits
                    .MaximumFieldKeyLength)
        {
            throw new ArgumentException(
                "Collaboration field key exceeds its governed length.",
                nameof(fieldKey));
        }

        if (
            string.Equals(
                resourceType,
                GovernedRichTextCollaborationResourceTypes
                    .ArtifactNarrative,
                StringComparison.Ordinal))
        {
            if (
                assessmentId.HasValue)
            {
                throw new ArgumentException(
                    "Artifact Narrative collaboration cannot carry an Assessment identifier.",
                    nameof(assessmentId));
            }

            if (
                !GovernedRichTextCollaborationFieldKeys
                    .ArtifactNarrativeFields
                    .Contains(
                        fieldKey))
            {
                throw new ArgumentException(
                    "Artifact Narrative collaboration field is invalid.",
                    nameof(fieldKey));
            }
        }
        else if (
            string.Equals(
                resourceType,
                GovernedRichTextCollaborationResourceTypes
                    .AssessmentObjectiveNarrative,
                StringComparison.Ordinal))
        {
            if (
                !assessmentId.HasValue ||
                assessmentId.Value ==
                    Guid.Empty)
            {
                throw new ArgumentException(
                    "Assessment Objective collaboration requires an Assessment identifier.",
                    nameof(assessmentId));
            }

            if (
                !GovernedRichTextCollaborationFieldKeys
                    .AssessmentObjectiveNarrativeFields
                    .Contains(
                        fieldKey))
            {
                throw new ArgumentException(
                    "Assessment Objective collaboration field is invalid.",
                    nameof(fieldKey));
            }
        }
        else
        {
            throw new ArgumentException(
                "Collaboration resource type is invalid.",
                nameof(resourceType));
        }

        return new
            GovernedRichTextCollaborationResourceIdentity(
                organizationId,
                resourceType,
                resourceId,
                assessmentId,
                fieldKey);
    }
}
