using System.Diagnostics;
using System.Net;
using Arty.Application.Artimation.Windows;

namespace Arty.Artimation.WindowsRunner;

public sealed class WindowsPowerShellProductionIsolationGuard
    : IWindowsPowerShellIsolationGuard
{
    private readonly WindowsPowerShellProductionIsolationOptions
        _options;

    private readonly IWindowsPowerShellRunnerIdentityProvider
        _identityProvider;

    private readonly IWindowsPowerShellDestinationResolver
        _destinationResolver;

    private readonly IWindowsPowerShellFirewallManager
        _firewallManager;

    public WindowsPowerShellProductionIsolationGuard(
        WindowsPowerShellProductionIsolationOptions options,
        IWindowsPowerShellRunnerIdentityProvider? identityProvider = null,
        IWindowsPowerShellDestinationResolver? destinationResolver = null,
        IWindowsPowerShellFirewallManager? firewallManager = null)
    {
        _options =
            options ??
            throw new ArgumentNullException(
                nameof(options));

        _identityProvider =
            identityProvider ??
            new WindowsPowerShellRunnerIdentityProvider();

        _destinationResolver =
            destinationResolver ??
            new WindowsPowerShellDestinationResolver();

        _firewallManager =
            firewallManager ??
            new WindowsPowerShellFirewallManager();
    }

    public static WindowsPowerShellProductionIsolationGuard
        CreateDefault() =>
        new(
            WindowsPowerShellProductionIsolationOptions
                .FromEnvironment());

    public async Task<IWindowsPowerShellIsolationLease>
        AcquireAsync(
            WindowsPowerShellExecutionRequest request,
            string executablePath,
            string workspacePath,
            CancellationToken cancellationToken = default)
    {
        cancellationToken
            .ThrowIfCancellationRequested();

        if (!_options.Enabled)
        {
            throw new WindowsPowerShellIsolationException(
                "Governed PowerShell production egress is not enabled.");
        }

        if (!OperatingSystem.IsWindows())
        {
            throw new WindowsPowerShellIsolationException(
                "Governed PowerShell production isolation requires Windows.");
        }

        var identity =
            _identityProvider.GetCurrent();

        if (
            _options.RequireNonInteractiveIdentity &&
            identity.UserInteractive)
        {
            throw new WindowsPowerShellIsolationException(
                "Governed PowerShell production execution requires a non-interactive runner service identity.");
        }

        if (
            _options.ApprovedRunnerServiceSids.Count == 0 ||
            !_options.ApprovedRunnerServiceSids.Contains(
                identity.Sid,
                StringComparer.OrdinalIgnoreCase))
        {
            throw new WindowsPowerShellIsolationException(
                "Current Windows Runner service SID is not approved for governed PowerShell execution.");
        }

        var destinations =
            await _destinationResolver.ResolveAsync(
                request.AllowedHosts,
                cancellationToken);

        var flattened =
            destinations
                .SelectMany(
                    value =>
                        value.Addresses)
                .Distinct()
                .ToArray();

        var requiresDns =
            request.AllowedHosts.Any(
                value =>
                    !IPAddress.TryParse(
                        value,
                        out _));

        var firewallLease =
            await _firewallManager.AcquireAsync(
                request.ExecutionId,
                executablePath,
                flattened,
                _options.ApprovedDnsServers,
                _options.HttpsPort,
                requiresDns,
                cancellationToken);

        return new IsolationLease(
            firewallLease,
            identity,
            destinations,
            executablePath,
            workspacePath);
    }

    private sealed class IsolationLease
        : IWindowsPowerShellIsolationLease
    {
        private readonly IWindowsPowerShellFirewallLease
            _firewallLease;

        private readonly string _executablePath;

        private readonly string _workspacePath;

        private int _attached;

        public IsolationLease(
            IWindowsPowerShellFirewallLease firewallLease,
            WindowsPowerShellRunnerIdentity identity,
            IReadOnlyList<WindowsPowerShellResolvedDestination>
                destinations,
            string executablePath,
            string workspacePath)
        {
            _firewallLease =
                firewallLease;

            RunnerIdentitySid =
                identity.Sid;

            RunnerIdentityName =
                identity.Name;

            ResolvedDestinations =
                destinations
                    .SelectMany(
                        destination =>
                            destination.Addresses
                                .Select(
                                    address =>
                                        destination.Host +
                                        "=" +
                                        address))
                    .OrderBy(
                        value =>
                            value,
                        StringComparer.Ordinal)
                    .ToArray();

            _executablePath =
                Path.GetFullPath(
                    executablePath);

            _workspacePath =
                Path.GetFullPath(
                    workspacePath);
        }

        public string RunnerIdentitySid { get; }

        public string RunnerIdentityName { get; }

        public IReadOnlyList<string>
            ResolvedDestinations { get; }

        public void Attach(
            Process process)
        {
            ArgumentNullException.ThrowIfNull(
                process);

            if (
                Interlocked.Exchange(
                    ref _attached,
                    1) != 0)
            {
                throw new WindowsPowerShellIsolationException(
                    "Governed PowerShell isolation lease was attached more than once.");
            }

            var actualExecutable =
                Path.GetFullPath(
                    process.StartInfo.FileName);

            var actualWorkspace =
                Path.GetFullPath(
                    process.StartInfo.WorkingDirectory);

            if (
                !string.Equals(
                    actualExecutable,
                    _executablePath,
                    StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(
                    actualWorkspace,
                    _workspacePath,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new WindowsPowerShellIsolationException(
                    "Governed PowerShell process does not match the isolation lease.");
            }
        }

        public ValueTask DisposeAsync() =>
            _firewallLease.DisposeAsync();
    }
}