using System.Net;

namespace Arty.Artimation.WindowsRunner;

public sealed record WindowsPowerShellProductionIsolationOptions(
    bool Enabled,
    IReadOnlyList<string> ApprovedRunnerServiceSids,
    IReadOnlyList<IPAddress> ApprovedDnsServers,
    bool RequireNonInteractiveIdentity = true,
    int HttpsPort = 443)
{
    public const string EnabledEnvironmentVariable =
        "ARTY_POWERSHELL_EGRESS_ENABLED";

    public const string ServiceSidsEnvironmentVariable =
        "ARTY_POWERSHELL_RUNNER_SERVICE_SIDS";

    public const string DnsServersEnvironmentVariable =
        "ARTY_POWERSHELL_DNS_SERVERS";

    public static WindowsPowerShellProductionIsolationOptions
        FromEnvironment()
    {
        var enabled =
            string.Equals(
                Environment.GetEnvironmentVariable(
                    EnabledEnvironmentVariable),
                "true",
                StringComparison.OrdinalIgnoreCase);

        var sids =
            Split(
                Environment.GetEnvironmentVariable(
                    ServiceSidsEnvironmentVariable));

        var dns =
            Split(
                Environment.GetEnvironmentVariable(
                    DnsServersEnvironmentVariable))
                .Select(
                    value =>
                        IPAddress.TryParse(
                            value,
                            out var address)
                            ? address
                            : throw new WindowsPowerShellIsolationException(
                                $"Configured DNS server '{value}' is not an IP address."))
                .ToArray();

        return new(
            enabled,
            sids,
            dns);
    }

    private static string[] Split(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? Array.Empty<string>()
            : value
                .Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries)
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();
    }
}