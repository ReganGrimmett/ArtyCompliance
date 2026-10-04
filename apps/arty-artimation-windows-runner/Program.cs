using Arty.Application.Artimation;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Artimation.WindowsRunner;

// Explicit namespace/name avoids introducing another global Program into existing API test references.
public static class WindowsRunnerProgram
{
    public static Task<int> Main(string[] args) => ArtimationRunnerConfiguredConsoleHost.RunAsync(args,
        ArtimationRunnerTypes.Windows, typeof(WindowsWorkflowActionAdapter).Assembly,
        options => new WindowsNativeAttemptExecutorFactory(options.TargetMachineId!.Value));
}