using Arty.Api.Services.Artimation;
namespace Arty.Api.Tests.Artimation;
public sealed class ArtimationRetainedReleaseTests
{
    [Theory]
    [InlineData("current",true)][InlineData("retained",true)][InlineData("unlisted",false)]
    [InlineData("parent",false)][InlineData("sibling",false)][InlineData("traversal",false)]
    [InlineData("unknown-type",false)][InlineData("relative",false)]
    public void Installed_package_requires_an_exact_operator_approved_root_and_workload(string cause,bool expected)
    {
        var root = Path.Combine(Path.GetTempPath(),"arty-approved-release"); var previous = Path.Combine(Path.GetTempPath(),"arty-retained-release");
        var options = new ArtimationInfrastructureOptions { ReleaseBundleDirectory = root, RetainedReleaseBundleDirectories = [previous] };
        var path = cause switch { "retained" => Path.Combine(previous,"Web"), "unlisted" => Path.Combine(Path.GetTempPath(),"arty-unlisted-release","Web"),
            "parent" => root, "sibling" => Path.Combine(root+"-other","Web"), "traversal" => Path.Combine(root,"..",Path.GetFileName(root),"Web"),
            "relative" => "relative/Web", _ => Path.Combine(root,"Web") };
        Assert.Equal(expected,ArtimationInfrastructureDeploymentService.IsApprovedInstalledBundle(options,path,cause=="unknown-type"?"Other":"Web"));
    }
    [Fact]
    public void Default_configuration_does_not_admit_a_retained_package()
    {
        Assert.Empty(new ArtimationInfrastructureOptions().RetainedReleaseBundleDirectories);
        Assert.False(ArtimationInfrastructureDeploymentService.IsApprovedInstalledBundle(new(),Path.Combine(Path.GetTempPath(),"Web"),"Web"));
    }
}