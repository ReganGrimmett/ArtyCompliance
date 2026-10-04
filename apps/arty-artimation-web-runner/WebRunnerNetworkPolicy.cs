using System.Net;
using System.Net.Sockets;
using Arty.Application.Artimation.Web;

namespace Arty.Artimation.WebRunner;

public interface IWebRunnerDnsResolver
{
    Task<IPAddress[]> ResolveAsync(
        string host,
        CancellationToken cancellationToken = default);
}

public sealed class SystemWebRunnerDnsResolver
    : IWebRunnerDnsResolver
{
    public async Task<IPAddress[]> ResolveAsync(
        string host,
        CancellationToken cancellationToken = default)
    {
        return
            await Dns
                .GetHostAddressesAsync(host)
                .WaitAsync(
                    cancellationToken);
    }
}
public sealed class WebRunnerNetworkPolicy
{
    private readonly IWebRunnerDnsResolver
        _dnsResolver;

    public WebRunnerNetworkPolicy(
        IWebRunnerDnsResolver? dnsResolver = null)
    {
        _dnsResolver =
            dnsResolver ??
            new SystemWebRunnerDnsResolver();
    }

    private static readonly IReadOnlySet<string>
        SafeNonNetworkSchemes =
            new HashSet<string>(
                new[]
                {
                    "about",
                    "blob",
                    "data"
                },
                StringComparer.OrdinalIgnoreCase);

    public async Task ValidateAllowedHostsAsync(
        IReadOnlySet<string> allowedHosts,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(allowedHosts);

        foreach (var host in allowedHosts)
        {
            IPAddress[] addresses;

            try
            {
                addresses =
                    await _dnsResolver
                        .ResolveAsync(
                            host,
                            cancellationToken);
            }
            catch (
                Exception exception)
                when (
                    exception is SocketException ||
                    exception is ArgumentException)
            {
                throw new WebRunnerNetworkPolicyException(
                    $"DNS resolution failed for allowed " +
                    $"host '{host}'.",
                    exception);
            }

            if (addresses.Length == 0)
            {
                throw new WebRunnerNetworkPolicyException(
                    $"Allowed host '{host}' did not " +
                    "resolve to an address.");
            }

            foreach (var address in addresses)
            {
                if (!IsPublicAddress(address))
                {
                    throw new WebRunnerNetworkPolicyException(
                        $"Allowed host '{host}' resolves to " +
                        "a non-public address and was denied.");
                }
            }
        }
    }

