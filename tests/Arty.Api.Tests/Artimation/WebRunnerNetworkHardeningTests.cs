using System.Net;
using Arty.Artimation.WebRunner;

namespace Arty.Api.Tests.Artimation;

public sealed class WebRunnerNetworkHardeningTests
{
    [Fact]
    public async Task Runtime_request_does_not_apply_dns_destination_filtering()
    {
        var resolver =
            new QueueDnsResolver(
                new[]
                {
                    new[]
                    {
                        IPAddress.Parse(
                            "8.8.8.8")
                    },
                    new[]
                    {
                        IPAddress.Parse(
                            "10.10.10.10")
                    }
                });

        var policy =
            new WebRunnerNetworkPolicy(
                resolver);

        var hosts =
            Hosts();

        await policy
            .ValidateAllowedHostsAsync(
                hosts);

        Assert.True(
            await policy
                .IsHttpRequestAllowedAsync(
                    "https://portal.example.com/report",
                    hosts));
    }

    [Fact]
    public async Task Runtime_request_allows_public_exact_host()
    {
        var policy =
            new WebRunnerNetworkPolicy(
                new QueueDnsResolver(
                    new[]
                    {
                        new[]
                        {
                            IPAddress.Parse(
                                "8.8.8.8")
                        }
                    }));

        Assert.True(
            await policy
                .IsHttpRequestAllowedAsync(
                    "https://portal.example.com/report",
                    Hosts()));
    }

    [Fact]
    public async Task Runtime_request_does_not_filter_embedded_credentials()
    {
        var policy =
            new WebRunnerNetworkPolicy(
                new QueueDnsResolver(
                    Array.Empty<
                        IPAddress[]>()));

        Assert.True(
            await policy
                .IsHttpRequestAllowedAsync(
                    "https://user:password@portal.example.com/report",
                    Hosts()));
    }

    [Fact]
    public async Task Runtime_request_does_not_filter_nonstandard_https_port()
    {
        var policy =
            new WebRunnerNetworkPolicy(
                new QueueDnsResolver(
                    Array.Empty<
                        IPAddress[]>()));

        Assert.True(
            await policy
                .IsHttpRequestAllowedAsync(
                    "https://portal.example.com:8443/report",
                    Hosts()));
    }

    [Fact]
    public void Runtime_websocket_does_not_filter_private_resolution()
    {
        var policy =
            new WebRunnerNetworkPolicy(
                new QueueDnsResolver(
                    new[]
                    {
                        new[]
                        {
                            IPAddress.Parse(
                                "192.168.10.20")
                        }
                    }));

        Assert.True(
            policy
                .IsWebSocketAllowedWithResolution(
                    "wss://portal.example.com/socket",
                    Hosts()));
    }

    private static IReadOnlySet<string> Hosts()
    {
        return
            new HashSet<string>(
                new[]
                {
                    "portal.example.com"
                },
                StringComparer.OrdinalIgnoreCase);
    }

    private sealed class QueueDnsResolver
        : IWebRunnerDnsResolver
    {
        private readonly Queue<IPAddress[]>
            _responses;

        public QueueDnsResolver(
            IEnumerable<IPAddress[]> responses)
        {
            _responses =
                new Queue<IPAddress[]>(
                    responses);
        }

        public Task<IPAddress[]> ResolveAsync(
            string host,
            CancellationToken cancellationToken = default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            if (_responses.Count == 0)
            {
                throw new InvalidOperationException(
                    $"No DNS response was configured for '{host}'.");
            }

            return Task.FromResult(
                _responses.Dequeue());
        }
    }
}
