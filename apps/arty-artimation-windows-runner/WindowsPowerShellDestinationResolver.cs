using System.Net;
using System.Net.Sockets;

namespace Arty.Artimation.WindowsRunner;

public sealed record WindowsPowerShellResolvedDestination(
    string Host,
    IReadOnlyList<IPAddress> Addresses);

public interface IWindowsPowerShellDestinationResolver
{
    Task<IReadOnlyList<WindowsPowerShellResolvedDestination>>
        ResolveAsync(
            IReadOnlyList<string> allowedHosts,
            CancellationToken cancellationToken = default);
}

public sealed class WindowsPowerShellDestinationResolver
    : IWindowsPowerShellDestinationResolver
{
    public async Task<
        IReadOnlyList<WindowsPowerShellResolvedDestination>>
        ResolveAsync(
            IReadOnlyList<string> allowedHosts,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            allowedHosts);

        var results =
            new List<
                WindowsPowerShellResolvedDestination>();

        foreach (
            var host in
                allowedHosts
                    .OrderBy(
                        value =>
                            value,
                        StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            IPAddress[] addresses;

            if (
                IPAddress.TryParse(
                    host,
                    out var literal))
            {
                addresses =
                    new[]
                    {
                        literal
                    };
            }
            else
            {
                addresses =
                    await Dns.GetHostAddressesAsync(
                        host,
                        cancellationToken);
            }

            var pinned =
                addresses
                    .Where(IsAllowedAddress)
                    .Distinct()
                    .OrderBy(
                        value =>
                            value.AddressFamily)
                    .ThenBy(
                        value =>
                            value.ToString(),
                        StringComparer.Ordinal)
                    .ToArray();

            if (pinned.Length == 0)
            {
                throw new WindowsPowerShellIsolationException(
                    $"Allowed host '{host}' did not resolve to an approved unicast address.");
            }

            results.Add(
                new(
                    host,
                    pinned));
        }

        return results;
    }

    private static bool IsAllowedAddress(
        IPAddress address)
    {
        if (
            IPAddress.IsLoopback(
                address) ||
            address.Equals(
                IPAddress.Any) ||
            address.Equals(
                IPAddress.IPv6Any) ||
            address.Equals(
                IPAddress.None) ||
            address.Equals(
                IPAddress.IPv6None))
        {
            return false;
        }

        if (
            address.AddressFamily ==
                AddressFamily.InterNetworkV6 &&
            address.IsIPv6Multicast)
        {
            return false;
        }

        return
            address.AddressFamily is
                AddressFamily.InterNetwork or
                AddressFamily.InterNetworkV6;
    }
}