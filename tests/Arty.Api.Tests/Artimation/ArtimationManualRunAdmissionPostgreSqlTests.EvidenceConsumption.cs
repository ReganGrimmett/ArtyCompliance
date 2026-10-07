using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_successful_receipts_materialize_independent_versions_without_provider_IO_or_duplicate_charge(bool pastOriginalLease) =>
        RunLiveOutputAsync(async(f,action,staging,ct) =>
        {

            await using var provider = f.Open();
            var session = await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target,f.StorageId,f.StorageHash,ct);
            var clock = pastOriginalLease ? new EvidenceFutureClock() : TimeProvider.System;
            var consumer = new ArtimationInvocationEvidenceMaterializationService(f.Source.RuntimeTenants,
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes,clock),f.Scopes(),f.Quota(),session.Storage);
            await CompleteCapturedJobAsync(f,action,staging,ct,pastOriginalLease ? null : consumer);
            if (!pastOriginalLease)
            {
                await using var automatic = f.Open();
                Assert.Equal(2,await automatic.ArtifactVersions.CountAsync(ct));
            }
            var result = await consumer.MaterializeAsync(f.Source.Target,f.Runner.Lease.JobId,ct);
            Assert.NotNull(result); Assert.Equal(ArtimationEvidenceMaterializationStates.Quarantined,result!.State);
            Assert.Equal(2,result.OutputCount); Assert.Equal(2,result.CompletedOutputCount); Assert.Single(result.Mappings);
            Assert.All(result.Outputs,x=>Assert.NotNull(x.ArtifactVersionId)); Assert.Null(result.Outputs[0].UploadSessionId);
            var replay = await consumer.MaterializeAsync(f.Source.Target,f.Runner.Lease.JobId,ct);
            Assert.Equal(result.MaterializationId,replay!.MaterializationId);
            await using var db = f.Open();
            var versions = await db.ArtifactVersions.Include(x=>x.Files).OrderBy(x=>x.Id).ToArrayAsync(ct);
            Assert.Equal(2,versions.Length); Assert.Equal(2,await db.ArtifactMalwareScans.CountAsync(ct));
            Assert.All(versions,x=> { Assert.Equal(ArtifactStorageStates.Quarantined,x.StorageState);Assert.Single(x.Files);Assert.Equal(1,x.VersionNumber); });
            Assert.Equal(2,await db.ArtifactStorageAdmissionSettlements.CountAsync(ct));
            var reservations = await db.ArtifactStorageAdmissionReservations.ToArrayAsync(ct);
            Assert.All(reservations,x=>Assert.Equal(ArtifactStorageQuotaReservationStates.Materialized,x.State));
            Assert.Equal(reservations.Sum(x=>x.ExpectedBytes),versions.Sum(x=>x.Files.Sum(file=>file.FileSizeBytes)));
            Assert.Equal(2,await db.AssessmentArtifactAssociations.CountAsync(ct));
            Assert.Equal(2,await db.AssessmentObjectiveArtifactAssociations.CountAsync(ct));
            Assert.All(await db.Artifacts.Where(x=>x.AssessmentId==f.Source.EvidenceAssessmentId).ToArrayAsync(ct),x=>Assert.Equal(f.Source.Target,x.OwnerOrganizationId));
            var requirement = await db.AssessmentArtifactRequirements.SingleAsync(ct);
            Assert.Equal(result.Outputs.Single(x=>x.IsPrimary).ArtifactId,requirement.ArtifactId);
            Assert.Equal(2,f.Provider.CompleteCalls);Assert.Equal(0,f.Provider.AbortCalls+f.Provider.DeleteCalls);Assert.Empty(await db.ArtifactUploadSessions.ToArrayAsync(ct));
        },multiple:true,assessment:true);

    [Fact]
    public Task PostgreSql_administrator_immediate_release_allocates_official_evidence_to_the_assessment() =>
        RunLiveOutputAsync(async (f, action, staging, ct) =>
        {
            await using (var settings = f.Open())
            {
                settings.Set<ArtifactEvidenceGovernanceSettings>().Add(new()
                {
                    Id = ArtifactEvidenceGovernanceSettings.SingletonId,
                    RequireArtifactQaApproval = false,
                    HoldArtimationEvidenceForSecurityClearance = false,
                    DefaultRetentionDays = 30,
                    UpdatedByUserId = f.Source.UserId,
                    UpdatedAtUtc = DateTime.UtcNow,
                    ConcurrencyToken = Guid.NewGuid()
                });
                await settings.SaveChangesAsync(ct);
            }

            await using var provider = f.Open();
            var session = await f.Bindings(provider).OpenRegisteredAsync(
                f.Source.Target, f.StorageId, f.StorageHash, ct);
            var consumer = new ArtimationInvocationEvidenceMaterializationService(
                f.Source.RuntimeTenants,
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes, TimeProvider.System),
                f.Scopes(), f.Quota(), session.Storage);

            await CompleteCapturedJobAsync(f, action, staging, ct, consumer);
            var result = await consumer.MaterializeAsync(f.Source.Target, f.Runner.Lease.JobId, ct);

            Assert.NotNull(result);
            var output = Assert.Single(result!.Outputs);
            Assert.NotNull(output.ArtifactVersionId);
            Assert.Equal(f.Source.EvidenceAssessmentId, result.AssessmentId);

            await using var db = f.Open();
            var version = await db.ArtifactVersions.Include(value => value.Files)
                .SingleAsync(value => value.Id == output.ArtifactVersionId, ct);
            Assert.Equal(ArtifactStorageStates.Released, version.StorageState);
            Assert.All(version.Files, file => Assert.Equal(ArtifactStorageStates.Released, file.StorageState));

            var scan = await db.ArtifactMalwareScans.SingleAsync(
                value => value.ArtifactVersionId == version.Id, ct);
            Assert.Equal(ArtifactMalwareScanStates.Pending, scan.Status);
            Assert.False(scan.ReleaseGateRequired);

            var requirement = await db.AssessmentArtifactRequirements.SingleAsync(ct);
            Assert.Equal(version.ArtifactId, requirement.ArtifactId);
            Assert.Equal(AssessmentArtifactRequirementStatuses.Pending, requirement.Status);
            Assert.Contains(await db.AssessmentArtifactAssociations.ToArrayAsync(ct),
                association => association.AssessmentId == f.Source.EvidenceAssessmentId &&
                    association.ArtifactId == version.ArtifactId &&
                    association.IsActive &&
                    association.RelationshipType == "AssessmentEvidence");
            Assert.Contains(await db.Set<ArtifactEvidenceRetentionPolicy>().ToArrayAsync(ct),
                retention => retention.ArtifactVersionId == version.Id &&
                    retention.AssessmentId == f.Source.EvidenceAssessmentId);
            Assert.Contains(await db.ArtifactStorageStateTransitions.ToArrayAsync(ct),
                transition => transition.ArtifactVersionId == version.Id &&
                    transition.FromState == ArtifactStorageStates.Quarantined &&
                    transition.ToState == ArtifactStorageStates.Released &&
                    transition.ReasonCode == "artimation_admin_immediate_release");
            var current = ArtifactPublicationContext(f.Source) with { Permissions = ArtifactPublicationContext(f.Source).Permissions
                .Concat(new[] { ArtyPermissions.Artimation.Runs.View, ArtyPermissions.Artimation.Evidence.View }).ToHashSet() };
            var observed = await new ArtimationOperationalWorkspaceService(db)
                .RunStateAsync(f.Source.Target, f.Runner.Lease.JobId, current, ct: ct);
            Assert.Equal(ArtifactStorageStates.Released, observed.Summary.EvidenceState);
        }, assessment: true);
    [Fact]
    public Task PostgreSql_consumer_recovers_second_output_failure_without_repeating_first_version_or_storage_completion() =>
        RunLiveOutputAsync(async(f,action,staging,ct) =>
        {
            await CompleteCapturedJobAsync(f,action,staging,ct);
            await using var provider = f.Open();var session = await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target,f.StorageId,f.StorageHash,ct);
            var gate = new FailSecondEvidenceVersion();
            var consumer = new ArtimationInvocationEvidenceMaterializationService(new RunnerOperationTenants(f.Source,gate),
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes,TimeProvider.System),f.Scopes(),f.Quota(),session.Storage);
            await Assert.ThrowsAsync<InvalidOperationException>(()=>consumer.MaterializeAsync(f.Source.Target,f.Runner.Lease.JobId,ct));
            await using(var db=f.Open())
            {
                Assert.Equal(1,await db.ArtifactVersions.CountAsync(ct));
                Assert.Equal(1,await db.ArtifactStorageAdmissionReservations.CountAsync(x=>x.State==ArtifactStorageQuotaReservationStates.Materialized,ct));
                Assert.Equal(1,await db.ArtifactStorageAdmissionReservations.CountAsync(x=>x.State==ArtifactStorageQuotaReservationStates.Reserved,ct));
            }
            Assert.Equal(0,await consumer.SweepTargetAsync(f.Source.Target,1,90,ct));
            var resumed = await consumer.MaterializeAsync(f.Source.Target,f.Runner.Lease.JobId,ct);
            Assert.Equal(2,resumed!.CompletedOutputCount);
            await using(var db=f.Open()){Assert.Equal(2,await db.ArtifactVersions.CountAsync(ct));Assert.Equal(2,await db.ArtifactMalwareScans.CountAsync(ct));}
            Assert.Equal(2,f.Provider.CompleteCalls);
        },multiple:true,assessment:true);

    [Fact]
    public Task PostgreSql_consumer_denies_revoked_original_grant_and_wrong_Target_without_materializing_or_releasing_charge() =>
        RunLiveOutputAsync(async(f,action,staging,ct) =>
        {
            await CompleteCapturedJobAsync(f,action,staging,ct);
            await using var provider=f.Open();var session=await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target,f.StorageId,f.StorageHash,ct);
            var consumer=new ArtimationInvocationEvidenceMaterializationService(f.Source.RuntimeTenants,
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes,TimeProvider.System),f.Scopes(),f.Quota(),session.Storage);
            await Assert.ThrowsAnyAsync<Exception>(()=>consumer.MaterializeAsync(Guid.NewGuid(),f.Runner.Lease.JobId,ct));
            await using(var central=await f.Source.ControlPlanes.OpenAsync(ct))
            {
                var grant=await central.Db.ThirdPartyAccessGrants.SingleAsync(x=>x.Id==f.Source.AccessGrantId,ct);
                grant.IsActive=false;grant.RevokedAtUtc=DateTime.UtcNow;await central.Db.SaveChangesAsync(ct);
            }
            await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(()=>consumer.MaterializeAsync(f.Source.Target,f.Runner.Lease.JobId,ct));
            await using var db=f.Open();Assert.Empty(await db.ArtifactVersions.ToArrayAsync(ct));Assert.Empty(await db.ArtimationEvidenceMaterializations.ToArrayAsync(ct));
            Assert.All(await db.ArtifactStorageAdmissionReservations.ToArrayAsync(ct),x=>Assert.Equal(ArtifactStorageQuotaReservationStates.Reserved,x.State));
            Assert.Equal(2,f.Provider.CompleteCalls);Assert.Equal(0,f.Provider.AbortCalls+f.Provider.DeleteCalls);
        },multiple:true,assessment:true);

    [Fact]
    public Task PostgreSql_consumer_rolls_back_version_and_quota_conversion_when_original_grant_expires_after_Save() =>
        RunLiveOutputAsync(async(f,action,staging,ct) =>
        {
            await CompleteCapturedJobAsync(f,action,staging,ct);
            await using(var central=await f.Source.ControlPlanes.OpenAsync(ct))
            {
                var grant=await central.Db.ThirdPartyAccessGrants.SingleAsync(x=>x.Id==f.Source.AccessGrantId,ct);
                grant.ExpiresAtUtc=DateTime.UtcNow.AddMinutes(2);await central.Db.SaveChangesAsync(ct);
            }
            await using var provider=f.Open();var session=await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target,f.StorageId,f.StorageHash,ct);
            var clock=new EvidenceMutableClock();var gate=new ExpireEvidenceGrantAfterSave(clock);
            var consumer=new ArtimationInvocationEvidenceMaterializationService(new RunnerOperationTenants(f.Source,gate),
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes,clock),f.Scopes(),f.Quota(),session.Storage);
            await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(()=>consumer.MaterializeAsync(f.Source.Target,f.Runner.Lease.JobId,ct));
            Assert.True(gate.Expired);
            await using var db=f.Open();Assert.Empty(await db.ArtifactVersions.ToArrayAsync(ct));Assert.Empty(await db.ArtifactFiles.ToArrayAsync(ct));
            Assert.Empty(await db.ArtifactStorageAdmissionSettlements.ToArrayAsync(ct));
            Assert.Empty(await db.AssessmentArtifactAssociations.ToArrayAsync(ct));
            Assert.All(await db.ArtifactStorageAdmissionReservations.ToArrayAsync(ct),x=>Assert.Equal(ArtifactStorageQuotaReservationStates.Reserved,x.State));
            Assert.Equal(2,f.Provider.CompleteCalls);
        },multiple:true,assessment:true);

    [Fact]
    public Task PostgreSql_consumer_cannot_convert_receipts_before_original_job_success() =>
        RunLiveOutputAsync(async(f,action,staging,ct) =>
        {
            f.Provider.VerifyStoredBytes=true;using var transport=NativeOutputTransport(f,action,staging,"none");
            var staged=await transport.StageOutputsAsync(NativeOutputLease(f,action),action.Request,NativeCapturedResult(f,action,true),ct);
            await f.Runner.Service.CompleteInvocationAsync(f.Runner.Request,f.Source.Target,f.Runner.Lease.JobId,f.Runner.Lease.AttemptId,f.Runner.Envelope,staged,ct);
            await using var provider=f.Open();var session=await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target,f.StorageId,f.StorageHash,ct);
            var consumer=new ArtimationInvocationEvidenceMaterializationService(f.Source.RuntimeTenants,
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes,TimeProvider.System),f.Scopes(),f.Quota(),session.Storage);
            var denied=await Assert.ThrowsAsync<ArtimationEvidenceTenantException>(()=>consumer.MaterializeAsync(f.Source.Target,f.Runner.Lease.JobId,ct));
            Assert.Equal("artimation.evidence.success_authority.invalid",denied.Code);
            await using var db=f.Open();Assert.Empty(await db.ArtifactVersions.ToArrayAsync(ct));
            Assert.All(await db.ArtifactStorageAdmissionReservations.ToArrayAsync(ct),x=>Assert.Equal(ArtifactStorageQuotaReservationStates.Reserved,x.State));
        },multiple:true,assessment:true);

    private sealed class EvidenceMutableClock : TimeProvider
    {internal DateTimeOffset Now=DateTimeOffset.UtcNow;public override DateTimeOffset GetUtcNow()=>Now;}
    private sealed class ExpireEvidenceGrantAfterSave(EvidenceMutableClock clock) : SaveChangesInterceptor
    {
        internal bool Expired;
        public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData data,int result,CancellationToken ct=default)
        {
            if(!Expired&&data.Context!.ChangeTracker.Entries<ArtifactVersion>().Any()) {Expired=true;clock.Now+=TimeSpan.FromDays(1);}
            return ValueTask.FromResult(result);
        }
    }
    private static async Task CompleteCapturedJobAsync(StorageQuotaSetup f,ArtimationAdmittedAction action,ArtimationInvocationOutputService staging,CancellationToken ct,ArtimationInvocationEvidenceMaterializationService? consumer=null)
    {
        f.Provider.VerifyStoredBytes=true;
        using var transport=NativeOutputTransport(f,action,staging,"none");
        var result=await transport.StageOutputsAsync(NativeOutputLease(f,action),action.Request,NativeCapturedResult(f,action,true),ct);
        await f.Runner.Service.CompleteInvocationAsync(f.Runner.Request,f.Source.Target,f.Runner.Lease.JobId,f.Runner.Lease.AttemptId,f.Runner.Envelope,result,ct);
        await (consumer is null ? f.Runner.Service : f.Runner.WithEvidence(consumer)).CompleteAsync(f.Runner.Request,f.Source.Target,f.Runner.Lease.JobId,f.Runner.Lease.AttemptId,f.Runner.Envelope,ct);
    }
    private static async Task SeedCaptureAssessmentAsync(Fixture f,CancellationToken ct)
    {
        var assessment=await SeedOccurrenceAssessmentAsync(f,ct);f.EvidenceAssessmentId=assessment;
        await using var db=f.OpenTenant();var requirement=await db.AssessmentArtifactRequirements.SingleAsync(x=>x.AssessmentId==assessment,ct);
        var framework=new FrameworkDefinition{Code="EVIDENCE-FIXTURE",Name="Evidence acceptance framework",Layer="Organization",OriginOrganizationId=f.Target,CreatedByUserId=f.UserId};
        var frameworkVersion=new FrameworkVersion{FrameworkId=framework.Id,Framework=framework,VersionLabel="1",Revision="1",CreatedByUserId=f.UserId};
        var sourceNode=new FrameworkNode{FrameworkVersionId=frameworkVersion.Id,FrameworkVersion=frameworkVersion,Key="evidence-objective",
            CanonicalType="Objective",DisplayType="Objective",Title="Collected evidence objective",Code="EVID-1"};
        db.AddRange(framework,frameworkVersion,sourceNode);
        var node=new AssessmentFrameworkNode{AssessmentId=assessment,FrameworkVersionId=frameworkVersion.Id,FrameworkNodeId=sourceNode.Id,LogicalNodeId=sourceNode.LogicalNodeId,
            NodeKey="evidence-objective",CanonicalType="Objective",DisplayType="Objective",Title="Collected evidence objective",Code="EVID-1"};
        db.AddRange(node,new AssessmentArtifactRequirementControlBinding{AssessmentId=assessment,AssessmentArtifactRequirementId=requirement.Id,
            AssessmentFrameworkNodeId=node.Id,ArtifactDefinitionVersionId=f.ArtifactVersionId,FrameworkVersionIdSnapshot=node.FrameworkVersionId,
            LogicalNodeIdSnapshot=node.LogicalNodeId,NodeKeySnapshot=node.NodeKey,TitleSnapshot=node.Title,CodeSnapshot=node.Code});
        await db.SaveChangesAsync(ct);
    }
    private sealed class EvidenceFutureClock : TimeProvider
    {public override DateTimeOffset GetUtcNow()=>DateTimeOffset.UtcNow.AddDays(1);}
    private sealed class FailSecondEvidenceVersion : SaveChangesInterceptor
    {
        private int _versions;
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,InterceptionResult<int> result,CancellationToken ct=default)
        {
            if(eventData.Context!.ChangeTracker.Entries<ArtifactVersion>().Any(x=>x.State==EntityState.Added)&&++_versions==2)
                throw new InvalidOperationException("Synthetic second-output metadata Save interruption.");
            return ValueTask.FromResult(result);
        }
    }
}