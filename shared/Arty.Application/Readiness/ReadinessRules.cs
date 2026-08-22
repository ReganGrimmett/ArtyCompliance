namespace Arty.Application.Readiness;

public static class ReadinessStatusKeys
{
    public const string NotCalculated =
        "NotCalculated";

    public const string Critical =
        "Critical";

    public const string AtRisk =
        "AtRisk";

    public const string Progressing =
        "Progressing";

    public const string Ready =
        "Ready";
}

public static class ReadinessPolicyProfiles
{
    /*
     * Historical policy. Never redefine this formula.
     */
    public const string DefaultV1 =
        "ARTY-READINESS-V1";

    /*
     * Step 184 policy. Future semantic changes require
     * another policy identifier rather than rewriting V2.
     */
    public const string DefaultV2 =
        "ARTY-READINESS-V2";

    public const string Current =
        DefaultV2;
}

public sealed record AssessmentReadinessInput(
    int TotalAssessmentNodes,
    int DeterminedAssessmentNodes,
    int MetAssessmentNodes,
    int NotMetAssessmentNodes,
    int NaAssessmentNodes,
    int OpenFindings,
    int UnderReviewFindings,
    int ResolvedFindings,
    int ClosedFindings,
    int ActivePoamItems,
    int OverduePoamItems);

public sealed record AssessmentReadinessResult(
    decimal CompletionPercent,
    decimal DeterminationHealthPercent,
    decimal FindingHealthPercent,
    decimal PoamHealthPercent,
    decimal OverallPercent,
    string StatusKey);

public static class AssessmentReadinessCalculator
{
    /*
     * ARTY-READINESS-V1.
     *
     * This implementation is intentionally retained without
     * semantic changes so historical V1 snapshots remain
     * reconstructable.
     */
    public static AssessmentReadinessResult Calculate(
        AssessmentReadinessInput input)
    {
        Validate(input);

        var completion =
            Percent(
                input.DeterminedAssessmentNodes,
                input.TotalAssessmentNodes);

        var determinationDenominator =
            input.MetAssessmentNodes +
            input.NotMetAssessmentNodes;

        var determinationHealth =
            determinationDenominator == 0
                ? 100m
                : Percent(
                    input.MetAssessmentNodes,
                    determinationDenominator);

        var activeFindingCount =
            input.OpenFindings +
            input.UnderReviewFindings;

        var totalFindingCount =
            activeFindingCount +
            input.ResolvedFindings +
            input.ClosedFindings;

        var findingHealth =
            totalFindingCount == 0
                ? 100m
                : Percent(
                    input.ResolvedFindings +
                    input.ClosedFindings,
                    totalFindingCount);

        var poamHealth =
            input.ActivePoamItems == 0
                ? 100m
                : Clamp(
                    100m -
                    Percent(
                        input.OverduePoamItems,
                        input.ActivePoamItems));

        /*
         * Readiness is an Arty operational indicator,
         * not an official CMMC score.
         *
         * Completion is intentionally weighted most
         * heavily because undetermined objectives make
         * an assessment operationally incomplete.
         */
        var overall =
            Round(
                completion * 0.40m +
                determinationHealth * 0.30m +
                findingHealth * 0.20m +
                poamHealth * 0.10m);

        return new(
            Round(completion),
            Round(determinationHealth),
            Round(findingHealth),
            Round(poamHealth),
            overall,
            GetStatus(overall));
    }

    private static string GetStatus(
        decimal value) =>
        value switch
        {
            >= 90m =>
                ReadinessStatusKeys.Ready,

            >= 75m =>
                ReadinessStatusKeys.Progressing,

            >= 50m =>
                ReadinessStatusKeys.AtRisk,

            _ =>
                ReadinessStatusKeys.Critical
        };

    private static decimal Percent(
        int numerator,
        int denominator)
    {
        if (denominator <= 0)
        {
            return 0m;
        }

        return Clamp(
            (decimal)numerator /
            denominator *
            100m);
    }

    private static decimal Clamp(
        decimal value) =>
        Math.Max(
            0m,
            Math.Min(
                100m,
                value));

    private static decimal Round(
        decimal value) =>
        Math.Round(
            Clamp(value),
            2,
            MidpointRounding.AwayFromZero);

