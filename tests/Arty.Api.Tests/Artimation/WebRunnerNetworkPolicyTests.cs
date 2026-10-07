using System.Net;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation.Web;
using Arty.Artimation.WebRunner;

namespace Arty.Api.Tests.Artimation;

public sealed class WebRunnerNetworkPolicyTests
{
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.0.0.1")]
    [InlineData("172.16.0.1")]
    [InlineData("192.168.1.1")]
    [InlineData("169.254.169.254")]
    [InlineData("100.64.0.1")]
    [InlineData("198.18.0.1")]
    [InlineData("192.0.2.1")]
    [InlineData("198.51.100.1")]
    [InlineData("203.0.113.1")]
    public void Private_or_reserved_ipv4_is_denied(
        string address)
    {
        Assert.False(
            WebRunnerNetworkPolicy
                .IsPublicAddress(
                    IPAddress.Parse(address)));
    }

    [Fact]
    public void Public_ipv4_is_allowed()
    {
        Assert.True(
            WebRunnerNetworkPolicy
                .IsPublicAddress(
                    IPAddress.Parse(
                        "8.8.8.8")));
    }

    [Fact]
    public void Unique_local_ipv6_is_denied()
    {
        Assert.False(
            WebRunnerNetworkPolicy
                .IsPublicAddress(
                    IPAddress.Parse(
                        "fd00::1")));
    }

    [Fact]
    public void Http_policy_allows_exact_https_host()
    {
        var policy =
            new WebRunnerNetworkPolicy();

        var hosts =
            new HashSet<string>(
                new[]
                {
                    "portal.example.com"
                },
                StringComparer.OrdinalIgnoreCase);

        Assert.True(
            policy.IsHttpRequestAllowed(
                "https://portal.example.com/path",
                hosts));
    }

    [Fact]
    public void Http_policy_allows_plain_http_without_destination_filtering()
    {
        var policy =
            new WebRunnerNetworkPolicy();

        var hosts =
            new HashSet<string>(
                new[]
                {
                    "portal.example.com"
                },
                StringComparer.OrdinalIgnoreCase);

        Assert.True(
            policy.IsHttpRequestAllowed(
                "http://portal.example.com/path",
                hosts));
    }

    [Fact]
    public void Http_policy_allows_unlisted_host()
    {
        var policy =
            new WebRunnerNetworkPolicy();

        var hosts =
            new HashSet<string>(
                new[]
                {
                    "portal.example.com"
                },
                StringComparer.OrdinalIgnoreCase);

        Assert.True(
            policy.IsHttpRequestAllowed(
                "https://other.example.com/path",
                hosts));
    }

    [Fact]
    public void Runner_network_is_not_restricted_by_Microsoft_connection_host_metadata()
    {
        var policy = new WebRunnerNetworkPolicy();
        var hosts = new HashSet<string>(ArtimationMicrosoftDirectoryMetadata.ApprovedHosts, StringComparer.OrdinalIgnoreCase);

        Assert.True(policy.IsHttpRequestAllowed(
            $"https://{WebMicrosoftAuthenticationRules.SignInManagementHost}/security-info", hosts));
        Assert.True(policy.IsHttpRequestAllowed("https://subdomain.account.microsoft.com/proofs/manage", hosts));
        Assert.True(policy.IsHttpRequestAllowed("https://unlisted.example.test/", hosts));
    }

    [Fact]
    public void Websocket_policy_allows_secure_and_plain_connections()
    {
        var policy =
            new WebRunnerNetworkPolicy();

        var hosts =
            new HashSet<string>(
                new[]
                {
                    "portal.example.com"
                },
                StringComparer.OrdinalIgnoreCase);

        Assert.True(
            policy.IsWebSocketAllowed(
                "wss://portal.example.com/socket",
                hosts));

        Assert.True(
            policy.IsWebSocketAllowed(
                "ws://portal.example.com/socket",
                hosts));
    }
}
