using Arty.Application.Deployment;

namespace Arty.Api.Tests.Step182;

public sealed class Step182StorageRoutingContractTests
{
    [Fact]
    public void Returned_upload_uri_may_use_query_signature()
    {
        var uri =
            Step182DeploymentRules
                .ValidateObjectAuthorizationUri(
                    "https://storage.example.test/object?sig=opaque",
                    new[]
                    {
                        "storage.example.test"
                    });

        Assert.Equal(
            "storage.example.test",
            uri.Host);
    }

    [Fact]
    public void Returned_upload_uri_cannot_embed_credentials()
    {
        Assert.Throws<ArgumentException>(
            () =>
                Step182DeploymentRules
                    .ValidateObjectAuthorizationUri(
                        "https://user:pass@storage.example.test/object",
                        new[]
                        {
                            "storage.example.test"
                        }));
    }

    [Fact]
    public void Root_prefix_rejects_traversal()
    {
        Assert.Throws<ArgumentException>(
            () =>
                Step182DeploymentRules
                    .RequireRootPrefix(
                        "organizations/../other"));
    }

    [Fact]
    public void Wildcard_object_hosts_are_rejected()
    {
        Assert.Throws<ArgumentException>(
            () =>
                Step182DeploymentRules
                    .NormalizeAllowedObjectHosts(
                        new[]
                        {
                            "*.blob.core.windows.net"
                        }));
    }
}