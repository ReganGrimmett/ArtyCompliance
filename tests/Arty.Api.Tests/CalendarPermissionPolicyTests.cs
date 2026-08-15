using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.OperatingCalendar;

public sealed class CalendarPermissionPolicyTests
{
    [Fact]
    public void ExternalAssessor_IsCalendarReadOnly()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Calendar.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Calendar.Create,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Calendar.Manage,
            effective);
    }

    [Fact]
    public void ExternalConsultant_CanManageCalendar()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Calendar.View,
            effective);

        Assert.Contains(
            ArtyPermissions.Calendar.Create,
            effective);

        Assert.Contains(
            ArtyPermissions.Calendar.Manage,
            effective);
    }

    [Fact]
    public void ExternalReviewer_IsCalendarReadOnly()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Reviewer,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Calendar.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Calendar.Create,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Calendar.Manage,
            effective);
    }
}