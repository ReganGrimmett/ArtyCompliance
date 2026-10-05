using System.Text.Json;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record ArtimationAutomationDraftItem(Guid Id,string Key,string SourceType,Guid? SourceOrganizationId,
    string Status,Guid ConcurrencyToken,int? CurrentPublishedVersionNumber,ArtifactDefinitionDraft? Draft);

// Workspace facade over the existing Artifact Definition lifecycle, not a second automation model.
public sealed class ArtimationAutomationWorkspaceService(TenantDbContext db,TenantDbContext? recipeOwnerDb=null)
{
    private static readonly JsonSerializerOptions JsonOptions=new(){PropertyNameCaseInsensitive=true};
    public static void RequireMutation(ActiveSecurityContext current,Guid target,string permission)
    {
        ArtimationWorkspaceAuthority.Require(current,target,permission);
        if(current.AssessmentId.HasValue||!current.HasPermission(ArtifactDefinitionPermissions.Manage))throw new UnauthorizedAccessException();
        if(permission==P.Automation.Publish&&!current.HasPermission(ArtifactDefinitionPermissions.Publish))throw new UnauthorizedAccessException();
    }
    private IQueryable<ArtifactDefinition> Owned(Guid target,ActiveSecurityContext current)=>db.ArtifactDefinitions.Where(x=>
        (x.SourceType=="Customer"&&x.SourceOrganizationId==target&&current.ActorOrganizationId==target&&current.AccessPath==AccessPath.DirectMember)||
        (x.SourceType=="Provider"&&x.SourceOrganizationId==current.ActorOrganizationId&&current.ActorOrganizationId!=target&&current.AccessPath==AccessPath.ProviderDelegated));
    public async Task<ArtimationWorkspacePage<ArtimationAutomationDraftItem>> DraftsAsync(Guid target,ActiveSecurityContext current,
        int skip=0,int take=25,string? query=null,CancellationToken ct=default)
    {
        RequireMutation(current,target,P.Automation.Edit);
        if(skip is <0 or >1000000||take is <1 or >100||query is {Length:>256})throw Invalid();
        var roots=Owned(target,current).AsNoTracking().Where(x=>x.DraftDefinitionJson!=null&&x.Status!="Retired");
        if(db.Database.IsNpgsql())roots=roots.Where(x=>
            EF.Functions.JsonContains(x.DraftDefinitionJson!,"{\"collectionMethod\":\"Automatic\"}")||
            EF.Functions.JsonContains(x.DraftDefinitionJson!,"{\"collectionMethod\":\"Artimation\"}"));
        else roots=roots.Where(x=>x.DraftDefinitionJson!.Contains("\"collectionMethod\":\"Automatic\"")||
            x.DraftDefinitionJson!.Contains("\"collectionMethod\":\"Artimation\""));
        query=query?.Trim().ToLowerInvariant();if(!string.IsNullOrEmpty(query))roots=roots.Where(x=>x.Key.ToLower().Contains(query));
        // Existing canonical draft serialization permits server-side filtering before bounded paging.
        var total=await roots.CountAsync(ct);
        var candidates=await roots.OrderBy(x=>x.Key).ThenBy(x=>x.Id).Skip(skip).Take(take).ToArrayAsync(ct);
        var items=candidates.Select(Item).ToArray();
        return new(skip,take,total,items);
    }
    public async Task<ArtimationAutomationDraftItem> GetDraftAsync(Guid target,Guid id,ActiveSecurityContext current,CancellationToken ct=default)
    {
        RequireMutation(current,target,P.Automation.Edit);
        var root=await Owned(target,current).AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new ArtimationNotFoundException("Owned automation was not found.");
        var item=Item(root);if(item.Draft?.CollectionMethod is not ("Automatic" or "Artimation"))throw new ArtimationNotFoundException("Automation draft was not found.");return item;
    }
    public async Task<ArtifactDefinitionRegistryState> CreateAsync(Guid target,string key,string sourceType,ArtifactDefinitionDraft draft,
        ActiveSecurityContext current,CancellationToken ct=default)
    {
        RequireMutation(current,target,P.Automation.Edit);
        var owner=sourceType switch{"Customer" when current.ActorOrganizationId==target&&current.AccessPath==AccessPath.DirectMember=>target,
            "Provider" when current.ActorOrganizationId!=target&&current.AccessPath==AccessPath.ProviderDelegated=>current.ActorOrganizationId!.Value,
            _=>throw new UnauthorizedAccessException()};
        await ValidateBindingAsync(owner,sourceType,draft,ct);
        await using var transaction=db.Database.IsRelational()?await db.Database.BeginTransactionAsync(ct):null;
        var lifecycle=new ArtifactDefinitionTenantService(db);
        var root=await lifecycle.CreateAsync(new(target,key,sourceType,owner,Actor(current)),ct);
        var result=await lifecycle.SaveDraftAsync(new(root.Id,root.ConcurrencyToken,draft,Actor(current)),ct);
        if(transaction is not null)await transaction.CommitAsync(ct);return result;
    }
    public async Task<ArtifactDefinitionRegistryState> SaveAsync(Guid target,Guid id,Guid token,ArtifactDefinitionDraft draft,
        ActiveSecurityContext current,CancellationToken ct=default)
    {
        RequireMutation(current,target,P.Automation.Edit);var root=await RootAsync(target,id,current,ct);
        await ValidateBindingAsync(root.SourceOrganizationId!.Value,root.SourceType,draft,ct);
        return await new ArtifactDefinitionTenantService(db).SaveDraftAsync(new(id,token,draft,Actor(current)),ct);
    }
    public async Task<ArtifactDefinitionPublicationResult> PublishAsync(Guid target,Guid id,Guid token,ActiveSecurityContext current,CancellationToken ct=default)
    {
        RequireMutation(current,target,P.Automation.Publish);var root=await RootAsync(target,id,current,ct);
        var draft=Item(root).Draft??throw Invalid();await ValidateBindingAsync(root.SourceOrganizationId!.Value,root.SourceType,draft,ct);
        return await new ArtifactDefinitionTenantService(db).PublishAsync(new(id,token,Actor(current),target),ct);
    }
    public async Task<ArtifactDefinitionRegistryState> RetireAsync(Guid target,Guid id,Guid token,ActiveSecurityContext current,CancellationToken ct=default)
    {
        RequireMutation(current,target,P.Automation.Deactivate);var root=await RootAsync(target,id,current,ct);
        if(!IsAutomation(Item(root).Draft)&&!await db.ArtifactDefinitionVersions.AnyAsync(x=>x.ArtifactDefinitionId==id&&
            (x.CollectionMethod=="Automatic"||x.CollectionMethod=="Artimation")&&x.ArtimationVersionId.HasValue,ct))throw Invalid();
        return await new ArtifactDefinitionTenantService(db).RetireAsync(new(id,token,Actor(current)),ct);
    }
    private Task<ArtifactDefinition> RootAsync(Guid target,Guid id,ActiveSecurityContext current,CancellationToken ct)=>
        FindAsync(Owned(target,current),id,ct);
    private static async Task<ArtifactDefinition> FindAsync(IQueryable<ArtifactDefinition> query,Guid id,CancellationToken ct)=>
        await query.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new ArtimationNotFoundException("Owned automation was not found.");
    private async Task ValidateBindingAsync(Guid owner,string sourceType,ArtifactDefinitionDraft draft,CancellationToken ct)
    {
        if(!IsAutomation(draft))throw Invalid();
        var validation=ArtifactDefinitionValidator.Validate(draft);if(!validation.IsValid)throw new ArtifactDefinitionOperationValidationException(validation.Errors);
        var source=sourceType=="Customer"?db:recipeOwnerDb??throw Invalid();
        var recipeType=sourceType=="Customer"?"Organization":"Provider";
        var version=await source.ArtimationVersions.AsNoTracking().Include(x=>x.Definition).SingleOrDefaultAsync(x=>
            x.Id==draft.ArtimationVersionId&&x.ArtimationDefinitionId==draft.ArtimationDefinitionId&&
            x.Definition.OwnerOrganizationId==owner&&x.Definition.SourceType==recipeType&&(x.Definition.Status=="Published"||x.Definition.Status=="Draft")&&x.VersionNumber>0&&x.Definition.CurrentPublishedVersionNumber>=x.VersionNumber,ct);
        if(version is null||string.IsNullOrWhiteSpace(version.ExecutablePlanJson)||string.IsNullOrWhiteSpace(version.ExecutablePlanFingerprint))throw Invalid();
    }
    private static bool IsAutomation(ArtifactDefinitionDraft? draft)=>draft is not null&&
        draft.CollectionMethod is "Automatic" or "Artimation"&&draft.ArtimationDefinitionId.HasValue&&draft.ArtimationDefinitionId!=Guid.Empty&&
        draft.ArtimationVersionId.HasValue&&draft.ArtimationVersionId!=Guid.Empty;
    private static ArtimationAutomationDraftItem Item(ArtifactDefinition root)=>new(root.Id,root.Key,root.SourceType,root.SourceOrganizationId,
        root.Status,root.ConcurrencyToken,root.CurrentPublishedVersionNumber,
        root.DraftDefinitionJson is null?null:JsonSerializer.Deserialize<ArtifactDefinitionDraft>(root.DraftDefinitionJson,JsonOptions));
    private static DefinitionActorContext Actor(ActiveSecurityContext current)=>new(current.UserId,current.ActorOrganizationId,
        current.AccessPath.ToString(),null,current.AccessGrantId);
    private static ArtimationPolicyException Invalid()=>new("artimation.automation.binding_invalid","Automation requires a valid exact published Recipe owned by its authoritative source.");
}