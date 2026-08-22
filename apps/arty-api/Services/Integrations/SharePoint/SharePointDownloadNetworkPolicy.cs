using System.Net;
using System.Net.Sockets;

namespace Arty.Api.Services.Integrations.SharePoint;

public static class SharePointDownloadNetworkPolicy
{
    public static void ValidateUri(
        Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);

        if (
            !uri.IsAbsoluteUri ||
            !string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(
                uri.UserInfo) ||
            !string.IsNullOrEmpty(
                uri.Fragment))
        {
            throw Failure(
                "sharepoint.download.uri_denied",
                "SharePoint download destination is not an approved HTTPS URI.");
        }

        var host =
            uri.IdnHost;

        if (
            string.IsNullOrWhiteSpace(host) ||
            string.Equals(
                host,
                "localhost",
                StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(
                ".localhost",
                StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(
                ".local",
                StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(
                ".internal",
                StringComparison.OrdinalIgnoreCase))
        {
            throw Failure(
                "sharepoint.download.host_denied",
                "SharePoint download destination host is not permitted.");
        }

        if (
            IPAddress.TryParse(
                host,
                out var address) &&
            !IsPublicAddress(address))
        {
            throw Failure(
                "sharepoint.download.address_denied",
                "SharePoint download destination resolved to a non-public address.");
        }
    }

    public static SocketsHttpHandler
        CreateHandler()
    {
        return new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression =
                DecompressionMethods.None,
            ConnectTimeout =
                TimeSpan.FromSeconds(10),
            PooledConnectionLifetime =
                TimeSpan.FromMinutes(5),
            UseProxy = false,
            ConnectCallback =
                ConnectAsync
        };
    }

    private static async ValueTask<Stream>
        ConnectAsync(
            SocketsHttpConnectionContext context,
            CancellationToken cancellationToken)
    {
        var host =
            context.DnsEndPoint.Host;

        var addresses =
            await Dns.GetHostAddressesAsync(
                host,
                cancellationToken);

        if (
            addresses.Length == 0 ||
            addresses.Any(
                address =>
                    !IsPublicAddress(address)))
        {
            throw Failure(
                "sharepoint.download.dns_denied",
                "SharePoint download destination did not resolve exclusively to public addresses.");
        }

        Exception? lastException =
            null;

        foreach (var address in addresses)
        {
            var socket =
                new Socket(
                    address.AddressFamily,
                    SocketType.Stream,
                    ProtocolType.Tcp);

            try
            {
                await socket.ConnectAsync(
                    new IPEndPoint(
                        address,
                        context.DnsEndPoint.Port),
                    cancellationToken);

                return new NetworkStream(
                    socket,
                    ownsSocket: true);
            }
            catch (Exception exception)
                when (
                    exception is SocketException ||
                    exception is IOException)
            {
                lastException =
                    exception;

                socket.Dispose();
            }
        }

        throw new HttpRequestException(
            "Unable to establish an approved SharePoint download connection.",
            lastException);
    }

    internal static bool IsPublicAddress(
        IPAddress address)
    {
        if (
            address.IsIPv4MappedToIPv6)
        {
            address =
                address.MapToIPv4();
        }

        if (
            IPAddress.IsLoopback(address) ||
            address.Equals(IPAddress.Any) ||
            address.Equals(IPAddress.None) ||
            address.Equals(IPAddress.IPv6Any) ||
            address.Equals(IPAddress.IPv6None))
        {
            return false;
        }

        if (
            address.AddressFamily ==
                AddressFamily.InterNetworkV6)
        {
            if (
                address.IsIPv6LinkLocal ||
                address.IsIPv6Multicast ||
                address.IsIPv6SiteLocal)
            {
                return false;
            }

            var bytes =
                address.GetAddressBytes();

            /*
             * fc00::/7 - unique-local addresses.
             */
            if (
                (bytes[0] & 0xFE) ==
                    0xFC)
            {
                return false;
            }

            return true;
        }

        if (
            address.AddressFamily !=
                AddressFamily.InterNetwork)
        {
            return false;
        }

        var value =
            address.GetAddressBytes();

        var first =
            value[0];

        var second =
            value[1];

        if (
            first == 0 ||
            first == 10 ||
            first == 127 ||
            (
                first == 169 &&
                second == 254
            ) ||
            (
                first == 172 &&
                second >= 16 &&
                second <= 31
            ) ||
            (
                first == 192 &&
                second == 168
            ) ||
            (
                first == 100 &&
                second >= 64 &&
                second <= 127
            ) ||
            (
                first == 192 &&
                second == 0 &&
                value[2] == 0
            ) ||
            (
                first == 192 &&
                second == 0 &&
                value[2] == 2
            ) ||
            (
                first == 198 &&
                (
                    second == 18 ||
                    second == 19
                )
            ) ||
            (
                first == 198 &&
                second == 51 &&
                value[2] == 100
            ) ||
            (
                first == 203 &&
                second == 0 &&
                value[2] == 113
            ) ||
            first >= 224)
        {
            return false;
        }

        return true;
    }

    private static SharePointIntegrationRuntimeException
        Failure(
            string code,
            string message)
    {
        return new SharePointIntegrationRuntimeException(
            StatusCodes.Status502BadGateway,
            code,
            message);
    }
}