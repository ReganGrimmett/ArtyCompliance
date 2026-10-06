using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationInvocationOutputStageFoundationTests
{
    [Fact]
    public async Task Output_stage_accepts_the_same_bounded_runner_version_as_runner_registration()
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync();
        var maximum = new string('v', ArtimationProtocol.MaximumApplicationVersionLength);

        Assert.Equal(maximum, ArtimationInvocationOutputRules.Normalize(
            f.Admission with { RunnerApplicationVersion = maximum }).RunnerApplicationVersion);

        var error = Assert.Throws<ArtimationInvocationOutputValidationException>(() =>
            ArtimationInvocationOutputRules.Normalize(f.Admission with
            {
                RunnerApplicationVersion = maximum + "v"
            }));
        Assert.Equal("artimation.output_stage.runner.invalid", error.Code);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(7)]
    public async Task Nondefault_part_plan_survives_restart_with_exact_bounded_part_coverage(int partSizeBytes)
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync(partSizeBytes: partSizeBytes);
        var receipt = await f.CompleteAsync();
        await using var restart = f.Open();
        var read = await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(restart, f.Target,
            new(receipt.StageId, receipt.ReceiptFingerprint));
        Assert.Equal(partSizeBytes, read.Admission.PartSizeBytes);
        Assert.Equal((f.Bytes.Length - 1) / partSizeBytes + 1, read.Admission.PartCount);
        var stage = await restart.ArtimationInvocationOutputStages.AsNoTracking().SingleAsync();
        Assert.Equal(partSizeBytes, stage.PartSizeBytes);
        Assert.Equal(read.Admission.PartCount, stage.PartCount);
        var parts = await restart.ArtimationInvocationOutputParts.AsNoTracking().OrderBy(value => value.PartNumber).ToArrayAsync();
        Assert.Equal(stage.PartCount, parts.Length);
        Assert.Equal(f.Bytes.Length, parts.Sum(value => value.FileSizeBytes));
        Assert.Throws<ArtimationInvocationOutputValidationException>(() =>
            ArtimationInvocationOutputRules.Normalize(f.Admission with { PartCount = f.Admission.PartCount + 1 }));
        stage.PartSizeBytes++;
        Assert.Throws<ArtimationInvocationOutputValidationException>(() => ArtimationInvocationOutputStageReader.ReadStage(stage));
    }

    [Fact]
    public async Task Genuine_provider_execution_stored_receipt_round_trips_exact_target_workload_and_original_storage_without_artifacts()
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync();
        var original = await SnapshotAsync(f);
        var receipt = await f.CompleteAsync();
        await using var restart = f.Open();
        var read = await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(restart, f.Target,
            new(receipt.StageId, receipt.ReceiptFingerprint));
        Assert.Equal(f.Target, read.Admission.TargetOrganizationId);
        Assert.NotEqual(f.Runtime.Owner, f.Target);
        Assert.Equal(f.Admission.WorkloadBindingId, read.Admission.WorkloadBindingId);
        Assert.Equal(f.Admission.WorkloadIdentityFingerprint, read.Admission.WorkloadIdentityFingerprint);
        Assert.Equal(f.Lease.AttemptId, read.Admission.AttemptId);
        Assert.Equal(f.Admission.StorageBindingId, read.Admission.StorageBindingId);
        Assert.Equal(f.Admission.StorageBindingFingerprint, read.Admission.StorageBindingFingerprint);
        Assert.Equal(ArtimationInvocationOutputRules.ObjectKey(f.Admission), read.Object.ObjectKey);
        Assert.Equal(f.Admission.Output.Sha256Hex, read.Object.Sha256Hex);
        Assert.Equal(f.Bytes.Length, read.Object.FileSizeBytes);
        Assert.Equal(original, await SnapshotAsync(f));
        var binding = await restart.ArtimationExecutionBindings.AsNoTracking()
            .SingleAsync(value => value.Id == f.Admission.ExecutionBindingId);
        Assert.Equal(f.Runtime.Owner, binding.ActorOrganizationId);
        Assert.Equal(f.Target, binding.TargetOrganizationId);
        Assert.Equal("ProviderDelegated", binding.AccessPath);
        Assert.NotNull(binding.AccessGrantId);
        Assert.Equal("Quarantined", (await restart.ArtimationInvocationOutputStages.AsNoTracking().SingleAsync()).State);
        Assert.Empty(await restart.Artifacts.ToArrayAsync());
    }

    [Fact]
    public async Task Receipt_lookup_rejects_wrong_target_missing_stage_and_forged_receipt_seal_without_mutating_history()
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync();
        var receipt = await f.CompleteAsync();
        var original = await SnapshotAsync(f);
        foreach (var selector in new[]
        {
            (Guid.NewGuid(), new ArtimationInvocationOutputReceiptReference(receipt.StageId, receipt.ReceiptFingerprint)),
            (f.Target, new ArtimationInvocationOutputReceiptReference(Guid.NewGuid(), receipt.ReceiptFingerprint)),
            (f.Target, new ArtimationInvocationOutputReceiptReference(receipt.StageId, new string('f', 64)))
        })
        {
            await using var read = f.Open();
            var denied = await Assert.ThrowsAsync<ArtimationInvocationOutputValidationException>(() =>
                ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(read, selector.Item1, selector.Item2));
            Assert.Equal("artimation.output_stage.provenance.invalid", denied.Code);
        }
        Assert.Equal(original, await SnapshotAsync(f));
    }

    [Fact]
    public async Task Historical_receipt_survives_source_and_workload_disable_without_live_authority_or_private_io()
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync();
        var receipt = await f.CompleteAsync();
        await f.Runtime.Manual.Source.RevokeAsync("source-disabled");
        var binding = await f.Central.ArtimationRunnerWorkloadBindings.SingleAsync(value => value.Id == f.Admission.WorkloadBindingId);
        binding.IsEnabled = false; binding.DisabledAtUtc = DateTime.UtcNow; binding.ConcurrencyToken = Guid.NewGuid();
        await f.Central.SaveChangesAsync();
        var guards = f.Runtime.Authority.Calls;
        var unprotect = f.Runtime.Protector.UnprotectCalls;
        var secrets = f.Runtime.SecretResolver.Calls;
        await using var read = f.Open();
        Assert.Equal(receipt.ReceiptFingerprint, (await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(
            read, f.Target, new(receipt.StageId, receipt.ReceiptFingerprint))).ReceiptFingerprint);
        Assert.Equal(guards, f.Runtime.Authority.Calls); Assert.Equal(unprotect, f.Runtime.Protector.UnprotectCalls);
        Assert.Equal(secrets, f.Runtime.SecretResolver.Calls);
    }

    [Fact]
    public async Task New_receipt_contract_uses_canonical_microseconds_without_changing_existing_binding_or_plan_seals()
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync();
        var value = f.Admission with { AdmittedAtUtc = f.Admission.AdmittedAtUtc.AddTicks(7),
            ExpiresAtUtc = f.Admission.ExpiresAtUtc.AddTicks(9),
            Output = f.Admission.Output with { ObservedAtUtc = f.Admission.Output.ObservedAtUtc.AddTicks(6) } };
        var normalized = ArtimationInvocationOutputRules.Normalize(value);
        Assert.Equal(f.Admission.AdmittedAtUtc, normalized.AdmittedAtUtc);
        Assert.Equal(f.Admission.ExpiresAtUtc, normalized.ExpiresAtUtc);
        Assert.Equal(f.Admission.Output.ObservedAtUtc, normalized.Output.ObservedAtUtc);
        var json = ArtimationInvocationOutputRules.SerializeAdmission(value);
        var restored = ArtimationInvocationOutputRules.ReadAdmission(json);
        Assert.Equal(ArtimationInvocationOutputRules.ComputeAdmissionFingerprint(f.Admission),
            ArtimationInvocationOutputRules.ComputeAdmissionFingerprint(restored));
        Assert.Equal(f.Admission.BindingFingerprint, restored.BindingFingerprint);
        Assert.Equal(f.Admission.PlanFingerprint, restored.PlanFingerprint);
        var reference = new ArtimationInvocationOutputReceiptReference(value.StageId, new string('a', 64));
        var referenceJson = JsonSerializer.Serialize(reference);
        foreach (var property in new[] { "LeaseToken", "ActorOrganizationId", "TargetOrganizationId", "StorageBindingId", "CredentialReference", "ObjectKey" })
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ArtimationInvocationOutputReceiptReference>(
                referenceJson[..^1] + ",\"" + property + "\":\"forbidden\"}"));
    }

    [Fact]
    public async Task Legacy_attempt_null_workload_provenance_cannot_be_backfilled_by_new_stage_metadata()
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync(workload: false);
        var original = await SnapshotAsync(f);
        var error = await Assert.ThrowsAsync<ArtimationInvocationOutputValidationException>(() => f.AddAsync());
        Assert.Equal("artimation.output_stage.provenance.invalid", error.Code);
        await using var read = f.Open();
        var attempt = await read.ArtimationJobAttempts.AsNoTracking().SingleAsync(value => value.Id == f.Lease.AttemptId);
        Assert.Null(attempt.WorkloadBindingId); Assert.Null(attempt.WorkloadIdentityFingerprint);
        Assert.Empty(await read.ArtimationInvocationOutputStages.ToArrayAsync());
        Assert.Equal(original, await SnapshotAsync(f));
    }

    [Fact]
    public async Task Supported_cancellation_prevents_new_stage_without_rewriting_original_attempt_or_invocation()
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync();
        var job = await f.Db.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == f.Lease.JobId);
        await new ArtimationJobTenantService(f.Runtime.Manual.Source.Authority).CancelAsync(f.Db, f.Target,
            new(job.Id, job.ConcurrencyToken, f.Runtime.Manual.Source.Actor));
        f.Db.ChangeTracker.Clear();
        var original = await SnapshotAsync(f);
        Assert.Equal("artimation.output_stage.provenance.invalid",
            (await Assert.ThrowsAsync<ArtimationInvocationOutputValidationException>(() => f.AddAsync())).Code);
        Assert.Equal(original, await SnapshotAsync(f));
        await using var read = f.Open(); Assert.Empty(await read.ArtimationInvocationOutputStages.ToArrayAsync());
    }

    [Fact]
    public async Task Supported_failed_invocation_settlement_prevents_new_stage_without_forcing_job_success()
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync();
        var settled = await f.Runtime.Journal.CompleteAsync(f.Db, f.Target, f.Lease,
            new(f.Admission.InvocationId, f.Admission.AdmissionInvocationToken, false, "{}",
                "artimation.action.failed", "Synthetic bounded failure"));
        Assert.Equal(ArtimationInvocationStates.Failed, settled.State);
        f.Db.ChangeTracker.Clear(); var original = await SnapshotAsync(f);
        Assert.Equal("artimation.output_stage.provenance.invalid",
            (await Assert.ThrowsAsync<ArtimationInvocationOutputValidationException>(() => f.AddAsync())).Code);
        Assert.Equal(original, await SnapshotAsync(f));
        await using var read = f.Open(); Assert.Empty(await read.ArtimationInvocationOutputStages.ToArrayAsync());
    }

    [Fact]
    public async Task Completing_stage_without_all_accepted_parts_cannot_create_a_verified_receipt()
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync();
        var stage = await f.AddAsync();
        await f.TransitionAsync(stage.Id, ArtimationInvocationOutputStageStates.Uploading);
        await f.TransitionAsync(stage.Id, ArtimationInvocationOutputStageStates.Completing);
        var row = await f.Db.ArtimationInvocationOutputStages.SingleAsync();
        var verified = f.Admission.AdmittedAtUtc.AddMilliseconds(4);
        var observed = new ArtimationInvocationOutputObjectReceipt(1, row.Id, row.AdmissionFingerprint,
            ArtimationInvocationOutputRules.ObjectKey(f.Admission), null, f.Bytes.Length, f.Admission.Output.Sha256Hex, new string('a', 64), verified);
        row.State = "Quarantined"; row.UpdatedAtUtc = verified; row.CompletedAtUtc = verified; row.ConcurrencyToken = Guid.NewGuid();
        f.Db.ArtimationInvocationOutputStageReceipts.Add(new() { StageId = row.Id, TargetOrganizationId = f.Target, AdmissionFingerprint = row.AdmissionFingerprint,
            ObjectKey = observed.ObjectKey, FileSizeBytes = observed.FileSizeBytes, Sha256Hex = observed.Sha256Hex,
            PartsFingerprint = observed.PartsFingerprint, VerifiedAtUtc = verified, ReceiptFingerprint = ArtimationInvocationOutputRules.ComputeReceiptFingerprint(f.Admission, observed) });
        Assert.Equal("artimation.output_stage.provenance.invalid",
            (await Assert.ThrowsAsync<ArtimationInvocationOutputValidationException>(() => f.Db.SaveChangesAsync())).Code);
        await using var read = f.Open(); Assert.Equal("Completing", (await read.ArtimationInvocationOutputStages.SingleAsync()).State);
        Assert.Empty(await read.ArtimationInvocationOutputStageReceipts.ToArrayAsync());
    }

    [Theory]
    [InlineData("target")][InlineData("binding-id")][InlineData("execution")][InlineData("job")]
    [InlineData("attempt")][InlineData("runner")][InlineData("workload")][InlineData("workload-hash")]
    [InlineData("lease")][InlineData("invocation")][InlineData("invocation-token")][InlineData("invocation-key")]
    [InlineData("frame")][InlineData("node")][InlineData("action")][InlineData("action-version")]
    [InlineData("binding-hash")][InlineData("plan-hash")][InlineData("input-hash")][InlineData("expires-after-lease")]
    [InlineData("runner-version")][InlineData("runner-build")]
    public async Task New_stage_denies_forged_original_execution_and_invocation_pins(string change)
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync();
        var value = change switch
        {
            "target" => f.Admission with { TargetOrganizationId = Guid.NewGuid() },
            "binding-id" => f.Admission with { ExecutionBindingId = Guid.NewGuid() },
            "execution" => f.Admission with { ExecutionId = Guid.NewGuid() },
            "job" => f.Admission with { JobId = Guid.NewGuid() },
            "attempt" => f.Admission with { AttemptId = Guid.NewGuid() },
            "runner" => f.Admission with { RunnerInstanceId = Guid.NewGuid() },
            "workload" => f.Admission with { WorkloadBindingId = Guid.NewGuid() },
            "workload-hash" => f.Admission with { WorkloadIdentityFingerprint = new string('f', 64) },
            "lease" => f.Admission with { LeaseFingerprint = new string('f', 64) },
            "invocation" => f.Admission with { InvocationId = Guid.NewGuid() },
            "invocation-token" => f.Admission with { AdmissionInvocationToken = Guid.NewGuid() },
            "invocation-key" => f.Admission with { InvocationKey = new string('f', 64) },
            "frame" => f.Admission with { FramePath = "root/foreign", InvocationKey =
                ArtimationInvocationRules.InvocationKey(f.Admission.JobId, f.Admission.PlanFingerprint, "root/foreign") },
            "node" => f.Admission with { NodeId = "foreign" },
            "action" => f.Admission with { ActionType = "browser.click" },
            "action-version" => f.Admission with { ActionVersion = 99 },
            "binding-hash" => f.Admission with { BindingFingerprint = new string('f', 64) },
            "plan-hash" => f.Admission with { PlanFingerprint = new string('f', 64), InvocationKey =
                ArtimationInvocationRules.InvocationKey(f.Admission.JobId, new string('f', 64), f.Admission.FramePath) },
            "input-hash" => f.Admission with { InputFingerprint = new string('f', 64) },
            "runner-version" => f.Admission with { RunnerApplicationVersion = "99.0.0" },
            "runner-build" => f.Admission with { RunnerBuildSha256 = new string('f', 64) },
            _ => f.Admission with { ExpiresAtUtc = f.Admission.ExpiresAtUtc.AddSeconds(1) }
        };
        var original = await SnapshotAsync(f);
        var error = await Assert.ThrowsAsync<ArtimationInvocationOutputValidationException>(() => f.AddAsync(value));
        Assert.StartsWith("artimation.output_stage.", error.Code, StringComparison.Ordinal);
        await using var read = f.Open(); Assert.Empty(await read.ArtimationInvocationOutputStages.ToArrayAsync());
        Assert.Equal(original, await SnapshotAsync(f));
    }

    [Theory]
    [InlineData("stage-identity")][InlineData("stage-state")][InlineData("stage-delete")]
    [InlineData("part-hash")][InlineData("part-etag")][InlineData("part-delete")]
    [InlineData("receipt-key")][InlineData("receipt-hash")][InlineData("receipt-delete")]
    public async Task Completed_stage_parts_and_receipts_are_immutable_and_append_only(string change)
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync();
        var receipt = await f.CompleteAsync(); var original = await SnapshotAsync(f);
        if (change.StartsWith("stage-", StringComparison.Ordinal))
        {
            var row = await f.Db.ArtimationInvocationOutputStages.SingleAsync();
            if (change == "stage-identity") row.WorkloadBindingId = Guid.NewGuid();
            else if (change == "stage-state") row.State = "Uploading";
            else f.Db.Remove(row);
        }
        else if (change.StartsWith("part-", StringComparison.Ordinal))
        {
            var row = await f.Db.ArtimationInvocationOutputParts.SingleAsync();
            if (change == "part-hash") row.Sha256Hex = new string('f', 64);
            else if (change == "part-etag") row.ProviderETag = "foreign";
            else f.Db.Remove(row);
        }
        else
        {
            var row = await f.Db.ArtimationInvocationOutputStageReceipts.SingleAsync();
            if (change == "receipt-key") row.ObjectKey = "foreign";
            else if (change == "receipt-hash") row.ReceiptFingerprint = new string('f', 64);
            else f.Db.Remove(row);
        }
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Db.SaveChangesAsync());
        await using var read = f.Open();
        Assert.Equal(receipt.ReceiptFingerprint, (await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(
            read, f.Target, new(receipt.StageId, receipt.ReceiptFingerprint))).ReceiptFingerprint);
        Assert.Equal(original, await SnapshotAsync(f));
    }

    [Theory]
    [InlineData("early-receipt")][InlineData("backward")][InlineData("missing-receipt")]
    [InlineData("resurrect")][InlineData("unknown")]
    public async Task Transfer_history_rejects_early_completion_unknown_or_backward_transitions(string change)
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync();
        var stage = await f.AddAsync();
        if (change is "backward" or "missing-receipt") await f.TransitionAsync(stage.Id, "Uploading");
        if (change == "missing-receipt") await f.TransitionAsync(stage.Id, "Completing");
        if (change == "resurrect") await f.TransitionAsync(stage.Id, "Aborted");
        var before = await f.Db.ArtimationInvocationOutputStages.AsNoTracking().SingleAsync();
        var row = await f.Db.ArtimationInvocationOutputStages.SingleAsync();
        row.State = change switch { "backward" => "Created", "resurrect" => "Uploading", "unknown" => "Released", _ => "Quarantined" };
        row.UpdatedAtUtc = f.Admission.AdmittedAtUtc.AddMilliseconds(5); row.ConcurrencyToken = Guid.NewGuid();
        if (row.State == "Quarantined") row.CompletedAtUtc = row.UpdatedAtUtc;
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Db.SaveChangesAsync());
        await using var read = f.Open(); Assert.Equal(before.State, (await read.ArtimationInvocationOutputStages.SingleAsync()).State);
        Assert.Empty(await read.ArtimationInvocationOutputStageReceipts.ToArrayAsync());
    }

    [Theory]
    [InlineData("ordinal")][InlineData("bytes")][InlineData("hash")][InlineData("foreign-stage")]
    [InlineData("late")][InlineData("capability-url")]
    public async Task Accepted_parts_require_exact_shape_stage_and_time_without_live_storage_authority(string change)
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync();
        var stage = await f.AddAsync(); await f.TransitionAsync(stage.Id, "Uploading");
        var part = new ArtimationInvocationOutputPart { StageId = stage.Id, TargetOrganizationId = f.Target, PartNumber = 1, FileSizeBytes = f.Bytes.Length,
            Sha256Hex = f.Admission.Output.Sha256Hex, ProviderETag = "\"synthetic-etag\"",
            RecordedAtUtc = f.Admission.AdmittedAtUtc.AddMilliseconds(3) };
        if (change == "ordinal") part.PartNumber = 2;
        if (change == "bytes") part.FileSizeBytes--;
        if (change == "hash") part.Sha256Hex = "not-a-hash";
        if (change == "foreign-stage") part.StageId = Guid.NewGuid();
        if (change == "late") part.RecordedAtUtc = f.Admission.ExpiresAtUtc;
        if (change == "capability-url") part.ProviderETag = "https://storage.invalid/object?sig=synthetic";
        f.Db.ArtimationInvocationOutputParts.Add(part);
        if (change is "hash" or "capability-url")
            Assert.Equal("artimation.output_stage.part.invalid",
                (await Assert.ThrowsAsync<ArtimationInvocationOutputValidationException>(() => f.Db.SaveChangesAsync())).Code);
        else await Assert.ThrowsAsync<InvalidOperationException>(() => f.Db.SaveChangesAsync());
        await using var read = f.Open(); Assert.Empty(await read.ArtimationInvocationOutputParts.ToArrayAsync());
    }

    [Theory]
    [InlineData("stage")][InlineData("admission")][InlineData("key")][InlineData("bytes")]
    [InlineData("hash")][InlineData("expired")]
    public async Task Object_receipt_requires_exact_immutable_admission_and_verified_integrity(string change)
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync();
        var admission = ArtimationInvocationOutputRules.Normalize(f.Admission);
        var receipt = new ArtimationInvocationOutputObjectReceipt(1, admission.StageId,
            ArtimationInvocationOutputRules.ComputeAdmissionFingerprint(admission), ArtimationInvocationOutputRules.ObjectKey(admission),
            null, admission.Output.FileSizeBytes, admission.Output.Sha256Hex, new string('a', 64), admission.AdmittedAtUtc.AddMilliseconds(4));
        receipt = change switch
        {
            "stage" => receipt with { StageId = Guid.NewGuid() },
            "admission" => receipt with { AdmissionFingerprint = new string('f', 64) },
            "key" => receipt with { ObjectKey = "quarantine/foreign" },
            "bytes" => receipt with { FileSizeBytes = receipt.FileSizeBytes + 1 },
            "hash" => receipt with { Sha256Hex = new string('f', 64) },
            _ => receipt with { VerifiedAtUtc = admission.ExpiresAtUtc }
        };
        Assert.StartsWith("artimation.output_stage.", Assert.Throws<ArtimationInvocationOutputValidationException>(() =>
            ArtimationInvocationOutputRules.NormalizeReceipt(admission, receipt)).Code, StringComparison.Ordinal);
        await using var read = f.Open(); Assert.Empty(await read.ArtimationInvocationOutputStageReceipts.ToArrayAsync());
    }

    [Theory]
    [InlineData("""{"password":"synthetic"}""")]
    [InlineData("""{"nested":{"value":"secretref:synthetic"}}""")]
    [InlineData("""{"url":"https://storage.invalid/object?sig=synthetic"}""")]
    [InlineData("""{"url":"https://user:synthetic@storage.invalid/object"}""")]
    [InlineData("""{"source":"first","source":"second"}""")]
    [InlineData("""{"nested":[{"a":1,"a":2}]}""")]
    public async Task New_stage_metadata_rejects_credentials_capability_urls_and_ambiguous_json(string metadata)
    {
        await using var f = await ArtimationInvocationOutputStageFixture.CreateAsync();
        Assert.StartsWith("artimation.output_stage.", Assert.Throws<ArtimationInvocationOutputValidationException>(() =>
            ArtimationInvocationOutputRules.Normalize(f.Admission with { Output = f.Admission.Output with { SourceMetadataJson = metadata } })).Code,
            StringComparison.Ordinal);
        await using var read = f.Open(); Assert.Empty(await read.ArtimationInvocationOutputStages.ToArrayAsync());
    }

    private static async Task<string> SnapshotAsync(ArtimationInvocationOutputStageFixture f)
    {
        await using var read = f.Open();
        return JsonSerializer.Serialize(new
        {
            Job = await read.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == f.Lease.JobId),
            Attempt = await read.ArtimationJobAttempts.AsNoTracking().SingleAsync(value => value.Id == f.Lease.AttemptId),
            Invocation = await read.ArtimationActionInvocations.AsNoTracking().SingleAsync(value => value.Id == f.Admission.InvocationId),
            Events = await read.ArtimationInvocationEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(),
            Transitions = await read.ArtimationJobTransitions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(),
            Audits = await read.ArtimationAuditEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(),
            ArtifactVersions = await read.ArtifactVersions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync()
        });
    }
}
