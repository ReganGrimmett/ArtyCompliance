namespace Arty.Application.Poam;

public static class PoamPurposeKeys
{
    public const string Remediation =
        "Remediation";

    public const string CmmcConditional =
        "CmmcConditional";
}

public static class PoamPlanStates
{
    public const string Draft =
        "Draft";

    public const string Active =
        "Active";

    public const string ReadyForCloseout =
        "ReadyForCloseout";

    public const string Closed =
        "Closed";

    public const string Expired =
        "Expired";

    public const string Cancelled =
        "Cancelled";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Draft,
                Active,
                ReadyForCloseout,
                Closed,
                Expired,
                Cancelled
            },
            StringComparer.Ordinal);
}

public static class PoamItemStates
{
    public const string Open =
        "Open";

    public const string InProgress =
        "InProgress";

    public const string ReadyForValidation =
        "ReadyForValidation";

    public const string Closed =
        "Closed";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Open,
                InProgress,
                ReadyForValidation,
                Closed
            },
            StringComparer.Ordinal);
}

public static class PoamMilestoneStates
{
    public const string Planned =
        "Planned";

    public const string InProgress =
        "InProgress";

    public const string Blocked =
        "Blocked";

    public const string Complete =
        "Complete";
}

public static class PoamEligibilityStates
{
    public const string NotEvaluated =
        "NotEvaluated";

    public const string Eligible =
        "Eligible";

    public const string Ineligible =
        "Ineligible";
}

public static class CmmcPoamPolicyProfiles
{
    /*
     * Immutable policy profile identifier.
     * Future regulatory changes receive a new
     * profile rather than silently changing
     * historical assessment behavior.
     */
    public const string Cfr32Part170V1 =
        "CMMC-32CFR170-V1";
}

public static class CmmcAssessmentTrackKeys
{
    public const string Level2Self =
        "CMMC-L2-Self";

    public const string Level2Certification =
        "CMMC-L2-Certification";

    public const string Level3Certification =
        "CMMC-L3-Certification";
}

public static class CmmcCloseoutAuthorityKinds
{
    public const string OrganizationSelfAssessment =
        "OrganizationSelfAssessment";

    public const string C3Pao =
        "C3PAO";

    public const string DcmaDibcac =
        "DCMA-DIBCAC";
}

public static class CmmcCloseoutOutcomes
{
    public const string Successful =
        "Successful";

    public const string Failed =
        "Failed";
}

public sealed record CmmcCloseoutAuthorityResult(
    bool IsValid,
    string ReasonCode,
    string Reason);

public static class CmmcCloseoutRules
{
    public static CmmcCloseoutAuthorityResult
        ValidateAuthority(
            string? assessmentTrackKey,
            string? authorityKind)
    {
        var expected =
            assessmentTrackKey switch
            {
                CmmcAssessmentTrackKeys.Level2Self =>
                    CmmcCloseoutAuthorityKinds
                        .OrganizationSelfAssessment,

                CmmcAssessmentTrackKeys.Level2Certification =>
                    CmmcCloseoutAuthorityKinds
                        .C3Pao,

                CmmcAssessmentTrackKeys.Level3Certification =>
                    CmmcCloseoutAuthorityKinds
                        .DcmaDibcac,

                _ => null
            };

        if (expected is null)
        {
            return new(
                false,
                "UnsupportedAssessmentTrack",
                "The CMMC assessment track does not define a POA&M closeout authority.");
        }

        if (!string.Equals(
                expected,
                authorityKind,
                StringComparison.Ordinal))
        {
            return new(
                false,
                "IncorrectCloseoutAuthority",
                $"The required closeout authority for '{assessmentTrackKey}' is '{expected}'.");
        }

        return new(
            true,
            "ValidCloseoutAuthority",
            "The closeout authority matches the CMMC assessment track.");
    }
}

public static class PoamEvidenceLinkTypes
{
    public const string AssessmentNode =
        "AssessmentNode";

    public const string Finding =
        "Finding";

    public const string ArtifactVersion =
        "ArtifactVersion";

    public const string ManagedDocumentVersion =
        "ManagedDocumentVersion";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                AssessmentNode,
                Finding,
                ArtifactVersion,
                ManagedDocumentVersion
            },
            StringComparer.Ordinal);
}

public static class CmmcPoamLevels
{
    public const string Level1 =
        "CMMC-L1";

    public const string Level2 =
        "CMMC-L2";

    public const string Level3 =
        "CMMC-L3";
}

public sealed record CmmcPoamEligibilityResult(
    bool IsEligible,
    string ReasonCode,
    string Reason,
    string PolicyProfile);

public static class CmmcPoamRules
{
    public const int Level2MaximumScore =
        110;

    public const int Level2MinimumConditionalScore =
        88;

    public const int CloseoutDays =
        180;

    public static IReadOnlySet<string>
        Level2ProhibitedRequirements { get; } =
        new HashSet<string>(
            new[]
            {
                "AC.L2-3.1.20",
                "AC.L2-3.1.22",
                "CA.L2-3.12.4",
                "PE.L2-3.10.3",
                "PE.L2-3.10.4",
                "PE.L2-3.10.5"
            },
            StringComparer.OrdinalIgnoreCase);

    public static IReadOnlySet<string>
        Level3ProhibitedRequirements { get; } =
        new HashSet<string>(
            new[]
            {
                "IR.L3-3.6.1e",
                "IR.L3-3.6.2e",
                "RA.L3-3.11.1e",
                "RA.L3-3.11.6e",
                "RA.L3-3.11.7e",
                "RA.L3-3.11.4e",
                "SI.L3-3.14.3e"
            },
            StringComparer.OrdinalIgnoreCase);