    // The download transport uses only these validated addresses when opening its socket.
    // Re-resolution by HttpClient or an ambient proxy would reopen a DNS rebinding boundary.
    internal async Task<IPAddress[]> ResolveDownloadAddressesAsync(
        string host, IReadOnlySet<string> allowedHosts, CancellationToken cancellationToken)
    {
        if (!WebRunnerRules.HostIsAllowed(host, allowedHosts))
            throw new WebRunnerNetworkPolicyException("Download host policy denied.");
        IPAddress[] addresses;
        try { addresses = await _dnsResolver.ResolveAsync(host, cancellationToken); }
        catch (Exception exception) when (exception is SocketException or ArgumentException)
        {
            throw new WebRunnerNetworkPolicyException("Download DNS policy denied.", exception);
        }
        if (addresses.Length == 0 || addresses.Any(address => !IsPublicAddress(address)))
            throw new WebRunnerNetworkPolicyException("Download DNS policy denied.");
        return addresses;
    }
    public bool IsHttpRequestAllowed(
        string value,
        IReadOnlySet<string> allowedHosts)
    {
        if (
            !Uri.TryCreate(
                value,
                UriKind.Absolute,
                out var uri))
        {
            return false;
        }

        if (
            SafeNonNetworkSchemes.Contains(
                uri.Scheme))
        {
            return true;
        }

        if (
            !string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return WebRunnerRules.HostIsAllowed(
            uri.DnsSafeHost,
            allowedHosts);
    }

    public bool IsWebSocketAllowed(
        string value,
        IReadOnlySet<string> allowedHosts)
    {
        if (
            !Uri.TryCreate(
                value,
                UriKind.Absolute,
                out var uri))
        {
            return false;
        }

        if (
            !string.Equals(
                uri.Scheme,
                "wss",
                StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return WebRunnerRules.HostIsAllowed(
            uri.DnsSafeHost,
            allowedHosts);
    }

    public async Task<bool>
        IsHttpRequestAllowedAsync(
            string value,
            IReadOnlySet<string> allowedHosts,
            CancellationToken cancellationToken = default)
    {
        if (
            !IsHttpRequestAllowed(
                value,
                allowedHosts))
        {
            return false;
        }

        if (
            !Uri.TryCreate(
                value,
                UriKind.Absolute,
                out var uri))
        {
            return false;
        }

        if (
            SafeNonNetworkSchemes.Contains(
                uri.Scheme))
        {
            return true;
        }

        /*
         * Runtime redirects/subresources must not introduce
         * embedded credentials or non-standard HTTPS ports even
         * when the DNS hostname remains allowlisted.
         */
        if (
            !string.IsNullOrEmpty(
                uri.UserInfo) ||
            uri.Port != 443)
        {
            return false;
        }

        return
            await ResolvesToPublicAddressesAsync(
                uri.DnsSafeHost,
                cancellationToken);
    }

    public bool IsWebSocketAllowedWithResolution(
        string value,
        IReadOnlySet<string> allowedHosts,
        CancellationToken cancellationToken = default)
    {
        if (
            !IsWebSocketAllowed(
                value,
                allowedHosts))
        {
            return false;
        }

        if (
            !Uri.TryCreate(
                value,
                UriKind.Absolute,
                out var uri) ||
            !string.IsNullOrEmpty(
                uri.UserInfo) ||
            uri.Port != 443)
        {
            return false;
        }

        try
        {
            var addresses =
                _dnsResolver
                    .ResolveAsync(
                        uri.DnsSafeHost,
                        cancellationToken)
                    .GetAwaiter()
                    .GetResult();

            return
                addresses.Length > 0 &&
                addresses.All(
                    IsPublicAddress);
        }
        catch (
            Exception exception)
            when (
                exception is SocketException ||
                exception is ArgumentException ||
                exception is OperationCanceledException)
        {
            return false;
        }
    }

    private async Task<bool>
        ResolvesToPublicAddressesAsync(
            string host,
            CancellationToken cancellationToken)
    {
        try
        {
            var addresses =
                await _dnsResolver
                    .ResolveAsync(
                        host,
                        cancellationToken);

            return
                addresses.Length > 0 &&
                addresses.All(
                    IsPublicAddress);
        }
        catch (
            Exception exception)
            when (
                exception is SocketException ||
                exception is ArgumentException ||
                exception is OperationCanceledException)
        {
            return false;
        }
    }

    public static bool IsPublicAddress(
        IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (address.IsIPv4MappedToIPv6)
        {
            address =
                address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address))
        {
            return false;
        }

        if (
            address.AddressFamily ==
            AddressFamily.InterNetwork)
        {
            var bytes =
                address.GetAddressBytes();

            var first = bytes[0];
            var second = bytes[1];
            var third = bytes[2];

            if (first == 0)
            {
                return false;
            }

            if (first == 10)
            {
                return false;
            }

            if (
                first == 100 &&
                second >= 64 &&
                second <= 127)
            {
                return false;
            }

            if (first == 127)
            {
                return false;
            }

            if (
                first == 169 &&
                second == 254)
            {
                return false;
            }

            if (
                first == 172 &&
                second >= 16 &&
                second <= 31)
            {
                return false;
            }

            if (
                first == 192 &&
                second == 0 &&
                third == 0)
            {
                return false;
            }

            if (
                first == 192 &&
                second == 0 &&
                third == 2)
            {
                return false;
            }

            if (
                first == 192 &&
                second == 168)
            {
                return false;
            }

            if (
                first == 198 &&
                (
                    second == 18 ||
                    second == 19
                ))
            {
                return false;
            }

            if (
                first == 198 &&
                second == 51 &&
                third == 100)
            {
                return false;
            }

            if (
                first == 203 &&
                second == 0 &&
                third == 113)
            {
                return false;
            }

            if (first >= 224)
            {
                return false;
            }

            return true;
        }

        if (
            address.AddressFamily ==
            AddressFamily.InterNetworkV6)
        {
            if (
                address.Equals(IPAddress.IPv6Any) ||
                address.Equals(IPAddress.IPv6None) ||
                address.Equals(IPAddress.IPv6Loopback) ||
                address.IsIPv6LinkLocal ||
                address.IsIPv6Multicast ||
                address.IsIPv6SiteLocal)
            {
                return false;
            }

            var bytes =
                address.GetAddressBytes();

            if (
                (bytes[0] & 0xFE) ==
                0xFC)
            {
                return false;
            }

            if (
                bytes[0] == 0x20 &&
                bytes[1] == 0x01 &&
                bytes[2] == 0x0D &&
                bytes[3] == 0xB8)
            {
                return false;
            }

            return true;
        }

        return false;
    }
}

public sealed class WebRunnerNetworkPolicyException
    : Exception
{
    public WebRunnerNetworkPolicyException(
        string message)
        : base(message)
    {
    }

    public WebRunnerNetworkPolicyException(
        string message,
        Exception innerException)
        : base(
            message,
            innerException)
    {
    }
}