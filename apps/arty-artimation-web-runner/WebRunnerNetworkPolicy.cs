using System.Net;
using System.Net.Sockets;
using Arty.Application.Artimation.Web;

namespace Arty.Artimation.WebRunner;

public sealed class WebRunnerNetworkPolicy
{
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
                    await Dns
                        .GetHostAddressesAsync(host)
                        .WaitAsync(cancellationToken);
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