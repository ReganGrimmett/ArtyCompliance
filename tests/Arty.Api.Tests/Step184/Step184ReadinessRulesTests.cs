using Arty.Application.Readiness;

namespace Arty.Api.Tests.Step184;

public sealed class Step184ReadinessRulesTests
{
    [Fact]
    public void V1_policy_identifier_is_preserved()
    {
        Assert.Equal(
            "ARTY-READINESS-V1",
            ReadinessPolicyProfiles.DefaultV1);

        Assert.Equal(
            "ARTY-READINESS-V2",
            ReadinessPolicyProfiles.Current);
    }

    [Fact]
    public void Healthy_v2_input_is_ready()
    {
        var result =
            AssessmentReadinessCalculatorV2
                .Calculate(
                    Healthy());

        Assert.Equal(
            100m,
            result.OverallPercent);

        Assert.Equal(
            ReadinessStatusKeys.Ready,
            result.StatusKey);

        Assert.Empty(
            result.Issues);
    }

    [Fact]
    public void No_assessable_nodes_cannot_appear_ready()
    {
        var input =
            Healthy() with
            {
                TotalAssessableNodes = 0,
                DeterminedAssessmentNodes = 0,
                MetAssessmentNodes = 0
            };

        var result =
            AssessmentReadinessCalculatorV2
                .Calculate(input);

        Assert.Equal(
            0m,
            result.OverallPercent);

        Assert.Contains(
            result.Issues,
            x =>
                x.Code ==
                    ReadinessIssueCodes
                        .NoAssessableNodes &&
                x.Severity ==
                    ReadinessIssueSeverities
                        .Blocking);
    }

    [Fact]
    public void Missing_finalized_evidence_reduces_readiness()
    {
        var result =
            AssessmentReadinessCalculatorV2
                .Calculate(
                    Healthy() with
                    {
                        RequiredArtifactRequirements =
                            4,

                        SatisfiedArtifactRequirements =
                            2
                    });

        Assert.Equal(
            50m,
            result.EvidenceHealthPercent);

        Assert.Contains(
            result.Issues,
            x =>
                x.Code ==
                    ReadinessIssueCodes
                        .MissingEvidence &&
                x.Count ==
                    2);
    }

    [Fact]
    public void Stale_but_not_expired_evidence_is_warning()
    {
        var result =
            AssessmentReadinessCalculatorV2
                .Calculate(
                    Healthy() with
                    {
                        RequiredArtifactRequirements =
                            2,

                        SatisfiedArtifactRequirements =
                            2,

                        StaleArtifactRequirements =
                            1
                    });

        Assert.Equal(
            100m,
            result.EvidenceHealthPercent);

        Assert.Contains(
            result.Issues,
            x =>
                x.Code ==
                    ReadinessIssueCodes
                        .StaleEvidence &&
                x.Severity ==
                    ReadinessIssueSeverities
                        .Warning);
    }

    [Fact]
    public void Existing_unfinalized_documents_reduce_document_health()
    {
        var result =
            AssessmentReadinessCalculatorV2
                .Calculate(
                    Healthy() with
                    {
                        ManagedDocumentCount =
                            4,

                        FinalizedManagedDocumentCount =
                            2
                    });

        Assert.Equal(
            50m,
            result.DocumentHealthPercent);
    }

    [Fact]
    public void Absent_ssp_is_neutral_without_modeled_requirement()
    {
        var result =
            AssessmentReadinessCalculatorV2
                .Calculate(
                    Healthy() with
                    {
                        SystemSecurityPlanCount =
                            0,

                        FinalizedSystemSecurityPlanCount =
                            0
                    });

        Assert.Equal(
            100m,
            result.SspHealthPercent);
    }

    [Fact]
    public void Existing_unfinalized_ssp_reduces_ssp_health()
    {
        var result =
            AssessmentReadinessCalculatorV2
                .Calculate(
                    Healthy() with
                    {
                        SystemSecurityPlanCount =
                            1,

                        FinalizedSystemSecurityPlanCount =
                            0
                    });

        Assert.Equal(
            0m,
            result.SspHealthPercent);

        Assert.Contains(
            result.Issues,
            x =>
                x.Code ==
                    ReadinessIssueCodes
                        .UnfinalizedSsp);
    }

    [Fact]
    public void Invalid_v2_counters_fail_closed()
    {
        Assert.Throws<ArgumentException>(
            () =>
                AssessmentReadinessCalculatorV2
                    .Calculate(
                        Healthy() with
                        {
                            RequiredArtifactRequirements =
                                1,

                            SatisfiedArtifactRequirements =
                                2
                        }));
    }

    private static AssessmentReadinessInputV2
        Healthy() =>
        new(
            TotalAssessableNodes:
                10,

            DeterminedAssessmentNodes:
                10,

            MetAssessmentNodes:
                10,

            NotMetAssessmentNodes:
                0,

            NaAssessmentNodes:
                0,

            RequiredArtifactRequirements:
                0,

            SatisfiedArtifactRequirements:
                0,

            StaleArtifactRequirements:
                0,

            ExpiredArtifactRequirements:
                0,

            ManagedDocumentCount:
                0,

            FinalizedManagedDocumentCount:
                0,

            SystemSecurityPlanCount:
                0,

            FinalizedSystemSecurityPlanCount:
                0,

            OpenFindings:
                0,

            UnderReviewFindings:
                0,

            ResolvedFindings:
                0,

            ClosedFindings:
                0,

            ActivePoamItems:
                0,

            OverduePoamItems:
                0);
}