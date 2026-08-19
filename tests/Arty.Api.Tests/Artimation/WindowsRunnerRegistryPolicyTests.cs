using Arty.Artimation.WindowsRunner;

namespace Arty.Api.Tests.Artimation;

public sealed class WindowsRunnerRegistryPolicyTests
{
    [Fact]
    public void Hklm_alias_is_normalized()
    {
        var policy =
            new WindowsRunnerRegistryPolicy();

        Assert.Equal(
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft",
            policy.NormalizeRegistryPath(
                @"HKLM\SOFTWARE\Microsoft"));
    }

    [Fact]
    public void Registry_child_is_authorized()
    {
        var policy =
            new WindowsRunnerRegistryPolicy();

        var roots =
            policy.NormalizeAllowedRoots(
                new[]
                {
                    @"HKLM\SOFTWARE\Microsoft"
                });

        var result =
            policy.ResolveAuthorizedPath(
                @"HKLM\SOFTWARE\Microsoft\Windows",
                roots);

        Assert.Equal(
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows",
            result);
    }

    [Fact]
    public void Registry_sibling_prefix_is_denied()
    {
        var policy =
            new WindowsRunnerRegistryPolicy();

        var roots =
            policy.NormalizeAllowedRoots(
                new[]
                {
                    @"HKLM\SOFTWARE\Arty"
                });

        Assert.Throws<
            WindowsRunnerPolicyException>(
                () =>
                    policy.ResolveAuthorizedPath(
                        @"HKLM\SOFTWARE\ArtyOther",
                        roots));
    }

    [Fact]
    public void Unsupported_registry_hive_is_denied()
    {
        var policy =
            new WindowsRunnerRegistryPolicy();

        Assert.Throws<
            WindowsRunnerPolicyException>(
                () =>
                    policy.NormalizeRegistryPath(
                        @"HKCR\Example"));
    }
}