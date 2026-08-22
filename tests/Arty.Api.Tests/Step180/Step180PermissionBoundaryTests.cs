using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Step180;

public sealed class Step180PermissionBoundaryTests
{
    [Fact]
    public void Step180_permissions_are_defined()
    {
        Assert.Contains(
            ArtyPermissions.Search.View,
            ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Notification.View,
            ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Notification.Manage,
            ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Productivity.View,
            ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Productivity.Manage,
            ArtyPermissions.All);
    }

    [Fact]
    public void External_read_only_can_use_personal_productivity()
    {
        var effective =
            Resolve(
                AccessDesignation.Other);

        Assert.Contains(
            ArtyPermissions.Search.View,
            effective);

        Assert.Contains(
            ArtyPermissions.Notification.Manage,
            effective);

        Assert.Contains(
            ArtyPermissions.Productivity.Manage,
            effective);
    }

    [Fact]
    public void External_assessor_can_use_personal_productivity()
    {
        var effective =
            Resolve(
                AccessDesignation.Assessor);

        Assert.Contains(
            ArtyPermissions.Productivity.Manage,
            effective);
    }

    [Fact]
    public void External_reviewer_can_use_personal_productivity()
    {
        var effective =
            Resolve(
                AccessDesignation.Reviewer);

        Assert.Contains(
            ArtyPermissions.Notification.Manage,
            effective);
    }

    [Fact]
    public void External_consultant_can_use_personal_productivity()
    {
        var effective =
            Resolve(
                AccessDesignation.Consultant);

        Assert.Contains(
            ArtyPermissions.Productivity.Manage,
            effective);
    }

    [Fact]
    public void Report_export_is_not_broadened_to_read_only_reviewer_or_assessor()
    {
        Assert.DoesNotContain(
            ArtyPermissions.Report.Export,
            Resolve(
                AccessDesignation.Other));

        Assert.DoesNotContain(
            ArtyPermissions.Report.Export,
            Resolve(
                AccessDesignation.Reviewer));

        Assert.DoesNotContain(
            ArtyPermissions.Report.Export,
            Resolve(
                AccessDesignation.Assessor));
    }

    [Fact]
    public void Consultant_retains_report_export()
    {
        Assert.Contains(
            ArtyPermissions.Report.Export,
            Resolve(
                AccessDesignation.Consultant));
    }

    private static IReadOnlySet<string> Resolve(
        AccessDesignation designation) =>
        AccessPermissionPolicy.Apply(
            AccessPath.ExternalGrant,
            designation,
            ArtyPermissions.All);
}