using Arty.Artimation.WindowsRunner;

namespace Arty.Api.Tests.Artimation;

public sealed class WindowsRunnerPathPolicyTests
{
    [Fact]
    public void Child_path_is_authorized()
    {
        var policy =
            new WindowsRunnerPathPolicy();

        var root =
            Path.Combine(
                Path.GetTempPath(),
                "arty-runner-root");

        var child =
            Path.Combine(
                root,
                "evidence.txt");

        var roots =
            policy.NormalizeAllowedRoots(
                new[]
                {
                    root
                });

        var result =
            policy.ResolveAuthorizedPath(
                child,
                roots);

        Assert.Equal(
            Path.GetFullPath(child),
            result);
    }

    [Fact]
    public void Sibling_prefix_is_not_authorized()
    {
        var policy =
            new WindowsRunnerPathPolicy();

        var parent =
            Path.Combine(
                Path.GetTempPath(),
                "arty-runner-policy");

        var root =
            Path.Combine(
                parent,
                "allowed");

        var sibling =
            Path.Combine(
                parent,
                "allowed-other",
                "secret.txt");

        var roots =
            policy.NormalizeAllowedRoots(
                new[]
                {
                    root
                });

        Assert.Throws<
            WindowsRunnerPolicyException>(
                () =>
                    policy.ResolveAuthorizedPath(
                        sibling,
                        roots));
    }

    [Fact]
    public void Unc_path_is_denied()
    {
        var policy =
            new WindowsRunnerPathPolicy();

        Assert.Throws<
            WindowsRunnerPolicyException>(
                () =>
                    policy.NormalizeAllowedRoots(
                        new[]
                        {
                            @"\\server\share"
                        }));
    }

    [Fact]
    public void Alternate_data_stream_is_denied()
    {
        var policy =
            new WindowsRunnerPathPolicy();

        var root =
            Path.GetPathRoot(
                Path.GetTempPath())!;

        var roots =
            policy.NormalizeAllowedRoots(
                new[]
                {
                    root
                });

        Assert.Throws<
            WindowsRunnerPolicyException>(
                () =>
                    policy.ResolveAuthorizedPath(
                        Path.Combine(
                            root,
                            "file.txt:secret"),
                        roots));
    }
}