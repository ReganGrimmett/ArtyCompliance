using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectivePermissionContractTests
{
    private static readonly string[]
        ObjectivePermissions =
        {
            ArtyPermissions.AssessmentObjective.View,
            ArtyPermissions.AssessmentObjective
                .EditPreparationStatus,
            ArtyPermissions.AssessmentObjective
                .EditTrendingDetermination,
            ArtyPermissions.AssessmentObjective
                .EditImplementationStatement,
            ArtyPermissions.AssessmentObjective
                .EditSummaryNotes,
            ArtyPermissions.AssessmentObjective
                .EditC3PaoEvidenceStatus,
            ArtyPermissions.AssessmentObjective
                .SetFinalDetermination,
            ArtyPermissions.AssessmentObjective
                .EditC3PaoAssessmentNotes,
            ArtyPermissions.AssessmentObjective
                .ViewHistory
        };

    [Fact]
    public void EveryObjectivePermission_IsRegistered()
    {
        foreach (
            var permission
            in ObjectivePermissions)
        {
            Assert.True(
                ArtyPermissions.IsDefined(
                    permission),
                permission);
        }
    }

    [Fact]
    public void DirectMember_DoesNotReceiveArtificialCeiling()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.DirectMember,
                null,
                ObjectivePermissions);

        Assert.Equal(
            ObjectivePermissions.Length,
            effective.Count);

        Assert.All(
            ObjectivePermissions,
            permission =>
                Assert.Contains(
                    permission,
                    effective));
    }

    [Fact]
    public void ProviderDelegated_DoesNotReceiveArtificialCeiling()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ProviderDelegated,
                null,
                ObjectivePermissions);

        Assert.Equal(
            ObjectivePermissions.Length,
            effective.Count);
    }

    [Fact]
    public void ExternalAssessor_CanUseFormalC3PaoPermissionsButNotPreparationEdits()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                ObjectivePermissions);

        Assert.Contains(
            ArtyPermissions.AssessmentObjective.View,
            effective);

        Assert.Contains(
            ArtyPermissions.AssessmentObjective
                .ViewHistory,
            effective);

        Assert.Contains(
            ArtyPermissions.AssessmentObjective
                .EditC3PaoEvidenceStatus,
            effective);

        Assert.Contains(
            ArtyPermissions.AssessmentObjective
                .SetFinalDetermination,
            effective);

        Assert.Contains(
            ArtyPermissions.AssessmentObjective
                .EditC3PaoAssessmentNotes,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentObjective
                .EditPreparationStatus,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentObjective
                .EditTrendingDetermination,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentObjective
                .EditImplementationStatement,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentObjective
                .EditSummaryNotes,
            effective);
    }

    [Fact]
    public void ExternalConsultant_CanPrepareButCannotPerformFormalC3PaoDetermination()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                ObjectivePermissions);

        Assert.Contains(
            ArtyPermissions.AssessmentObjective.View,
            effective);

        Assert.Contains(
            ArtyPermissions.AssessmentObjective
                .EditPreparationStatus,
            effective);

        Assert.Contains(
            ArtyPermissions.AssessmentObjective
                .EditTrendingDetermination,
            effective);

        Assert.Contains(
            ArtyPermissions.AssessmentObjective
                .EditImplementationStatement,
            effective);

        Assert.Contains(
            ArtyPermissions.AssessmentObjective
                .EditSummaryNotes,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentObjective
                .EditC3PaoEvidenceStatus,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentObjective
                .SetFinalDetermination,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentObjective
                .EditC3PaoAssessmentNotes,
            effective);
    }

    [Fact]
    public void ExternalReviewer_IsViewOnlyForObjectiveState()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Reviewer,
                ObjectivePermissions);

        Assert.Contains(
            ArtyPermissions.AssessmentObjective.View,
            effective);

        Assert.Contains(
            ArtyPermissions.AssessmentObjective
                .ViewHistory,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentObjective
                .EditPreparationStatus,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentObjective
                .SetFinalDetermination,
            effective);
    }

    [Fact]
    public void ExternalOther_IsViewOnlyForObjectiveState()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Other,
                ObjectivePermissions);

        Assert.Contains(
            ArtyPermissions.AssessmentObjective.View,
            effective);

        Assert.Contains(
            ArtyPermissions.AssessmentObjective
                .ViewHistory,
            effective);

        Assert.Equal(
            2,
            effective.Count);
    }
}