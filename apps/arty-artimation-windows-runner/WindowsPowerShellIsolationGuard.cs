using System.Diagnostics;
using Arty.Application.Artimation.Windows;

namespace Arty.Artimation.WindowsRunner;

public sealed class WindowsPowerShellIsolationException
    : Exception
{
    public WindowsPowerShellIsolationException(
        string message)
        : base(message)
    {
    }
}

public interface IWindowsPowerShellIsolationLease
    : IAsyncDisposable
{
    string RunnerIdentitySid =>
        string.Empty;

    string RunnerIdentityName =>
        string.Empty;

    IReadOnlyList<string> ResolvedDestinations =>
        Array.Empty<string>();

    void Attach(
        Process process);
}

public interface IWindowsPowerShellIsolationGuard
{
    Task<IWindowsPowerShellIsolationLease>
        AcquireAsync(
            WindowsPowerShellExecutionRequest request,
            string executablePath,
            string workspacePath,
            CancellationToken cancellationToken = default);
}

/*
 * Production default is deliberately fail-closed.
 *
 * Step 241E.B3B replaces this with the governed Windows isolation/
 * egress implementation. Until then, the concrete runner contains
 * the process sandbox but cannot execute production PowerShell.
 */
public sealed class DenyAllWindowsPowerShellIsolationGuard
    : IWindowsPowerShellIsolationGuard
{
    public Task<IWindowsPowerShellIsolationLease>
        AcquireAsync(
            WindowsPowerShellExecutionRequest request,
            string executablePath,
            string workspacePath,
            CancellationToken cancellationToken = default)
    {
        cancellationToken
            .ThrowIfCancellationRequested();

        throw new WindowsPowerShellIsolationException(
            "Governed PowerShell OS isolation is not enabled on this runner.");
    }
}