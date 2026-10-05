using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationInfrastructureDeploymentTests
{
    [Theory][InlineData("missing")][InlineData("target")][InlineData("actor")][InlineData("grant")][InlineData("assessment")][InlineData("delegated")][InlineData("runner")][InlineData("view")]
    public async Task Runner_release_readiness_rejects_untrusted_authority_without_filesystem_side_effects(string change)
    {
        await using var f=new Fixture();f.Security.Current=change switch {
            "missing"=>null,"target"=>f.Current with{TargetOrganizationId=Guid.NewGuid()},"actor"=>f.Current with{ActorOrganizationId=Guid.NewGuid()},
            "grant"=>f.Current with{AccessGrantId=Guid.NewGuid()},"assessment"=>f.Current with{AssessmentId=Guid.NewGuid()},"delegated"=>f.Current with{AccessPath=AccessPath.ProviderDelegated},
            "runner"=>f.Current with{Permissions=new HashSet<string>{ArtyPermissions.Deployment.View}},_=>f.Current with{Permissions=new HashSet<string>{ArtyPermissions.Artimation.Runner.Admin}}};
        Assert.Equal(403,(await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>f.Service.PlanRunnerReleaseAsync(f.Target,Guid.NewGuid(),"Web",default))).StatusCode);
        Assert.False(Directory.Exists(f.StateDirectory));Assert.Empty(await f.Db.SecurityAuditEvents.ToArrayAsync());
    }
    [Fact]
    public async Task Runner_release_without_management_permission_is_denied_before_review_or_host_access()
    {
        await using var f=new Fixture();f.Security.Current=f.Current with{Permissions=new HashSet<string>{ArtyPermissions.Artimation.Runner.Admin,ArtyPermissions.Deployment.View}};
        Assert.Equal(403,(await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>f.Service.UpdateRunnerReleaseAsync(f.Target,Guid.NewGuid(),"Web",new string('a',64),default))).StatusCode);
        Assert.False(Directory.Exists(f.StateDirectory));
    }
}