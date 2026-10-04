using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_manual_admission_queued_organization_disable_does_not_deadlock_recipe_resolution_behind_its_own_live_fence() => RunAsync(async (f, ct) =>
    {
        var gate = new GatedPublishedRecipeResolver(new ArtimationPublishedRecipeAdmissionResolver(f.ControlPlanes, f.RuntimeTenants));
        var service = new ArtimationRunAdmissionService(f.Authority, gate, new ArtimationJobTenantService(f.Authority));
        using var admissionDeadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        await using var db = f.OpenTenant();
        var command = f.Command("manual-organization-writer-fence");
        var admission = service.AdmitManualAsync(db, f.Target, command, f.Current, admissionDeadline.Token);
        await using var revoker = await f.OpenConnectionAsync(false, ct);
        await using var disable = revoker.CreateCommand();
        disable.CommandTimeout = 30;
        disable.CommandText = """UPDATE organizations SET "IsActive" = FALSE WHERE "Id" = @target""";
        disable.Parameters.AddWithValue("target", f.Target);
        Task<int>? revocation = null;
        ArtimationRunAdmissionResult? committed = null;
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            var held = Assert.IsType<ArtimationConnectionAuthorityLease>(gate.HeldConnection);
            Assert.False(held.IsCommitted);
            Assert.True(held.OwnsTenantTransaction);
            Assert.Equal(f.Target, held.State.Descriptor.TargetOrganizationId);
            Assert.Equal(f.Target, held.State.SourceAdmission!.TargetOrganizationId);
            Assert.Equal(f.SourceVersionId, held.State.SourceAdmission.SourceVersionId);
            revocation = disable.ExecuteNonQueryAsync(ct);
            await f.WaitForBlockingAsync(revoker.ProcessID, ct);
            Assert.False(revocation.IsCompleted);
            await using (var outside = f.OpenTenant()) await AssertAtomicCountsAsync(outside, 0, ct);
            // The production resolver must use this exact held source fence proof.
            // A second independent target Organization SHARE waits behind the queued
            // UPDATE, which cannot finish until this admission commits and disposes.
            gate.Release();
            committed = await admission.WaitAsync(TimeSpan.FromSeconds(15), ct);
            Assert.False(committed.WasReplay);
            Assert.Equal(1, await revocation.WaitAsync(TimeSpan.FromSeconds(15), ct));
            Assert.True(held.IsCommitted);
        }
        finally
        {
            gate.Release();
            if (!admission.IsCompleted) admissionDeadline.Cancel();
            try { await admission; }
            catch (Exception) when (admissionDeadline.IsCancellationRequested) { }
            finally { if (revocation is not null) await revocation.WaitAsync(TimeSpan.FromSeconds(15), ct); }
        }
        Assert.Null(db.Database.CurrentTransaction);
        await using var restart = f.OpenTenant();
        await AssertAtomicCountsAsync(restart, 1, ct);
        Assert.Equal(Assert.IsType<ArtimationRunAdmissionResult>(committed).AdmissionId,
            (await restart.ArtimationRunAdmissions.AsNoTracking().SingleAsync(ct)).Id);
        var denied = await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.AdmitManualAsync(restart,
            f.Target, command, f.Current, ct));
        Assert.Equal("artimation.connection.source.not_current", denied.Code);
        await AssertAtomicCountsAsync(restart, 1, ct);
    });

    private sealed class GatedPublishedRecipeResolver(IArtimationPublishedRecipeAdmissionResolver production)
        : IArtimationPublishedRecipeAdmissionResolver
    {
        private readonly TaskCompletionSource<bool> _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Entered => _entered.Task;
        public ArtimationConnectionAuthorityLease? HeldConnection { get; private set; }
        public void Release() => _release.TrySetResult(true);
        public async Task<ArtimationPublishedRecipeAdmissionLease> AcquireAsync(TenantDbContext targetDb,
            Guid targetOrganizationId, Guid artifactDefinitionId, Guid artifactDefinitionVersionId,
            ArtimationConnectionAuthorityLease connectionAuthority, CancellationToken cancellationToken = default)
        {
            HeldConnection = connectionAuthority;
            _entered.TrySetResult(true);
            await _release.Task.WaitAsync(cancellationToken);
            return await production.AcquireAsync(targetDb, targetOrganizationId, artifactDefinitionId,
                artifactDefinitionVersionId, connectionAuthority, cancellationToken);
        }
    }
}