    public static CmmcPoamEligibilityResult
        EvaluateLevel1(
            string determination)
    {
        return Ineligible(
            "Level1PoamProhibited",
            "CMMC Level 1 does not permit POA&M use for Conditional status.");
    }

    public static CmmcPoamEligibilityResult
        EvaluateLevel2(
            int assessmentScore,
            string requirementKey,
            string determination,
            int deductionPoints,
            bool encryptionEmployedButNotFipsValidated =
                false)
    {
        if (!IsNotMet(
                determination))
        {
            return Ineligible(
                "FindingNotNotMet",
                "Only NOT MET requirements are evaluated for Conditional-status POA&M eligibility.");
        }

        if (assessmentScore <
            Level2MinimumConditionalScore)
        {
            return Ineligible(
                "AssessmentScoreBelowThreshold",
                "The Level 2 assessment score does not meet the Conditional-status threshold.");
        }

        if (Level2ProhibitedRequirements.Contains(
                requirementKey))
        {
            return Ineligible(
                "RequirementExplicitlyProhibited",
                "The Level 2 requirement is explicitly prohibited from Conditional-status POA&M use.");
        }

        if (string.Equals(
                requirementKey,
                "SC.L2-3.13.11",
                StringComparison.OrdinalIgnoreCase) &&
            deductionPoints == 3 &&
            encryptionEmployedButNotFipsValidated)
        {
            return Eligible(
                "Sc1311PartialEncryptionException",
                "SC.L2-3.13.11 is eligible under the partial-encryption exception.");
        }

        if (deductionPoints != 1)
        {
            return Ineligible(
                "RequirementPointValueNotEligible",
                "The Level 2 requirement is not an eligible one-point requirement.");
        }

        return Eligible(
            "EligibleOnePointRequirement",
            "The Level 2 NOT MET requirement is eligible for Conditional-status POA&M use.");
    }

    public static CmmcPoamEligibilityResult
        EvaluateLevel3(
            int enhancedRequirementScore,
            int totalEnhancedRequirements,
            string requirementKey,
            string determination)
    {
        if (!IsNotMet(
                determination))
        {
            return Ineligible(
                "FindingNotNotMet",
                "Only NOT MET requirements are evaluated for Conditional-status POA&M eligibility.");
        }

        if (totalEnhancedRequirements <= 0)
        {
            return Ineligible(
                "InvalidAssessmentMaximum",
                "The Level 3 enhanced-requirement maximum must be greater than zero.");
        }

        if ((long)enhancedRequirementScore * 10 <
            (long)totalEnhancedRequirements * 8)
        {
            return Ineligible(
                "AssessmentScoreBelowThreshold",
                "The Level 3 enhanced-requirement score does not meet the Conditional-status threshold.");
        }

        if (Level3ProhibitedRequirements.Contains(
                requirementKey))
        {
            return Ineligible(
                "RequirementExplicitlyProhibited",
                "The Level 3 requirement is explicitly prohibited from Conditional-status POA&M use.");
        }

        return Eligible(
            "EligibleLevel3Requirement",
            "The Level 3 NOT MET requirement is eligible for Conditional-status POA&M use.");
    }

    public static DateTime CalculateCloseoutDueAtUtc(
        DateTime conditionalStatusDateUtc) =>
        conditionalStatusDateUtc
            .ToUniversalTime()
            .AddDays(
                CloseoutDays);

    private static bool IsNotMet(
        string determination) =>
        string.Equals(
            determination?.Trim(),
            "NOT MET",
            StringComparison.OrdinalIgnoreCase) ||
        string.Equals(
            determination?.Trim(),
            "NotMet",
            StringComparison.OrdinalIgnoreCase);

    private static CmmcPoamEligibilityResult Eligible(
        string reasonCode,
        string reason) =>
        new(
            true,
            reasonCode,
            reason,
            CmmcPoamPolicyProfiles.Cfr32Part170V1);

    private static CmmcPoamEligibilityResult Ineligible(
        string reasonCode,
        string reason) =>
        new(
            false,
            reasonCode,
            reason,
            CmmcPoamPolicyProfiles.Cfr32Part170V1);
}

public static class PoamLifecycleRules
{
    public static bool CanTransitionPlan(
        string fromState,
        string toState)
    {
        if (string.Equals(
                fromState,
                toState,
                StringComparison.Ordinal))
        {
            return false;
        }

        return fromState switch
        {
            PoamPlanStates.Draft =>
                toState is
                    PoamPlanStates.Active or
                    PoamPlanStates.Cancelled,

            PoamPlanStates.Active =>
                toState is
                    PoamPlanStates.ReadyForCloseout or
                    PoamPlanStates.Expired or
                    PoamPlanStates.Cancelled,

            PoamPlanStates.ReadyForCloseout =>
                toState is
                    PoamPlanStates.Active or
                    PoamPlanStates.Closed or
                    PoamPlanStates.Expired,

            _ => false
        };
    }

    public static bool CanTransitionItem(
        string fromState,
        string toState)
    {
        if (string.Equals(
                fromState,
                toState,
                StringComparison.Ordinal))
        {
            return false;
        }

        return fromState switch
        {
            PoamItemStates.Open =>
                toState ==
                    PoamItemStates.InProgress,

            PoamItemStates.InProgress =>
                toState is
                    PoamItemStates.Open or
                    PoamItemStates.ReadyForValidation,

            PoamItemStates.ReadyForValidation =>
                toState is
                    PoamItemStates.InProgress or
                    PoamItemStates.Closed,

            PoamItemStates.Closed =>
                toState ==
                    PoamItemStates.InProgress,

            _ => false
        };
    }
}