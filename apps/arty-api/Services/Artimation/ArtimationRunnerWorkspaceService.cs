using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed record ArtimationWorkspaceRunnerItem(Guid RunnerInstanceId,string RunnerType,string ScopeType,bool IsEnabled,
    bool WorkloadEnrolled,string ApplicationVersion,int ProtocolVersion,int MaxConcurrentJobs,DateTime LastHeartbeatAtUtc,
    Guid ConcurrencyToken);
public sealed class ArtimationRunnerWorkspaceService(ArtyDbContext db)
{
    public async Task<ArtimationWorkspacePage<ArtimationWorkspaceRunnerItem>> ListAsync(Guid target,ActiveSecurityContext current,
        int skip=0,int take=25,string? runnerType=null,bool? enabled=null,CancellationToken ct=default)
    {
        ArtimationRunnerEnrollmentService.RequireAdministrator(current,target);
        if(skip is <0 or >1000000||take is <1 or >100||runnerType is {Length:>64})throw new ArtimationRunnerWorkloadException(400,"artimation.runner.workspace.query_invalid","Runner inventory query is invalid.");
        var runners=db.ArtimationRunnerRegistrations.AsNoTracking().Where(x=>x.ScopeOrganizationId==target&&
            (x.ScopeType=="Organization"||x.ScopeType=="Provider"));
        if(!string.IsNullOrWhiteSpace(runnerType))runners=runners.Where(x=>x.RunnerType==runnerType);
        if(enabled.HasValue)runners=runners.Where(x=>x.IsEnabled==enabled);var total=await runners.CountAsync(ct);
        var items=await runners.OrderBy(x=>x.RunnerType).ThenBy(x=>x.RunnerInstanceId).Skip(skip).Take(take).Select(x=>
            new ArtimationWorkspaceRunnerItem(x.RunnerInstanceId,x.RunnerType,x.ScopeType,x.IsEnabled,
                db.ArtimationRunnerWorkloadBindings.Any(b=>b.RunnerRegistrationId==x.Id&&b.IsEnabled),x.ApplicationVersion,x.ProtocolVersion,
                x.MaxConcurrentJobs,x.LastHeartbeatAtUtc,x.ConcurrencyToken)).ToArrayAsync(ct);
        return new(skip,take,total,items);
    }
}