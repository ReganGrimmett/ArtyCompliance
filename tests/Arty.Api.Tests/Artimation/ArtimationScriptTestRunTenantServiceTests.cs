using System.Text;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Secrets;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Windows;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class
    ArtimationScriptTestRunTenantServiceTests
{
    [Fact]
    public async Task Queue_pins_exact_validation_and_connection_without_secret()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        var run =
            await fixture.QueueAsync();

        Assert.Equal(
            fixture.ScriptDefinitionId,
            run.ScriptDefinitionId);

        Assert.Equal(
            fixture.ValidationId,
            run.ValidationSnapshotId);

        Assert.Equal(
            fixture.ConnectionVersion.Id,
            run.ConnectionVersionId);

        Assert.Equal(
            ArtimationScriptTestRunStates.Queued,
            run.State);

        var entity =
            await fixture.TenantDb
                .Set<ArtimationScriptTestRun>()
                .SingleAsync();

        Assert.DoesNotContain(
            "resolved-target-secret",
            entity.ParametersJson,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            fixture.ConnectionVersion
                .CredentialReference!,
            entity.ParametersJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Queue_rejects_local_resource_connection()
    {
        await using var fixture =
            await Fixture.CreateAsync(
                approvedFileRoots:
                    new[]
                    {
                        @"C:\Sensitive"
                    });

        var exception =
            await Assert.ThrowsAsync<
                ArtimationScriptTestRunException>(
                    fixture.QueueAsync);

        Assert.Equal(
            "artimation.script.test_run.local_resource_isolation_unavailable",
            exception.Code);
    }

    [Fact]
    public async Task Claim_uses_registered_runner_capacity_and_jit_secret()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        _ =
            await fixture.QueueAsync();

        var lease =
            await fixture.Service.ClaimNextAsync(
                fixture.TenantDb,
                new(
                    fixture.Owner,
                    fixture.Runner.RunnerInstanceId,
                    Guid.NewGuid()));

        Assert.NotNull(
            lease);

        Assert.Equal(
            fixture.Runner.RunnerInstanceId,
            lease!.Request.RunnerInstanceId);

        Assert.Equal(
            fixture.ConnectionVersion.Id,
            lease.Request.ConnectionVersionId);

        Assert.Equal(
            fixture.ValidationId,
            lease.Request.ValidationSnapshotId);

        Assert.Equal(
            fixture.Draft.Content,
            Encoding.UTF8.GetString(
                Convert.FromBase64String(
                    lease.Request
                        .ScriptContentBase64)));

        var secret =
            Assert.Single(
                lease.Request.EnvironmentVariables);

        Assert.Equal(
            "ARTY_SECRET_CREDENTIAL",
            secret.Name);

        Assert.Equal(
            "resolved-target-secret",
            secret.Value);

        var persisted =
            await fixture.TenantDb
                .Set<ArtimationScriptTestRun>()
                .SingleAsync();

        Assert.DoesNotContain(
            "resolved-target-secret",
            persisted.ParametersJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Successful_completion_records_existing_trusted_test_snapshot()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        _ =
            await fixture.QueueAsync();

        var lease =
            await fixture.Service.ClaimNextAsync(
                fixture.TenantDb,
                new(
                    fixture.Owner,
                    fixture.Runner.RunnerInstanceId,
                    Guid.NewGuid()));

        Assert.NotNull(
            lease);

        var manifest =
            JsonSerializer.Serialize(
                new
                {
                    outputs =
                        new[]
                        {
                            new
                            {
                                key =
                                    "users",
                                kind =
                                    ArtimationScriptOutputKinds.File,
                                fileName =
                                    "Entra_Users.csv",
                                contentType =
                                    "text/csv",
                                bytes =
                                    42,
                                sha256 =
                                    Hash('d')
                            }
                        }
                });

        var completed =
            await fixture.Service.CompleteAsync(
                fixture.TenantDb,
                new(
                    fixture.Owner,
                    lease!.Run.Id,
                    fixture.Runner.RunnerInstanceId,
                    lease.Run.AttemptId!.Value,
                    lease.LeaseToken,
                    lease.Run.ConcurrencyToken,
                    true,
                    manifest,
                    null));

        Assert.Equal(
            ArtimationScriptTestRunStates.Succeeded,
            completed.State);

        Assert.True(
            completed.TestSnapshotId.HasValue);

        var snapshot =
            await fixture.TenantDb
                .ArtimationScriptTestSnapshots
                .SingleAsync(
                    value =>
                        value.Id ==
                            completed.TestSnapshotId);

        Assert.True(
            snapshot.Succeeded);

        Assert.Equal(
            fixture.ValidationId,
            snapshot.ValidationSnapshotId);

        Assert.Equal(
            fixture.Runner.BuildSha256,
            snapshot.RunnerBuildSha256);
    }

    [Fact]
    public async Task Cancellation_forces_nonpublishable_failed_snapshot()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        _ =
            await fixture.QueueAsync();

        var lease =
            await fixture.Service.ClaimNextAsync(
                fixture.TenantDb,
                new(
                    fixture.Owner,
                    fixture.Runner.RunnerInstanceId,
                    Guid.NewGuid()));

        Assert.NotNull(
            lease);

        var cancel =
            await fixture.Service.CancelAsync(
                fixture.TenantDb,
                new(
                    fixture.ScriptDefinitionId,
                    fixture.Owner,
                    lease!.Run.Id,
                    lease.Run.ConcurrencyToken,
                    fixture.Actor));

        Assert.True(
            cancel.CancellationRequested);

        var completed =
            await fixture.Service.CompleteAsync(
                fixture.TenantDb,
                new(
                    fixture.Owner,
                    cancel.Id,
                    fixture.Runner.RunnerInstanceId,
                    lease.Run.AttemptId!.Value,
                    lease.LeaseToken,
                    cancel.ConcurrencyToken,
                    true,
                    """{"outputs":[]}""",
                    null));

        Assert.Equal(
            ArtimationScriptTestRunStates.Cancelled,
            completed.State);

        var snapshot =
            await fixture.TenantDb
                .ArtimationScriptTestSnapshots
                .SingleAsync(
                    value =>
                        value.Id ==
                            completed.TestSnapshotId);

        Assert.False(
            snapshot.Succeeded);

        Assert.Equal(
            "artimation.script.test.cancelled",
            snapshot.FailureCode);
    }

    [Fact]
    public async Task Wrong_runner_lease_cannot_complete()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        _ =
            await fixture.QueueAsync();

        var lease =
            await fixture.Service.ClaimNextAsync(
                fixture.TenantDb,
                new(
                    fixture.Owner,
                    fixture.Runner.RunnerInstanceId,
                    Guid.NewGuid()));

        Assert.NotNull(
            lease);

        var exception =
            await Assert.ThrowsAsync<
                ArtimationScriptTestRunException>(
                    () =>
                        fixture.Service.CompleteAsync(
                            fixture.TenantDb,
                            new(
                                fixture.Owner,
                                lease!.Run.Id,
                                fixture.Runner
                                    .RunnerInstanceId,
                                lease.Run.AttemptId!.Value,
                                Guid.NewGuid(),
                                lease.Run.ConcurrencyToken,
                                false,
                                null,
                                "test.failure")));

        Assert.Equal(
            "artimation.script.test_run.lease_mismatch",
            exception.Code);
    }

    [Theory]
    [InlineData("expired", false, "artimation.script.test_run.lease_expired")]
    [InlineData("expired", true, "artimation.script.test_run.lease_expired")]
    [InlineData("missing-lease", false, "artimation.script.test_run.lease_expired")]
    [InlineData("missing-lease", true, "artimation.script.test_run.lease_expired")]
    [InlineData("timeout", false, "artimation.script.test_run.timeout")]
    [InlineData("timeout", true, "artimation.script.test_run.timeout")]
    [InlineData("missing-start", false, "artimation.script.test_run.timeout")]
    [InlineData("missing-start", true, "artimation.script.test_run.timeout")]
    [InlineData("capacity-released", false, "artimation.script.test_run.capacity_lost")]
    [InlineData("capacity-released", true, "artimation.script.test_run.capacity_lost")]
    [InlineData("capacity-expired", false, "artimation.script.test_run.capacity_lost")]
    [InlineData("capacity-expired", true, "artimation.script.test_run.capacity_lost")]
    [InlineData("disabled", false, "artimation.script.test_run.runner_ineligible")]
    [InlineData("disabled", true, "artimation.script.test_run.runner_ineligible")]
    [InlineData("protocol", false, "artimation.script.test_run.runner_ineligible")]
    [InlineData("protocol", true, "artimation.script.test_run.runner_ineligible")]
    [InlineData("cloud", false, "artimation.script.test_run.runner_ineligible")]
    [InlineData("cloud", true, "artimation.script.test_run.runner_ineligible")]
    [InlineData("stale-runner", false, "artimation.script.test_run.runner_ineligible")]
    [InlineData("stale-runner", true, "artimation.script.test_run.runner_ineligible")]
    [InlineData("build", false, "artimation.script.test_run.runner_identity_changed")]
    [InlineData("build", true, "artimation.script.test_run.runner_identity_changed")]
    [InlineData("capacity-other-target", false, "artimation.script.test_run.capacity_lost")]
    [InlineData("capacity-other-target", true, "artimation.script.test_run.capacity_lost")]
    public async Task Lost_authority_cannot_renew_or_create_publishable_snapshot(
        string loss, bool heartbeat, string expectedCode)
    {
        await using var fixture = await Fixture.CreateAsync();
        var lease = await fixture.ClaimAsync();
        var run = await fixture.TenantDb.Set<ArtimationScriptTestRun>().SingleAsync();
        var runner = await fixture.ControlDb.ArtimationRunnerRegistrations.SingleAsync();
        var capacity = await fixture.ControlDb.ArtimationRunnerCapacityLeases.SingleAsync();
        switch (loss)
        {
            case "expired": run.LeaseExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1); break;
            case "missing-lease": run.LeaseExpiresAtUtc = null; break;
            case "timeout": run.StartedAtUtc = DateTime.UtcNow.AddSeconds(-run.TimeoutSeconds - 1); break;
            case "missing-start": run.StartedAtUtc = null; break;
            case "capacity-released": capacity.ReleasedAtUtc = DateTime.UtcNow; break;
            case "capacity-expired": capacity.ExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1); break;
            case "capacity-other-target": capacity.TargetOrganizationId = Guid.NewGuid(); break;
            case "disabled": runner.IsEnabled = false; break;
            case "protocol": runner.ProtocolVersion++; break;
            case "cloud": runner.AllowedCloudEnvironmentsJson = "[\"GCCHigh\"]"; break;
            case "stale-runner": runner.LastHeartbeatAtUtc = DateTime.UtcNow.AddMinutes(-3); break;
            case "build": runner.BuildSha256 = Hash('b'); break;
            default: throw new InvalidOperationException(loss);
        }
        await fixture.TenantDb.SaveChangesAsync();
        await fixture.ControlDb.SaveChangesAsync();
        var previousExpiry = run.LeaseExpiresAtUtc;
        var previousToken = run.ConcurrencyToken;

        var exception = await Assert.ThrowsAsync<ArtimationScriptTestRunException>(
            () => heartbeat
                ? fixture.HeartbeatAsync(lease)
                : fixture.CompleteAsync(lease));

        Assert.Equal(expectedCode, exception.Code);
        Assert.Equal(previousExpiry, run.LeaseExpiresAtUtc);
        Assert.Equal(previousToken, run.ConcurrencyToken);
        Assert.Equal(ArtimationScriptTestRunStates.Running, run.State);
        Assert.Empty(await fixture.TenantDb.ArtimationScriptTestSnapshots.ToArrayAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Another_target_cannot_renew_or_complete_owned_lease(bool heartbeat)
    {
        await using var fixture = await Fixture.CreateAsync();
        await using var otherTarget = await Fixture.CreateAsync();
        var lease = await fixture.ClaimAsync();
        var exception = await Assert.ThrowsAsync<ArtimationScriptTestRunException>(
            () => heartbeat
                ? fixture.HeartbeatAsync(lease, otherTarget.Owner)
                : fixture.CompleteAsync(lease, otherTarget.Owner));
        Assert.Equal("artimation.script.test_run.not_found", exception.Code);
        Assert.Empty(await fixture.TenantDb.ArtimationScriptTestSnapshots.ToArrayAsync());
        Assert.Empty(await otherTarget.TenantDb.ArtimationScriptTestSnapshots.ToArrayAsync());
    }

    [Fact]
    public async Task Heartbeat_is_capped_by_timeout_and_old_token_cannot_complete()
    {
        await using var fixture = await Fixture.CreateAsync();
        var lease = await fixture.ClaimAsync();
        var run = await fixture.TenantDb.Set<ArtimationScriptTestRun>().SingleAsync();
        run.StartedAtUtc = DateTime.UtcNow.AddSeconds(-run.TimeoutSeconds + 30);
        await fixture.TenantDb.SaveChangesAsync();
        var renewed = await fixture.HeartbeatAsync(lease);
        var deadline = run.StartedAtUtc.Value.AddSeconds(run.TimeoutSeconds);
        Assert.Equal(deadline, run.LeaseExpiresAtUtc);
        var capacity = await fixture.ControlDb.ArtimationRunnerCapacityLeases.SingleAsync();
        Assert.Equal(deadline, capacity.ExpiresAtUtc);
        Assert.NotEqual(lease.Run.ConcurrencyToken, renewed.ConcurrencyToken);

        var replay = await Assert.ThrowsAsync<ArtimationScriptTestRunException>(
            () => fixture.CompleteAsync(lease));
        Assert.Equal("artimation.script.test_run.concurrency", replay.Code);
        var completed = await fixture.CompleteAsync(lease with { Run = renewed });
        Assert.Equal(ArtimationScriptTestRunStates.Succeeded, completed.State);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Recovery_makes_late_completion_terminal_without_success_snapshot(bool timedOut)
    {
        await using var fixture = await Fixture.CreateAsync();
        var lease = await fixture.ClaimAsync();
        var run = await fixture.TenantDb.Set<ArtimationScriptTestRun>().SingleAsync();
        if (timedOut)
            run.StartedAtUtc = DateTime.UtcNow.AddSeconds(-run.TimeoutSeconds - 1);
        else
            run.LeaseExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1);
        await fixture.TenantDb.SaveChangesAsync();

        Assert.Equal(1, await fixture.Service.RecoverExpiredAsync(fixture.TenantDb, fixture.Owner));
        Assert.Equal(timedOut ? ArtimationScriptTestRunStates.TimedOut : ArtimationScriptTestRunStates.Failed, run.State);
        Assert.NotNull((await fixture.ControlDb.ArtimationRunnerCapacityLeases.SingleAsync()).ReleasedAtUtc);
        var replay = await Assert.ThrowsAsync<ArtimationScriptTestRunException>(
            () => fixture.CompleteAsync(lease with
            {
                Run = lease.Run with { ConcurrencyToken = run.ConcurrencyToken }
            }));
        Assert.Equal("artimation.script.test_run.state_invalid", replay.Code);
        Assert.Empty(await fixture.TenantDb.ArtimationScriptTestSnapshots.ToArrayAsync());
    }

    [Theory]
    [InlineData(null, ArtimationScriptDiagnosticRules.RunnerFailed)]
    [InlineData("Bearer synthetic-diagnostic-marker", ArtimationScriptDiagnosticRules.RunnerFailed)]
    [InlineData("script line\nsynthetic-diagnostic-marker", ArtimationScriptDiagnosticRules.RunnerFailed)]
    [InlineData("unknown.runtime.code", ArtimationScriptDiagnosticRules.RunnerFailed)]
    [InlineData(WindowsPowerShellFailureCodes.Timeout, WindowsPowerShellFailureCodes.Timeout)]
    [InlineData(WindowsPowerShellFailureCodes.OutputInvalid, WindowsPowerShellFailureCodes.OutputInvalid)]
    [InlineData(WindowsPowerShellFailureCodes.ProcessFailed, WindowsPowerShellFailureCodes.ProcessFailed)]
    public async Task Failed_completion_sanitizes_run_and_snapshot_diagnostics(string? supplied, string expected)
    {
        await using var fixture = await Fixture.CreateAsync();
        var lease = await fixture.ClaimAsync();
        var completed = await fixture.Service.CompleteAsync(fixture.TenantDb, new(
            fixture.Owner, lease.Run.Id, fixture.Runner.RunnerInstanceId,
            lease.Run.AttemptId!.Value, lease.LeaseToken, lease.Run.ConcurrencyToken,
            false, """{"arbitrary":"synthetic-diagnostic-marker"}""", supplied));
        Assert.Equal(ArtimationScriptTestRunStates.Failed, completed.State);
        Assert.Equal(expected, completed.FailureCode);
        var persisted = await fixture.TenantDb.ArtimationScriptTestSnapshots.SingleAsync();
        Assert.False(persisted.Succeeded);
        Assert.Equal(expected, persisted.FailureCode);
        Assert.DoesNotContain("synthetic-diagnostic-marker", persisted.OutputManifestJson);
        Assert.DoesNotContain("synthetic-diagnostic-marker", JsonSerializer.Serialize(completed));
    }
    private sealed class Fixture
        : IAsyncDisposable
    {
        public required TenantDbContext TenantDb
        {
            get;
            init;
        }

        public required ArtyDbContext ControlDb
        {
            get;
            init;
        }

        public required Guid Owner
        {
            get;
            init;
        }

        public required ArtimationActorContext Actor
        {
            get;
            init;
        }

        public required ArtimationScriptDraft Draft
        {
            get;
            init;
        }

        public required Guid ScriptDefinitionId
        {
            get;
            init;
        }

        public required Guid ScriptConcurrencyToken
        {
            get;
            init;
        }

        public required Guid ValidationId
        {
            get;
            init;
        }

        public required ArtimationConnection Connection
        {
            get;
            init;
        }

        public required ArtimationConnectionVersion
            ConnectionVersion
        {
            get;
            init;
        }

        public required ArtimationRunnerDescriptor Runner
        {
            get;
            init;
        }

        public required ArtimationScriptTestRunTenantService
            Service
        {
            get;
            init;
        }

        public static async Task<Fixture> CreateAsync(
            IReadOnlyList<string>? approvedFileRoots = null,
            string? scriptContent = null)
        {
            var tenantOptions =
                new DbContextOptionsBuilder<
                        TenantDbContext>()
                    .UseInMemoryDatabase(
                        "script-test-tenant-" +
                        Guid.NewGuid())
                    .Options;

            var controlOptions =
                new DbContextOptionsBuilder<
                        ArtyDbContext>()
                    .UseInMemoryDatabase(
                        "script-test-control-" +
                        Guid.NewGuid())
                    .Options;

            var tenantDb =
                new TenantDbContext(
                    tenantOptions);

            var controlDb =
                new ArtyDbContext(
                    controlOptions);

            var owner =
                Guid.NewGuid();

            var user =
                Guid.NewGuid();

            var actor =
                new ArtimationActorContext(
                    user,
                    owner,
                    owner,
                    "DirectMember",
                    null,
                    null);

            var protector =
                new TestProtector();

            var script =
                new ArtimationScriptTenantService(
                    tenantDb,
                    protector);

            var created =
                await script.CreateAsync(
                    new(
                        "entra-users-test",
                        ArtimationRecipeSourceTypes
                            .Organization,
                        owner,
                        actor));

            var draft =
                new ArtimationScriptDraft(
                    "Entra Users Export",
                    null,
                    ArtimationScriptRuntimeEngines
                        .WindowsPowerShell51,
                    scriptContent ?? "param([guid]$TenantId)`n",
                    new[]
                    {
                        new ArtimationScriptParameterDefinition(
                            "TenantId",
                            ArtimationScriptParameterValueTypes
                                .Guid,
                            true)
                    },
                    new[]
                    {
                        new ArtimationScriptOutputDefinition(
                            "users",
                            ArtimationScriptOutputKinds.File,
                            true,
                            "Entra_Users.csv",
                            "text/csv")
                    },
                    Array.Empty<
                        ArtimationScriptModuleRequirement>(),
                    new[]
                    {
                        "powershell.core"
                    });

            var saved =
                await script.SaveDraftAsync(
                    new(
                        created.Id,
                        created.ConcurrencyToken,
                        draft,
                        actor));

            var validation =
                await script.ValidateDraftAsync(
                    new(
                        saved.Id,
                        saved.ConcurrencyToken,
                        actor));

            var connection =
                new ArtimationConnection
                {
                    TargetOrganizationId =
                        owner,
                    Key =
                        "entra-script-test",
                    ServiceType =
                        "microsoft.graph",
                    Status =
                        ArtimationConnectionStatuses.Active,
                    CurrentPublishedVersionNumber =
                        1,
                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            var version =
                new ArtimationConnectionVersion
                {
                    ArtimationConnectionId =
                        connection.Id,
                    Connection =
                        connection,
                    VersionNumber =
                        1,
                    CloudEnvironment =
                        "Commercial",
                    AuthenticationMode =
                        ArtimationAuthenticationModes
                            .ApplicationOAuth,
                    CredentialReference =
                        "secretref:test:script-test",
                    ApprovedHostsJson =
                        JsonSerializer.Serialize(
                            new[]
                            {
                                "graph.microsoft.com",
                                "login.microsoftonline.com"
                            }),
                    ApprovedScopesJson =
                        "[]",
                    ApprovedFileRootsJson =
                        JsonSerializer.Serialize(
                            approvedFileRoots ??
                            Array.Empty<string>()),
                    ApprovedRegistryRootsJson =
                        "[]",
                    MetadataJson =
                        "{}",
                    Fingerprint =
                        Hash('c'),
                    PublishedAtUtc =
                        DateTime.UtcNow
                };

            version.Fingerprint = ArtimationFingerprint.ComputeConnection(connection.ServiceType,
                ArtimationGovernanceRules.NormalizeConnectionDraft(connection.ServiceType, new(
                    version.CloudEnvironment, version.AuthenticationMode, version.CredentialReference,
                    ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedHostsJson),
                    ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedScopesJson),
                    ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedFileRootsJson),
                    ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedRegistryRootsJson), version.MetadataJson)));
            tenantDb.AddRange(
                connection,
                version);

            await tenantDb.SaveChangesAsync();

            var registry =
                new ArtimationRunnerRegistryService(
                    controlDb);

            var runner =
                await registry.RegisterOrUpdateAsync(
                    new ArtimationRunnerRegistrationDraft(
                        Guid.NewGuid(),
                        ArtimationRunnerTypes.Windows,
                        ArtimationRunnerScopes.Hosted,
                        null,
                        new[]
                        {
                            "Commercial"
                        },
                        "1.0.0-test",
                        Hash('a'),
                        1,
                        2));

            var capacity =
                new ArtimationRunnerCapacityLeaseService(
                    controlDb);

            var service =
                new ArtimationScriptTestRunTenantService(
                    registry,
                    capacity,
                    new FakeSecretResolver(),
                    protector);

            return new Fixture
            {
                TenantDb =
                    tenantDb,
                ControlDb =
                    controlDb,
                Owner =
                    owner,
                Actor =
                    actor,
                Draft =
                    draft,
                ScriptDefinitionId =
                    created.Id,
                ScriptConcurrencyToken =
                    saved.ConcurrencyToken,
                ValidationId =
                    validation.Id,
                Connection =
                    connection,
                ConnectionVersion =
                    version,
                Runner =
                    runner,
                Service =
                    service
            };
        }

        public Task<ArtimationScriptTestRunState>
            QueueAsync()
        {
            return Service.QueueAsync(
                TenantDb,
                new(
                    ScriptDefinitionId,
                    Owner,
                    ScriptConcurrencyToken,
                    ValidationId,
                    Connection.Id,
                    ConnectionVersion.Id,
                    JsonSerializer.Serialize(
                        new
                        {
                            TenantId =
                                Guid.NewGuid()
                        }),
                    120,
                    Actor));
        }

        public async Task<ArtimationScriptTestRunLease> ClaimAsync()
        {
            await QueueAsync();
            return Assert.IsType<ArtimationScriptTestRunLease>(
                await Service.ClaimNextAsync(TenantDb,
                    new(Owner, Runner.RunnerInstanceId, Guid.NewGuid())));
        }

        public Task<ArtimationScriptTestRunState> HeartbeatAsync(
            ArtimationScriptTestRunLease lease, Guid? target = null) =>
            Service.HeartbeatAsync(TenantDb,
                new(target ?? Owner, lease.Run.Id, Runner.RunnerInstanceId,
                    lease.Run.AttemptId!.Value, lease.LeaseToken, lease.Run.ConcurrencyToken));

        public Task<ArtimationScriptTestRunState> CompleteAsync(
            ArtimationScriptTestRunLease lease, Guid? target = null) =>
            Service.CompleteAsync(TenantDb,
                new(target ?? Owner, lease.Run.Id, Runner.RunnerInstanceId,
                    lease.Run.AttemptId!.Value, lease.LeaseToken, lease.Run.ConcurrencyToken,
                    true, JsonSerializer.Serialize(new
                    {
                        outputs = new[] { new
                        {
                            key = "users", kind = ArtimationScriptOutputKinds.File,
                            fileName = "Entra_Users.csv", contentType = "text/csv",
                            bytes = 42, sha256 = Hash('d')
                        }}
                    }), null));

        public async ValueTask DisposeAsync()
        {
            await TenantDb.DisposeAsync();
            await ControlDb.DisposeAsync();
        }
    }

    private sealed class TestProtector
        : IArtimationScriptContentProtector
    {
        public Task<ArtimationProtectedScriptContent>
            ProtectAsync(
                Guid ownerOrganizationId,
                Guid scriptDefinitionId,
                string purpose,
                string plaintext,
                CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                new ArtimationProtectedScriptContent(
                    Convert.ToBase64String(
                        Encoding.UTF8.GetBytes(
                            plaintext)),
                    "test-key",
                    ArtimationScriptContentProtectionAlgorithms
                        .Aes256Gcm));
        }

        public Task<string> UnprotectAsync(
            Guid ownerOrganizationId,
            Guid scriptDefinitionId,
            string purpose,
            string ciphertext,
            string keyId,
            string algorithm,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                Encoding.UTF8.GetString(
                    Convert.FromBase64String(
                        ciphertext)));
        }
    }

    private sealed class FakeSecretResolver
        : ISecretReferenceResolver
    {
        public Task<string> ResolveAsync(
            string secretReference,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                "resolved-target-secret");
        }
    }

    private static string Hash(
        char value) =>
        new(value, 64);
}