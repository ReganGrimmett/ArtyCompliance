using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record ArtimationTargetCoverageItem(Guid RequirementId,Guid AssessmentId,Guid ArtifactDefinitionId,
    Guid ArtifactDefinitionVersionId,string Name,string RequirementStatus,Guid? ArtifactId,Guid? ArtifactVersionId,string? StorageState);

public sealed partial class ArtimationTargetWorkspaceService
{
    public async Task<ArtimationWorkspacePage<ArtimationTargetCoverageItem>> CoverageAsync(Guid target,ActiveSecurityContext current,
        int skip=0,int take=25,string? query=null,CancellationToken ct=default)
    {
        RequireAutomation(current,target);
        ArtimationWorkspaceAuthority.Require(current,target,P.Evidence.View);
        if(!current.HasPermission(ArtyPermissions.Assessment.View))throw new UnauthorizedAccessException();
        RequirePage(skip,take);query=query?.Trim().ToLowerInvariant();if(query is {Length:>256})throw Invalid();
        var versions=BaseAutomationVersions(target);
        var requirements=db.AssessmentArtifactRequirements.AsNoTracking().Where(r=>versions.Any(v=>
            v.ArtifactDefinitionId==r.ArtifactDefinitionId&&v.Id==r.ArtifactDefinitionVersionId));
        if(current.AssessmentId.HasValue)requirements=requirements.Where(r=>r.AssessmentId==current.AssessmentId);
        if(query is {Length:>0})requirements=requirements.Where(r=>r.Name.ToLower().Contains(query));
        var total=await requirements.CountAsync(ct);
        var selected=await requirements.OrderBy(r=>r.Name).ThenBy(r=>r.Id).Skip(skip).Take(take).ToArrayAsync(ct);
        var rows=new List<ArtimationTargetCoverageItem>(selected.Length);
        foreach(var requirement in selected)
        {
            var artifact=await EvidenceArtifacts(target,current).SingleOrDefaultAsync(a=>a.Id==requirement.ArtifactId&&
                ((a.AssessmentId==requirement.AssessmentId&&!db.AssessmentArtifactAssociations.Any(x=>
                    x.AssessmentId==requirement.AssessmentId&&x.ArtifactId==a.Id))||db.AssessmentArtifactAssociations.Any(x=>
                    x.AssessmentId==requirement.AssessmentId&&x.ArtifactId==a.Id&&x.ArtifactOwnerOrganizationId==target&&x.IsActive)),ct);
            Guid? versionId=artifact?.CurrentVersionId;
            if(artifact is not null)
            {
                var association=await db.AssessmentArtifactAssociations.AsNoTracking().SingleOrDefaultAsync(x=>
                    x.AssessmentId==requirement.AssessmentId&&x.ArtifactId==artifact.Id&&x.ArtifactOwnerOrganizationId==target&&x.IsActive,ct);
                versionId=association?.ArtifactVersionId??artifact.CurrentVersionId;
            }
            var version=versionId.HasValue?await db.ArtifactVersions.AsNoTracking().SingleOrDefaultAsync(x=>
                x.Id==versionId&&x.ArtifactId==artifact!.Id,ct):null;
            if(versionId.HasValue&&version is null)throw Invalid();
            rows.Add(new(requirement.Id,requirement.AssessmentId,requirement.ArtifactDefinitionId,requirement.ArtifactDefinitionVersionId,
                requirement.Name,requirement.Status,artifact?.Id,version?.Id,version?.StorageState));
        }
        return new(skip,take,total,rows);
    }
}
