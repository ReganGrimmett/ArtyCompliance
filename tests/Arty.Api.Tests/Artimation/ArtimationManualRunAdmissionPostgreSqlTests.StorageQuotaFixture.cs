using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Authority;
using Arty.Api.Data.Deployment;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authority;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Deployment;
using Arty.Application.ProviderOperations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    // Genuine migrated tenant + the existing mapped source/runner/human central tables
    // and four exact mapped registration/authority/storage tables. Deterministic backend calls
    // prove contract ordering; they do not prove a deployed storage provider.
    private static async Task RunStorageQuotaAsync(Func<StorageQuotaSetup,CancellationToken,Task> test)
    {
        if (!Required) return;
        using var setupDeadline = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        await using var source = await Fixture.CreateAsync(setupDeadline.Token);
        await using var setup = await StorageQuotaSetup.CreateAsync(source,setupDeadline.Token);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        await test(setup,deadline.Token);
    }
    private sealed class StorageQuotaSetup : IAsyncDisposable
    {
        internal Fixture Source { get; }
        internal RunnerOperationHarness Runner { get; }
        private ArtimationConnectionControlPlaneScope Control { get; }
        internal Artifact Artifact { get; private set; } = null!;
        internal ArtifactUploadLimits Limits { get; private set; } = ArtifactUploadLimits.Default with
            { MaxFileBytes=100, TenantQuotaBytes=100, MaxBatchBytes=100, PartSizeBytes=10 };
        internal StorageQuotaBackendStore Provider { get; } = new();
        internal Guid StorageId { get; private set; }
        internal string StorageHash { get; private set; } = string.Empty;
        internal DefinitionActorContext Actor => new(Source.UserId,Source.ActorOrganizationId,"ProviderDelegated","Consultant",Source.AccessGrantId);
        private StorageQuotaSetup(Fixture source,RunnerOperationHarness runner,ArtimationConnectionControlPlaneScope control) { Source=source; Runner=runner; Control=control; }
        internal static async Task<StorageQuotaSetup> CreateAsync(Fixture source,CancellationToken ct,string bindingKind=OrganizationStorageBindingKinds.Hosted,long tenantQuotaBytes=100)
        {
            var runner = await RunnerOperationHarness.CreateAsync(source,source.CaptureRunnerType == ArtimationRunnerTypes.Web,false,null,ct);
            StorageQuotaSetup? setup=null;
            try
            {
                setup=new StorageQuotaSetup(source,runner,await source.ControlPlanes.OpenAsync(ct));
                setup.Limits=setup.Limits with{TenantQuotaBytes=tenantQuotaBytes};
                if(source.CaptureRunnerType == ArtimationRunnerTypes.Web) setup.Limits=setup.Limits with{MaxFileBytes=tenantQuotaBytes,MaxBatchBytes=tenantQuotaBytes,PartSizeBytes=16384};
                await setup.SeedStorageAsync(ct,bindingKind);
                setup.Artifact = await setup.AddArtifactAsync(ct);
                return setup;
            }
            catch { if(setup is not null) await setup.DisposeAsync(); else await runner.DisposeAsync(); throw; }
        }
        internal TenantDbContext Open(IInterceptor? interceptor=null) => Source.OpenTenant(interceptor);
        internal async Task<Artifact> AddArtifactAsync(CancellationToken ct)
        {
            await using var db=Open();
            var artifact=new Artifact { OwnerOrganizationId=Source.Target,OwnershipKind="Organization",Name="Synthetic quota evidence",Status=ArtifactLifecycleStates.Pending };
            db.Artifacts.Add(artifact); await db.SaveChangesAsync(ct); return artifact;
        }
        internal StartArtifactUploadCommand Command(long bytes=10,Guid? operation=null,Guid? artifact=null) =>
            new(Source.Target,null,artifact??Artifact.Id,operation??Guid.NewGuid(),null,"evidence.pdf","application/pdf",bytes,new string('a',64),Actor);
        internal ArtifactStorageQuotaTenantService Quota(ArtifactUploadLimits? limits=null) =>
            new(limits??Limits,new PostgresArtifactStorageAdmissionBudgetFenceProvider());
        internal ArtifactStorageAdmissionScopeFactory Scopes() => new(Source.Authority);
        internal IArtifactObjectStorageBindingSessionFactory Bindings(TenantDbContext db) => new CanonicalQuotaStorageSessions(this,db);
        internal ArtifactUploadTenantService Service(TenantDbContext db,ArtifactUploadLimits? limits=null) =>
            new(db,Bindings(db),Scopes(),Quota(limits),limits??Limits);
        internal async Task<ArtimationRunnerLeaseOperationScope> OpenOperationAsync(CancellationToken ct,IInterceptor? interceptor=null)
        {
            var operations=new ArtimationRunnerLeaseOperationAuthority(new(Control.Db,new(Control.Db)),Source.ControlPlanes,interceptor is null?Runner.RuntimeScopes:new RunnerOperationTenants(Source,interceptor));
            return await operations.OpenAsync(Runner.Request,Source.Target,Runner.Lease.JobId,Runner.Lease.AttemptId,Runner.Envelope,true,ct);
        }
        internal async Task<ArtimationInvocationOutputAdmission> AdmitStageDeclarationAsync(long bytes,CancellationToken ct)
        {
            await Runner.Service.StartAsync(Runner.Request,Source.Target,Runner.Lease.JobId,Runner.Lease.AttemptId,Runner.Envelope,ct);
            var next=await Runner.Service.AdmitNextAsync(Runner.Request,Source.Target,Runner.Lease.JobId,Runner.Lease.AttemptId,Runner.Envelope,ct);
            var action=Assert.Single(next.Actions);
            await using var db=Open();
            var job=await db.ArtimationJobs.AsNoTracking().SingleAsync(value=>value.Id==Runner.Lease.JobId,ct);
            var binding=await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(value=>value.Id==job.ExecutionBindingId,ct);
            var attempt=await db.ArtimationJobAttempts.AsNoTracking().SingleAsync(value=>value.Id==Runner.Lease.AttemptId,ct);
            var invocation=await db.ArtimationActionInvocations.AsNoTracking().SingleAsync(value=>value.Id==action.Request.InvocationId,ct);
            var admitted=ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow);
            // The output declaration remains a trusted test observation; actual live
            // output-policy derivation and binary journal gates are separate acceptance.
            return new(1,Guid.NewGuid(),Guid.NewGuid(),Source.Target,binding.Id,binding.ExecutionId,job.Id,attempt.Id,
                attempt.RunnerInstanceId,attempt.WorkloadBindingId!.Value,attempt.WorkloadIdentityFingerprint!,
                ArtimationInvocationOutputRules.LeaseFingerprint(Runner.Lease),attempt.RunnerApplicationVersion,attempt.RunnerBuildSha256,
                invocation.Id,invocation.ConcurrencyToken,invocation.InvocationKey,invocation.FramePath,invocation.NodeId,
                invocation.ActionType,invocation.ActionVersion,binding.BindingFingerprint,invocation.PlanFingerprint,invocation.InputFingerprint,
                StorageId,StorageHash,Limits.PartSizeBytes,checked((int)((bytes + Limits.PartSizeBytes - 1) / Limits.PartSizeBytes)),new("system-info",ArtimationEvidenceOutputKinds.Structured,"system-info.json","application/json",
                    bytes,new string('a',64),true,admitted,"{}"),admitted,ArtimationInvocationOutputRules.Microseconds(attempt.LeaseExpiresAtUtc));
        }
        private async Task SeedStorageAsync(CancellationToken ct,string bindingKind)
        {
            await using var central=await Source.ControlPlanes.OpenAsync(ct); var db=central.Db;
            var model=db.GetService<IDesignTimeModel>().Model;
            var names=new HashSet<string>(new[] { typeof(TenantDatabase),typeof(OrganizationDataInstance),typeof(OrganizationAuthorityState),typeof(OrganizationStorageBinding) }
                .Select(type=>model.FindEntityType(type)!.GetTableName()!),StringComparer.Ordinal);
            var operations=db.GetService<IMigrationsModelDiffer>().GetDifferences(null,model.GetRelationalModel())
                .Where(value=>value is CreateTableOperation table&&names.Contains(table.Name)||value is CreateIndexOperation index&&names.Contains(index.Table)).ToArray();
            foreach(var command in db.GetService<IMigrationsSqlGenerator>().Generate(operations,model))
                await db.Database.ExecuteSqlRawAsync(command.CommandText,ct);
            var now=ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow);
            var instance=new OrganizationDataInstance { OrganizationId=Source.Target,RegistrationIdempotencyKey=Guid.NewGuid(),
                HostingModel=OrganizationDataHostingModels.Hosted,Purpose=OrganizationDataInstancePurposes.Working,
                LifecycleState=OrganizationDataInstanceLifecycleStates.Ready,ServerHost="synthetic-canonical.invalid",
                DatabaseName="synthetic-quota-existing",StorageBindingKey="quota-original",RegisteredAccessPath="DirectMember",CreatedAtUtc=now };
            var binding=new OrganizationStorageBinding { OrganizationId=Source.Target,RegistrationIdempotencyKey=Guid.NewGuid(),ValidationIdempotencyKey=Guid.NewGuid(),
                BindingKey=instance.StorageBindingKey,BindingKind=bindingKind,ProviderKind=ArtifactStorageProviderKinds.RemoteAdapter,
                AdapterBaseUri="https://storage.synthetic.invalid/",AllowedObjectHostsJson="[\"objects.synthetic.invalid\"]",
                RootPrefix="organizations/"+Source.Target.ToString("N"),State=OrganizationStorageBindingStates.Validated,
                CreatedByUserId=Source.UserId,ActorOrganizationId=Source.ActorOrganizationId,AccessPath="ProviderDelegated",CreatedAtUtc=now,ValidatedAtUtc=now };
            db.AddRange(instance,binding,new OrganizationAuthorityState { OrganizationId=Source.Target,CurrentInstanceId=instance.Id,
                Status=OrganizationAuthorityStatuses.Stable,EstablishedAtUtc=now,UpdatedAtUtc=now });
            await db.SaveChangesAsync(ct); db.ChangeTracker.Clear();
            await using var tenant=Open(); var pinned=await Bindings(tenant).OpenCurrentAsync(Source.Target,ct);
            StorageId=pinned.BindingId; StorageHash=pinned.BindingFingerprint;
            Assert.Equal(binding.Id,StorageId); Assert.Equal(ArtimationFingerprint.ComputeObject(OrganizationStorageBindingResolver.Map(binding)),StorageHash);
        }
        internal async Task<string> SnapshotAsync(CancellationToken ct)
        {
            await using var db=Open(); return ArtimationFingerprint.ComputeObject(new
            {
                Sessions=await db.ArtifactUploadSessions.AsNoTracking().OrderBy(v=>v.Id).ToArrayAsync(ct),
                Reservations=await db.ArtifactStorageAdmissionReservations.AsNoTracking().OrderBy(v=>v.Id).ToArrayAsync(ct),
                Settlements=await db.ArtifactStorageAdmissionSettlements.AsNoTracking().OrderBy(v=>v.Id).ToArrayAsync(ct),
                Stages=await db.ArtimationInvocationOutputStages.AsNoTracking().OrderBy(v=>v.Id).ToArrayAsync(ct),
                Versions=await db.ArtifactVersions.AsNoTracking().OrderBy(v=>v.Id).ToArrayAsync(ct),
                Files=await db.ArtifactFiles.AsNoTracking().OrderBy(v=>v.Id).ToArrayAsync(ct),
                Events=await db.ArtifactLifecycleEvents.AsNoTracking().OrderBy(v=>v.Id).ToArrayAsync(ct)
            });
        }
        public async ValueTask DisposeAsync() { try { await Control.DisposeAsync(); } finally { await Runner.DisposeAsync(); } }
    }
    private sealed class CanonicalQuotaStorageSessions(StorageQuotaSetup setup,TenantDbContext tenant) : IArtifactObjectStorageBindingSessionFactory
    {
        // Every resolver has an independent central context; concurrent operations
        // never issue EF queries through one shared mutable DbContext.
        public async Task<ArtifactObjectStorageBindingSession> OpenCurrentAsync(Guid target,CancellationToken ct=default)
        {
            await using var central=await setup.Source.ControlPlanes.OpenAsync(ct);
            var factory=new ArtifactObjectStorageBindingSessionFactory(new(central.Db,new(central.Db)),[new StorageQuotaBackend(setup,tenant)]);
            return await factory.OpenCurrentAsync(target,ct);
        }
        public async Task<ArtifactObjectStorageBindingSession> OpenRegisteredAsync(Guid target,Guid id,string hash,CancellationToken ct=default)
        {
            await using var central=await setup.Source.ControlPlanes.OpenAsync(ct);
            var factory=new ArtifactObjectStorageBindingSessionFactory(new(central.Db,new(central.Db)),[new StorageQuotaBackend(setup,tenant)]);
            return await factory.OpenRegisteredAsync(target,id,hash,ct);
        }
    }
    private sealed class StorageQuotaBackendStore
    {
        internal System.Collections.Concurrent.ConcurrentDictionary<Guid,ArtifactObjectStorageSessionRequest> Sessions { get; }=new();
        internal System.Collections.Concurrent.ConcurrentDictionary<Guid,bool> Aborted { get; }=new();
        internal int BeginCalls,CompleteCalls,AbortCalls,DeleteCalls,HistoricalDownloadCalls;
        internal bool AllowHistoricalDownload;
        internal bool FailBegin,FailComplete,FailDelete;
        internal bool VerifyStoredBytes;
        internal System.Collections.Concurrent.ConcurrentDictionary<(Guid Owner,int Part),byte[]> StoredParts { get; }=new();
        internal Func<Task>? BeforeBegin,BeforeComplete,BeforeDelete;
    }
    private sealed class StorageQuotaBackend(StorageQuotaSetup setup,TenantDbContext tenant) : IArtifactObjectStorageBackend
    {
        public string ProviderKind=>ArtifactStorageProviderKinds.RemoteAdapter;
        private void RequireIo(ResolvedOrganizationStorageBinding binding,Guid target)
        {
            Assert.Equal(setup.Source.Target,target); Assert.Equal(target,binding.OrganizationId);
            Assert.Equal(setup.StorageId,binding.Id); Assert.Null(tenant.Database.CurrentTransaction); Assert.False(tenant.ChangeTracker.HasChanges());
        }
        public Task ValidateBindingAsync(ResolvedOrganizationStorageBinding binding,CancellationToken ct=default)=>throw new InvalidOperationException("Trusted prior registration is already validated.");
        public async Task<ArtifactObjectStorageSession> BeginAsync(ResolvedOrganizationStorageBinding binding,ArtifactObjectStorageSessionRequest request,CancellationToken ct=default)
        {
            RequireIo(binding,request.OrganizationId); Interlocked.Increment(ref setup.Provider.BeginCalls);
            var old=setup.Provider.Sessions.GetOrAdd(request.UploadSessionId,request); Assert.Equal(old,request);
            if(setup.Provider.BeforeBegin is not null) await setup.Provider.BeforeBegin();
            ct.ThrowIfCancellationRequested(); if(setup.Provider.FailBegin) throw Unavailable();
            return new("synthetic-provider-"+request.UploadSessionId.ToString("N"));
        }
        public Task<ArtifactObjectStoragePartDestination> AuthorizePartAsync(ResolvedOrganizationStorageBinding binding,ArtifactObjectStoragePartRequest request,CancellationToken ct=default)
        {
            RequireIo(binding,request.OrganizationId); ct.ThrowIfCancellationRequested();
            return Task.FromResult(new ArtifactObjectStoragePartDestination("https://objects.synthetic.invalid/part?owner="+request.UploadSessionId.ToString("D")+"&part="+request.PartNumber,request.MaximumExpiresAtUtc is { } deadline ? new[] { deadline, DateTime.UtcNow.AddMinutes(1) }.Min() : DateTime.UtcNow.AddMinutes(1),new Dictionary<string,string>()));
        }
        public async Task<ArtifactStoredObjectInfo> CompleteAsync(ResolvedOrganizationStorageBinding binding,ArtifactObjectStorageCompletionRequest request,CancellationToken ct=default)
        {
            RequireIo(binding,request.OrganizationId); Interlocked.Increment(ref setup.Provider.CompleteCalls);
            var original=setup.Provider.Sessions[request.UploadSessionId];
            Assert.Equal(original.OrganizationId,request.OrganizationId); Assert.Equal(original.UploadSessionId,request.UploadSessionId);
            Assert.Equal("synthetic-provider-"+original.UploadSessionId.ToString("N"),request.ProviderSessionId);
            Assert.Equal(original.StorageObjectKey,request.StorageObjectKey); Assert.Equal(original.PartCount,request.Parts.Count);
            Assert.Equal(original.ExpectedBytes,request.Parts.Sum(part=>part.Bytes));
            if(setup.Provider.BeforeComplete is not null) await setup.Provider.BeforeComplete();
            ct.ThrowIfCancellationRequested(); if(setup.Provider.FailComplete||setup.Provider.Aborted.ContainsKey(request.UploadSessionId)) throw Unavailable();
            if(setup.Provider.VerifyStoredBytes)
            {
                var bytes=request.Parts.OrderBy(value=>value.PartNumber).SelectMany(value=>setup.Provider.StoredParts[(request.UploadSessionId,value.PartNumber)]).ToArray();
                Assert.Equal(original.ExpectedBytes,bytes.LongLength);
                Assert.Equal(original.ExpectedSha256,Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant());
                foreach(var part in request.Parts)
                {
                    var data=setup.Provider.StoredParts[(request.UploadSessionId,part.PartNumber)];
                    Assert.Equal(part.Bytes,data.LongLength); Assert.Equal(part.Sha256,Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(data)).ToLowerInvariant());
                }
            }
            return new(request.StorageObjectKey,original.ExpectedBytes,original.ExpectedSha256){ObjectVersion="synthetic-object-version"};
        }
        public Task AbortAsync(ResolvedOrganizationStorageBinding binding,Guid target,Guid owner,string provider,string key,CancellationToken ct=default)
        {
            RequireIo(binding,target); ct.ThrowIfCancellationRequested(); Interlocked.Increment(ref setup.Provider.AbortCalls);
            var original=setup.Provider.Sessions[owner];
            Assert.Equal(original.OrganizationId,target); Assert.Equal(original.UploadSessionId,owner);
            Assert.Equal("synthetic-provider-"+original.UploadSessionId.ToString("N"),provider); Assert.Equal(original.StorageObjectKey,key);
            setup.Provider.Aborted[owner]=true; return Task.CompletedTask;
        }
        public async Task<ArtifactObjectStorageDeleteResult> DeleteAsync(ResolvedOrganizationStorageBinding binding,ArtifactObjectStorageDeleteRequest request,CancellationToken ct=default)
        {
            RequireIo(binding,request.OrganizationId); Interlocked.Increment(ref setup.Provider.DeleteCalls);
            var original=Assert.Single(setup.Provider.Sessions.Values.Where(value=>value.OrganizationId==request.OrganizationId&&value.StorageObjectKey==request.StorageObjectKey));
            Assert.Equal(original.OrganizationId,request.OrganizationId); Assert.Equal(original.StorageObjectKey,request.StorageObjectKey);
            Assert.Equal(original.ExpectedBytes,request.ExpectedBytes); Assert.Equal(original.ExpectedSha256,request.ExpectedSha256);
            Assert.True(setup.Provider.Aborted.TryGetValue(original.UploadSessionId,out var aborted)&&aborted);
            if(setup.Provider.BeforeDelete is not null) await setup.Provider.BeforeDelete();
            ct.ThrowIfCancellationRequested(); if(setup.Provider.FailDelete) throw Unavailable();
            return new(request.StorageObjectKey,true);
        }
        public Task<ArtifactObjectStorageDownloadAuthorization> AuthorizeDownloadAsync(ResolvedOrganizationStorageBinding binding,ArtifactObjectStorageDownloadRequest request,CancellationToken ct=default)
        {
            if(!setup.Provider.AllowHistoricalDownload) throw new InvalidOperationException("No download is authorized by quota acceptance.");
            RequireIo(binding,request.OrganizationId);ct.ThrowIfCancellationRequested();
            var original=Assert.Single(setup.Provider.Sessions.Values,value=>value.StorageObjectKey==request.StorageObjectKey);
            Assert.Equal(original.ExpectedBytes,request.ExpectedBytes);Assert.Equal(original.ExpectedSha256,request.ExpectedSha256);
            Interlocked.Increment(ref setup.Provider.HistoricalDownloadCalls);
            return Task.FromResult(new ArtifactObjectStorageDownloadAuthorization("https://objects.synthetic.invalid/historical",DateTime.UtcNow.AddMinutes(1),new Dictionary<string,string>()));
        }
        private static ArtifactObjectStorageUnavailableException Unavailable()=>new("Synthetic storage provider contract unavailable.");
    }
}