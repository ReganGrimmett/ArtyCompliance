using System.Reflection;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunnerClaimRequestProvenanceTests
{
    [Fact]
    public void Versioned_request_seal_is_stable_and_excludes_mutable_lease_job_and_timestamps()
    {
        var target = Guid.NewGuid(); var binding = Guid.NewGuid(); var identity = new string('b', 64);
        var request = Request(); var fingerprint = ArtimationRunnerClaimRequestFingerprint.Compute(target, binding, identity, request);
        Assert.Matches("^[0-9a-f]{64}$", fingerprint);
        var attempt = Attempt(Guid.NewGuid()); attempt.WorkloadBindingId = binding; attempt.WorkloadIdentityFingerprint = identity;
        attempt.WorkloadClaimRequestId = request.RequestId; attempt.WorkloadClaimRequestFingerprint = fingerprint;
        ArtimationRunnerClaimRequestFingerprint.RequireReceipt(attempt, target, binding, identity, request);
        attempt.JobId = Guid.NewGuid(); attempt.LeaseToken = Guid.NewGuid(); attempt.State = ArtimationAttemptStates.LeaseLost;
        attempt.CompletedAtUtc = DateTime.UtcNow; attempt.ConcurrencyToken = Guid.NewGuid();
        ArtimationRunnerClaimRequestFingerprint.RequireReceipt(attempt, target, binding, identity, request);
        Assert.Equal(fingerprint, ArtimationRunnerClaimRequestFingerprint.Compute(target, binding, identity, request));
        // This read proves receipt identity only. Terminal/expired replay never authorizes or creates work.
    }

    [Theory]
    [InlineData("target")]
    [InlineData("binding")]
    [InlineData("identity")]
    [InlineData("request")]
    [InlineData("version")]
    [InlineData("build")]
    public void Every_immutable_request_selector_changes_the_seal(string change)
    {
        var target = Guid.NewGuid(); var binding = Guid.NewGuid(); var identity = new string('b', 64); var request = Request();
        var original = ArtimationRunnerClaimRequestFingerprint.Compute(target, binding, identity, request);
        if (change == "target") target = Guid.NewGuid();
        else if (change == "binding") binding = Guid.NewGuid();
        else if (change == "identity") identity = new string('c', 64);
        else if (change == "request") request = request with { RequestId = Guid.NewGuid() };
        else if (change == "version") request = request with { ApplicationVersion = "2.0.0" };
        else request = request with { BuildSha256 = new string('d', 64) };
        Assert.NotEqual(original, ArtimationRunnerClaimRequestFingerprint.Compute(target, binding, identity, request));
    }

    [Theory]
    [InlineData("empty-target")]
    [InlineData("empty-binding")]
    [InlineData("empty-request")]
    [InlineData("wrong-protocol")]
    [InlineData("whitespace-version")]
    [InlineData("oversized-version")]
    [InlineData("upper-build")]
    [InlineData("short-build")]
    [InlineData("nonhex-identity")]
    public void Noncanonical_request_envelopes_fail_without_a_receipt(string change)
    {
        var target = Guid.NewGuid(); var binding = Guid.NewGuid(); var identity = new string('b', 64); var request = Request();
        if (change == "empty-target") target = Guid.Empty;
        else if (change == "empty-binding") binding = Guid.Empty;
        else if (change == "empty-request") request = request with { RequestId = Guid.Empty };
        else if (change == "wrong-protocol") request = request with { ProtocolVersion = ArtimationProtocol.CurrentVersion + 1 };
        else if (change == "whitespace-version") request = request with { ApplicationVersion = " 1.0.0 " };
        else if (change == "oversized-version") request = request with { ApplicationVersion = new string('x', 129) };
        else if (change == "upper-build") request = request with { BuildSha256 = new string('A', 64) };
        else if (change == "short-build") request = request with { BuildSha256 = "abc" };
        else identity = new string('z', 64);
        var error = Assert.Throws<ArtimationDispatchException>(() =>
            ArtimationRunnerClaimRequestFingerprint.Compute(target, binding, identity, request));
        Assert.Equal("artimation.dispatch.claim_request.invalid", error.Code);
    }

    [Theory]
    [InlineData("target")]
    [InlineData("binding")]
    [InlineData("identity")]
    [InlineData("request")]
    [InlineData("seal")]
    [InlineData("version")]
    [InlineData("build")]
    [InlineData("legacy")]
    public void Receipt_reconstruction_rejects_mismatched_original_pins(string change)
    {
        var target = Guid.NewGuid(); var binding = Guid.NewGuid(); var identity = new string('b', 64); var request = Request();
        var attempt = Attempt(Guid.NewGuid()); attempt.WorkloadBindingId = binding; attempt.WorkloadIdentityFingerprint = identity;
        attempt.WorkloadClaimRequestId = request.RequestId;
        attempt.WorkloadClaimRequestFingerprint = ArtimationRunnerClaimRequestFingerprint.Compute(target, binding, identity, request);
        if (change == "target") target = Guid.NewGuid();
        else if (change == "binding") attempt.WorkloadBindingId = Guid.NewGuid();
        else if (change == "identity") attempt.WorkloadIdentityFingerprint = new string('c', 64);
        else if (change == "request") attempt.WorkloadClaimRequestId = Guid.NewGuid();
        else if (change == "seal") attempt.WorkloadClaimRequestFingerprint = new string('e', 64);
        else if (change == "version") attempt.RunnerApplicationVersion = "2.0.0";
        else if (change == "build") attempt.RunnerBuildSha256 = new string('e', 64);
        else { attempt.WorkloadClaimRequestId = null; attempt.WorkloadClaimRequestFingerprint = null; }
        var error = Assert.Throws<ArtimationDispatchException>(() =>
            ArtimationRunnerClaimRequestFingerprint.RequireReceipt(attempt, target, binding, identity, request));
        Assert.Equal("artimation.dispatch.claim_request.conflict", error.Code);
    }

    [Fact]
    public void Private_request_proof_has_no_public_constructor_and_requires_private_workload_pin()
    {
        Assert.Empty(typeof(ArtimationRunnerWorkloadClaimRequestPin).GetConstructors(BindingFlags.Public | BindingFlags.Instance));
        var factory = typeof(ArtimationRunnerWorkloadClaimRequestPin).GetMethod("Create", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(factory);
        Assert.Equal(typeof(ArtimationRunnerWorkloadClaimPin), factory!.GetParameters()[0].ParameterType);
        Assert.Empty(typeof(ArtimationRunnerWorkloadClaimPin).GetConstructors(BindingFlags.Public | BindingFlags.Instance));
    }

    [Fact]
    public async Task Added_request_pins_survive_reload_and_operational_heartbeat_updates()
    {
        await using var fixture = await ArtimationManualAdmissionFixture.CreateAsync();
        var job = (await fixture.Service.AdmitManualAsync(fixture.Db, fixture.Target, fixture.Command, fixture.Current)).Job;
        fixture.Db.ChangeTracker.Clear(); var attempt = Attempt(job.Id); var request = Request();
        attempt.WorkloadBindingId = Guid.NewGuid(); attempt.WorkloadIdentityFingerprint = new string('b', 64);
        attempt.WorkloadClaimRequestId = request.RequestId;
        attempt.WorkloadClaimRequestFingerprint = ArtimationRunnerClaimRequestFingerprint.Compute(fixture.Target,
            attempt.WorkloadBindingId.Value, attempt.WorkloadIdentityFingerprint, request);
        fixture.Db.Add(attempt); await fixture.Db.SaveChangesAsync(); fixture.Db.ChangeTracker.Clear();
        var reloaded = await fixture.Db.ArtimationJobAttempts.SingleAsync();
        reloaded.LastHeartbeatAtUtc = DateTime.UtcNow; reloaded.LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(1);
        reloaded.ConcurrencyToken = Guid.NewGuid(); await fixture.Db.SaveChangesAsync();
        await using var restart = fixture.Source.Open(); var persisted = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync();
        ArtimationRunnerClaimRequestFingerprint.RequireReceipt(persisted, fixture.Target, attempt.WorkloadBindingId.Value,
            attempt.WorkloadIdentityFingerprint, request);
        Assert.Equal(attempt.Id, persisted.Id); Assert.Equal(attempt.LeaseToken, persisted.LeaseToken);
    }

    [Theory]
    [InlineData("request-id")]
    [InlineData("fingerprint")]
    [InlineData("remove-both")]
    [InlineData("prior-workload-backfill")]
    [InlineData("legacy-backfill")]
    public async Task Request_pins_cannot_change_or_be_backfilled_into_persisted_history(string change)
    {
        await using var fixture = await ArtimationManualAdmissionFixture.CreateAsync();
        var job = (await fixture.Service.AdmitManualAsync(fixture.Db, fixture.Target, fixture.Command, fixture.Current)).Job;
        fixture.Db.ChangeTracker.Clear(); var attempt = Attempt(job.Id);
        if (change != "legacy-backfill") { attempt.WorkloadBindingId = Guid.NewGuid(); attempt.WorkloadIdentityFingerprint = new string('b', 64); }
        if (change is not ("prior-workload-backfill" or "legacy-backfill"))
        { attempt.WorkloadClaimRequestId = Guid.NewGuid(); attempt.WorkloadClaimRequestFingerprint = new string('c', 64); }
        fixture.Db.Add(attempt); await fixture.Db.SaveChangesAsync(); fixture.Db.ChangeTracker.Clear();
        var oldRequest = attempt.WorkloadClaimRequestId; var oldSeal = attempt.WorkloadClaimRequestFingerprint;
        var tracked = await fixture.Db.ArtimationJobAttempts.SingleAsync();
        if (change == "request-id") tracked.WorkloadClaimRequestId = Guid.NewGuid();
        else if (change == "fingerprint") tracked.WorkloadClaimRequestFingerprint = new string('d', 64);
        else if (change == "remove-both") { tracked.WorkloadClaimRequestId = null; tracked.WorkloadClaimRequestFingerprint = null; }
        else
        {
            tracked.WorkloadClaimRequestId = Guid.NewGuid(); tracked.WorkloadClaimRequestFingerprint = new string('d', 64);
            if (change == "legacy-backfill") { tracked.WorkloadBindingId = Guid.NewGuid(); tracked.WorkloadIdentityFingerprint = new string('b', 64); }
        }
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Db.SaveChangesAsync());
        await using var restart = fixture.Source.Open(); var persisted = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync();
        Assert.Equal(oldRequest, persisted.WorkloadClaimRequestId); Assert.Equal(oldSeal, persisted.WorkloadClaimRequestFingerprint);
        Assert.Equal(attempt.LeaseToken, persisted.LeaseToken); Assert.Equal(attempt.JobId, persisted.JobId);
    }

    [Theory]
    [InlineData("request-only")]
    [InlineData("fingerprint-only")]
    [InlineData("empty-request")]
    [InlineData("short")]
    [InlineData("upper")]
    [InlineData("nonhex")]
    [InlineData("missing-workload")]
    [InlineData("partial-workload")]
    public async Task Added_request_pin_must_be_complete_canonical_and_attached_to_original_workload(string change)
    {
        await using var fixture = await ArtimationManualAdmissionFixture.CreateAsync();
        var job = (await fixture.Service.AdmitManualAsync(fixture.Db, fixture.Target, fixture.Command, fixture.Current)).Job;
        fixture.Db.ChangeTracker.Clear(); var attempt = Attempt(job.Id);
        attempt.WorkloadBindingId = Guid.NewGuid(); attempt.WorkloadIdentityFingerprint = new string('b', 64);
        attempt.WorkloadClaimRequestId = Guid.NewGuid(); attempt.WorkloadClaimRequestFingerprint = new string('c', 64);
        if (change == "request-only") attempt.WorkloadClaimRequestFingerprint = null;
        else if (change == "fingerprint-only") attempt.WorkloadClaimRequestId = null;
        else if (change == "empty-request") attempt.WorkloadClaimRequestId = Guid.Empty;
        else if (change == "short") attempt.WorkloadClaimRequestFingerprint = "abc";
        else if (change == "upper") attempt.WorkloadClaimRequestFingerprint = new string('A', 64);
        else if (change == "nonhex") attempt.WorkloadClaimRequestFingerprint = new string('z', 64);
        else if (change == "missing-workload") { attempt.WorkloadBindingId = null; attempt.WorkloadIdentityFingerprint = null; }
        else attempt.WorkloadIdentityFingerprint = null;
        fixture.Db.Add(attempt);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Db.SaveChangesAsync());
        await using var restart = fixture.Source.Open(); Assert.Empty(await restart.ArtimationJobAttempts.ToArrayAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Earlier_attempts_keep_null_request_history_without_inference(bool hasWorkload)
    {
        await using var fixture = await ArtimationManualAdmissionFixture.CreateAsync();
        var job = (await fixture.Service.AdmitManualAsync(fixture.Db, fixture.Target, fixture.Command, fixture.Current)).Job;
        fixture.Db.ChangeTracker.Clear(); var attempt = Attempt(job.Id);
        if (hasWorkload) { attempt.WorkloadBindingId = Guid.NewGuid(); attempt.WorkloadIdentityFingerprint = new string('b', 64); }
        fixture.Db.Add(attempt); await fixture.Db.SaveChangesAsync();
        await using var restart = fixture.Source.Open(); var historical = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync();
        Assert.Null(historical.WorkloadClaimRequestId); Assert.Null(historical.WorkloadClaimRequestFingerprint);
        Assert.Equal(attempt.WorkloadBindingId, historical.WorkloadBindingId); Assert.Equal(attempt.LeaseToken, historical.LeaseToken);
    }

    private static ArtimationRunnerClaimRequestEnvelope Request() => new(Guid.NewGuid(), ArtimationProtocol.CurrentVersion, "1.0.0", new string('a', 64));
    // Test-owned initial rows isolate EF append-only model invariants. No authenticated claim or dispatcher effect is asserted here.
    private static ArtimationJobAttempt Attempt(Guid jobId) => new()
    {
        JobId = jobId, AttemptNumber = 1, RunnerInstanceId = Guid.NewGuid(), RunnerApplicationVersion = "1.0.0",
        RunnerBuildSha256 = new string('a', 64), LeaseAcquiredAtUtc = DateTime.UtcNow, LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(1)
    };
}