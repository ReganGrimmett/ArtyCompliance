using Arty.Application.Deployment;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Step182;

public sealed class Step182DeploymentRulesTests
{
    [Fact]
    public void Missing_deployment_mode_defaults_to_hosted()
    {
        Assert.Equal(
            ArtyDeploymentModes.Hosted,
            Step182DeploymentRules
                .NormalizeDeploymentMode(
                    null));
    }

    [Fact]
    public void Self_hosted_mode_is_supported()
    {
        Assert.Equal(
            ArtyDeploymentModes.SelfHosted,
            Step182DeploymentRules
                .NormalizeDeploymentMode(
                    "selfhosted"));
    }

    [Fact]
    public void Default_binding_key_is_reserved()
    {
        Assert.Throws<ArgumentException>(
            () =>
                Step182DeploymentRules
                    .RequireBindingKey(
                        "default"));
    }

    [Fact]
    public void Raw_secret_is_rejected()
    {
        Assert.Throws<ArgumentException>(
            () =>
                Step182DeploymentRules
                    .RequireSecretReference(
                        "AccountKey=super-secret"));
    }

    [Fact]
    public void Secret_reference_is_accepted()
    {
        Assert.Equal(
            "secretref:env:ARTY_STORAGE_KEY",
            Step182DeploymentRules
                .RequireSecretReference(
                    "secretref:env:ARTY_STORAGE_KEY"));
    }

    [Fact]
    public void Http_adapter_is_rejected()
    {
        Assert.Throws<ArgumentException>(
            () =>
                Step182DeploymentRules
                    .RequireAdapterBaseUri(
                        "http://storage.example.test"));
    }

    [Fact]
    public void Object_authorization_requires_allowed_host()
    {
        Assert.Throws<ArgumentException>(
            () =>
                Step182DeploymentRules
                    .ValidateObjectAuthorizationUri(
                        "https://evil.example.test/blob?sig=x",
                        new[]
                        {
                            "storage.example.test"
                        }));
    }

    [Fact]
    public void Authorization_header_from_adapter_is_rejected()
    {
        Assert.Throws<ArgumentException>(
            () =>
                Step182DeploymentRules
                    .ValidateReturnedHeaders(
                        new Dictionary<string, string>
                        {
                            ["Authorization"] =
                                "Bearer secret"
                        }));
    }

    [Fact]
    public void External_grants_never_receive_step182_permissions()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                ArtyPermissions.All);

        Assert.DoesNotContain(
            ArtyPermissions.Deployment.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Deployment.Manage,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Storage.Manage,
            effective);
    }
}