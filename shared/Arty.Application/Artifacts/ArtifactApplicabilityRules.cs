namespace Arty.Application.Artifacts;

public sealed record ArtifactApplicabilityDraft(
    string TechnologyMode =
        ArtifactApplicabilityModes.Unrestricted,
    IReadOnlyList<Guid>? InScopeTechnologyDefinitionIds =
        null,
    string ServiceAgreementMode =
        ArtifactApplicabilityModes.Unrestricted,
    IReadOnlyList<Guid>? ServiceAgreementDefinitionIds =
        null)
{
    public static ArtifactApplicabilityDraft
        Unrestricted() =>
            new(
                ArtifactApplicabilityModes.Unrestricted,
                Array.Empty<Guid>(),
                ArtifactApplicabilityModes.Unrestricted,
                Array.Empty<Guid>());
}

public static class ArtifactApplicabilityDecisionReasons
{
    public const string Applicable =
        "Applicable";

    public const string InvalidConfiguration =
        "InvalidConfiguration";

    public const string TechnologyMismatch =
        "TechnologyMismatch";

    public const string ServiceAgreementMismatch =
        "ServiceAgreementMismatch";
}

public sealed record ArtifactApplicabilityEvaluationInput(
    string TechnologyMode,
    IReadOnlyCollection<Guid>
        AllowedTechnologyDefinitionIds,
    IReadOnlyCollection<Guid>
        EffectiveAssessmentTechnologyDefinitionIds,
    string ServiceAgreementMode,
    IReadOnlyCollection<Guid>
        AllowedServiceAgreementDefinitionIds,
    IReadOnlyCollection<Guid>
        AssessmentServiceAgreementDefinitionIds);

public sealed record ArtifactApplicabilityEvaluationResult(
    bool IsApplicable,
    bool TechnologyMatched,
    bool ServiceAgreementMatched,
    string Reason);

public static class ArtifactApplicabilityRules
{
    public static ArtifactApplicabilityEvaluationResult
        Evaluate(
            ArtifactApplicabilityEvaluationInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (
            !ArtifactApplicabilityModes.All.Contains(
                input.TechnologyMode) ||
            !ArtifactApplicabilityModes.All.Contains(
                input.ServiceAgreementMode))
        {
            return Invalid();
        }

        var allowedTechnologies =
            Distinct(
                input.AllowedTechnologyDefinitionIds);

        var effectiveTechnologies =
            Distinct(
                input
                    .EffectiveAssessmentTechnologyDefinitionIds);

        var allowedServiceAgreements =
            Distinct(
                input.AllowedServiceAgreementDefinitionIds);

        var assessmentServiceAgreements =
            Distinct(
                input
                    .AssessmentServiceAgreementDefinitionIds);

        /*
         * Unrestricted and Restricted are deliberately
         * explicit. Association rows are forbidden for an
         * Unrestricted dimension because otherwise the
         * persisted meaning becomes ambiguous.
         */
        if (
            input.TechnologyMode ==
                ArtifactApplicabilityModes.Unrestricted &&
            allowedTechnologies.Count > 0)
        {
            return Invalid();
        }

        if (
            input.ServiceAgreementMode ==
                ArtifactApplicabilityModes.Unrestricted &&
            allowedServiceAgreements.Count > 0)
        {
            return Invalid();
        }

        if (
            input.TechnologyMode ==
                ArtifactApplicabilityModes.Restricted &&
            allowedTechnologies.Count == 0)
        {
            return Invalid();
        }

        if (
            input.ServiceAgreementMode ==
                ArtifactApplicabilityModes.Restricted &&
            allowedServiceAgreements.Count == 0)
        {
            return Invalid();
        }

        var serviceAgreementMatched =
            input.ServiceAgreementMode ==
                ArtifactApplicabilityModes.Unrestricted ||
            allowedServiceAgreements.Overlaps(
                assessmentServiceAgreements);

        /*
         * Service Agreement applicability is a hard gate.
         * It is evaluated before Technology so a service
         * mismatch cannot be masked by a Technology match.
         */
        if (!serviceAgreementMatched)
        {
            return new(
                false,
                false,
                false,
                ArtifactApplicabilityDecisionReasons
                    .ServiceAgreementMismatch);
        }

        var technologyMatched =
            input.TechnologyMode ==
                ArtifactApplicabilityModes.Unrestricted ||
            allowedTechnologies.Overlaps(
                effectiveTechnologies);

        if (!technologyMatched)
        {
            return new(
                false,
                false,
                true,
                ArtifactApplicabilityDecisionReasons
                    .TechnologyMismatch);
        }

        return new(
            true,
            true,
            true,
            ArtifactApplicabilityDecisionReasons
                .Applicable);
    }

    public static IReadOnlySet<Guid>
        ResolveEffectiveTechnologyScope(
            IReadOnlyCollection<Guid>
                assessmentTechnologyDefinitionIds,
            bool requirementOverrideExists,
            IReadOnlyCollection<Guid>
                requirementTechnologyDefinitionIds)
    {
        ArgumentNullException.ThrowIfNull(
            assessmentTechnologyDefinitionIds);

        ArgumentNullException.ThrowIfNull(
            requirementTechnologyDefinitionIds);

        return requirementOverrideExists
            ? Distinct(
                requirementTechnologyDefinitionIds)
            : Distinct(
                assessmentTechnologyDefinitionIds);
    }

    private static HashSet<Guid> Distinct(
        IEnumerable<Guid> values)
    {
        return values
            .Where(x => x != Guid.Empty)
            .ToHashSet();
    }

    private static ArtifactApplicabilityEvaluationResult
        Invalid() =>
            new(
                false,
                false,
                false,
                ArtifactApplicabilityDecisionReasons
                    .InvalidConfiguration);
}