    private static void Validate(
        AssessmentReadinessInput input)
    {
        var values =
            new[]
            {
                input.TotalAssessmentNodes,
                input.DeterminedAssessmentNodes,
                input.MetAssessmentNodes,
                input.NotMetAssessmentNodes,
                input.NaAssessmentNodes,
                input.OpenFindings,
                input.UnderReviewFindings,
                input.ResolvedFindings,
                input.ClosedFindings,
                input.ActivePoamItems,
                input.OverduePoamItems
            };

        if (values.Any(x => x < 0))
        {
            throw new ArgumentOutOfRangeException(
                nameof(input),
                "Readiness counters cannot be negative.");
        }

        if (input.DeterminedAssessmentNodes >
            input.TotalAssessmentNodes)
        {
            throw new ArgumentException(
                "Determined assessment nodes cannot exceed total assessment nodes.",
                nameof(input));
        }

        if (input.MetAssessmentNodes +
                input.NotMetAssessmentNodes +
                input.NaAssessmentNodes >
            input.DeterminedAssessmentNodes)
        {
            throw new ArgumentException(
                "Determination counters cannot exceed determined assessment nodes.",
                nameof(input));
        }

        if (input.OverduePoamItems >
            input.ActivePoamItems)
        {
            throw new ArgumentException(
                "Overdue POA&M items cannot exceed active POA&M items.",
                nameof(input));
        }
    }
}

public static class ReadinessIssueSeverities
{
    public const string Blocking =
        "Blocking";

    public const string Warning =
        "Warning";
}

public static class ReadinessIssueCodes
{
    public const string NoAssessableNodes =
        "assessment.no_assessable_nodes";

    public const string UndeterminedNodes =
        "assessment.undetermined_nodes";

    public const string NotMetNodes =
        "assessment.not_met_nodes";

    public const string MissingEvidence =
        "evidence.missing_finalized";

    public const string ExpiredEvidence =
        "evidence.expired";

    public const string StaleEvidence =
        "evidence.stale";

    public const string UnfinalizedDocuments =
        "documents.unfinalized";

    public const string UnfinalizedSsp =
        "ssp.unfinalized";

    public const string ActiveFindings =
        "findings.active";

    public const string OverduePoam =
        "poam.overdue";
}

public sealed record AssessmentReadinessIssue(
    string Code,
    string Severity,
    int Count);

public sealed record AssessmentReadinessInputV2(
    int TotalAssessableNodes,
    int DeterminedAssessmentNodes,
    int MetAssessmentNodes,
    int NotMetAssessmentNodes,
    int NaAssessmentNodes,
    int RequiredArtifactRequirements,
    int SatisfiedArtifactRequirements,
    int StaleArtifactRequirements,
    int ExpiredArtifactRequirements,
    int ManagedDocumentCount,
    int FinalizedManagedDocumentCount,
    int SystemSecurityPlanCount,
    int FinalizedSystemSecurityPlanCount,
    int OpenFindings,
    int UnderReviewFindings,
    int ResolvedFindings,
    int ClosedFindings,
    int ActivePoamItems,
    int OverduePoamItems);

public sealed record AssessmentReadinessResultV2(
    decimal CompletionPercent,
    decimal DeterminationHealthPercent,
    decimal EvidenceHealthPercent,
    decimal DocumentHealthPercent,
    decimal SspHealthPercent,
    decimal FindingHealthPercent,
    decimal PoamHealthPercent,
    decimal OverallPercent,
    string StatusKey,
    IReadOnlyList<AssessmentReadinessIssue> Issues);

