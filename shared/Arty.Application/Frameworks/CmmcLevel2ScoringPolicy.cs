namespace Arty.Application.Frameworks;

public static class CmmcLevel2SpecialScoringKinds
{
    public const string MfaPartial3Or5 =
        "MfaPartial3Or5";

    public const string EncryptionPartial3Or5 =
        "EncryptionPartial3Or5";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                MfaPartial3Or5,
                EncryptionPartial3Or5
            },
            StringComparer.Ordinal);
}

public static class
    CmmcLevel2SpecialImplementationStates
{
    /*
     * 32 CFR 170.24(c)(2)(i)(B)(4)(i):
     * MFA implemented only for remote and privileged users
     * receives the three-point deduction.
     */
    public const string MfaRemoteAndPrivilegedOnly =
        "MfaRemoteAndPrivilegedOnly";

    public const string MfaNotImplementedForAnyUsers =
        "MfaNotImplementedForAnyUsers";

    /*
     * 32 CFR 170.24(c)(2)(i)(B)(4)(ii):
     * Encryption exists but is not FIPS validated
     * receives the three-point deduction.
     */
    public const string EncryptionEmployedButNotFipsValidated =
        "EncryptionEmployedButNotFipsValidated";

    public const string EncryptionNotEmployed =
        "EncryptionNotEmployed";
}

public static class CmmcLevel2ScoringReasonCodes
{
    public const string DeterminationUnresolved =
        "DeterminationUnresolved";

    public const string OrdinaryRequirement =
        "OrdinaryRequirement";

    public const string RequirementMet =
        "RequirementMet";

    public const string MfaPartialImplementation =
        "MfaPartialImplementation";

    public const string MfaNotImplemented =
        "MfaNotImplemented";

    public const string EncryptionNonFips =
        "EncryptionNonFips";

    public const string EncryptionNotEmployed =
        "EncryptionNotEmployed";

    public const string SpecialStateRequired =
        "SpecialStateRequired";

    public const string GenericScoringIncomplete =
        "GenericScoringIncomplete";

    public const string SpecialScoringUnresolved =
        "SpecialScoringUnresolved";

    public const string SspPrerequisiteNotMet =
        "SspPrerequisiteNotMet";

    public const string AssessmentComplete =
        "AssessmentComplete";
}

public sealed record CmmcLevel2RequirementScoringResolution(
    int? DeductionPoints,
    decimal? ScoreDelta,
    bool IsResolved,
    string ReasonCode);

public sealed record CmmcLevel2AssessmentCompletionResolution(
    bool IsComplete,
    string? BlockingRequirementCode,
    string? ReasonCode);

public static class CmmcLevel2ScoringPolicy
{
    public const string MfaRequirementCode =
        "IA.L2-3.5.3";

    public const string EncryptionRequirementCode =
        "SC.L2-3.13.11";

    public const string SspRequirementCode =
        "CA.L2-3.12.4";

    public const int PartialDeductionPoints =
        3;

    public const int FullDeductionPoints =
        5;

    public const string RegulatoryScoringCitation =
        "32 CFR 170.24(c)(2)(i)(B)";

    public const string RegulatorySpecialScoringCitation =
        "32 CFR 170.24(c)(2)(i)(B)(4)";

    public const string RegulatorySspCitation =
        "32 CFR 170.24(c)(2)(i)(B)(5)";

    public static string? GetExpectedSpecialScoringKind(
        string requirementCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            requirementCode);

