using System.Reflection;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunnerWorkloadAttemptProvenanceTests
{
    [Fact]
    public async Task Trusted_workload_claim_persists_exact_original_identity_with_capacity_and_restart_history()
    {
        await using var f = await Fixture.CreateAsync();
        var pin = await f.PinAsync();
        var lease = await f.Dispatcher.ClaimNextForWorkloadAsync(f.Admission.Db, f.Target, pin);
        Assert.NotNull(lease);
        await using var restart = f.Admission.Source.Open();
        var attempt = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync();
        Assert.Equal(f.Enrolled.WorkloadBindingId, attempt.WorkloadBindingId);
        Assert.Equal(pin.IdentityFingerprint, attempt.WorkloadIdentityFingerprint);
        Assert.Equal(64, attempt.WorkloadIdentityFingerprint!.Length);
        Assert.Equal(lease!.AttemptId, attempt.Id); Assert.Equal(lease.LeaseToken, attempt.LeaseToken);
        Assert.Equal(lease.RunnerInstanceId, attempt.RunnerInstanceId);
        Assert.Equal(ArtimationAttemptStates.Dispatching, attempt.State);
        var capacity = await f.Central.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync();
        Assert.Equal(attempt.Id, capacity.AttemptId); Assert.Equal(attempt.LeaseToken, capacity.LeaseToken);
        Assert.Equal(f.Target, capacity.TargetOrganizationId);
        Assert.Single(await restart.ArtimationJobTransitions.AsNoTracking().Where(value => value.ReasonCode == "dispatch.lease.acquired").ToArrayAsync());
    }

    [Fact]
    public async Task Organization_workload_claim_cannot_use_a_different_target_selector()
    {
        await using var f = await Fixture.CreateAsync(); var pin = await f.PinAsync();
        Assert.Null(await f.Dispatcher.ClaimNextForWorkloadAsync(f.Admission.Db, Guid.NewGuid(), pin));
        await f.AssertUnclaimedAsync();
    }
    [Fact]
    public async Task Existing_trusted_claim_preserves_legacy_null_provenance_without_backfill()
    {
        await using var f = await Fixture.CreateAsync();
        var lease = await f.Dispatcher.ClaimNextAsync(f.Admission.Db, f.Target, f.Enrolled.Registration.RunnerInstanceId);
        Assert.NotNull(lease);
        await using var restart = f.Admission.Source.Open();
        var attempt = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync();
        Assert.Null(attempt.WorkloadBindingId); Assert.Null(attempt.WorkloadIdentityFingerprint);
    }

    [Fact]
    public async Task Same_registration_reenrollment_cannot_inherit_original_attempt_authority()
    {
        await using var f = await Fixture.CreateAsync();
        var original = await f.PinAsync();
        Assert.NotNull(await f.Dispatcher.ClaimNextForWorkloadAsync(f.Admission.Db, f.Target, original));
        await f.Enrollment.DisableAsync(f.Target, f.Enrolled.Registration.RunnerInstanceId,
            f.Enrolled.WorkloadConcurrencyToken, f.Current);
        f.Central.ChangeTracker.Clear();
        var next = await f.Enrollment.EnrollAsync(f.Target, f.Command with
        { ExpectedRegistrationToken = f.Enrolled.Registration.ConcurrencyToken }, f.Current);
        var newPin = await f.PinAsync();
        Assert.Equal(f.Enrolled.Registration.Id, next.Registration.Id);
        Assert.NotEqual(original.BindingId, newPin.BindingId);
        Assert.NotEqual(original.IdentityFingerprint, newPin.IdentityFingerprint);
        var denial = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() =>
            original.RequireCurrentAsync(next.Registration, CancellationToken.None));
        Assert.Equal(403, denial.StatusCode);
        await using var restart = f.Admission.Source.Open();
        var attempt = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync();
        Assert.Equal(original.BindingId, attempt.WorkloadBindingId);
        Assert.Equal(original.IdentityFingerprint, attempt.WorkloadIdentityFingerprint);
        var old = await f.Central.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync(value => value.Id == original.BindingId);
        Assert.False(old.IsEnabled); Assert.NotNull(old.DisabledAtUtc);
    }

    [Fact]
    public async Task Disabled_original_binding_rejects_claim_without_attempt_or_capacity()
    {
        await using var f = await Fixture.CreateAsync(); var pin = await f.PinAsync();
        await f.Enrollment.DisableAsync(f.Target, f.Enrolled.Registration.RunnerInstanceId,
            f.Enrolled.WorkloadConcurrencyToken, f.Current);
        await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() =>
            f.Dispatcher.ClaimNextForWorkloadAsync(f.Admission.Db, f.Target, pin));
        await f.AssertUnclaimedAsync();
    }

    [Fact]
    public async Task Approved_build_change_after_pin_creation_rejects_stale_claim()
    {
        await using var f = await Fixture.CreateAsync(); var pin = await f.PinAsync();
        f.Central.ChangeTracker.Clear();
        await f.Enrollment.EnrollAsync(f.Target, f.Command with
        { Registration = f.Command.Registration with { BuildSha256 = new string('b', 64) },
          ExpectedRegistrationToken = f.Enrolled.Registration.ConcurrencyToken }, f.Current);
        await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() =>
            f.Dispatcher.ClaimNextForWorkloadAsync(f.Admission.Db, f.Target, pin));
        await f.AssertUnclaimedAsync();
    }

    [Fact]
    public async Task Missing_validated_private_request_marker_cannot_mint_pin_from_human_claims()
    {
        await using var f = await Fixture.CreateAsync();
        var request = new DefaultHttpContext { User = new(new System.Security.Claims.ClaimsIdentity(
            [new("tid", f.Principal.TenantId.ToString("D")), new("oid", f.Principal.ServicePrincipalObjectId.ToString("D"))], "synthetic-human")) };
        await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => ArtimationRunnerWorkloadClaimPin.CreateAsync(
            request, f.Identity, f.Admission.Source.Control));
        await f.AssertUnclaimedAsync();
    }

    [Fact]
    public void Claim_pin_has_no_public_constructor_or_public_dispatcher_input()
    {
        Assert.Empty(typeof(ArtimationRunnerWorkloadClaimPin).GetConstructors(BindingFlags.Public | BindingFlags.Instance));
        var method = typeof(ArtimationDispatcherTenantService).GetMethod("ClaimNextForWorkloadAsync", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(method); Assert.True(method!.IsAssembly);
        Assert.DoesNotContain(typeof(ArtimationDispatcherTenantService).GetMethods(BindingFlags.Public | BindingFlags.Instance),
            value => value.GetParameters().Any(parameter => parameter.ParameterType == typeof(ArtimationRunnerWorkloadClaimPin)));
    }

    [Fact]
    public async Task Dirty_claim_scope_is_rejected_without_clearing_caller_changes()
    {
        await using var f = await Fixture.CreateAsync(); var pin = await f.PinAsync();
        var job = await f.Admission.Db.ArtimationJobs.SingleAsync(); job.CancellationRequestedAtUtc = DateTime.UtcNow;
        var error = await Assert.ThrowsAsync<ArtimationDispatchException>(() =>
            f.Dispatcher.ClaimNextForWorkloadAsync(f.Admission.Db, f.Target, pin));
        Assert.Equal("artimation.dispatch.unit_of_work.invalid", error.Code);
        Assert.True(f.Admission.Db.ChangeTracker.HasChanges());
        await using var restart = f.Admission.Source.Open();
        Assert.Null((await restart.ArtimationJobs.AsNoTracking().SingleAsync()).CancellationRequestedAtUtc);
        Assert.Empty(await restart.ArtimationJobAttempts.ToArrayAsync());
    }

    [Theory]
    [InlineData("binding")]
    [InlineData("fingerprint")]
    [InlineData("remove-both")]
    [InlineData("legacy-backfill")]
    public async Task Persisted_attempt_workload_pins_are_immutable_including_legacy_history(string change)
    {
        await using var f = await Fixture.CreateAsync(); var pin = await f.PinAsync();
        if (change == "legacy-backfill") await f.Dispatcher.ClaimNextAsync(f.Admission.Db, f.Target, f.Enrolled.Registration.RunnerInstanceId);
        else await f.Dispatcher.ClaimNextForWorkloadAsync(f.Admission.Db, f.Target, pin);
        f.Admission.Db.ChangeTracker.Clear();
        var attempt = await f.Admission.Db.ArtimationJobAttempts.SingleAsync();
        if (change == "binding") attempt.WorkloadBindingId = Guid.NewGuid();
        else if (change == "fingerprint") attempt.WorkloadIdentityFingerprint = new string('f', 64);
        else if (change == "remove-both") { attempt.WorkloadBindingId = null; attempt.WorkloadIdentityFingerprint = null; }
        else { attempt.WorkloadBindingId = pin.BindingId; attempt.WorkloadIdentityFingerprint = pin.IdentityFingerprint; }
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Admission.Db.SaveChangesAsync());
        await using var restart = f.Admission.Source.Open(); var persisted = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync();
        Assert.Equal(change == "legacy-backfill" ? (Guid?)null : pin.BindingId, persisted.WorkloadBindingId);
        Assert.Equal(change == "legacy-backfill" ? null : pin.IdentityFingerprint, persisted.WorkloadIdentityFingerprint);
    }

    [Theory]
    [InlineData("binding-only")]
    [InlineData("fingerprint-only")]
    [InlineData("empty-guid")]
    [InlineData("short")]
    [InlineData("upper")]
    [InlineData("nonhex")]
    public async Task New_attempt_rejects_partial_or_noncanonical_provenance(string change)
    {
        await using var f = await Fixture.CreateAsync(); var pin = await f.PinAsync();
        var attempt = new ArtimationJobAttempt { JobId = f.Job.Id, AttemptNumber = 1, RunnerInstanceId = f.Enrolled.Registration.RunnerInstanceId,
            RunnerApplicationVersion = "1.0.0", RunnerBuildSha256 = new string('a', 64), WorkloadBindingId = pin.BindingId,
            WorkloadIdentityFingerprint = pin.IdentityFingerprint, LeaseAcquiredAtUtc = DateTime.UtcNow, LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(1) };
        if (change == "binding-only") attempt.WorkloadIdentityFingerprint = null;
        else if (change == "fingerprint-only") attempt.WorkloadBindingId = null;
        else if (change == "empty-guid") attempt.WorkloadBindingId = Guid.Empty;
        else if (change == "short") attempt.WorkloadIdentityFingerprint = "abc";
        else if (change == "upper") attempt.WorkloadIdentityFingerprint = new string('A', 64);
        else attempt.WorkloadIdentityFingerprint = new string('z', 64);
        f.Admission.Db.ArtimationJobAttempts.Add(attempt);
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Admission.Db.SaveChangesAsync());
        await using var restart = f.Admission.Source.Open(); Assert.Empty(await restart.ArtimationJobAttempts.ToArrayAsync());
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public ArtimationManualAdmissionFixture Admission { get; }
        public Guid Target => Admission.Target;
        public ArtyDbContext Central { get; }
        public ArtimationRunnerWorkloadIdentityResolver Identity { get; }
        public ArtimationRunnerEnrollmentService Enrollment { get; }
        public ArtimationDispatcherTenantService Dispatcher { get; }
        public ArtimationRunnerWorkloadPrincipal Principal { get; }
        public ActiveSecurityContext Current { get; }
        public EnrollArtimationRunnerWorkloadCommand Command { get; }
        public ArtimationRunnerEnrollmentState Enrolled { get; private set; } = null!;
        public ArtimationJobState Job { get; private set; } = null!;
        private Fixture(ArtimationManualAdmissionFixture admission)
        {
            Admission = admission; Central = admission.Source.OpenControl();
            var registry = new ArtimationRunnerRegistryService(Central);
            Identity = new(Central, registry);
            var configuration = new ArtimationRunnerAuthenticationOptions { Enabled = true, AuthorityProfileKey = "local-acceptance",
                Authority = "https://login.microsoftonline.com/organizations/v2.0", Audience = "api://arty-local-acceptance",
                TrustedIssuers = [admission.Source.Issuer] };
            Principal = new(configuration.AuthorityProfileKey, admission.Source.Issuer, admission.Source.DirectoryTenant, Guid.NewGuid(), Guid.NewGuid());
            Current = new(Guid.NewGuid(), Target, Target, null, AccessPath.DirectMember, null, null,
                new HashSet<string>([ArtyPermissions.Artimation.Runner.Admin], StringComparer.Ordinal));
            Command = new(new(Guid.NewGuid(), ArtimationRunnerTypes.Web, ArtimationRunnerScopes.Organization, Target,
                ["Commercial"], "1.0.0", new string('a', 64), 1, 2), configuration.AuthorityProfileKey,
                Principal.Issuer, Principal.TenantId, Principal.ServicePrincipalObjectId, Principal.ApplicationId);
            Enrollment = new(Central, registry, Options.Create(configuration));
            Dispatcher = new(registry, new(Central), admission.Source.Authority);
        }
        public static async Task<Fixture> CreateAsync()
        {
            var f = new Fixture(await ArtimationManualAdmissionFixture.CreateAsync());
            try
            {
                f.Enrolled = await f.Enrollment.EnrollAsync(f.Target, f.Command, f.Current);
                f.Central.ChangeTracker.Clear();
                f.Job = (await f.Admission.Service.AdmitManualAsync(f.Admission.Db, f.Target, f.Admission.Command, f.Admission.Current)).Job;
                f.Admission.Db.ChangeTracker.Clear(); return f;
            }
            catch { await f.DisposeAsync(); throw; }
        }
        public Task<ArtimationRunnerWorkloadClaimPin> PinAsync()
        {
            var request = new DefaultHttpContext(); ArtimationRunnerPrincipalValidator.BindRequest(request, Principal);
            return ArtimationRunnerWorkloadClaimPin.CreateAsync(request, Identity, Admission.Source.Control);
        }
        public async Task AssertUnclaimedAsync()
        {
            await using var restart = Admission.Source.Open();
            Assert.Equal(ArtimationJobStates.Queued, (await restart.ArtimationJobs.AsNoTracking().SingleAsync()).State);
            Assert.Empty(await restart.ArtimationJobAttempts.ToArrayAsync()); Assert.Empty(await Central.ArtimationRunnerCapacityLeases.ToArrayAsync());
        }
        public async ValueTask DisposeAsync() { await Central.DisposeAsync(); await Admission.DisposeAsync(); }
    }
}