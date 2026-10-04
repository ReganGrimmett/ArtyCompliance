using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData("intact")]
    [InlineData("occurrence")]
    [InlineData("receipt")]
    public Task PostgreSql_scheduled_metadata_receipt_seal_requires_exact_occurrence_without_current_creator_authority(string corruption) => RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct);
        await using (var db = f.OpenTenant()) await OccurrenceService(f, clock).AdmitScheduledAsync(db, f.Target, OccurrenceCommand(schedule), ct);
        await using (var db = f.OpenTenant())
        {
            var root = await db.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct);
            await OccurrenceManagement(f, clock).RetireAsync(db, f.Target, new(root.Id, root.ConcurrencyToken), OccurrenceCurrent(subject), ct);
            db.ChangeTracker.Clear();
            (await db.ArtimationConnections.SingleAsync(v => v.Id == f.RuntimeId, ct)).Status = "Disabled"; await db.SaveChangesAsync(ct);
            if (corruption != "intact") await db.Database.ExecuteSqlRawAsync("DELETE FROM artimation_run_schedule_occurrences", ct);
            if (corruption == "receipt") await db.Database.ExecuteSqlRawAsync("DELETE FROM artimation_run_admissions", ct);
        }
        await using (var central = f.OpenActorControl())
        { (await central.ThirdPartyAccessGrants.SingleAsync(ct)).IsActive = false; await central.SaveChangesAsync(ct); }
        await using var restart = f.OpenTenant();
        var job = await restart.ArtimationJobs.AsNoTracking().Include(v => v.ExecutionBinding).SingleAsync(ct);
        var binding = job.ExecutionBinding;
        var plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(job.ExecutablePlanJson!, job.ExecutablePlanFingerprint!, binding.RunnerType, binding.ServiceType);
        var restored = ArtimationRuntimeContextRules.Restore(plan, job.SchedulingContractVersion, job.SchedulingLimitsJson,
            job.InitialVariablesJson, job.ExecutionContractFingerprint, job.RuntimeContextFingerprint);
        var policy = ArtimationOrchestrationRules.NormalizePolicy(job.RunnerType, job.MaxAttempts, job.RetryBaseDelaySeconds, job.TimeoutSeconds);
        var before = await OccurrenceDurableHistoryAsync(f, ct);
        if (corruption != "intact")
            await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => ArtimationRunAdmissionService.RequireHistoricalReceiptAsync(restart, job, binding, policy, restored.Context, ct));
        else await ArtimationRunAdmissionService.RequireHistoricalReceiptAsync(restart, job, binding, policy, restored.Context, ct);
        Assert.False(restart.ChangeTracker.HasChanges()); Assert.Equal(before, await OccurrenceDurableHistoryAsync(f, ct));
    });
}