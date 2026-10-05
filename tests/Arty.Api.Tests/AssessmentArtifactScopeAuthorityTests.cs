using System.Reflection;
using Arty.Api.Endpoints;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
namespace Arty.Api.Tests;
public sealed class AssessmentArtifactScopeAuthorityTests
{
    [Theory]
    [InlineData("anonymous",401)][InlineData("foreign-target",404)][InlineData("foreign-assessment",404)][InlineData("external",403)][InlineData("direct",0)][InlineData("provider",0)]
    public async Task Scope_authority_rejects_cross_target_external_and_mismatched_assessment_context(string scenario,int expected)
    {
        var target=Guid.NewGuid();var assessment=Guid.NewGuid();var user=Guid.NewGuid();var actor=Guid.NewGuid();
        ActiveSecurityContext? current=scenario=="anonymous"?null:new(user,scenario=="foreign-target"?Guid.NewGuid():target,actor,
            scenario=="foreign-assessment"?Guid.NewGuid():assessment,scenario=="external"?AccessPath.ExternalGrant:scenario=="provider"?AccessPath.ProviderDelegated:AccessPath.DirectMember,null,null,new HashSet<string>());
        var method=typeof(ArtifactApplicabilityEndpoints).GetMethod("ResolveScopeActorAsync",BindingFlags.Static|BindingFlags.NonPublic)!;
        var task=(Task)method.Invoke(null,[target,assessment,new Security(current),CancellationToken.None])!;await task;
        var result=task.GetType().GetProperty("Result")!.GetValue(task)!;
        var failure=(IResult?)result.GetType().GetProperty("Failure")!.GetValue(result);
        var resolved=result.GetType().GetProperty("Actor")!.GetValue(result);
        if(expected==0){Assert.Null(failure);Assert.NotNull(resolved);Assert.Equal(actor,resolved.GetType().GetProperty("ActorOrganizationId")!.GetValue(resolved));}
        else{Assert.Null(resolved);if(expected==403)Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.ForbidHttpResult>(failure);else Assert.Equal(expected,Assert.IsAssignableFrom<IStatusCodeHttpResult>(failure).StatusCode);}
    }
    private sealed class Security(ActiveSecurityContext? current):ICurrentSecurityContext
    {
        public Task<ActiveSecurityContext?> GetCurrentAsync(CancellationToken cancellationToken=default)=>Task.FromResult(current);
    }
}