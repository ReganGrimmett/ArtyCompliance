using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationConnectionSourceAdmissionPostgreSqlTests
{
    private static async Task<ArtimationConnectionVersionDescriptor> PublishDirectoryAsync(Fixture f,Arty.Api.Data.Tenant.TenantDbContext db,CancellationToken ct)
    {
        var actor=new ArtimationActorContext(Guid.NewGuid(),f.Target,f.Target,"DirectMember",null,null);
        var connections=new ArtimationConnectionTenantServiceFactory(f.Authority);
        var connection=await connections.Create(db).CreateAsync(new(f.Target,"browser-directory",ArtimationMicrosoftDirectoryMetadata.ServiceType,actor),ct);
        var service=new ArtimationMicrosoftBrowserConnectionService(f.Authority,connections);
        var validation=await service.ValidateAsync(db,f.Target,connection.Id,actor,ct);
        return await service.PublishAsync(db,f.Target,connection.Id,connection.ConcurrencyToken,validation.Fingerprint,actor,ct);
    }
    [Theory]
    [InlineData("identity-provider")][InlineData("organization")][InlineData("connection")]
    public Task PostgreSql_interactive_directory_revocation_is_fenced_through_tenant_commit(string mutation)=>RunAsync(async(f,ct)=>
    {
        await using var db=f.OpenTenant();var version=await PublishDirectoryAsync(f,db,ct);
        var baseline=await db.ArtimationAuditEvents.CountAsync(ct);
        await using var lease=await f.Authority.AcquireAsync(db,f.Target,version.ConnectionId,version.ConnectionVersionId,version.Fingerprint,ct);
        Assert.True(lease.State.MicrosoftDirectory is not null);Assert.True(lease.OwnsTenantTransaction);
        await using var revoker=await f.OpenConnectionAsync(mutation=="connection",ct);await using var command=revoker.CreateCommand();command.CommandTimeout=30;
        command.CommandText=mutation switch{
            "identity-provider"=>"""UPDATE organization_identity_providers SET "IsEnabled"=FALSE WHERE "Id"=@id""",
            "organization"=>"""UPDATE organizations SET "IsActive"=FALSE WHERE "Id"=@id""",
            _=>"""UPDATE artimation_connections SET "Status"='Disabled' WHERE "Id"=@id"""};
        command.Parameters.AddWithValue("id",mutation=="identity-provider"?f.IdentityProviderId:mutation=="organization"?f.Target:version.ConnectionId);
        var revocation=command.ExecuteNonQueryAsync(ct);
        try
        {
            await f.WaitForBlockingAsync(revoker.ProcessID,ct);Assert.False(revocation.IsCompleted);
            db.ArtimationAuditEvents.Add(f.Audit("acceptance.directory.admitted"));await db.SaveChangesAsync(ct);
            await using(var outside=f.OpenTenant())Assert.Equal(baseline,await outside.ArtimationAuditEvents.CountAsync(ct));
            await lease.CommitAsync(ct);
            if(mutation!="connection"){await f.WaitForBlockingAsync(revoker.ProcessID,ct);Assert.False(revocation.IsCompleted);}
        }
        finally{await lease.DisposeAsync();await revocation;}
        await using var restarted=f.OpenTenant();Assert.Equal(baseline+1,await restarted.ArtimationAuditEvents.CountAsync(ct));
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>f.Authority.RequireAsync(restarted,f.Target,version.ConnectionId,version.ConnectionVersionId,version.Fingerprint,ct));
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>f.Authority.AcquireAsync(restarted,f.Target,version.ConnectionId,version.ConnectionVersionId,version.Fingerprint,ct));
        Assert.Equal(version.Fingerprint,(await restarted.ArtimationConnectionVersions.SingleAsync(x=>x.Id==version.ConnectionVersionId,ct)).Fingerprint);
    });
    [Fact]
    public Task PostgreSql_directory_uncommitted_runtime_writes_roll_back_without_rewriting_history()=>RunAsync(async(f,ct)=>
    {
        await using var db=f.OpenTenant();var version=await PublishDirectoryAsync(f,db,ct);var baseline=await db.ArtimationAuditEvents.CountAsync(ct);
        var original=await db.ArtimationConnections.AsNoTracking().SingleAsync(x=>x.Id==version.ConnectionId,ct);
        await using(var lease=await f.Authority.AcquireAsync(db,f.Target,version.ConnectionId,version.ConnectionVersionId,version.Fingerprint,ct))
        {
            var row=await db.ArtimationConnections.SingleAsync(x=>x.Id==version.ConnectionId,ct);row.ConcurrencyToken=Guid.NewGuid();
            db.ArtimationAuditEvents.Add(f.Audit("acceptance.directory.uncommitted"));await db.SaveChangesAsync(ct);
            await using var outside=f.OpenTenant();Assert.Equal(baseline,await outside.ArtimationAuditEvents.CountAsync(ct));
        }
        Assert.Null(db.Database.CurrentTransaction);Assert.Empty(db.ChangeTracker.Entries());
        await using var restarted=f.OpenTenant();Assert.Equal(baseline,await restarted.ArtimationAuditEvents.CountAsync(ct));
        Assert.Equal(original.ConcurrencyToken,(await restarted.ArtimationConnections.AsNoTracking().SingleAsync(x=>x.Id==version.ConnectionId,ct)).ConcurrencyToken);
        Assert.NotNull((await f.Authority.RequireAsync(restarted,f.Target,version.ConnectionId,version.ConnectionVersionId,version.Fingerprint,ct)).MicrosoftDirectory);
    });
    [Fact]
    public Task PostgreSql_directory_fence_preserves_an_existing_caller_transaction()=>RunAsync(async(f,ct)=>
    {
        await using var db=f.OpenTenant();var version=await PublishDirectoryAsync(f,db,ct);await using var caller=await db.Database.BeginTransactionAsync(ct);
        var state=await f.Authority.RequireAsync(db,f.Target,version.ConnectionId,version.ConnectionVersionId,version.Fingerprint,ct);
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>f.Authority.AcquireDirectoryAsync(db,f.Target,version.ConnectionId,state.MicrosoftDirectory,ct));
        Assert.Same(caller,db.Database.CurrentTransaction);await caller.RollbackAsync(ct);
    });
}