using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
using RuntimePrimitives = Arty.Api.Tests.Artimation.ArtimationProviderScriptRuntimeFixture;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationConnectionSourceAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_provider_script_approved_jsonb_and_microsecond_chain_delivers_after_fresh_context_reload() =>
        RunProviderScriptAsync(async (f, ct) =>
        {
            var before = await ProviderTargetHistoryAsync(f, ct);
            await using (var owner = f.OpenOwner())
            {
                var validation = await owner.ArtimationScriptValidationSnapshots.AsNoTracking().SingleAsync(ct);
                var test = await owner.ArtimationScriptTestSnapshots.AsNoTracking().SingleAsync(ct);
                Assert.Equal(0, validation.ValidatedAtUtc.Ticks % 10);
                Assert.Equal(0, test.TestedAtUtc.Ticks % 10);
                Assert.Equal(DateTimeKind.Utc, validation.ValidatedAtUtc.Kind);
                Assert.Equal(DateTimeKind.Utc, test.TestedAtUtc.Kind);
                Assert.Equal(f.Script.ValidationSnapshotId, validation.Id);
                Assert.Equal(f.Script.TestSnapshotId, test.Id);
                Assert.Equal(f.Target, test.TargetOrganizationId);
                Assert.Equal(f.Source.RuntimeFingerprint, test.ConnectionFingerprint);
                Assert.Empty(await owner.ArtimationJobs.AsNoTracking().ToArrayAsync(ct));
            }
            ArtimationNativeActionRequest bound;
            await using (var restart = f.OpenTarget()) bound = await f.Binder.BindAsync(restart, f.Lease, f.Request, ct);
            Assert.NotEqual(f.Target, f.Owner);
            Assert.Equal(f.Target, bound.TargetOrganizationId);
            Assert.Equal(f.Owner, bound.ActorOrganizationId);
            Assert.Equal(f.Owner, bound.PowerShell!.ScriptOwnerOrganizationId);
            Assert.Equal(f.Script.ScriptVersionId, bound.PowerShell.ScriptVersionId);
            Assert.Equal(f.Script.PublicationFingerprint, bound.PowerShell.ScriptPublicationFingerprint);
            Assert.Equal(f.Source.RuntimeId, bound.PowerShell.ConnectionId);
            Assert.Equal(f.Source.RuntimeVersionId, bound.PowerShell.ConnectionVersionId);
            Assert.Equal(RuntimePrimitives.SourceText, Encoding.UTF8.GetString(Convert.FromBase64String(bound.PowerShell.ScriptContentBase64)));
            Assert.Equal(RuntimePrimitives.SyntheticSecret, Assert.Single(bound.PowerShell.EnvironmentVariables).Value);
            await using (var restart = f.OpenTarget()) await f.Resolver.RequireDeliveryAsync(restart, f.Target, f.Lease, bound, ct);
            Assert.Equal(1, f.Protector.UnprotectCalls);
            Assert.Equal(1, f.Secrets.Calls);
            Assert.All(f.Tenants.Opened, value => Assert.Equal(f.Owner, value));
            Assert.Equal(before, await ProviderTargetHistoryAsync(f, ct));
            await AssertProviderPrivatePayloadNotPersistedAsync(f, ct);
        });

    [Fact]
    public Task PostgreSql_provider_script_wrong_owner_script_node_and_original_lease_are_denied_before_private_scope() =>
        RunProviderScriptAsync(async (f, ct) =>
        {
            var before = await ProviderTargetHistoryAsync(f, ct);
            foreach (var selection in new[] { "owner", "script", "invocation", "lease", "runner" })
            {
                var request = f.Request;
                var lease = f.Lease;
                if (selection is "owner" or "script") request = request with { InputsJson = JsonSerializer.Serialize(new
                {
                    scriptOwnerOrganizationId = selection == "owner" ? Guid.NewGuid() : f.Owner,
                    scriptDefinitionId = selection == "script" ? Guid.NewGuid() : f.Script.ScriptDefinitionId,
                    scriptVersionId = f.Script.ScriptVersionId, parameters = new { TenantId = f.Target.ToString("D") }
                }) };
                if (selection == "invocation") request = request with { InvocationId = Guid.NewGuid() };
                if (selection == "lease") lease = lease with { LeaseToken = Guid.NewGuid() };
                if (selection == "runner") lease = lease with { RunnerInstanceId = Guid.NewGuid() };
                await using var db = f.OpenTarget();
                AssertProviderDenied(await Assert.ThrowsAsync<ArtimationJobTenantException>(() => f.Resolver.ResolveAsync(db, f.Target, lease, request, ct)));
            }
            // Corrupt only this synthetic journal through SQL to prove compiled node selection is checked,
            // while leaving the append-only EF history guard enabled for every production write.
            await using (var connection = await f.Source.OpenConnectionAsync(true, ct))
            await using (var command = connection.CreateCommand())
            {
                command.CommandTimeout = 15;
                command.CommandText = """UPDATE artimation_action_invocations SET "NodeId" = @node WHERE "Id" = @id""";
                command.Parameters.AddWithValue("node", "unknown-script-node"); command.Parameters.AddWithValue("id", f.Request.InvocationId);
                Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
            }
            try
            {
                await using var db = f.OpenTarget();
                AssertProviderDenied(await Assert.ThrowsAsync<ArtimationJobTenantException>(() => f.Resolver.ResolveAsync(db, f.Target, f.Lease, f.Request, ct)));
            }
            finally
            {
                await using var connection = await f.Source.OpenConnectionAsync(true, ct);
                await using var command = connection.CreateCommand();
                command.CommandTimeout = 15; command.CommandText = """UPDATE artimation_action_invocations SET "NodeId" = @node WHERE "Id" = @id""";
                command.Parameters.AddWithValue("node", "first"); command.Parameters.AddWithValue("id", f.Request.InvocationId);
                Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
            }
            Assert.Empty(f.Tenants.Opened); Assert.Equal(0, f.Protector.UnprotectCalls); Assert.Equal(0, f.Secrets.Calls);
            Assert.Equal(before, await ProviderTargetHistoryAsync(f, ct));
            await AssertProviderPrivatePayloadNotPersistedAsync(f, ct);
        });

    [Fact]
    public Task PostgreSql_provider_script_corrupted_approval_and_protected_content_fail_closed_without_new_receipts() =>
        RunProviderScriptAsync(async (f, ct) =>
        {
            var before = await ProviderTargetHistoryAsync(f, ct);
            DateTime timestamp;
            await using (var owner = f.OpenOwner()) timestamp = (await owner.ArtimationScriptValidationSnapshots.AsNoTracking().SingleAsync(ct)).ValidatedAtUtc;
            await using (var connection = await f.OpenOwnerConnectionAsync(ct))
            await using (var command = connection.CreateCommand())
            {
                command.CommandTimeout = 15;
                command.CommandText = """UPDATE artimation_script_validation_snapshots SET "ValidatedAtUtc" = @timestamp WHERE "Id" = @id""";
                command.Parameters.AddWithValue("timestamp", timestamp.AddTicks(10)); command.Parameters.AddWithValue("id", f.Script.ValidationSnapshotId);
                Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
            }
            await using (var db = f.OpenTarget())
                AssertProviderDenied(await Assert.ThrowsAsync<ArtimationJobTenantException>(() => f.Resolver.ResolveAsync(db, f.Target, f.Lease, f.Request, ct)));
            Assert.Equal(0, f.Protector.UnprotectCalls);
            await using (var connection = await f.OpenOwnerConnectionAsync(ct))
            {
                await using var restore = connection.CreateCommand(); restore.CommandTimeout = 15;
                restore.CommandText = """UPDATE artimation_script_validation_snapshots SET "ValidatedAtUtc" = @timestamp WHERE "Id" = @id""";
                restore.Parameters.AddWithValue("timestamp", timestamp); restore.Parameters.AddWithValue("id", f.Script.ValidationSnapshotId);
                Assert.Equal(1, await restore.ExecuteNonQueryAsync(ct));
                await using var corrupt = connection.CreateCommand(); corrupt.CommandTimeout = 15;
                corrupt.CommandText = """UPDATE artimation_script_versions SET "ContentCiphertext" = @ciphertext WHERE "Id" = @id""";
                corrupt.Parameters.AddWithValue("ciphertext", Convert.ToBase64String(Encoding.UTF8.GetBytes("corrupted synthetic content")));
                corrupt.Parameters.AddWithValue("id", f.Script.ScriptVersionId); Assert.Equal(1, await corrupt.ExecuteNonQueryAsync(ct));
            }
            await using (var db = f.OpenTarget())
                AssertProviderDenied(await Assert.ThrowsAsync<ArtimationJobTenantException>(() => f.Resolver.ResolveAsync(db, f.Target, f.Lease, f.Request, ct)));
            Assert.Equal(1, f.Protector.UnprotectCalls); Assert.Equal(0, f.Secrets.Calls);
            Assert.Equal(before, await ProviderTargetHistoryAsync(f, ct));
            await AssertProviderPrivatePayloadNotPersistedAsync(f, ct);
        });
    [Fact]
    public Task PostgreSql_provider_script_retirement_during_gated_unprotect_denies_private_delivery_and_disposes_owner() =>
        RunProviderScriptAsync(async (f, ct) =>
        {
            var before = await ProviderTargetHistoryAsync(f, ct);
            var gate = new RuntimePrimitives.Gate(); f.Protector.Gate = gate;
            await using var db = f.OpenTarget();
            var pending = f.Resolver.ResolveAsync(db, f.Target, f.Lease, f.Request, ct);
            try
            {
                await RequireProviderGateAsync(f, gate, pending, ct);
                Assert.Equal(1, f.Tenants.ActiveScopes);
                await f.RetireAsync(f.Script.ScriptDefinitionId, ct);
                gate.Release.TrySetResult(true);
                AssertProviderDenied(await Assert.ThrowsAsync<ArtimationJobTenantException>(() => pending.WaitAsync(TimeSpan.FromSeconds(15), ct)));
            }
            finally { gate.Release.TrySetResult(true); await Record.ExceptionAsync(async () => await pending.WaitAsync(TimeSpan.FromSeconds(15))); }
            Assert.Equal(1, f.Protector.UnprotectCalls); Assert.Equal(0, f.Secrets.Calls);
            Assert.Equal(before, await ProviderTargetHistoryAsync(f, ct));
            await AssertProviderPrivatePayloadNotPersistedAsync(f, ct);
        });

    [Fact]
    public Task PostgreSql_provider_owner_revocation_during_target_secret_resolution_denies_payload_after_last_private_await() =>
        RunProviderScriptAsync(async (f, ct) =>
        {
            var before = await ProviderTargetHistoryAsync(f, ct);
            var gate = new RuntimePrimitives.Gate(); f.Secrets.Gate = gate;
            await using var db = f.OpenTarget();
            var pending = f.Binder.BindAsync(db, f.Lease, f.Request, ct);
            try
            {
                await RequireProviderGateAsync(f, gate, pending, ct);
                await f.DisableOwnerAsync(ct);
                gate.Release.TrySetResult(true);
                AssertProviderDenied(await Assert.ThrowsAsync<ArtimationJobTenantException>(() => pending.WaitAsync(TimeSpan.FromSeconds(15), ct)));
            }
            finally { gate.Release.TrySetResult(true); await Record.ExceptionAsync(async () => await pending.WaitAsync(TimeSpan.FromSeconds(15))); }
            Assert.Equal(1, f.Protector.UnprotectCalls); Assert.Equal(1, f.Secrets.Calls);
            Assert.Equal(before, await ProviderTargetHistoryAsync(f, ct));
            await AssertProviderPrivatePayloadNotPersistedAsync(f, ct);
        });

    [Fact]
    public Task PostgreSql_provider_final_batch_rechecks_earlier_script_retired_during_later_metadata_approval() =>
        RunProviderScriptAsync(async (f, ct) =>
        {
            var before = await ProviderTargetHistoryAsync(f, ct);
            var prepared = new List<ArtimationNativeActionRequest>();
            foreach (var request in f.Requests)
            {
                await using var restart = f.OpenTarget();
                prepared.Add(await f.Binder.BindAsync(restart, f.Lease, request, ct));
            }
            Assert.Equal(2, prepared.Count);
            var first = f.Script;
            var later = f.SecondScript!;
            // Sort the actual request batch to ensure first is already approved before the later query is gated.
            prepared = prepared.OrderBy(value => value.PowerShell!.ScriptVersionId == first.ScriptVersionId ? 0 : 1).ToList();
            Assert.Equal(later.ScriptVersionId, prepared[1].PowerShell!.ScriptVersionId);
            var unprotectCalls = f.Protector.UnprotectCalls; var secretCalls = f.Secrets.Calls;
            var gate = new RuntimePrimitives.Gate(); f.MetadataGate.Arm(later.ValidationSnapshotId, gate);
            await using var target = f.OpenTarget();
            var pending = f.Resolver.RequireDeliveriesAsync(target, f.Target, f.Lease, prepared, ct);
            try
            {
                await RequireProviderGateAsync(f, gate, pending, ct);
                Assert.Equal(1, f.Tenants.ActiveScopes);
                await f.RetireAsync(first.ScriptDefinitionId, ct);
                gate.Release.TrySetResult(true);
                AssertProviderDenied(await Assert.ThrowsAsync<ArtimationJobTenantException>(() => pending.WaitAsync(TimeSpan.FromSeconds(15), ct)));
            }
            finally { gate.Release.TrySetResult(true); await Record.ExceptionAsync(async () => await pending.WaitAsync(TimeSpan.FromSeconds(15))); }
            Assert.Equal(unprotectCalls, f.Protector.UnprotectCalls); Assert.Equal(secretCalls, f.Secrets.Calls);
            Assert.Equal(before, await ProviderTargetHistoryAsync(f, ct));
            await AssertProviderPrivatePayloadNotPersistedAsync(f, ct);
        }, parallel: true);

    [Fact]
    public Task PostgreSql_provider_source_only_resolve_rechecks_script_after_final_target_authority_await() =>
        RunProviderScriptAsync(async (f, ct) =>
        {
            var before = await ProviderTargetHistoryAsync(f, ct);
            var gate = new RuntimePrimitives.Gate();
            f.RuntimeAuthority.GateOnCall = 2; f.RuntimeAuthority.Gate = gate;
            await using var target = f.OpenTarget();
            var pending = f.Resolver.ResolveAsync(target, f.Target, f.Lease, f.Request, ct);
            try
            {
                await RequireProviderGateAsync(f, gate, pending, ct);
                Assert.Equal(1, f.Protector.UnprotectCalls);
                await f.RetireAsync(f.Script.ScriptDefinitionId, ct);
                gate.Release.TrySetResult(true);
                AssertProviderDenied(await Assert.ThrowsAsync<ArtimationJobTenantException>(() => pending.WaitAsync(TimeSpan.FromSeconds(15), ct)));
            }
            finally { gate.Release.TrySetResult(true); await Record.ExceptionAsync(async () => await pending.WaitAsync(TimeSpan.FromSeconds(15))); }
            Assert.Equal(0, f.Secrets.Calls);
            Assert.Equal(before, await ProviderTargetHistoryAsync(f, ct));
            await AssertProviderPrivatePayloadNotPersistedAsync(f, ct);
        });

    [Fact]
    public Task PostgreSql_provider_owner_scope_outage_is_retryable_and_cancellation_disposes_open_private_scope() =>
        RunProviderScriptAsync(async (f, ct) =>
        {
            var before = await ProviderTargetHistoryAsync(f, ct);
            f.Tenants.Unavailable = true;
            await using (var target = f.OpenTarget())
                AssertProviderDenied(await Assert.ThrowsAsync<ArtimationJobTenantException>(() => f.Resolver.ResolveAsync(target, f.Target, f.Lease, f.Request, ct)), 503);
            Assert.Empty(f.Tenants.Opened); Assert.Equal(0, f.Protector.UnprotectCalls); Assert.Equal(0, f.Secrets.Calls);
            f.Tenants.Unavailable = false;
            await using (var retry = f.OpenTarget())
                Assert.Equal(RuntimePrimitives.SourceText, (await f.Resolver.ResolveAsync(retry, f.Target, f.Lease, f.Request, ct)).Content);
            Assert.Equal(0, f.Tenants.ActiveScopes);
            var gate = new RuntimePrimitives.Gate(); f.Protector.Gate = gate;
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct);
            await using var targetDb = f.OpenTarget();
            var pending = f.Resolver.ResolveAsync(targetDb, f.Target, f.Lease, f.Request, cancellation.Token);
            try
            {
                await RequireProviderGateAsync(f, gate, pending, ct);
                Assert.Equal(1, f.Tenants.ActiveScopes);
                cancellation.Cancel();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.WaitAsync(TimeSpan.FromSeconds(15), ct));
            }
            finally { gate.Release.TrySetResult(true); await Record.ExceptionAsync(async () => await pending.WaitAsync(TimeSpan.FromSeconds(15))); }
            Assert.Equal(0, f.Secrets.Calls);
            Assert.Equal(before, await ProviderTargetHistoryAsync(f, ct));
            await AssertProviderPrivatePayloadNotPersistedAsync(f, ct);
        });
    private static async Task RequireProviderGateAsync(ProviderScriptRuntimeSetup f,
        RuntimePrimitives.Gate gate, Task pending, CancellationToken ct)
    {
        var first = await Task.WhenAny(gate.Entered.Task, pending).WaitAsync(TimeSpan.FromSeconds(15), ct);
        if (first == gate.Entered.Task) return;
        var error = await Record.ExceptionAsync(() => pending);
        var outcome = error is ArtimationJobTenantException denied
            ? $"status={denied.StatusCode};code={denied.Code}"
            : $"outcome={error?.GetType().Name ?? "Completed"}";
        throw new Xunit.Sdk.XunitException($"Provider runtime ended before its gate: {outcome};" +
            $"connectionChecks={f.RuntimeAuthority.Calls};unprotectCalls={f.Protector.UnprotectCalls};secretCalls={f.Secrets.Calls}.");
    }
}
