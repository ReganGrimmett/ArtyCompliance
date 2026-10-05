using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Artimation.WebRunner;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Npgsql;
using Microsoft.Playwright;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private sealed class BrowserDeadlineClock(DateTime now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(now);
    }
    private sealed partial class RunnerOperationHarness
    {
        internal ArtimationRunnerLeaseOperationService WithBrowserClock(TimeProvider clock) => new(
            new(new(_central.Db, new(_central.Db)), _fixture.ControlPlanes, RuntimeScopes),
            new(new(_central.Db), new(_central.Db), _fixture.Authority),
            new(new(_fixture.Authority, clock), clock, null, null, _fixture.Authority), _fixture.Authority);
    }
    private sealed partial class Fixture
    {
        internal async Task PublishLiveBrowserRecipeAsync(CancellationToken ct, string browserAction)
        {
            CaptureRunnerType = ArtimationRunnerTypes.Web;
            await using var db = OpenTenant();
            var node = new Dictionary<string, object?> {
                ["id"]="root", ["type"]="action", ["actionType"]=browserAction,
                ["actionVersion"]=1, ["timeoutSeconds"]=30 };
            if (browserAction == "browser.extract-table")
            { node["selector"]="table"; node["outputKey"]="rowsAlias"; node["maxRows"]=3; node["maxColumns"]=2; node["maxBytes"]=1024; }
            else { node["fullPage"]=true; node["fileName"]="caller-name.exe"; }
            var graph = JsonSerializer.Serialize(new { graphVersion=2, entryNodeId="root", nodes=new[] {node} });
            await SeedManualArtifactAsync(db, ct, graph);
        }
    }

    [Fact]
    public Task PostgreSql_original_invocation_deadline_migration_is_narrow_reversible_and_preserves_used_history() =>
        RunStorageQuotaAsync(async (f, ct) =>
        {
            await using var db = f.Open();
            var assembly = db.GetService<IMigrationsAssembly>();
            var entry = Assert.Single(assembly.Migrations, value => value.Key.EndsWith("_Step241HOriginalInvocationDeadline", StringComparison.Ordinal));
            var migration = assembly.CreateMigration(entry.Value, db.Database.ProviderName!);
            var column = Assert.IsType<AddColumnOperation>(Assert.Single(migration.UpOperations));
            Assert.Equal("artimation_action_invocations", column.Table);
            Assert.Equal("AdmittedNotAfterUtc", column.Name);
            Assert.True(column.IsNullable); Assert.Null(column.DefaultValue);
            Assert.IsType<SqlOperation>(migration.DownOperations[0]);
            var migrations = db.Database.GetMigrations().ToArray();
            var index = Array.IndexOf(migrations, entry.Key);
            var before = await RunnerOperationHistoryAsync(f.Source, ct);
            await db.GetService<IMigrator>().MigrateAsync(migrations[index - 1], ct);
            await db.GetService<IMigrator>().MigrateAsync(migrations[^1], ct);
            Assert.Equal(before, await RunnerOperationHistoryAsync(f.Source, ct));
            Assert.False(db.Database.HasPendingModelChanges());
            await f.Runner.Service.StartAsync(f.Runner.Request, f.Source.Target, f.Runner.Lease.JobId,
                f.Runner.Lease.AttemptId, f.Runner.Envelope, ct);
            var next = await f.Runner.Service.AdmitNextAsync(f.Runner.Request, f.Source.Target, f.Runner.Lease.JobId,
                f.Runner.Lease.AttemptId, f.Runner.Envelope, ct);
            var admitted = Assert.Single(next.Actions);
            var persisted = await db.ArtimationActionInvocations.AsNoTracking().SingleAsync(ct);
            Assert.True(persisted.AdmittedNotAfterUtc <= admitted.Request.NotAfterUtc);
            before = await RunnerOperationHistoryAsync(f.Source, ct);
            var denied = await Assert.ThrowsAsync<PostgresException>(() => db.GetService<IMigrator>().MigrateAsync(migrations[index - 1], ct));
            Assert.Equal(PostgresErrorCodes.RaiseException, denied.SqlState);
            Assert.Equal(before, await RunnerOperationHistoryAsync(f.Source, ct));
            Assert.False(db.Database.HasPendingModelChanges());
        });
    [Fact]
    public Task PostgreSql_actual_browser_table_materializes_canonical_JSON_bytes_after_JSONB_round_trip() =>
        RunLiveOutputAsync(async (f, action, staging, ct) =>
        {
            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
            await using var context = await browser.NewContextAsync();
            var page = await context.NewPageAsync();
            await page.SetContentAsync("<table><tr><th>Name</th><th>Value</th></tr><tr><td>café</td><td>approved</td></tr></table>");
            await using var session = new PlaywrightWorkflowSession(page);
            var captured = await session.ExecuteAsync(action.Request, ct);
            Assert.True(captured.Succeeded, captured.FailureMessage);
            var native = Assert.Single(captured.CapturedOutputs!);
            Assert.Equal("table", native.OutputKey);
            f.Provider.VerifyStoredBytes = true;
            using var transport = NativeOutputTransport(f, action, staging, "none");
            var staged = await transport.StageOutputsAsync(NativeOutputLease(f, action), action.Request, captured, ct);
            await using var provider = f.Open();
            var original = await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target, f.StorageId, f.StorageHash, ct);
            var consumer = new ArtimationInvocationEvidenceMaterializationService(f.Source.RuntimeTenants,
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes, TimeProvider.System), f.Scopes(), f.Quota(), original.Storage);
            Assert.Equal(ArtimationScheduleStates.Succeeded, (await f.Runner.Service.CompleteInvocationAsync(f.Runner.Request,
                f.Source.Target, f.Runner.Lease.JobId, f.Runner.Lease.AttemptId, f.Runner.Envelope, staged, ct)).Decision.State);
            await f.Runner.WithEvidence(consumer).CompleteAsync(f.Runner.Request, f.Source.Target, f.Runner.Lease.JobId,
                f.Runner.Lease.AttemptId, f.Runner.Envelope, ct);
            await using var db = f.Open();
            var version = await db.ArtifactVersions.Include(x => x.Files).SingleAsync(ct);
            var invocation = await db.ArtimationActionInvocations.AsNoTracking().SingleAsync(ct);
            Assert.Equal($"arty-table-{invocation.InvocationKey[..24]}.json", Assert.Single(version.Files).FileName);
            Assert.Equal("application/json", version.ContentType);
            Assert.Equal(native.Sha256Hex, version.Sha256Hash);
            Assert.Equal(native.Content.LongLength, version.FileSizeBytes);
            Assert.Equal(ArtifactStorageStates.Quarantined, version.StorageState);
            using var bytes = JsonDocument.Parse(native.Content);
            Assert.Equal("café", bytes.RootElement.GetProperty("rows")[0][0].GetString());
            Assert.Equal(1, (await consumer.MaterializeAsync(f.Source.Target, f.Runner.Lease.JobId, ct))!.CompletedOutputCount);
            Assert.Single(await db.AssessmentObjectiveArtifactAssociations.ToArrayAsync(ct));
            Assert.Equal(1, f.Provider.CompleteCalls);
        }, assessment:true, operationTimeoutSeconds:150, tenantQuotaBytes:262144, browserCapture:true, browserAction:"browser.extract-table");
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_actual_browser_screenshot_materializes_exact_named_quarantined_evidence(bool byos) =>
        RunLiveOutputAsync(async (f, action, staging, ct) =>
        {
            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
            await using var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 320, Height = 180 } });
            var page = await context.NewPageAsync();
            await page.SetContentAsync("<html><body style='background:#eef'><h1>Controlled evidence</h1></body></html>");
            await using var session = new PlaywrightWorkflowSession(page);
            var capture = await session.ExecuteAsync(action.Request, ct);
            Assert.True(capture.Succeeded, capture.FailureMessage);
            var bytes = Assert.Single(capture.CapturedOutputs!).Content;
            Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, bytes.Take(8));
            f.Provider.VerifyStoredBytes = true;
            using var transport = NativeOutputTransport(f, action, staging, "lost-ack");
            var staged = await transport.StageOutputsAsync(NativeOutputLease(f, action), action.Request, capture, ct);
            var exactReplay = await transport.StageOutputsAsync(NativeOutputLease(f, action), action.Request, capture, ct);
            Assert.Equal(staged.OutputsJson, exactReplay.OutputsJson);
            Assert.Null(staged.CapturedOutputs);
            Assert.DoesNotContain("caller-name", staged.OutputsJson);
            Assert.DoesNotContain(Convert.ToBase64String(bytes), JsonSerializer.Serialize(staged));

            var tampered = JsonNode.Parse(staged.OutputsJson)!.AsObject();
            tampered["file"]!["bytes"] = bytes.Length + 1;
            var denied = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
                f.Runner.Service.CompleteInvocationAsync(f.Runner.Request, f.Source.Target, f.Runner.Lease.JobId,
                    f.Runner.Lease.AttemptId, f.Runner.Envelope, staged with { OutputsJson = tampered.ToJsonString() }, ct));
            Assert.Equal("artimation.invocation.output_staging.invalid", denied.Code);

            await using (var history = f.Open())
            {
                var originalInvocation = await history.ArtimationActionInvocations.AsNoTracking().SingleAsync(ct);
                Assert.NotNull(originalInvocation.AdmittedNotAfterUtc);
                var originalAttempt = await history.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
                var justLate = originalInvocation.AdmittedNotAfterUtc!.Value.AddMilliseconds(1);
                Assert.True(justLate < originalAttempt.LeaseExpiresAtUtc);
                var late = f.Runner.WithBrowserClock(new BrowserDeadlineClock(justLate));
                var lateDenied = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
                    late.CompleteInvocationAsync(f.Runner.Request, f.Source.Target, f.Runner.Lease.JobId,
                        f.Runner.Lease.AttemptId, f.Runner.Envelope, staged, ct));
                Assert.Equal("artimation.invocation.output_staging.invalid", lateDenied.Code);
                Assert.Equal(ArtimationInvocationStates.Running,
                    (await history.ArtimationActionInvocations.AsNoTracking().SingleAsync(ct)).State);
                Assert.Empty(await history.ArtifactVersions.ToArrayAsync(ct));
            }
            await using var provider = f.Open();
            var original = await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target, f.StorageId, f.StorageHash, ct);
            var consumer = new ArtimationInvocationEvidenceMaterializationService(f.Source.RuntimeTenants,
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes, TimeProvider.System), f.Scopes(), f.Quota(), original.Storage);
            var success = await f.Runner.Service.CompleteInvocationAsync(f.Runner.Request, f.Source.Target, f.Runner.Lease.JobId,
                f.Runner.Lease.AttemptId, f.Runner.Envelope, staged, ct);
            Assert.Equal(ArtimationScheduleStates.Succeeded, success.Decision.State);
            Assert.Equal(ArtimationJobStates.Succeeded, (await f.Runner.WithEvidence(consumer).CompleteAsync(f.Runner.Request,
                f.Source.Target, f.Runner.Lease.JobId, f.Runner.Lease.AttemptId, f.Runner.Envelope, ct)).State);

            await using var db = f.Open();
            var invocation = await db.ArtimationActionInvocations.AsNoTracking().SingleAsync(ct);
            Assert.True(invocation.AdmittedNotAfterUtc <= action.Request.NotAfterUtc);
            Assert.True(invocation.AdmittedNotAfterUtc > invocation.StartedAtUtc);
            var expectedName = $"arty-screenshot-{invocation.InvocationKey[..24]}.png";
            var stage = await db.ArtimationInvocationOutputStages.AsNoTracking().SingleAsync(ct);
            var version = await db.ArtifactVersions.Include(x => x.Files).SingleAsync(ct);
            var file = Assert.Single(version.Files);
            Assert.Equal(ArtifactStorageStates.Quarantined, version.StorageState);
            Assert.Equal("image/png", version.ContentType);
            Assert.Equal(expectedName, file.FileName);
            Assert.Equal(bytes.LongLength, file.FileSizeBytes);
            Assert.Equal(Assert.Single(capture.CapturedOutputs!).Sha256Hex, version.Sha256Hash);
            Assert.Equal(f.Source.Target, (await db.Artifacts.SingleAsync(x => x.Id == version.ArtifactId, ct)).OwnerOrganizationId);
            Assert.Single(await db.ArtifactMalwareScans.ToArrayAsync(ct));
            Assert.Single(await db.AssessmentArtifactAssociations.ToArrayAsync(ct));
            Assert.Single(await db.AssessmentObjectiveArtifactAssociations.ToArrayAsync(ct));
            Assert.Equal(ArtifactStorageQuotaReservationStates.Materialized,
                (await db.ArtifactStorageAdmissionReservations.SingleAsync(ct)).State);
            Assert.Equal(f.StorageId, stage.StorageBindingId);
            Assert.True(stage.ExpiresAtUtc <= invocation.AdmittedNotAfterUtc);
            var materialized = await consumer.MaterializeAsync(f.Source.Target, f.Runner.Lease.JobId, ct);
            Assert.Equal(1, materialized!.CompletedOutputCount);
            Assert.Equal(1, await db.ArtifactVersions.CountAsync(ct));
            Assert.Equal(1, f.Provider.CompleteCalls);
            Assert.Equal(0, f.Provider.DeleteCalls + f.Provider.AbortCalls);
        }, assessment: true, operationTimeoutSeconds: 150, byos: byos, tenantQuotaBytes: 262144, browserCapture: true);
}