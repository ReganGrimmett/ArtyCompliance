using System.Text;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

internal sealed class ArtimationInvocationOutputStageFixture : IAsyncDisposable
{
    internal ArtimationProviderScriptRuntimeFixture Runtime { get; }
    internal TenantDbContext Db => Runtime.Db;
    internal ArtyDbContext Central { get; }
    internal Guid Target => Runtime.Target;
    internal ArtimationInvocationLease Lease { get; private set; } = null!;
    internal ArtimationInvocationOutputAdmission Admission { get; private set; } = null!;
    internal ArtimationDispatcherTenantService Dispatcher { get; }
    internal byte[] Bytes { get; } = Encoding.UTF8.GetBytes("TenantId\nsynthetic\n");
    private ArtimationInvocationOutputStageFixture(ArtimationProviderScriptRuntimeFixture runtime)
    {
        Runtime = runtime;
        Central = runtime.Manual.Source.OpenControl();
        var registry = new ArtimationRunnerRegistryService(Central);
        Dispatcher = new(registry, new(Central), runtime.Manual.Source.Authority);
    }

    internal static async Task<ArtimationInvocationOutputStageFixture> CreateAsync(bool workload = true, int? partSizeBytes = null)
    {
        var f = new ArtimationInvocationOutputStageFixture(await ArtimationProviderScriptRuntimeFixture.CreateAsync(pendingRequest: false));
        try
        {
            // The reusable source fixture contains an existing legacy Running job. Admit a new exact
            // genuine published selection; do not backfill that old attempt or weaken history guards.
            var original = await f.Db.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == f.Runtime.Lease.JobId);
            var originalBinding = await f.Db.ArtimationExecutionBindings.AsNoTracking()
                .SingleAsync(value => value.Id == original.ExecutionBindingId);
            var current = f.Runtime.Manual.Current with
            {
                ActorOrganizationId = f.Runtime.Owner, AccessPath = AccessPath.ProviderDelegated,
                Designation = AccessDesignation.Consultant, AccessGrantId = Guid.NewGuid(),
                Permissions = new HashSet<string>(f.Runtime.Manual.Current.Permissions, StringComparer.Ordinal)
                    { P.Script.View, P.Script.Execute }
            };
            var admitted = await f.Runtime.Manual.Service.AdmitManualAsync(f.Db, f.Target, new(
                originalBinding.ArtifactDefinitionId, originalBinding.ArtifactDefinitionVersionId,
                originalBinding.ConnectionId, originalBinding.ConnectionVersionId, null, "output-stage-foundation",
                TimeoutSeconds: 120, InitialVariablesJson: JsonSerializer.Serialize(new { tenant = f.Target })), current);
            var registry = new ArtimationRunnerRegistryService(f.Central);
            var profile = new ArtimationRunnerAuthenticationOptions
            {
                Enabled = true, AuthorityProfileKey = "output-stage-local",
                Authority = "https://login.microsoftonline.com/organizations/v2.0",
                Audience = Guid.NewGuid().ToString("D"), TrustedIssuers = [f.Runtime.Manual.Source.Issuer]
            };
            var principal = new ArtimationRunnerWorkloadPrincipal(profile.AuthorityProfileKey,
                f.Runtime.Manual.Source.Issuer, f.Runtime.Manual.Source.DirectoryTenant, Guid.NewGuid(), Guid.NewGuid());
            var administrator = f.Runtime.Manual.Current with
            { Permissions = new HashSet<string>([P.Runner.Admin], StringComparer.Ordinal) };
            var enrollment = new ArtimationRunnerEnrollmentService(f.Central, registry, Options.Create(profile));
            var enrolled = await enrollment.EnrollAsync(f.Target, new(new(Guid.NewGuid(), ArtimationRunnerTypes.Windows,
                ArtimationRunnerScopes.Organization, f.Target, ["Commercial"], "1.0.0",
                ArtimationProviderScriptRuntimeFixture.Hash("stage-workload-runner"), 1, 2), profile.AuthorityProfileKey,
                principal.Issuer, principal.TenantId, principal.ServicePrincipalObjectId, principal.ApplicationId), administrator);
            f.Db.ChangeTracker.Clear(); f.Central.ChangeTracker.Clear();
            ArtimationDispatchLease? claim;
            if (workload)
            {
                var request = new DefaultHttpContext();
                ArtimationRunnerPrincipalValidator.BindRequest(request, principal);
                var pin = await ArtimationRunnerWorkloadClaimPin.CreateAsync(request,
                    new(f.Central, registry), f.Runtime.Manual.Source.Control);
                claim = await f.Dispatcher.ClaimNextForWorkloadAsync(f.Db, f.Target, pin);
            }
            else claim = await f.Dispatcher.ClaimNextAsync(f.Db, f.Target, enrolled.Registration.RunnerInstanceId);
            Assert.NotNull(claim); Assert.Equal(admitted.Job.Id, claim!.JobId);
            await f.Dispatcher.StartAsync(f.Db, claim.JobId, claim.AttemptId, claim.RunnerInstanceId, claim.LeaseToken);
            f.Lease = new(claim.JobId, claim.AttemptId, claim.RunnerInstanceId, claim.LeaseToken);
            f.Runtime.Clock.Now = DateTimeOffset.UtcNow.AddMilliseconds(50);
            var plan = await f.Runtime.Workflow.PlanAsync(f.Db, f.Target, f.Lease);
            var start = await f.Runtime.Journal.StartScheduledAsync(f.Db, f.Target, f.Lease,
                Assert.Single(plan.Actions), plan.ExecutionContractFingerprint);
            Assert.Equal(ArtimationInvocationDispositions.Execute, start.Disposition);
            var job = await f.Db.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == f.Lease.JobId);
            var binding = await f.Db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(value => value.Id == job.ExecutionBindingId);
            var attempt = await f.Db.ArtimationJobAttempts.AsNoTracking().SingleAsync(value => value.Id == f.Lease.AttemptId);
            var invocation = await f.Db.ArtimationActionInvocations.AsNoTracking().SingleAsync(value => value.Id == start.InvocationId);
            var admittedAt = ArtimationInvocationOutputRules.Microseconds(invocation.StartedAtUtc.AddMilliseconds(1));
            // The only output declaration here is the genuinely published approved Script's users CSV.
            // Live policy-to-declaration derivation and real provider verification belong to the later I/O slice.
            f.Admission = new(1, Guid.NewGuid(), Guid.NewGuid(), f.Target, binding.Id, binding.ExecutionId,
                job.Id, attempt.Id, attempt.RunnerInstanceId, attempt.WorkloadBindingId ?? enrolled.WorkloadBindingId,
                attempt.WorkloadIdentityFingerprint ?? ArtimationProviderScriptRuntimeFixture.Hash("legacy-will-deny"),
                ArtimationInvocationOutputRules.LeaseFingerprint(f.Lease), attempt.RunnerApplicationVersion, attempt.RunnerBuildSha256,
                invocation.Id, invocation.ConcurrencyToken,
                invocation.InvocationKey, invocation.FramePath, invocation.NodeId, invocation.ActionType, invocation.ActionVersion,
                binding.BindingFingerprint, invocation.PlanFingerprint, invocation.InputFingerprint, Guid.NewGuid(),
                ArtimationProviderScriptRuntimeFixture.Hash("synthetic-pinned-storage-registration"),
                partSizeBytes ?? Arty.Application.Artifacts.ArtifactUploadLimits.Default.PartSizeBytes,
                checked((int)((f.Bytes.Length - 1L) / (partSizeBytes ?? Arty.Application.Artifacts.ArtifactUploadLimits.Default.PartSizeBytes) + 1)),
                new("users", ArtimationEvidenceOutputKinds.CapturedFile, "Users.csv", "text/csv", f.Bytes.Length,
                    ArtimationProviderScriptRuntimeFixture.Hash(Encoding.UTF8.GetString(f.Bytes)), true, admittedAt,
                    """{"source":"approved-script"}"""), admittedAt,
                ArtimationInvocationOutputRules.Microseconds(attempt.LeaseExpiresAtUtc));
            f.Db.ChangeTracker.Clear(); return f;
        }
        catch { await f.DisposeAsync(); throw; }
    }

    internal TenantDbContext Open() => Runtime.Manual.Source.Open();
    internal async Task<ArtimationInvocationOutputStage> AddAsync(ArtimationInvocationOutputAdmission? value = null)
    {
        var stage = ArtimationInvocationOutputStageReader.Create(value ?? Admission);
        Db.ArtimationInvocationOutputStages.Add(stage); await Db.SaveChangesAsync(); Db.ChangeTracker.Clear();
        return stage;
    }
    internal async Task TransitionAsync(Guid stageId, string state)
    {
        var row = await Db.ArtimationInvocationOutputStages.SingleAsync(value => value.Id == stageId);
        row.State = state; row.UpdatedAtUtc = ArtimationInvocationOutputRules.Microseconds((row.UpdatedAtUtc ?? Admission.AdmittedAtUtc).AddMilliseconds(2));
        row.ConcurrencyToken = Guid.NewGuid();
        if (state == ArtimationInvocationOutputStageStates.Uploading) row.ProviderSessionId = "synthetic-provider-session";
        if (ArtimationInvocationOutputStageStates.IsTerminal(state)) row.CompletedAtUtc = row.UpdatedAtUtc;
        await Db.SaveChangesAsync(); Db.ChangeTracker.Clear();
    }
    // Trusted initial provider-observation setup for model/history acceptance only. No object provider
    // was called or byte validation proved. The seals below use production format rules, not an alternate hash.
    internal async Task<ArtimationInvocationOutputStageReceipt> CompleteAsync()
    {
        var stage = await AddAsync();
        await TransitionAsync(stage.Id, ArtimationInvocationOutputStageStates.Uploading);
        for (var number = 1; number <= Admission.PartCount; number++)
        {
            var offset = (number - 1) * Admission.PartSizeBytes;
            var bytes = Bytes.Skip(offset).Take(Math.Min(Bytes.Length - offset, Admission.PartSizeBytes)).ToArray();
            Db.ArtimationInvocationOutputParts.Add(new() { StageId = stage.Id, TargetOrganizationId = Target,
                PartNumber = number, FileSizeBytes = bytes.Length,
                Sha256Hex = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant(),
                ProviderETag = "synthetic-object-etag-" + number,
                RecordedAtUtc = ArtimationInvocationOutputRules.Microseconds(Admission.AdmittedAtUtc.AddMilliseconds(3)) });
        }
        await Db.SaveChangesAsync(); Db.ChangeTracker.Clear();
        await TransitionAsync(stage.Id, ArtimationInvocationOutputStageStates.Completing);
        var row = await Db.ArtimationInvocationOutputStages.SingleAsync(value => value.Id == stage.Id);
        var observed = ArtimationInvocationOutputRules.NormalizeReceipt(Admission, new(1, stage.Id, row.AdmissionFingerprint,
            ArtimationInvocationOutputRules.ObjectKey(Admission), "synthetic-object-version", Bytes.Length,
            Admission.Output.Sha256Hex,
            ArtimationInvocationOutputStageReader.ComputePartsFingerprint(row,
                await Db.ArtimationInvocationOutputParts.AsNoTracking().OrderBy(part => part.PartNumber).ToArrayAsync()),
            Admission.AdmittedAtUtc.AddMilliseconds(4)));
        row.State = ArtimationInvocationOutputStageStates.Quarantined;
        row.CompletedAtUtc = observed.VerifiedAtUtc; row.UpdatedAtUtc = observed.VerifiedAtUtc; row.ConcurrencyToken = Guid.NewGuid();
        var receipt = new ArtimationInvocationOutputStageReceipt { StageId = stage.Id, TargetOrganizationId = Target, SchemaVersion = 1,
            AdmissionFingerprint = observed.AdmissionFingerprint, ObjectKey = observed.ObjectKey, ObjectVersionId = observed.ObjectVersionId,
            FileSizeBytes = observed.FileSizeBytes, Sha256Hex = observed.Sha256Hex, PartsFingerprint = observed.PartsFingerprint, VerifiedAtUtc = observed.VerifiedAtUtc,
            ReceiptFingerprint = ArtimationInvocationOutputRules.ComputeReceiptFingerprint(Admission, observed) };
        Db.ArtimationInvocationOutputStageReceipts.Add(receipt);
        await Db.SaveChangesAsync(); Db.ChangeTracker.Clear(); return receipt;
    }
    public async ValueTask DisposeAsync() { await Central.DisposeAsync(); await Runtime.DisposeAsync(); }
}