public static class AssessmentReadinessCalculatorV2
{
    public static AssessmentReadinessResultV2 Calculate(
        AssessmentReadinessInputV2 input)
    {
        Validate(input);

        var completion =
            Percent(
                input.DeterminedAssessmentNodes,
                input.TotalAssessableNodes);

        var determinationDenominator =
            input.MetAssessmentNodes +
            input.NotMetAssessmentNodes;

        var determinationHealth =
            determinationDenominator == 0
                ? 100m
                : Percent(
                    input.MetAssessmentNodes,
                    determinationDenominator);

        /*
         * Zero materialized requirements is neutral:
         * Readiness does not invent an Artifact requirement
         * that the authoritative Assessment has not modeled.
         */
        var evidenceHealth =
            input.RequiredArtifactRequirements == 0
                ? 100m
                : Percent(
                    input.SatisfiedArtifactRequirements,
                    input.RequiredArtifactRequirements);

        /*
         * The same neutral rule applies to Documents and SSP.
         * Presence of those canonical objects makes their
         * completion relevant; absence alone does not imply
         * that a framework requires them.
         */
        var documentHealth =
            input.ManagedDocumentCount == 0
                ? 100m
                : Percent(
                    input.FinalizedManagedDocumentCount,
                    input.ManagedDocumentCount);

        var sspHealth =
            input.SystemSecurityPlanCount == 0
                ? 100m
                : Percent(
                    input.FinalizedSystemSecurityPlanCount,
                    input.SystemSecurityPlanCount);

        var activeFindingCount =
            input.OpenFindings +
            input.UnderReviewFindings;

        var totalFindingCount =
            activeFindingCount +
            input.ResolvedFindings +
            input.ClosedFindings;

        var findingHealth =
            totalFindingCount == 0
                ? 100m
                : Percent(
                    input.ResolvedFindings +
                    input.ClosedFindings,
                    totalFindingCount);

        var poamHealth =
            input.ActivePoamItems == 0
                ? 100m
                : Clamp(
                    100m -
                    Percent(
                        input.OverduePoamItems,
                        input.ActivePoamItems));

        decimal overall;

        if (input.TotalAssessableNodes == 0)
        {
            overall = 0m;
        }
        else
        {
            /*
             * ARTY-READINESS-V2 is an operational readiness
             * indicator. It is not a framework score and must
             * never be represented as the official CMMC score.
             *
             * V2 incorporates the canonical work products that
             * make the Assessment defensible while keeping the
             * framework score independent.
             */
            overall =
                Round(
                    completion * 0.25m +
                    determinationHealth * 0.20m +
                    evidenceHealth * 0.20m +
                    documentHealth * 0.10m +
                    sspHealth * 0.10m +
                    findingHealth * 0.10m +
                    poamHealth * 0.05m);
        }

        var issues =
            BuildIssues(input);

        return new(
            Round(completion),
            Round(determinationHealth),
            Round(evidenceHealth),
            Round(documentHealth),
            Round(sspHealth),
            Round(findingHealth),
            Round(poamHealth),
            Round(overall),
            GetStatus(overall),
            issues);
    }

    private static IReadOnlyList<AssessmentReadinessIssue>
        BuildIssues(
            AssessmentReadinessInputV2 input)
    {
        var issues =
            new List<AssessmentReadinessIssue>();

        if (input.TotalAssessableNodes == 0)
        {
            issues.Add(
                new(
                    ReadinessIssueCodes.NoAssessableNodes,
                    ReadinessIssueSeverities.Blocking,
                    1));
        }

        var undetermined =
            input.TotalAssessableNodes -
            input.DeterminedAssessmentNodes;

        if (undetermined > 0)
        {
            issues.Add(
                new(
                    ReadinessIssueCodes.UndeterminedNodes,
                    ReadinessIssueSeverities.Blocking,
                    undetermined));
        }

        if (input.NotMetAssessmentNodes > 0)
        {
            issues.Add(
                new(
                    ReadinessIssueCodes.NotMetNodes,
                    ReadinessIssueSeverities.Warning,
                    input.NotMetAssessmentNodes));
        }

        var missingEvidence =
            input.RequiredArtifactRequirements -
            input.SatisfiedArtifactRequirements;

        if (missingEvidence > 0)
        {
            issues.Add(
                new(
                    ReadinessIssueCodes.MissingEvidence,
                    ReadinessIssueSeverities.Blocking,
                    missingEvidence));
        }

        if (input.ExpiredArtifactRequirements > 0)
        {
            issues.Add(
                new(
                    ReadinessIssueCodes.ExpiredEvidence,
                    ReadinessIssueSeverities.Blocking,
                    input.ExpiredArtifactRequirements));
        }

        if (input.StaleArtifactRequirements > 0)
        {
            issues.Add(
                new(
                    ReadinessIssueCodes.StaleEvidence,
                    ReadinessIssueSeverities.Warning,
                    input.StaleArtifactRequirements));
        }

        var unfinalizedDocuments =
            input.ManagedDocumentCount -
            input.FinalizedManagedDocumentCount;

        if (unfinalizedDocuments > 0)
        {
            issues.Add(
                new(
                    ReadinessIssueCodes.UnfinalizedDocuments,
                    ReadinessIssueSeverities.Warning,
                    unfinalizedDocuments));
        }

        var unfinalizedSsp =
            input.SystemSecurityPlanCount -
            input.FinalizedSystemSecurityPlanCount;

        if (unfinalizedSsp > 0)
        {
            issues.Add(
                new(
                    ReadinessIssueCodes.UnfinalizedSsp,
                    ReadinessIssueSeverities.Warning,
                    unfinalizedSsp));
        }

        var activeFindings =
            input.OpenFindings +
            input.UnderReviewFindings;

        if (activeFindings > 0)
        {
            issues.Add(
                new(
                    ReadinessIssueCodes.ActiveFindings,
                    ReadinessIssueSeverities.Warning,
                    activeFindings));
        }

        if (input.OverduePoamItems > 0)
        {
            issues.Add(
                new(
                    ReadinessIssueCodes.OverduePoam,
                    ReadinessIssueSeverities.Warning,
                    input.OverduePoamItems));
        }

        return issues;
    }

