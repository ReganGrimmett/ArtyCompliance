using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunAdmissionLeaseLifetimeTests
{
    [Fact]
    public async Task Disposing_genuine_source_authority_releases_its_fence_and_cannot_commit_afterward()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var auditCount = await f.Db.ArtimationAuditEvents.CountAsync();
        var lease = await f.Source.Authority.AcquireAsync(f.Db, f.Target,
            f.Connection.ConnectionId, f.Connection.ConnectionVersionId, f.Connection.Fingerprint);
        Assert.True(lease.HoldsTargetOrganizationFence);
        Assert.False(lease.IsDisposed);
        await lease.DisposeAsync();
        Assert.True(lease.IsDisposed);
        Assert.False(lease.HoldsTargetOrganizationFence);
        await lease.DisposeAsync();
        var error = await Assert.ThrowsAsync<ArtimationPolicyException>(() => lease.CommitAsync());
        Assert.Equal("artimation.connection.source.authority_released", error.Code);
        Assert.False(lease.IsCommitted);
        Assert.Equal(auditCount, await f.Db.ArtimationAuditEvents.CountAsync());
        Assert.Empty(await f.Db.ArtimationJobs.ToArrayAsync());
        Assert.Empty(await f.Db.ArtimationRunAdmissions.ToArrayAsync());
    }

    [Fact]
    public async Task Published_recipe_resolver_rejects_released_real_source_lease_before_opening_fresh_scopes()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var lease = await f.Source.Authority.AcquireAsync(f.Db, f.Target,
            f.Connection.ConnectionId, f.Connection.ConnectionVersionId, f.Connection.Fingerprint);
        await lease.DisposeAsync();
        var resolver = new ArtimationPublishedRecipeAdmissionResolver(f.Source.Control, f.Source.Tenants);
        var error = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => resolver.AcquireAsync(f.Db,
            f.Target, f.Artifact.ArtifactDefinitionId, f.Artifact.VersionId, lease));
        Assert.Equal(503, error.StatusCode);
        Assert.Equal("artimation.run.authority_unavailable", error.Code);
        Assert.Empty(await f.Db.ArtimationExecutionBindings.ToArrayAsync());
        Assert.Empty(await f.Db.ArtimationJobs.ToArrayAsync());
        Assert.Empty(await f.Db.ArtimationRunAdmissions.ToArrayAsync());
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }

    [Fact]
    public async Task Binding_and_job_staging_cannot_reuse_released_real_source_authority()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var actor = ArtimationRunAdmissionAuthority.Require(f.Current, f.Target, null);
        var bindingCommand = new CreateArtimationExecutionBindingCommand(Guid.NewGuid(), Guid.NewGuid(),
            f.Target, null, f.Artifact.ArtifactDefinitionId, f.Artifact.VersionId,
            f.Connection.ConnectionId, f.Connection.ConnectionVersionId, f.Recipe, actor);
        var bindings = new ArtimationExecutionBindingTenantService(f.Db, f.Source.Authority);
        var releasedBindingLease = await f.Source.Authority.AcquireAsync(f.Db, f.Target,
            f.Connection.ConnectionId, f.Connection.ConnectionVersionId, f.Connection.Fingerprint);
        await releasedBindingLease.DisposeAsync();
        var before = await f.Db.ArtimationAuditEvents.CountAsync();
        var bindingError = await Assert.ThrowsAsync<ArtimationPolicyException>(() =>
            bindings.StageCreateAsync(bindingCommand, releasedBindingLease));
        Assert.Equal("artimation.binding.authority_mismatch", bindingError.Code);
        Assert.Empty(await f.Db.ArtimationExecutionBindings.ToArrayAsync());
        Assert.Equal(before, await f.Db.ArtimationAuditEvents.CountAsync());
        Assert.False(f.Db.ChangeTracker.HasChanges());

        var savedBinding = await bindings.CreateAsync(bindingCommand);
        var binding = await f.Db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(value => value.Id == savedBinding.Id);
        var releasedJobLease = await f.Source.Authority.AcquireAsync(f.Db, f.Target,
            f.Connection.ConnectionId, f.Connection.ConnectionVersionId, f.Connection.Fingerprint);
        await releasedJobLease.DisposeAsync();
        var jobs = new ArtimationJobTenantService(f.Source.Authority);
        var jobError = await Assert.ThrowsAsync<ArtimationPolicyException>(() => jobs.StageCreateAsync(f.Db, f.Target,
            new CreateArtimationJobCommand(savedBinding.Id, "released-job-authority", null, null, null, actor),
            binding, releasedJobLease));
        Assert.Equal("artimation.job.authority_mismatch", jobError.Code);
        Assert.Single(await f.Db.ArtimationExecutionBindings.ToArrayAsync());
        Assert.Empty(await f.Db.ArtimationJobs.ToArrayAsync());
        Assert.Empty(await f.Db.ArtimationRunAdmissions.ToArrayAsync());
        Assert.Equal(before + 1, await f.Db.ArtimationAuditEvents.CountAsync());
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }
}