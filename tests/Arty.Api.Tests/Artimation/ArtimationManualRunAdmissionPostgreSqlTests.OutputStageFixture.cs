using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private static async Task RunOutputStageAsync(Func<OutputStageSetup, CancellationToken, Task> test)
    {
        if (!Required) return;
        using var setupDeadline = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        await using var source = await Fixture.CreateAsync(setupDeadline.Token);
        await using var setup = await OutputStageSetup.CreateAsync(source, setupDeadline.Token);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        await test(setup, deadline.Token);
    }

    private sealed class OutputStageSetup : IAsyncDisposable
    {
        public Fixture Source { get; }
        public ArtimationConnectionControlPlaneScope Central { get; }
        public Guid Target => Source.Target;
        public ArtimationInvocationLease Lease { get; private set; } = null!;
        public ArtimationInvocationOutputAdmission Admission { get; private set; } = null!;
        public ArtimationRunnerWorkloadClaimPin Pin { get; private set; } = null!;
        public ArtimationDispatcherTenantService Dispatcher { get; }
        public byte[] Bytes { get; } = Encoding.UTF8.GetBytes("""{"system":"synthetic model observation"}""");
        private OutputStageSetup(Fixture source, ArtimationConnectionControlPlaneScope central)
        {
            Source = source; Central = central;
            Dispatcher = new(new(central.Db), new(central.Db), source.Authority);
        }
        public static async Task<OutputStageSetup> CreateAsync(Fixture source, CancellationToken ct)
        {
            var central = await source.ControlPlanes.OpenAsync(ct);
            var setup = new OutputStageSetup(source, central);
            try
            {
                // Reuse the seven mapped central source/IdP/Organization + runner/binding/capacity
                // tables and production identity/claim path. No full central migration-chain claim.
                var enrolled = await SeedWorkloadConsumptionAsync(source, central.Db, ct);
                setup.Pin = await WorkloadPinAsync(source, central.Db, enrolled.Principal, ct);
                var (job, lease) = await setup.AdmitClaimAsync("output-stage-postgres", workload: true, ct);
                setup.Lease = lease;
                await using var db = setup.Open();
                var fixedUtc = DateTime.UtcNow.AddMilliseconds(50);
                var clock = new ArtimationProviderScriptRuntimeFixture.FixedClock
                { Now = new DateTimeOffset(ArtimationInvocationOutputRules.Microseconds(fixedUtc)) };
                var journal = new ArtimationInvocationJournalTenantService(source.Authority, clock);
                var workflow = new ArtimationWorkflowExecutionTenantService(journal, clock, null, null, source.Authority);
                var plan = await workflow.PlanAsync(db, setup.Target, lease, ct);
                var start = await journal.StartScheduledAsync(db, setup.Target, lease, Assert.Single(plan.Actions),
                    plan.ExecutionContractFingerprint, ct);
                Assert.Equal(ArtimationInvocationDispositions.Execute, start.Disposition);
                var binding = await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(value => value.Id == job.ExecutionBindingId, ct);
                var attempt = await db.ArtimationJobAttempts.AsNoTracking().SingleAsync(value => value.Id == lease.AttemptId, ct);
                var invocation = await db.ArtimationActionInvocations.AsNoTracking().SingleAsync(value => value.Id == start.InvocationId, ct);
                var admitted = ArtimationInvocationOutputRules.Microseconds(invocation.StartedAtUtc.AddMilliseconds(1));
                // The declaration/storage/object observations below are trusted synthetic model inputs.
                // Actual policy-to-output derivation/provider byte validation remain later live service acceptance.
                setup.Admission = new(1, Guid.NewGuid(), Guid.NewGuid(), setup.Target, binding.Id, binding.ExecutionId,
                    job.Id, attempt.Id, attempt.RunnerInstanceId, attempt.WorkloadBindingId!.Value,
                    attempt.WorkloadIdentityFingerprint!, ArtimationInvocationOutputRules.LeaseFingerprint(lease),
                    attempt.RunnerApplicationVersion, attempt.RunnerBuildSha256,
                    invocation.Id, invocation.ConcurrencyToken, invocation.InvocationKey, invocation.FramePath,
                    invocation.NodeId, invocation.ActionType, invocation.ActionVersion,
                    binding.BindingFingerprint, invocation.PlanFingerprint, invocation.InputFingerprint,
                    Guid.NewGuid(), ArtimationFingerprint.ComputeObject(new { StorageObservation = "synthetic-model-only" }), Arty.Application.Artifacts.ArtifactUploadLimits.Default.PartSizeBytes, 1,
                    new("system-info", ArtimationEvidenceOutputKinds.Structured, "system-info.json", "application/json",
                        setup.Bytes.Length, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(setup.Bytes)).ToLowerInvariant(),
                        true, admitted, """{"source":"synthetic-model-observation"}"""),
                    admitted, ArtimationInvocationOutputRules.Microseconds(attempt.LeaseExpiresAtUtc));
                return setup;
            }
            catch { await setup.DisposeAsync(); throw; }
        }
        public TenantDbContext Open(IInterceptor? interceptor = null) => Source.OpenTenant(interceptor);
        public async Task<(ArtimationJobState Job, ArtimationInvocationLease Lease)> AdmitClaimAsync(
            string key, bool workload, CancellationToken ct)
        {
            await using var db = Open();
            var admitted = await Source.Service().AdmitManualAsync(db, Target, Source.Command(key), Source.Current, ct);
            db.ChangeTracker.Clear();
            var claimed = workload
                ? await Dispatcher.ClaimNextForWorkloadAsync(db, Target, Pin, ct)
                : await Dispatcher.ClaimNextAsync(db, Target, Pin.Registration.RunnerInstanceId, ct);
            Assert.NotNull(claimed); Assert.Equal(admitted.Job.Id, claimed!.JobId);
            await Dispatcher.StartAsync(db, claimed.JobId, claimed.AttemptId, claimed.RunnerInstanceId, claimed.LeaseToken, ct);
            return (admitted.Job, new(claimed.JobId, claimed.AttemptId, claimed.RunnerInstanceId, claimed.LeaseToken));
        }

        public async Task<ArtimationInvocationOutputStage> AddStageAsync(
            ArtimationInvocationOutputAdmission? admission, CancellationToken ct)
        {
            await using var db = Open();
            var stage = ArtimationInvocationOutputStageReader.Create(admission ?? Admission);
            db.ArtimationInvocationOutputStages.Add(stage); await db.SaveChangesAsync(ct); return stage;
        }
        public async Task SetStateAsync(Guid stageId, string state, CancellationToken ct)
        {
            await using var db = Open(); var stage = await db.ArtimationInvocationOutputStages.SingleAsync(value => value.Id == stageId, ct);
            stage.State = state;
            stage.UpdatedAtUtc = ArtimationInvocationOutputRules.Microseconds((stage.UpdatedAtUtc ?? stage.AdmittedAtUtc).AddMilliseconds(2));
            stage.ConcurrencyToken = Guid.NewGuid();
            if (state == ArtimationInvocationOutputStageStates.Uploading) stage.ProviderSessionId = "synthetic-model-provider-session";
            if (ArtimationInvocationOutputStageStates.IsTerminal(state)) stage.CompletedAtUtc = stage.UpdatedAtUtc;
            await db.SaveChangesAsync(ct);
        }
        public async Task<ArtimationInvocationOutputStage> PrepareCompletingAsync(CancellationToken ct)
        {
            var stage = await AddStageAsync(null, ct);
            await SetStateAsync(stage.Id, "Uploading", ct);
            await using (var db = Open())
            {
                db.ArtimationInvocationOutputParts.Add(Part(stage.Id));
                await db.SaveChangesAsync(ct);
            }
            await SetStateAsync(stage.Id, "Completing", ct);
            return stage;
        }
        public ArtimationInvocationOutputPart Part(Guid stageId) => new()
        {
            StageId = stageId, TargetOrganizationId = Target, PartNumber = 1, FileSizeBytes = Bytes.Length,
            Sha256Hex = Admission.Output.Sha256Hex, ProviderETag = "\"synthetic-model-etag\"",
            RecordedAtUtc = Admission.AdmittedAtUtc.AddMilliseconds(3)
        };
        // Trusted initial provider observation for schema/history tests; no storage I/O was performed.
        public ArtimationInvocationOutputStageReceipt StageCompletion(TenantDbContext db,
            ArtimationInvocationOutputStage stage, string objectVersion = "synthetic-model-object-version")
        {
            var admission = ArtimationInvocationOutputStageReader.ReadStage(stage);
            var observed = ArtimationInvocationOutputRules.NormalizeReceipt(admission, new(1, stage.Id, stage.AdmissionFingerprint,
                ArtimationInvocationOutputRules.ObjectKey(admission), objectVersion, admission.Output.FileSizeBytes,
                admission.Output.Sha256Hex, ArtimationInvocationOutputStageReader.ComputePartsFingerprint(stage,
                    db.ArtimationInvocationOutputParts.AsNoTracking().Where(part => part.StageId == stage.Id).OrderBy(part => part.PartNumber).ToArray()),
                admission.AdmittedAtUtc.AddMilliseconds(4)));
            stage.State = "Quarantined"; stage.CompletedAtUtc = observed.VerifiedAtUtc;
            stage.UpdatedAtUtc = observed.VerifiedAtUtc; stage.ConcurrencyToken = Guid.NewGuid();
            var receipt = new ArtimationInvocationOutputStageReceipt
            {
                StageId = stage.Id, TargetOrganizationId = Target, SchemaVersion = 1,
                AdmissionFingerprint = observed.AdmissionFingerprint, ObjectKey = observed.ObjectKey,
                ObjectVersionId = observed.ObjectVersionId, FileSizeBytes = observed.FileSizeBytes,
                Sha256Hex = observed.Sha256Hex, PartsFingerprint = observed.PartsFingerprint, VerifiedAtUtc = observed.VerifiedAtUtc,
                ReceiptFingerprint = ArtimationInvocationOutputRules.ComputeReceiptFingerprint(admission, observed)
            };
            db.ArtimationInvocationOutputStageReceipts.Add(receipt); return receipt;
        }
        public async Task<ArtimationInvocationOutputStageReceipt> CompleteAsync(CancellationToken ct)
        {
            var prepared = await PrepareCompletingAsync(ct);
            await using var db = Open(); var stage = await db.ArtimationInvocationOutputStages.SingleAsync(value => value.Id == prepared.Id, ct);
            var receipt = StageCompletion(db, stage); await db.SaveChangesAsync(ct); return receipt;
        }
        public async Task<string> ParentSnapshotAsync(CancellationToken ct)
        {
            await using var db = Open(); await using var central = await Source.ControlPlanes.OpenAsync(ct);
            return JsonSerializer.Serialize(new
            {
                Jobs = await db.ArtimationJobs.AsNoTracking().OrderBy(value => value.Id).Select(value => new
                { value.Id, value.TargetOrganizationId, value.AssessmentId, value.ExecutionBindingId, value.ExecutionId,
                    value.CorrelationId, value.State, value.AttemptCount, value.BindingFingerprint, value.ConcurrencyToken }).ToArrayAsync(ct),
                Attempts = await db.ArtimationJobAttempts.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
                Bindings = await db.ArtimationExecutionBindings.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
                Admissions = await db.ArtimationRunAdmissions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
                Invocations = await db.ArtimationActionInvocations.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
                Events = await db.ArtimationInvocationEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
                Transitions = await db.ArtimationJobTransitions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
                Audits = await db.ArtimationAuditEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
                ArtifactVersions = await db.ArtifactVersions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
                SourceVersions = await central.Db.ApplicationUserSyncSourceVersions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
                SourceBindings = await central.Db.ArtimationRunnerWorkloadBindings.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
                Capacity = await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct)
            });
        }
        public ValueTask DisposeAsync() => Central.DisposeAsync();
    }

    private sealed class OutputStageSaveBarrier : SaveChangesInterceptor
    {
        private int _arrivals;
        private readonly TaskCompletionSource<bool> _both = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<ArtimationInvocationOutputStage>().Any(value =>
                value.State is EntityState.Added or EntityState.Modified))
            {
                if (Interlocked.Increment(ref _arrivals) == 2) _both.TrySetResult(true);
                await _both.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            }
            return result;
        }
    }
}