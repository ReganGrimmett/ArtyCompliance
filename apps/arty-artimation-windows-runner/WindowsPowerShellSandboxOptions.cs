namespace Arty.Artimation.WindowsRunner;

public sealed record WindowsPowerShellSandboxOptions(
    string WorkspaceRoot,
    IReadOnlyList<string> ApprovedModuleRoots,
    string? PowerShell7ExecutablePath = null,
    string? WindowsPowerShell51ExecutablePath = null,
    int MaximumStandardOutputChars = 131_072,
    int MaximumStandardErrorChars = 131_072,
    long MaximumCapturedOutputBytes = 104_857_600,
    long MaximumSingleOutputBytes = 52_428_800)
{
    public static WindowsPowerShellSandboxOptions
        CreateDefault()
    {
        var programData =
            Environment.GetFolderPath(
                Environment.SpecialFolder
                    .CommonApplicationData);

        var programFiles =
            Environment.GetFolderPath(
                Environment.SpecialFolder
                    .ProgramFiles);

        var systemRoot =
            Environment.GetEnvironmentVariable(
                "SystemRoot") ??
            @"C:\Windows";

        var moduleRoots =
            new[]
            {
                Path.Combine(
                    programFiles,
                    "PowerShell",
                    "Modules"),
                Path.Combine(
                    programFiles,
                    "WindowsPowerShell",
                    "Modules"),
                Path.Combine(
                    systemRoot,
                    "System32",
                    "WindowsPowerShell",
                    "v1.0",
                    "Modules")
            };

        return new(
            Path.Combine(
                programData,
                "Arty",
                "Artimation",
                "PowerShell",
                "Work"),
            moduleRoots,
            Path.Combine(
                programFiles,
                "PowerShell",
                "7",
                "pwsh.exe"),
            Path.Combine(
                systemRoot,
                "System32",
                "WindowsPowerShell",
                "v1.0",
                "powershell.exe"));
    }
}