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

public sealed class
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
            IReadOnlyList<string>? approvedFileRoots = null)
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
                    "param([guid]$TenantId)`n",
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