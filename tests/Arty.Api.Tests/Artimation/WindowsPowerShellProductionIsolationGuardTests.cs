using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Windows;
using Arty.Artimation.WindowsRunner;

namespace Arty.Api.Tests.Artimation;

public sealed class WindowsPowerShellProductionIsolationGuardTests
{
    [Fact]
    public async Task Disabled_production_egress_fails_closed()
    {
        var guard =
            Guard(
                enabled:
                    false);

        await Assert.ThrowsAsync<
            WindowsPowerShellIsolationException>(
                () =>
                    guard.AcquireAsync(
                        Request(),
                        Executable(),
                        Workspace()));
    }

    [Fact]
    public async Task Interactive_identity_is_denied()
    {
        var guard =
            Guard(
                identity:
                    new(
                        Sid,
                        "ARTY\\Runner",
                        true));

        await Assert.ThrowsAsync<
            WindowsPowerShellIsolationException>(
                () =>
                    guard.AcquireAsync(
                        Request(),
                        Executable(),
                        Workspace()));
    }

    [Fact]
    public async Task Unapproved_service_sid_is_denied()
    {
        var guard =
            Guard(
                identity:
                    new(
                        "S-1-5-21-999",
                        "ARTY\\Other",
                        false));

        await Assert.ThrowsAsync<
            WindowsPowerShellIsolationException>(
                () =>
                    guard.AcquireAsync(
                        Request(),
                        Executable(),
                        Workspace()));
    }

    [Fact]
    public async Task Fqdn_is_resolved_and_pinned_into_firewall()
    {
        var firewall =
            new CapturingFirewallManager();

        var guard =
            Guard(
                firewall:
                    firewall);

        await using var lease =
            await guard.AcquireAsync(
                Request(),
                Executable(),
                Workspace());

        Assert.Contains(
            IPAddress.Parse(
                "20.190.128.1"),
            firewall.TargetAddresses);

        Assert.Contains(
            IPAddress.Parse(
                "10.0.0.53"),
            firewall.DnsServers);

        Assert.True(
            firewall.RequireDns);

        Assert.Equal(
            443,
            firewall.HttpsPort);

        Assert.Contains(
            "graph.microsoft.com=20.190.128.1",
            lease.ResolvedDestinations);
    }

    [Fact]
    public async Task Ip_literal_does_not_require_dns_egress()
    {
        var firewall =
            new CapturingFirewallManager();

        var guard =
            Guard(
                firewall:
                    firewall,
                resolver:
                    new FixedResolver(
                        "20.190.128.1",
                        IPAddress.Parse(
                            "20.190.128.1")));

        await using var lease =
            await guard.AcquireAsync(
                Request(
                    new[]
                    {
                        "20.190.128.1"
                    }),
                Executable(),
                Workspace());

        Assert.False(
            firewall.RequireDns);
    }

    [Fact]
    public async Task Missing_dns_configuration_is_rejected_by_firewall_boundary()
    {
        var firewall =
            new CapturingFirewallManager
            {
                RejectMissingDns =
                    true
            };

        var options =
            new WindowsPowerShellProductionIsolationOptions(
                true,
                new[]
                {
                    Sid
                },
                Array.Empty<IPAddress>());

        var guard =
            new WindowsPowerShellProductionIsolationGuard(
                options,
                new FixedIdentityProvider(
                    new(
                        Sid,
                        "ARTY\\Runner",
                        false)),
                new FixedResolver(
                    "graph.microsoft.com",
                    IPAddress.Parse(
                        "20.190.128.1")),
                firewall);

        await Assert.ThrowsAsync<
            WindowsPowerShellIsolationException>(
                () =>
                    guard.AcquireAsync(
                        Request(),
                        Executable(),
                        Workspace()));
    }

    [Fact]
    public async Task Lease_attach_rejects_mismatched_process_executable()
    {
        var guard =
            Guard();

        await using var lease =
            await guard.AcquireAsync(
                Request(),
                Executable(),
                Workspace());

        using var process =
            new Process
            {
                StartInfo =
                    new ProcessStartInfo
                    {
                        FileName =
                            Path.Combine(
                                Path.GetTempPath(),
                                "wrong.exe"),
                        WorkingDirectory =
                            Workspace()
                    }
            };

        Assert.Throws<
            WindowsPowerShellIsolationException>(
                () =>
                    lease.Attach(
                        process));
    }

    [Fact]
    public async Task Firewall_lease_cleanup_is_invoked()
    {
        var firewall =
            new CapturingFirewallManager();

        var guard =
            Guard(
                firewall:
                    firewall);

        var lease =
            await guard.AcquireAsync(
                Request(),
                Executable(),
                Workspace());

        await lease.DisposeAsync();

        Assert.True(
            firewall.LeaseDisposed);
    }

