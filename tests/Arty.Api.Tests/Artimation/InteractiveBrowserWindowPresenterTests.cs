using Arty.Artimation.WebRunner;

namespace Arty.Api.Tests.Artimation;

public sealed class InteractiveBrowserWindowPresenterTests
{
    [Fact]
    public void SelectCandidate_uses_only_visible_titled_descendant_windows()
    {
        var selected = InteractiveBrowserWindowPresenter.SelectCandidate(
            [
                new(10, 100, true, false, "Unrelated browser"),
                new(11, 200, false, false, "Hidden runner window"),
                new(12, 200, true, true, "Secure runner window"),
                new(13, 201, true, false, "")
            ],
            new HashSet<uint> { 200, 201 });

        Assert.NotNull(selected);
        Assert.Equal((nint)12, selected.Handle);
    }

    [Fact]
    public void SelectCandidate_prefers_a_restored_window()
    {
        var selected = InteractiveBrowserWindowPresenter.SelectCandidate(
            [
                new(20, 300, true, true, "Minimized secure window"),
                new(21, 301, true, false, "Visible secure window")
            ],
            new HashSet<uint> { 300, 301 });

        Assert.NotNull(selected);
        Assert.Equal((nint)21, selected.Handle);
    }

    [Fact]
    public void SelectCandidate_returns_null_without_a_visible_descendant()
    {
        Assert.Null(InteractiveBrowserWindowPresenter.SelectCandidate(
            [new(30, 400, false, false, "Hidden")],
            new HashSet<uint> { 400 }));
    }
}