        return requirementCode switch
        {
            MfaRequirementCode =>
                CmmcLevel2SpecialScoringKinds
                    .MfaPartial3Or5,

            EncryptionRequirementCode =>
                CmmcLevel2SpecialScoringKinds
                    .EncryptionPartial3Or5,

            _ =>
                null
        };
    }

    public static void ValidateBaselineSpecialScoring(
        string requirementCode,
        string? configuredSpecialScoring)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            requirementCode);

        var expected =
            GetExpectedSpecialScoringKind(
                requirementCode);

        var actual =
            string.IsNullOrWhiteSpace(
                configuredSpecialScoring)
                ? null
                : configuredSpecialScoring.Trim();

        if (!string.Equals(
                expected,
                actual,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"CMMC Level 2 requirement '{requirementCode}' has special-scoring kind '{actual ?? "<null>"}'; expected '{expected ?? "<null>"}'.");
        }
    }

    public static CmmcLevel2RequirementScoringResolution
        ResolveRequirement(
            string requirementCode,
            string evaluationState,
            int configuredNotMetDeduction,
            string? specialImplementationState = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            requirementCode);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            evaluationState);

        if (!FrameworkRules.IsKnownDetermination(
                evaluationState))
        {
            throw new ArgumentOutOfRangeException(
                nameof(evaluationState),
                evaluationState,
                "Unknown framework evaluation state.");
        }

        if (configuredNotMetDeduction is not (
                1 or
                3 or
                5))
        {
            throw new ArgumentOutOfRangeException(
                nameof(configuredNotMetDeduction),
                configuredNotMetDeduction,
                "CMMC Level 2 deductions must be 1, 3, or 5.");
        }

        if (string.Equals(
                evaluationState,
                FrameworkDeterminations.NeedsEvidence,
                StringComparison.Ordinal))
        {
            return Unresolved(
                CmmcLevel2ScoringReasonCodes
                    .DeterminationUnresolved);
        }

        /*
         * CMMC objective N/A is equivalent to MET for scoring.
         * Requirement rollup already normalizes that behavior,
         * but retain the equivalence here as defense in depth.
         */
        if (
            string.Equals(
                evaluationState,
                FrameworkDeterminations.Met,
                StringComparison.Ordinal) ||
            string.Equals(
                evaluationState,
                FrameworkDeterminations.NotApplicable,
                StringComparison.Ordinal)
        )
        {
            return Resolved(
                0,
                CmmcLevel2ScoringReasonCodes
                    .RequirementMet);
        }

        if (!string.Equals(
                evaluationState,
                FrameworkDeterminations.NotMet,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"CMMC Level 2 requirement '{requirementCode}' has unsupported evaluation state '{evaluationState}'.");
        }

        if (string.Equals(
                requirementCode,
                MfaRequirementCode,
                StringComparison.Ordinal))
        {
            RequireSpecialBaselineDeduction(
                requirementCode,
                configuredNotMetDeduction);

            return ResolveMfa(
                specialImplementationState);
        }

        if (string.Equals(
                requirementCode,
                EncryptionRequirementCode,
                StringComparison.Ordinal))
        {
            RequireSpecialBaselineDeduction(
                requirementCode,
                configuredNotMetDeduction);

            return ResolveEncryption(
                specialImplementationState);
        }

        if (!string.IsNullOrWhiteSpace(
                specialImplementationState))
        {
            throw new InvalidOperationException(
                $"CMMC Level 2 requirement '{requirementCode}' does not support a special scoring implementation state.");
        }

        return Resolved(
            configuredNotMetDeduction,
            CmmcLevel2ScoringReasonCodes
                .OrdinaryRequirement);
    }

    public static CmmcLevel2AssessmentCompletionResolution
        EvaluateAssessmentCompletion(
            bool genericScoringComplete,
            bool specialScoringComplete,
            string sspEvaluationState)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            sspEvaluationState);

        if (!FrameworkRules.IsKnownDetermination(
                sspEvaluationState))
        {
            throw new ArgumentOutOfRangeException(
                nameof(sspEvaluationState),
                sspEvaluationState,
                "Unknown SSP evaluation state.");
        }

        if (!genericScoringComplete)
        {
            return new(
                false,
                null,
                CmmcLevel2ScoringReasonCodes
                    .GenericScoringIncomplete);
        }

        if (!specialScoringComplete)
        {
            return new(
                false,
                null,
                CmmcLevel2ScoringReasonCodes
                    .SpecialScoringUnresolved);
        }

        /*
         * 32 CFR 170.24(c)(2)(i)(B)(5) is a completion
         * prerequisite, not a state that may be inferred
         * from a numeric score. Only MET satisfies it.
         */
        if (!string.Equals(
                sspEvaluationState,
                FrameworkDeterminations.Met,
                StringComparison.Ordinal))
        {
            return new(
                false,
                SspRequirementCode,
                CmmcLevel2ScoringReasonCodes
                    .SspPrerequisiteNotMet);
        }

        return new(
            true,
            null,
            CmmcLevel2ScoringReasonCodes
                .AssessmentComplete);
    }

    private static CmmcLevel2RequirementScoringResolution
        ResolveMfa(
            string? specialImplementationState)
    {
        var state =
            NormalizeSpecialState(
                specialImplementationState);

        if (state is null)
        {
            return Unresolved(
                CmmcLevel2ScoringReasonCodes
                    .SpecialStateRequired);
        }

        if (string.Equals(
                state,
                CmmcLevel2SpecialImplementationStates
                    .MfaRemoteAndPrivilegedOnly,
                StringComparison.Ordinal))
        {
            return Resolved(
                PartialDeductionPoints,
                CmmcLevel2ScoringReasonCodes
                    .MfaPartialImplementation);
        }

        if (string.Equals(
                state,
                CmmcLevel2SpecialImplementationStates
                    .MfaNotImplementedForAnyUsers,
                StringComparison.Ordinal))
        {
            return Resolved(
                FullDeductionPoints,
                CmmcLevel2ScoringReasonCodes
                    .MfaNotImplemented);
        }

        throw new ArgumentOutOfRangeException(
            nameof(specialImplementationState),
            state,
            "Unknown CMMC MFA special-scoring implementation state.");
    }

    private static CmmcLevel2RequirementScoringResolution
        ResolveEncryption(
            string? specialImplementationState)
    {
        var state =
            NormalizeSpecialState(
                specialImplementationState);

        if (state is null)
        {
            return Unresolved(
                CmmcLevel2ScoringReasonCodes
                    .SpecialStateRequired);
        }

        if (string.Equals(
                state,
                CmmcLevel2SpecialImplementationStates
                    .EncryptionEmployedButNotFipsValidated,
                StringComparison.Ordinal))
        {
            return Resolved(
                PartialDeductionPoints,
                CmmcLevel2ScoringReasonCodes
                    .EncryptionNonFips);
        }

        if (string.Equals(
                state,
                CmmcLevel2SpecialImplementationStates
                    .EncryptionNotEmployed,
                StringComparison.Ordinal))
        {
            return Resolved(
                FullDeductionPoints,
                CmmcLevel2ScoringReasonCodes
                    .EncryptionNotEmployed);
        }

        throw new ArgumentOutOfRangeException(
            nameof(specialImplementationState),
            state,
            "Unknown CMMC encryption special-scoring implementation state.");
    }

    private static void RequireSpecialBaselineDeduction(
        string requirementCode,
        int configuredNotMetDeduction)
    {
        /*
         * The baseline stores the maximum/non-effective
         * five-point deduction. The policy resolves the
         * three-point partially-effective case at runtime.
         */
        if (configuredNotMetDeduction !=
            FullDeductionPoints)
        {
            throw new InvalidOperationException(
                $"CMMC Level 2 special requirement '{requirementCode}' must retain a five-point baseline deduction.");
        }
    }

    private static string? NormalizeSpecialState(
        string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();

    private static CmmcLevel2RequirementScoringResolution
        Resolved(
            int deductionPoints,
            string reasonCode) =>
        new(
            deductionPoints,
            -deductionPoints,
            true,
            reasonCode);

    private static CmmcLevel2RequirementScoringResolution
        Unresolved(
            string reasonCode) =>
        new(
            null,
            null,
            false,
            reasonCode);
}