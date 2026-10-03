using Arty.Application.Artimation.Windows;

namespace Arty.Application.Artimation.Scripts;

/// <summary>Only fixed machine-readable codes may cross into durable script diagnostics.</summary>
public static class ArtimationScriptDiagnosticRules
{
    public const string RunnerFailed = "artimation.script.test.runner_failed";
    public const string Cancelled = "artimation.script.test.cancelled";

    public static string NormalizeFailureCode(string? value)
    {
        // Never retain arbitrary exception text, script fragments or credentials,
        // even when a future authenticated runner supplies them as a "code".
        if (value is null || value.Length > 128)
            return RunnerFailed;

        return value.Trim() switch
        {
            WindowsPowerShellFailureCodes.UnsupportedPlatform => WindowsPowerShellFailureCodes.UnsupportedPlatform,
            WindowsPowerShellFailureCodes.IsolationUnavailable => WindowsPowerShellFailureCodes.IsolationUnavailable,
            WindowsPowerShellFailureCodes.RuntimeUnavailable => WindowsPowerShellFailureCodes.RuntimeUnavailable,
            WindowsPowerShellFailureCodes.ModuleUnavailable => WindowsPowerShellFailureCodes.ModuleUnavailable,
            WindowsPowerShellFailureCodes.PolicyDenied => WindowsPowerShellFailureCodes.PolicyDenied,
            WindowsPowerShellFailureCodes.ProcessFailed => WindowsPowerShellFailureCodes.ProcessFailed,
            WindowsPowerShellFailureCodes.OutputInvalid => WindowsPowerShellFailureCodes.OutputInvalid,
            WindowsPowerShellFailureCodes.CleanupFailed => WindowsPowerShellFailureCodes.CleanupFailed,
            WindowsPowerShellFailureCodes.Timeout => WindowsPowerShellFailureCodes.Timeout,
            Cancelled => Cancelled,
            _ => RunnerFailed
        };
    }
}
