using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Services.Artimation;

/// <summary>Publishes a secret-free interactive profile from the Target's existing enabled Entra IdP.
/// No app registration, credential, IAM grant, or identity-provider mutation occurs.</summary>
public sealed class ArtimationMicrosoftBrowserConnectionService(IArtimationMicrosoftDirectoryAuthority authority,
    IArtimationConnectionTenantServiceFactory connections)
{
    public sealed record Validation(Guid TargetOrganizationId,Guid ConnectionId,string Fingerprint,bool ConfigurationValid,string ConnectivityStatus);
    public async Task<Validation> ValidateAsync(TenantDbContext db,Guid target,Guid id,ArtimationActorContext actor,CancellationToken ct=default)
    {
        ArtimationGovernanceRules.ValidateExecutionActor(actor,target);
        _=await connections.Create(db).GetAsync(target,id,actor,ct);
        await using var lease=await authority.AcquireDirectoryAsync(db,target,id,cancellationToken:ct);
        var draft=Draft(lease.Admission);
        return new(target,id,ArtimationFingerprint.ComputeConnection(ArtimationMicrosoftDirectoryMetadata.ServiceType,draft),true,"HumanAuthenticationRequired");
    }
    public async Task<ArtimationConnectionVersionDescriptor> PublishAsync(TenantDbContext db,Guid target,Guid id,Guid expectedToken,
        string validatedFingerprint,ArtimationActorContext actor,CancellationToken ct=default)
    {
        ArtimationGovernanceRules.ValidateExecutionActor(actor,target);
        if(db.ChangeTracker.HasChanges() || !ArtimationGovernanceRules.IsSha256(validatedFingerprint))throw Invalid();
        var service=connections.Create(db);var current=await service.GetAsync(target,id,actor,ct);
        if(current.ConcurrencyToken!=expectedToken)throw new ArtimationConcurrencyException("Connection changed before Microsoft browser publication.");
        await using var lease=await authority.AcquireDirectoryAsync(db,target,id,cancellationToken:ct);
        var locked=await db.ArtimationConnections.SingleAsync(x=>x.Id==id && x.TargetOrganizationId==target,ct);await db.Entry(locked).ReloadAsync(ct);
        current=await service.GetAsync(target,id,actor,ct);
        if(current.ConcurrencyToken!=expectedToken)throw new ArtimationConcurrencyException("Connection changed during Microsoft browser publication.");
        var draft=Draft(lease.Admission);
        if(ArtimationFingerprint.ComputeConnection(ArtimationMicrosoftDirectoryMetadata.ServiceType,draft)!=validatedFingerprint)throw Invalid();
        var version=await service.PublishVersionAsync(new(id,expectedToken,draft,actor),ct);
        db.ArtimationAuditEvents.Add(new ArtimationAuditEvent{EventType="artimation.connection.microsoft_directory_admitted",ConnectionId=id,
            ConnectionVersionId=version.ConnectionVersionId,UserId=actor.UserId,ActorOrganizationId=actor.ActorOrganizationId,TargetOrganizationId=target,
            AccessPath=actor.AccessPath,AccessGrantId=actor.AccessGrantId,Designation=actor.Designation,OccurredAtUtc=DateTime.UtcNow,
            MetadataJson=JsonSerializer.Serialize(new{lease.Admission.IdentityProviderId,lease.Admission.ProviderFingerprint,version.Fingerprint},new JsonSerializerOptions(JsonSerializerDefaults.Web))});
        await db.SaveChangesAsync(ct);await lease.CommitAsync(ct);return version;
    }
    public static ArtimationConnectionVersionDraft Draft(ArtimationMicrosoftDirectoryAdmission admission)
    {
        var draft=ArtimationGovernanceRules.NormalizeConnectionDraft(ArtimationMicrosoftDirectoryMetadata.ServiceType,
            new(admission.CloudEnvironment,ArtimationAuthenticationModes.Interactive,null,ArtimationMicrosoftDirectoryMetadata.HostsFor(admission.SchemaVersion),[],[],[],
                ArtimationMicrosoftDirectoryMetadata.Serialize(admission)));
        ArtimationMicrosoftDirectoryMetadata.RequireDraft(ArtimationMicrosoftDirectoryMetadata.ServiceType,draft,admission);return draft;
    }
    private static ArtimationPolicyException Invalid()=>new("artimation.connection.microsoft_directory.changed","Validate the current target directory profile again before publication.");
}