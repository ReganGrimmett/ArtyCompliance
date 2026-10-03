using System.Net;

namespace Arty.Artimation.WindowsRunner;

public interface IWindowsPowerShellFirewallLease
    : IAsyncDisposable
{
}

public interface IWindowsPowerShellFirewallManager
{
    Task<IWindowsPowerShellFirewallLease>
        AcquireAsync(
            Guid executionId,
            string executablePath,
            IReadOnlyList<IPAddress> targetAddresses,
            IReadOnlyList<IPAddress> dnsServers,
            int httpsPort,
            bool requireDns,
            CancellationToken cancellationToken = default);
}

public sealed class WindowsPowerShellFirewallManager
    : IWindowsPowerShellFirewallManager
{
    private const int DomainProfile = 1;
    private const int PrivateProfile = 2;
    private const int PublicProfile = 4;

    private const int BlockAction = 0;
    private const int AllowAction = 1;

    private const int OutboundDirection = 2;

    private const int TcpProtocol = 6;
    private const int UdpProtocol = 17;

    private const string RuleGroup =
        "Arty Artimation Governed PowerShell";

    public Task<IWindowsPowerShellFirewallLease>
        AcquireAsync(
            Guid executionId,
            string executablePath,
            IReadOnlyList<IPAddress> targetAddresses,
            IReadOnlyList<IPAddress> dnsServers,
            int httpsPort,
            bool requireDns,
            CancellationToken cancellationToken = default)
    {
        cancellationToken
            .ThrowIfCancellationRequested();

        if (!OperatingSystem.IsWindows())
        {
            throw new WindowsPowerShellIsolationException(
                "Windows Firewall isolation requires Windows.");
        }

        if (
            executionId == Guid.Empty ||
            string.IsNullOrWhiteSpace(
                executablePath) ||
            !Path.IsPathFullyQualified(
                executablePath) ||
            !File.Exists(
                executablePath))
        {
            throw new WindowsPowerShellIsolationException(
                "Windows Firewall isolation request is invalid.");
        }

        if (
            httpsPort < 1 ||
            httpsPort > 65535)
        {
            throw new WindowsPowerShellIsolationException(
                "HTTPS egress port is invalid.");
        }

        var policyType =
            Type.GetTypeFromProgID(
                "HNetCfg.FwPolicy2",
                throwOnError:
                    true) ??
            throw new WindowsPowerShellIsolationException(
                "Windows Firewall policy COM class is unavailable.");

        dynamic policy =
            Activator.CreateInstance(
                policyType) ??
            throw new WindowsPowerShellIsolationException(
                "Windows Firewall policy could not be created.");

        var activeProfiles =
            (int)policy.CurrentProfileTypes;

        ValidateProfiles(
            policy,
            activeProfiles);

        var rules =
            new List<string>();

        try
        {
            var targets =
                targetAddresses
                    .Distinct()
                    .Select(
                        value =>
                            value.ToString())
                    .OrderBy(
                        value =>
                            value,
                        StringComparer.Ordinal)
                    .ToArray();

            if (targets.Length > 0)
            {
                var targetRule =
                    RuleName(
                        executionId,
                        "https");

                AddRule(
                    policy,
                    targetRule,
                    executablePath,
                    activeProfiles,
                    TcpProtocol,
                    httpsPort.ToString(
                        System.Globalization.CultureInfo
                            .InvariantCulture),
                    string.Join(
                        ",",
                        targets));

                rules.Add(
                    targetRule);
            }

            if (requireDns)
            {
                var dns =
                    dnsServers
                        .Distinct()
                        .Select(
                            value =>
                                value.ToString())
                        .OrderBy(
                            value =>
                                value,
                            StringComparer.Ordinal)
                        .ToArray();

                if (dns.Length == 0)
                {
                    throw new WindowsPowerShellIsolationException(
                        "FQDN egress requires explicitly approved DNS server addresses.");
                }

                var dnsRemote =
                    string.Join(
                        ",",
                        dns);

                var udpRule =
                    RuleName(
                        executionId,
                        "dns-udp");

                AddRule(
                    policy,
                    udpRule,
                    executablePath,
                    activeProfiles,
                    UdpProtocol,
                    "53",
                    dnsRemote);

                rules.Add(
                    udpRule);

                var tcpRule =
                    RuleName(
                        executionId,
                        "dns-tcp");

                AddRule(
                    policy,
                    tcpRule,
                    executablePath,
                    activeProfiles,
                    TcpProtocol,
                    "53",
                    dnsRemote);

                rules.Add(
                    tcpRule);
            }

            return Task.FromResult<
                IWindowsPowerShellFirewallLease>(
                    new FirewallLease(
                        policy,
                        rules));
        }
        catch
        {
            RemoveRules(
                policy,
                rules);

            throw;
        }
    }

    private static void ValidateProfiles(
        dynamic policy,
        int activeProfiles)
    {
        if (activeProfiles == 0)
        {
            throw new WindowsPowerShellIsolationException(
                "No active Windows Firewall profile was detected.");
        }

        foreach (
            var profile in
                new[]
                {
                    DomainProfile,
                    PrivateProfile,
                    PublicProfile
                })
        {
            if (
                (activeProfiles & profile) == 0)
            {
                continue;
            }

            bool enabled =
                policy.FirewallEnabled[
                    profile];

            int outbound =
                policy.DefaultOutboundAction[
                    profile];

            if (!enabled)
            {
                throw new WindowsPowerShellIsolationException(
                    $"Windows Firewall profile {profile} is disabled.");
            }

            if (outbound != BlockAction)
            {
                throw new WindowsPowerShellIsolationException(
                    $"Windows Firewall profile {profile} must use default outbound BLOCK.");
            }
        }
    }

    private static void AddRule(
        dynamic policy,
        string name,
        string executablePath,
        int profiles,
        int protocol,
        string remotePorts,
        string remoteAddresses)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new WindowsPowerShellIsolationException(
                "Windows Firewall rule creation requires Windows.");
        }

        var ruleType =
            Type.GetTypeFromProgID(
                "HNetCfg.FWRule",
                throwOnError:
                    true) ??
            throw new WindowsPowerShellIsolationException(
                "Windows Firewall rule COM class is unavailable.");

        dynamic rule =
            Activator.CreateInstance(
                ruleType) ??
            throw new WindowsPowerShellIsolationException(
                "Windows Firewall rule could not be created.");

        rule.Name =
            name;

        rule.Description =
            "Temporary governed Artimation PowerShell egress rule.";

        rule.Grouping =
            RuleGroup;

        rule.ApplicationName =
            Path.GetFullPath(
                executablePath);

        rule.Direction =
            OutboundDirection;

        rule.Enabled =
            true;

        rule.Profiles =
            profiles;

        rule.Protocol =
            protocol;

        rule.RemotePorts =
            remotePorts;

        rule.RemoteAddresses =
            remoteAddresses;

        rule.Action =
            AllowAction;

        rule.EdgeTraversal =
            false;

        policy.Rules.Add(
            rule);
    }

    private static string RuleName(
        Guid executionId,
        string suffix) =>
        $"Arty-Artimation-PS-{executionId:N}-{suffix}";

    private static void RemoveRules(
        dynamic policy,
        IEnumerable<string> names)
    {
        foreach (
            var name in
                names.Reverse())
        {
            try
            {
                policy.Rules.Remove(
                    name);
            }
            catch
            {
            }
        }
    }

    private sealed class FirewallLease
        : IWindowsPowerShellFirewallLease
    {
        private readonly dynamic _policy;

        private readonly IReadOnlyList<string>
            _rules;

        private int _disposed;

        public FirewallLease(
            dynamic policy,
            IReadOnlyList<string> rules)
        {
            _policy =
                policy;

            _rules =
                rules;
        }

        public ValueTask DisposeAsync()
        {
            if (
                Interlocked.Exchange(
                    ref _disposed,
                    1) != 0)
            {
                return ValueTask.CompletedTask;
            }

            List<Exception>? failures =
                null;

            foreach (
                var rule in
                    _rules.Reverse())
            {
                try
                {
                    _policy.Rules.Remove(
                        rule);
                }
                catch (Exception exception)
                {
                    failures ??=
                        new();

                    failures.Add(
                        exception);
                }
            }

            if (
                failures is not null &&
                failures.Count > 0)
            {
                throw new WindowsPowerShellIsolationException(
                    "One or more temporary Windows Firewall egress rules could not be removed.");
            }

            return ValueTask.CompletedTask;
        }
    }
}