    private static WindowsPowerShellProductionIsolationGuard
        Guard(
            bool enabled = true,
            WindowsPowerShellRunnerIdentity? identity = null,
            CapturingFirewallManager? firewall = null,
            IWindowsPowerShellDestinationResolver? resolver = null)
    {
        var options =
            new WindowsPowerShellProductionIsolationOptions(
                enabled,
                new[]
                {
                    Sid
                },
                new[]
                {
                    IPAddress.Parse(
                        "10.0.0.53")
                });

        return new(
            options,
            new FixedIdentityProvider(
                identity ??
                new(
                    Sid,
                    "ARTY\\Runner",
                    false)),
            resolver ??
            new FixedResolver(
                "graph.microsoft.com",
                IPAddress.Parse(
                    "20.190.128.1")),
            firewall ??
            new CapturingFirewallManager());
    }

    private static WindowsPowerShellExecutionRequest
        Request(
            IReadOnlyList<string>? allowedHosts = null)
    {
        var script =
            Encoding.UTF8.GetBytes(
                "param([string]$Name)`n");

        return new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Hash('c'),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Hash('a'),
            Convert.ToBase64String(
                script),
            Convert.ToHexString(
                    SHA256.HashData(
                        script))
                .ToLowerInvariant(),
            ArtimationScriptRuntimeEngines
                .WindowsPowerShell51,
            new[]
            {
                new WindowsPowerShellParameterBinding(
                    "Name",
                    ArtimationScriptParameterValueTypes
                        .String,
                    true,
                    "\"Arty\"")
            },
            new[]
            {
                new ArtimationScriptOutputDefinition(
                    "result",
                    ArtimationScriptOutputKinds.File,
                    true,
                    "result.txt",
                    "text/plain")
            },
            Array.Empty<
                ArtimationScriptModuleRequirement>(),
            Array.Empty<string>(),
            Array.Empty<
                WindowsPowerShellEnvironmentVariable>(),
            allowedHosts ??
            new[]
            {
                "graph.microsoft.com"
            },
            30);
    }

    private static string Executable()
    {
        var systemRoot =
            Environment.GetEnvironmentVariable(
                "SystemRoot") ??
            @"C:\Windows";

        return Path.Combine(
            systemRoot,
            "System32",
            "WindowsPowerShell",
            "v1.0",
            "powershell.exe");
    }

    private static string Workspace() =>
        Path.Combine(
            Path.GetTempPath(),
            "ArtyIsolationGuardTests",
            "workspace");

    private static string Hash(
        char value) =>
        new(value, 64);

    private const string Sid =
        "S-1-5-21-1000";

    private sealed class FixedIdentityProvider
        : IWindowsPowerShellRunnerIdentityProvider
    {
        private readonly WindowsPowerShellRunnerIdentity
            _identity;

        public FixedIdentityProvider(
            WindowsPowerShellRunnerIdentity identity)
        {
            _identity =
                identity;
        }

        public WindowsPowerShellRunnerIdentity
            GetCurrent() =>
            _identity;
    }

    private sealed class FixedResolver
        : IWindowsPowerShellDestinationResolver
    {
        private readonly string _host;
        private readonly IPAddress _address;

        public FixedResolver(
            string host,
            IPAddress address)
        {
            _host =
                host;

            _address =
                address;
        }

        public Task<
            IReadOnlyList<
                WindowsPowerShellResolvedDestination>>
            ResolveAsync(
                IReadOnlyList<string> allowedHosts,
                CancellationToken cancellationToken = default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            return Task.FromResult<
                IReadOnlyList<
                    WindowsPowerShellResolvedDestination>>(
                new[]
                {
                    new WindowsPowerShellResolvedDestination(
                        allowedHosts.FirstOrDefault() ??
                            _host,
                        new[]
                        {
                            _address
                        })
                });
        }
    }

    private sealed class CapturingFirewallManager
        : IWindowsPowerShellFirewallManager
    {
        public List<IPAddress> TargetAddresses { get; } =
            new();

        public List<IPAddress> DnsServers { get; } =
            new();

        public int HttpsPort { get; private set; }

        public bool RequireDns { get; private set; }

        public bool LeaseDisposed { get; set; }

        public bool RejectMissingDns { get; set; }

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
            TargetAddresses.AddRange(
                targetAddresses);

            DnsServers.AddRange(
                dnsServers);

            HttpsPort =
                httpsPort;

            RequireDns =
                requireDns;

            if (
                RejectMissingDns &&
                requireDns &&
                dnsServers.Count == 0)
            {
                throw new WindowsPowerShellIsolationException(
                    "FQDN egress requires explicitly approved DNS server addresses.");
            }

            return Task.FromResult<
                IWindowsPowerShellFirewallLease>(
                new Lease(
                    this));
        }

        private sealed class Lease
            : IWindowsPowerShellFirewallLease
        {
            private readonly CapturingFirewallManager
                _owner;

            public Lease(
                CapturingFirewallManager owner)
            {
                _owner =
                    owner;
            }

            public ValueTask DisposeAsync()
            {
                _owner.LeaseDisposed =
                    true;

                return ValueTask.CompletedTask;
            }
        }
    }
}