    private static string GetStatus(
        decimal value) =>
        value switch
        {
            >= 90m =>
                ReadinessStatusKeys.Ready,

            >= 75m =>
                ReadinessStatusKeys.Progressing,

            >= 50m =>
                ReadinessStatusKeys.AtRisk,

            _ =>
                ReadinessStatusKeys.Critical
        };

    private static decimal Percent(
        int numerator,
        int denominator)
    {
        if (denominator <= 0)
        {
            return 0m;
        }

        return Clamp(
            (decimal)numerator /
            denominator *
            100m);
    }

    private static decimal Clamp(
        decimal value) =>
        Math.Max(
            0m,
            Math.Min(
                100m,
                value));

    private static decimal Round(
        decimal value) =>
        Math.Round(
            Clamp(value),
            2,
            MidpointRounding.AwayFromZero);

    private static void Validate(
        AssessmentReadinessInputV2 input)
    {
        var values =
            new[]
            {
                input.TotalAssessableNodes,
                input.DeterminedAssessmentNodes,
                input.MetAssessmentNodes,
                input.NotMetAssessmentNodes,
                input.NaAssessmentNodes,
                input.RequiredArtifactRequirements,
                input.SatisfiedArtifactRequirements,
                input.StaleArtifactRequirements,
                input.ExpiredArtifactRequirements,
                input.ManagedDocumentCount,
                input.FinalizedManagedDocumentCount,
                input.SystemSecurityPlanCount,
                input.FinalizedSystemSecurityPlanCount,
                input.OpenFindings,
                input.UnderReviewFindings,
                input.ResolvedFindings,
                input.ClosedFindings,
                input.ActivePoamItems,
                input.OverduePoamItems
            };

        if (values.Any(x => x < 0))
        {
            throw new ArgumentOutOfRangeException(
                nameof(input),
                "Readiness counters cannot be negative.");
        }

        if (input.DeterminedAssessmentNodes >
            input.TotalAssessableNodes)
        {
            throw new ArgumentException(
                "Determined assessment nodes cannot exceed total assessable nodes.",
                nameof(input));
        }

        if (
            input.MetAssessmentNodes +
                input.NotMetAssessmentNodes +
                input.NaAssessmentNodes >
            input.DeterminedAssessmentNodes)
        {
            throw new ArgumentException(
                "Determination counters cannot exceed determined assessment nodes.",
                nameof(input));
        }

        if (
            input.SatisfiedArtifactRequirements >
            input.RequiredArtifactRequirements)
        {
            throw new ArgumentException(
                "Satisfied Artifact requirements cannot exceed required Artifact requirements.",
                nameof(input));
        }

        if (
            input.StaleArtifactRequirements >
            input.SatisfiedArtifactRequirements)
        {
            throw new ArgumentException(
                "Stale Artifact requirements cannot exceed satisfied Artifact requirements.",
                nameof(input));
        }

        if (
            input.ExpiredArtifactRequirements >
            input.RequiredArtifactRequirements)
        {
            throw new ArgumentException(
                "Expired Artifact requirements cannot exceed required Artifact requirements.",
                nameof(input));
        }

        if (
            input.FinalizedManagedDocumentCount >
            input.ManagedDocumentCount)
        {
            throw new ArgumentException(
                "Finalized Managed Documents cannot exceed total Managed Documents.",
                nameof(input));
        }

        if (
            input.FinalizedSystemSecurityPlanCount >
            input.SystemSecurityPlanCount)
        {
            throw new ArgumentException(
                "Finalized SSP count cannot exceed SSP count.",
                nameof(input));
        }

        if (
            input.SystemSecurityPlanCount > 1 ||
            input.FinalizedSystemSecurityPlanCount > 1)
        {
            throw new ArgumentException(
                "An Assessment may have at most one canonical SSP.",
                nameof(input));
        }

        if (input.OverduePoamItems >
            input.ActivePoamItems)
        {
            throw new ArgumentException(
                "Overdue POA&M items cannot exceed active POA&M items.",
                nameof(input));
        }
    }
}