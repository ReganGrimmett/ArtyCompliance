using Arty.Application.Artimation.Web;
using Microsoft.Playwright;

namespace Arty.Artimation.WebRunner;

internal static class PlaywrightWebInteractions
{
    internal static async Task<bool> TryExecuteAsync(
        IPage page, WebRunnerStep step, CancellationToken cancellationToken, IFrame? frame = null)
    {
        if (!WebRunnerInteractionRules.IsSupported(step.Kind)) return false;
        WebRunnerInteractionRules.Validate(step);
        cancellationToken.ThrowIfCancellationRequested();
        frame ??= page.MainFrame;
        var timeout = step.TimeoutMilliseconds ?? 30000;
        Task operation = step.Kind switch
        {
            WebRunnerStepKind.ScrollIntoView => frame.Locator(step.Selector!).ScrollIntoViewIfNeededAsync(
                new LocatorScrollIntoViewIfNeededOptions { Timeout = timeout }),
            WebRunnerStepKind.Clear => frame.Locator(step.Selector!).FillAsync("",
                new LocatorFillOptions { Timeout = timeout }),
            WebRunnerStepKind.Keyboard => frame.Locator(step.Selector!).PressAsync(step.Value!,
                new LocatorPressOptions { Timeout = timeout }),
            WebRunnerStepKind.Hover => frame.Locator(step.Selector!).HoverAsync(
                new LocatorHoverOptions { Timeout = timeout }),
            WebRunnerStepKind.DoubleClick => frame.Locator(step.Selector!).DblClickAsync(
                new LocatorDblClickOptions { Timeout = timeout }),
            WebRunnerStepKind.WaitForSelector => frame.WaitForSelectorAsync(step.Selector!,
                new FrameWaitForSelectorOptions
                {
                    State = step.WaitState switch
                    {
                        "attached" => WaitForSelectorState.Attached,
                        "detached" => WaitForSelectorState.Detached,
                        "hidden" => WaitForSelectorState.Hidden,
                        _ => WaitForSelectorState.Visible
                    },
                    Timeout = timeout
                }),
            WebRunnerStepKind.WaitForLoadState => page.WaitForLoadStateAsync(
                step.WaitState == "load" ? LoadState.Load : LoadState.DOMContentLoaded,
                new PageWaitForLoadStateOptions { Timeout = timeout }),
            _ => throw new InvalidOperationException()
        };
        await operation.WaitAsync(cancellationToken);
        return true;
    }
}
