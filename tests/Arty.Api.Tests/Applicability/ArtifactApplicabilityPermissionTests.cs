using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Applicability;

public sealed class ArtifactApplicabilityPermissionTests
{
    [Fact]
    public void ApplicabilityPermissions_AreCanonical()
    {
        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Applicability.View));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Applicability.ManageCatalog));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Applicability.ManageScope));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Applicability.ManageSettings));
    }

    [Fact]
    public void ExternalAssessor_CanOnlyViewApplicability()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Applicability.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Applicability.ManageCatalog,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Applicability.ManageScope,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Applicability.ManageSettings,
            effective);
    }

    [Fact]
    public void ExternalConsultant_CanManageAssessmentScopeOnly()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Applicability.View,
            effective);

        Assert.Contains(
            ArtyPermissions.Applicability.ManageScope,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Applicability.ManageCatalog,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Applicability.ManageSettings,
            effective);
    }

    [Fact]
    public void ExternalReviewer_CannotModifyApplicability()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Reviewer,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Applicability.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Applicability.ManageCatalog,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Applicability.ManageScope,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Applicability.ManageSettings,
            effective);
    }
}