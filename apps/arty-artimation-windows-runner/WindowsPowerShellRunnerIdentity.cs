using System.Security.Principal;

namespace Arty.Artimation.WindowsRunner;

public sealed record WindowsPowerShellRunnerIdentity(
    string Sid,
    string Name,
    bool UserInteractive);

public interface IWindowsPowerShellRunnerIdentityProvider
{
    WindowsPowerShellRunnerIdentity GetCurrent();
}

public sealed class WindowsPowerShellRunnerIdentityProvider
    : IWindowsPowerShellRunnerIdentityProvider
{
    public WindowsPowerShellRunnerIdentity
        GetCurrent()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new WindowsPowerShellIsolationException(
                "Windows Runner identity is available only on Windows.");
        }

        using var identity =
            WindowsIdentity.GetCurrent(
                TokenAccessLevels.Query);

        var sid =
            identity.User?.Value;

        if (string.IsNullOrWhiteSpace(sid))
        {
            throw new WindowsPowerShellIsolationException(
                "Windows Runner service SID could not be resolved.");
        }

        return new(
            sid,
            identity.Name ?? string.Empty,
            Environment.UserInteractive);
    }
}