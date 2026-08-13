using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Frameworks;

public sealed class FrameworkPermissionTests
{
    [Fact]
    public void FrameworkPermissions_AreCanonical()
    {
        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Framework.View));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Framework.Manage));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Framework.Publish));
    }

    [Theory]
    [InlineData(AccessDesignation.Assessor)]
    [InlineData(AccessDesignation.Consultant)]
    [InlineData(AccessDesignation.Reviewer)]
    [InlineData(AccessDesignation.Other)]
    public void ExternalGrant_CannotManageOrPublishFrameworks(
        AccessDesignation designation)
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                designation,
                new[]
                {
                    ArtyPermissions.Framework.View,
                    ArtyPermissions.Framework.Manage,
                    ArtyPermissions.Framework.Publish
                });

        Assert.Contains(
            ArtyPermissions.Framework.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Framework.Manage,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Framework.Publish,
            effective);
    }
}