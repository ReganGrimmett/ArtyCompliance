using Arty.Application.Artimation;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Artimation.WebRunner;

public static class WebRunnerProgram
{
    public static Task<int> Main(string[] args) => ArtimationRunnerConfiguredConsoleHost.RunAsync(args,
        ArtimationRunnerTypes.Web, typeof(PlaywrightWorkflowSession).Assembly,
        options => new WebNativeAttemptExecutorFactory(options.AllowInteractiveMicrosoftAuthentication));
}