using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using System.Text.Json;
using Arty.Api.Data.Deployment;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Deployment;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_refresh_preserves_original_versions_packages_and_registered_Hosted_or_BYOS_storage(bool byos) =>
        RunLiveOutputAsync(async(f,action,staging,ct)=>
        {
            await CompleteCapturedJobAsync(f,action,staging,ct);
            await using var provider=f.Open();var original=await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target,f.StorageId,f.StorageHash,ct);
            var consumer=new ArtimationInvocationEvidenceMaterializationService(f.Source.RuntimeTenants,
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes,TimeProvider.System),f.Scopes(),f.Quota(),original.Storage);
            var first=(await consumer.MaterializeAsync(f.Source.Target,f.Runner.Lease.JobId,ct))!;
            var firstPrimary=first.Outputs.Single(x=>x.IsPrimary);
            Guid packageId;string frozenVersions;string frozenPackage;
            await using(var db=f.Open())
            {
                frozenVersions=await EvidenceVersionSnapshotAsync(db,first.Outputs.Select(x=>x.ArtifactVersionId!.Value).ToArray(),ct);
                var version=await db.ArtifactVersions.AsNoTracking().Include(x=>x.Files).SingleAsync(x=>x.Id==firstPrimary.ArtifactVersionId,ct);
                // A prior finalized preparation snapshot is persisted using the canonical
                // entities. This tests exact historical retention, not package publication policy.
                var package=new ArtifactEvidencePackage{AssessmentId=first.AssessmentId!.Value,TargetOrganizationId=f.Source.Target,
                    Name="Historical collection snapshot",VersionNumber=1,CreatedByUserId=f.Source.UserId,ActorOrganizationId=f.Source.ActorOrganizationId,
                    AccessPath="ProviderDelegated",Designation="Consultant",AccessGrantId=f.Source.AccessGrantId};
                db.ArtifactEvidencePackages.Add(package);db.SaveChanges();packageId=package.Id;
                db.ArtifactEvidencePackageBindings.Add(new(){ArtifactEvidencePackageId=package.Id,AssessmentId=first.AssessmentId!.Value,
                    ArtifactId=version.ArtifactId,ArtifactVersionId=version.Id,ArtifactOwnerOrganizationId=f.Source.Target,
                    ArtifactDefinitionId=f.Source.ArtifactId,ArtifactDefinitionVersionId=f.Source.ArtifactVersionId,
                    ArtifactNameSnapshot="Historical collection",ArtifactVersionNumberSnapshot=version.VersionNumber,Sha256HashSnapshot=version.Sha256Hash,
                    StorageObjectKeySnapshot=version.StorageObjectKey,ObjectVersionSnapshot=version.ObjectVersion,FileNameSnapshot=version.FileName,
                    ContentTypeSnapshot=version.ContentType,FileSizeBytesSnapshot=version.FileSizeBytes,
                    FilesSnapshotJson=JsonSerializer.Serialize(version.Files.Select(x=>new{x.Id,x.Ordinal,x.FileName,x.StorageObjectKey,x.ObjectVersion,x.FileSizeBytes,x.Sha256Hash})),
                    CollectionMethodSnapshot=ArtifactCollectionMethods.Automatic,SourceTypeSnapshot="Artimation"});
                await db.SaveChangesAsync(ct);
                await FinalizePackageWithConcurrentMutationAsync(f,package.Id,ct);
                var primaryLink=await db.AssessmentArtifactAssociations.SingleAsync(x=>x.ArtifactId==version.ArtifactId,ct);
                primaryLink.ArtifactVersionId=version.Id;
                var secondaryLink=await db.AssessmentArtifactAssociations.SingleAsync(x=>x.ArtifactId!=version.ArtifactId,ct);secondaryLink.IsActive=false;
                await db.SaveChangesAsync(ct);frozenPackage=await PackageSnapshotAsync(db,packageId,ct);
            }
            await f.Runner.AdmitRefreshAsync("captured-history-refresh",ct);
            await f.Runner.Service.StartAsync(f.Runner.Request,f.Source.Target,f.Runner.Lease.JobId,f.Runner.Lease.AttemptId,f.Runner.Envelope,ct);
            var next=await f.Runner.Service.AdmitNextAsync(f.Runner.Request,f.Source.Target,f.Runner.Lease.JobId,f.Runner.Lease.AttemptId,f.Runner.Envelope,ct);
            await CompleteCapturedJobAsync(f,Assert.Single(next.Actions),staging,ct);
            var refreshed=(await consumer.MaterializeAsync(f.Source.Target,f.Runner.Lease.JobId,ct))!;
            Assert.Equal(2,refreshed.CollectionVersionNumber);Assert.Equal(2,refreshed.CompletedOutputCount);
            foreach(var output in refreshed.Outputs)
            {
                var prior=first.Outputs.Single(x=>x.OutputKey==output.OutputKey);
                Assert.Equal(prior.ArtifactId,output.ArtifactId);Assert.NotEqual(prior.ArtifactVersionId,output.ArtifactVersionId);
            }
            await consumer.MaterializeAsync(f.Source.Target,f.Runner.Lease.JobId,ct);
            await using(var db=f.Open())
            {
                Assert.Equal(frozenVersions,await EvidenceVersionSnapshotAsync(db,first.Outputs.Select(x=>x.ArtifactVersionId!.Value).ToArray(),ct));
                Assert.Equal(frozenPackage,await PackageSnapshotAsync(db,packageId,ct));
                Assert.Equal(4,await db.ArtifactVersions.CountAsync(ct));Assert.Equal(4,await db.ArtifactFiles.CountAsync(ct));
                Assert.All(await db.Artifacts.Where(x=>x.AssessmentId==first.AssessmentId).ToArrayAsync(ct),x=>Assert.Contains(x.CurrentVersionId,refreshed.Outputs.Select(o=>o.ArtifactVersionId)));
                Assert.All(await db.ArtifactVersions.Where(x=>refreshed.Outputs.Select(o=>o.ArtifactVersionId).Contains(x.Id)).ToArrayAsync(ct),x=>Assert.Equal(2,x.VersionNumber));
                var links=await db.AssessmentArtifactAssociations.ToArrayAsync(ct);
                Assert.Equal(firstPrimary.ArtifactVersionId,links.Single(x=>x.ArtifactId==firstPrimary.ArtifactId).ArtifactVersionId);
                Assert.False(links.Single(x=>x.ArtifactId!=firstPrimary.ArtifactId).IsActive);
                var pinned=await db.ArtifactEvidencePackageBindings.SingleAsync(ct);pinned.ArtifactVersionId=refreshed.Outputs.Single(x=>x.IsPrimary).ArtifactVersionId!.Value;
                await Assert.ThrowsAsync<InvalidOperationException>(()=>db.SaveChangesAsync(ct));
            }
            await using(var db=f.Open())
            {
                var package=await db.ArtifactEvidencePackages.SingleAsync(ct);package.State=ArtifactEvidencePackageStates.Draft;
                await Assert.ThrowsAsync<InvalidOperationException>(()=>db.SaveChangesAsync(ct));
            }
            Guid replacement;
            await using(var central=await f.Source.ControlPlanes.OpenAsync(ct))
            {
                var old=await central.Db.OrganizationStorageBindings.SingleAsync(x=>x.Id==f.StorageId,ct);
                var storage=new OrganizationStorageBinding{OrganizationId=f.Source.Target,RegistrationIdempotencyKey=Guid.NewGuid(),ValidationIdempotencyKey=Guid.NewGuid(),
                    BindingKey="history-replacement",BindingKind=byos?OrganizationStorageBindingKinds.Hosted:OrganizationStorageBindingKinds.BringYourOwn,
                    ProviderKind=old.ProviderKind,AdapterBaseUri="https://replacement.synthetic.invalid/",AllowedObjectHostsJson=old.AllowedObjectHostsJson,
                    RootPrefix="organizations/"+f.Source.Target.ToString("N")+"/replacement",State=OrganizationStorageBindingStates.Validated,
                    CreatedByUserId=f.Source.UserId,AccessPath="ProviderDelegated",CreatedAtUtc=DateTime.UtcNow,ValidatedAtUtc=DateTime.UtcNow};
                central.Db.OrganizationStorageBindings.Add(storage);
                var instance=await central.Db.OrganizationDataInstances.SingleAsync(ct);instance.StorageBindingKey=storage.BindingKey;
                var grant=await central.Db.ThirdPartyAccessGrants.SingleAsync(x=>x.Id==f.Source.AccessGrantId,ct);grant.IsActive=false;grant.RevokedAtUtc=DateTime.UtcNow;
                await central.Db.SaveChangesAsync(ct);replacement=storage.Id;
            }
            f.Provider.AllowHistoricalDownload=true;
            await using(var db=f.Open())
            {
                Assert.Equal(replacement,(await f.Bindings(db).OpenCurrentAsync(f.Source.Target,ct)).BindingId);
                var version=await db.ArtifactVersions.AsNoTracking().SingleAsync(x=>x.Id==firstPrimary.ArtifactVersionId,ct);
                var historical=await ArtifactEvidenceStorageRegistration.ResolveAsync(db,f.Source.Target,version,original.Storage,f.Bindings(db),ct);
                await historical.AuthorizeDownloadAsync(new(f.Source.Target,version.StorageObjectKey,version.FileName,version.ContentType,version.FileSizeBytes,version.Sha256Hash,TimeSpan.FromMinutes(1)),ct);
                Assert.Equal(1,f.Provider.HistoricalDownloadCalls);
                await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>ArtifactEvidenceStorageRegistration.ResolveAsync(db,Guid.NewGuid(),version,original.Storage,f.Bindings(db),ct));
            }
            await using(var central=await f.Source.ControlPlanes.OpenAsync(ct))
            {var old=await central.Db.OrganizationStorageBindings.SingleAsync(x=>x.Id==f.StorageId,ct);old.AdapterBaseUri="https://changed.synthetic.invalid/";await central.Db.SaveChangesAsync(ct);}
            await using(var db=f.Open())
            {
                var version=await db.ArtifactVersions.AsNoTracking().SingleAsync(x=>x.Id==firstPrimary.ArtifactVersionId,ct);
                await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>ArtifactEvidenceStorageRegistration.ResolveAsync(db,f.Source.Target,version,original.Storage,f.Bindings(db),ct));
                Assert.Equal(frozenPackage,await PackageSnapshotAsync(db,packageId,ct));
            }
            Assert.Equal(1,f.Provider.HistoricalDownloadCalls);Assert.Equal(4,f.Provider.CompleteCalls);Assert.Equal(0,f.Provider.AbortCalls+f.Provider.DeleteCalls);
        },multiple:true,assessment:true,operationTimeoutSeconds:240,byos:byos,tenantQuotaBytes:128);

    private static async Task FinalizePackageWithConcurrentMutationAsync(StorageQuotaSetup f,Guid packageId,CancellationToken ct)
    {
        var commitGate=new PackageFinalizationSavedGate();
        await using var finalizer=f.Open(commitGate);
        var package=await finalizer.ArtifactEvidencePackages.SingleAsync(x=>x.Id==packageId,ct);
        package.State=ArtifactEvidencePackageStates.Finalized;package.FinalizedAtUtc=DateTime.UtcNow;package.FinalizedByUserId=f.Source.UserId;
        var finalized=finalizer.SaveChangesAsync(ct);
        var lockGate=new PackageMutationLockWitness();await using var editor=f.Open(lockGate);
        Task<int>? mutation=null;InvalidOperationException? denied=null;
        try
        {
            await commitGate.Entered.WaitAsync(TimeSpan.FromSeconds(15),ct);
            var binding=await editor.ArtifactEvidencePackageBindings.SingleAsync(x=>x.ArtifactEvidencePackageId==packageId,ct);
            editor.ChangeTracker.AutoDetectChangesEnabled=false;
            binding.Sha256HashSnapshot=new string('b',64);mutation=editor.SaveChangesAsync(ct);
            await lockGate.Entered.WaitAsync(TimeSpan.FromSeconds(15),ct);
            await f.Source.WaitForBlockingAsync(((NpgsqlConnection)editor.Database.GetDbConnection()).ProcessID,ct);
            Assert.False(mutation.IsCompleted);
        }
        finally
        {
            commitGate.Release();await finalized;
            if(mutation is not null){try{await mutation;}catch(InvalidOperationException failure){denied=failure;}}
        }
        Assert.NotNull(denied);
    }
    private sealed class PackageFinalizationSavedGate:SaveChangesInterceptor
    {
        private readonly TaskCompletionSource<bool> entered=new(TaskCreationOptions.RunContinuationsAsynchronously),release=new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal Task Entered=>entered.Task;internal void Release()=>release.TrySetResult(true);
        public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData data,int result,CancellationToken ct=default)
        {entered.TrySetResult(true);await release.Task.WaitAsync(ct);return result;}
    }
    private sealed class PackageMutationLockWitness:DbCommandInterceptor
    {
        private readonly TaskCompletionSource<bool> entered=new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal Task Entered=>entered.Task;
        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command,CommandEventData data,InterceptionResult<int> result,CancellationToken ct=default)
        {
            var table=data.Context!.Model.FindEntityType(typeof(ArtifactEvidencePackage))!.GetTableName()!;
            if(command.CommandText.Contains("\""+table+"\"",StringComparison.Ordinal)&&command.CommandText.Contains("FOR UPDATE",StringComparison.Ordinal)) entered.TrySetResult(true);
            return ValueTask.FromResult(result);
        }
    }

    private static async Task<string> EvidenceVersionSnapshotAsync(Arty.Api.Data.Tenant.TenantDbContext db,Guid[] ids,CancellationToken ct) =>
        ArtimationFingerprint.ComputeObject(await db.ArtifactVersions.AsNoTracking().Where(x=>ids.Contains(x.Id)).OrderBy(x=>x.Id)
            .Select(x=>new{x.Id,x.ArtifactId,x.VersionNumber,x.FileName,x.ContentType,x.FileSizeBytes,x.Sha256Hash,x.StorageObjectKey,x.ObjectVersion,
                x.StorageState,x.LifecycleState,x.EvidenceObservedAtUtc,x.ProvenanceJson,x.CreatedAtUtc,x.CreatedBy}).ToArrayAsync(ct));
    private static async Task<string> PackageSnapshotAsync(Arty.Api.Data.Tenant.TenantDbContext db,Guid id,CancellationToken ct) =>
        ArtimationFingerprint.ComputeObject(new{Package=await db.ArtifactEvidencePackages.AsNoTracking().SingleAsync(x=>x.Id==id,ct),
            Bindings=await db.ArtifactEvidencePackageBindings.AsNoTracking().Where(x=>x.ArtifactEvidencePackageId==id).OrderBy(x=>x.Id).ToArrayAsync(ct)});

    private sealed partial class RunnerOperationHarness
    {
        internal async Task AdmitRefreshAsync(string key,CancellationToken ct)
        {
            await using var tenant=_fixture.OpenTenant();
            var admitted=await _fixture.Service().AdmitManualAsync(tenant,_fixture.Target,_fixture.Command(key),_fixture.Current,ct);
            tenant.ChangeTracker.Clear();var principal=ArtimationRunnerPrincipalValidator.FromRequest(Request)!;
            var pin=await WorkloadPinAsync(_fixture,_central.Db,principal,ct);
            var dispatcher=new ArtimationDispatcherTenantService(new(_central.Db),new(_central.Db),_fixture.Authority);
            var claimed=await dispatcher.ClaimNextForWorkloadAsync(tenant,_fixture.Target,pin,ct);
            Assert.NotNull(claimed);Assert.Equal(admitted.Job.Id,claimed!.JobId);
            Lease=new(claimed.JobId,claimed.AttemptId,Lease.RunnerInstanceId,claimed.LeaseToken);
            Envelope=Envelope with{LeaseToken=claimed.LeaseToken};
        }
    }
}
