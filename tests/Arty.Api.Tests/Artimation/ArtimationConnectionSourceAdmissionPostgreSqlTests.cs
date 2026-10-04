using System.Data.Common;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationConnectionSourceAdmissionPostgreSqlTests
{
    private static bool Required => Environment.GetEnvironmentVariable("ARTY_REQUIRE_POSTGRES_REGRESSION") == "1";
    private static async Task RunAsync(Func<Fixture, CancellationToken, Task> test)
    {
        if (!Required) return;
        using var setupDeadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await using var fixture = await Fixture.CreateAsync(setupDeadline.Token);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        await test(fixture, deadline.Token);
    }

    [Theory]
    [InlineData("source")]
    [InlineData("identity-provider")]
    [InlineData("organization")]
    [InlineData("anchor")]
    public Task PostgreSql_revocation_waits_for_admission_commit_then_fresh_authority_denies(string mutation) => RunAsync(async (f, ct) =>
    {
        await using var db = f.OpenTenant();
        await using var lease = await f.AcquireAsync(db, ct);
        Assert.True(lease.OwnsTenantTransaction);
        Assert.Equal(f.Target, lease.State.Descriptor.TargetOrganizationId);
        Assert.Equal(f.SourceId, lease.State.SourceAdmission!.SourceId);
        await using var revoker = await f.OpenConnectionAsync(mutation == "anchor", ct);
        await using var command = revoker.CreateCommand();
        command.CommandTimeout = 30;
        command.CommandText = mutation switch
        {
            "source" => """UPDATE application_user_sync_sources SET "ConcurrencyToken" = @token, "CurrentVersionNumber" = 2 WHERE "Id" = @id""",
            "identity-provider" => """UPDATE organization_identity_providers SET "IsEnabled" = FALSE WHERE "Id" = @id""",
            "organization" => """UPDATE organizations SET "IsActive" = FALSE WHERE "Id" = @id""",
            _ => """UPDATE artimation_connections SET "Status" = 'Disabled', "ConcurrencyToken" = @token WHERE "Id" = @id"""
        };
        command.Parameters.AddWithValue("id", mutation switch
        {
            "source" => f.SourceId, "identity-provider" => f.IdentityProviderId,
            "organization" => f.Target, _ => f.AnchorId
        });
        if (mutation is "source" or "anchor") command.Parameters.AddWithValue("token", Guid.NewGuid());
        var revocation = command.ExecuteNonQueryAsync(ct);
        try
        {
            await f.WaitForBlockingAsync(revoker.ProcessID, ct);
            Assert.False(revocation.IsCompleted);
            db.ArtimationAuditEvents.Add(f.Audit("acceptance.runtime.admitted"));
            await db.SaveChangesAsync(ct);
            await using (var outside = f.OpenTenant())
                Assert.Empty(await outside.ArtimationAuditEvents.ToArrayAsync(ct));
            await lease.CommitAsync(ct);
            Assert.True(lease.IsCommitted);
            await using (var committed = f.OpenTenant())
                Assert.Single(await committed.ArtimationAuditEvents.ToArrayAsync(ct));
            // Central locks survive tenant commit until disposal. The anchor lock
            // belongs to the tenant transaction and releases at its commit.
            if (mutation != "anchor")
            {
                await f.WaitForBlockingAsync(revoker.ProcessID, ct);
                Assert.False(revocation.IsCompleted);
            }
        }
        finally { await lease.DisposeAsync(); await revocation; }
        Assert.Null(db.Database.CurrentTransaction);
        await using var restart = f.OpenTenant();
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.Authority.RequireAsync(
            restart, f.Target, f.RuntimeId, f.RuntimeVersionId, f.RuntimeFingerprint, ct));
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.AcquireAsync(restart, ct));
        Assert.Empty(restart.ChangeTracker.Entries());
        Assert.Single(await restart.ArtimationAuditEvents.AsNoTracking().ToArrayAsync(ct));
        Assert.Equal(f.RuntimeFingerprint, (await restart.ArtimationConnectionVersions.AsNoTracking()
            .SingleAsync(value => value.Id == f.RuntimeVersionId, ct)).Fingerprint);
        Assert.True(f.ControlPlanes.OpenCount >= 3);
    });

    [Fact]
    public Task PostgreSql_uncommitted_owned_admission_rolls_back_saved_rows_tokens_and_tracking() => RunAsync(async (f, ct) =>
    {
        await using var db = f.OpenTenant();
        var original = await db.ArtimationConnections.AsNoTracking().SingleAsync(value => value.Id == f.RuntimeId, ct);
        await using (var lease = await f.AcquireAsync(db, ct))
        {
            var row = await db.ArtimationConnections.SingleAsync(value => value.Id == f.RuntimeId, ct);
            row.ConcurrencyToken = Guid.NewGuid();
            db.ArtimationAuditEvents.Add(f.Audit("acceptance.runtime.uncommitted"));
            await db.SaveChangesAsync(ct);
            Assert.False(lease.IsCommitted);
            await using var outside = f.OpenTenant();
            Assert.Empty(await outside.ArtimationAuditEvents.ToArrayAsync(ct));
            Assert.Equal(original.ConcurrencyToken, (await outside.ArtimationConnections.AsNoTracking()
                .SingleAsync(value => value.Id == f.RuntimeId, ct)).ConcurrencyToken);
        }
        Assert.Null(db.Database.CurrentTransaction);
        Assert.Empty(db.ChangeTracker.Entries());
        await using var restart = f.OpenTenant();
        Assert.Empty(await restart.ArtimationAuditEvents.ToArrayAsync(ct));
        Assert.Equal(original.ConcurrencyToken, (await restart.ArtimationConnections.AsNoTracking()
            .SingleAsync(value => value.Id == f.RuntimeId, ct)).ConcurrencyToken);
        Assert.Equal(f.RuntimeFingerprint, (await f.Authority.ReloadAsync(
            f.Target, f.RuntimeId, f.RuntimeVersionId, f.RuntimeFingerprint, ct)).Descriptor.Fingerprint);
        Assert.Equal(new[] { f.Target }, f.RuntimeTenants.RequestedTargets);
    });

    [Fact]
    public Task PostgreSql_owned_commit_failure_rolls_back_and_context_reuse_can_commit() => RunAsync(async (f, ct) =>
    {
        var failure = new CommitFailureInterceptor();
        await using var db = f.OpenTenant(failure);
        var original = await db.ArtimationConnections.AsNoTracking().SingleAsync(value => value.Id == f.RuntimeId, ct);
        await using (var lease = await f.AcquireAsync(db, ct))
        {
            var row = await db.ArtimationConnections.SingleAsync(value => value.Id == f.RuntimeId, ct);
            row.ConcurrencyToken = Guid.NewGuid();
            db.ArtimationAuditEvents.Add(f.Audit("acceptance.runtime.commit_failed"));
            await db.SaveChangesAsync(ct);
            failure.Armed = true;
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => lease.CommitAsync(ct));
            Assert.Equal("Synthetic owned commit failure.", error.Message);
            Assert.False(lease.IsCommitted);
        }
        Assert.Null(db.Database.CurrentTransaction);
        Assert.Empty(db.ChangeTracker.Entries());
        await using (var restart = f.OpenTenant())
        {
            Assert.Empty(await restart.ArtimationAuditEvents.ToArrayAsync(ct));
            Assert.Equal(original.ConcurrencyToken, (await restart.ArtimationConnections.AsNoTracking()
                .SingleAsync(value => value.Id == f.RuntimeId, ct)).ConcurrencyToken);
        }
        failure.Armed = false;
        await using (var retry = await f.AcquireAsync(db, ct))
        {
            db.ArtimationAuditEvents.Add(f.Audit("acceptance.runtime.retry_committed"));
            await db.SaveChangesAsync(ct);
            await retry.CommitAsync(ct);
        }
        await using var verify = f.OpenTenant();
        Assert.Equal("acceptance.runtime.retry_committed", (await verify.ArtimationAuditEvents.SingleAsync(ct)).EventType);
    });

    [Fact]
    public Task PostgreSql_read_preserves_caller_transaction_and_write_fence_rejects_without_committing_or_rolling_it_back() => RunAsync(async (f, ct) =>
    {
        await using var db = f.OpenTenant();
        await using var caller = await db.Database.BeginTransactionAsync(ct);
        var audit = f.Audit("acceptance.caller.owned");
        db.ArtimationAuditEvents.Add(audit);
        await db.SaveChangesAsync(ct);
        var read = await f.Authority.RequireAsync(db, f.Target, f.RuntimeId, f.RuntimeVersionId, f.RuntimeFingerprint, ct);
        Assert.Equal(f.RuntimeId, read.Descriptor.ConnectionId);
        Assert.Same(caller, db.Database.CurrentTransaction);
        var opens = f.ControlPlanes.OpenCount;
        var error = await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.AcquireAsync(db, ct));
        Assert.Equal("artimation.connection.source.transaction_conflict", error.Code);
        Assert.Equal(opens, f.ControlPlanes.OpenCount);
        Assert.Same(caller, db.Database.CurrentTransaction);
        Assert.Same(audit, Assert.Single(db.ChangeTracker.Entries<ArtimationAuditEvent>()).Entity);
        await using (var outside = f.OpenTenant())
            Assert.Empty(await outside.ArtimationAuditEvents.ToArrayAsync(ct));
        await caller.CommitAsync(ct);
        await using var restart = f.OpenTenant();
        Assert.Equal(audit.Id, (await restart.ArtimationAuditEvents.SingleAsync(ct)).Id);
    });

    [Fact]
    public Task PostgreSql_simultaneous_runtime_acquires_serialize_token_writes_without_upgrade_deadlock() => RunAsync(async (f, ct) =>
    {
        await using var first = f.OpenTenant();
        await using var second = f.OpenTenant();
        await using var firstLease = await f.AcquireAsync(first, ct);
        await second.Database.OpenConnectionAsync(ct);
        var pid = ((NpgsqlConnection)second.Database.GetDbConnection()).ProcessID;
        var waiting = f.AcquireAsync(second, ct);
        ArtimationConnectionAuthorityLease? secondLease = null;
        try
        {
            await f.WaitForBlockingAsync(pid, ct);
            Assert.False(waiting.IsCompleted);
            var row = await first.ArtimationConnections.SingleAsync(value => value.Id == f.RuntimeId, ct);
            row.ConcurrencyToken = Guid.NewGuid();
            var firstToken = row.ConcurrencyToken;
            first.ArtimationAuditEvents.Add(f.Audit("acceptance.runtime.first"));
            await first.SaveChangesAsync(ct);
            await firstLease.CommitAsync(ct);
            secondLease = await waiting.WaitAsync(TimeSpan.FromSeconds(15), ct);
            var next = await second.ArtimationConnections.SingleAsync(value => value.Id == f.RuntimeId, ct);
            Assert.Equal(firstToken, next.ConcurrencyToken);
            next.ConcurrencyToken = Guid.NewGuid();
            var secondToken = next.ConcurrencyToken;
            second.ArtimationAuditEvents.Add(f.Audit("acceptance.runtime.second"));
            await second.SaveChangesAsync(ct);
            await secondLease.CommitAsync(ct);
            await using var restart = f.OpenTenant();
            Assert.Equal(secondToken, (await restart.ArtimationConnections.AsNoTracking()
                .SingleAsync(value => value.Id == f.RuntimeId, ct)).ConcurrencyToken);
            Assert.Equal(2, await restart.ArtimationAuditEvents.CountAsync(ct));
            Assert.Equal(f.RuntimeFingerprint, (await f.Authority.RequireAsync(
                restart, f.Target, f.RuntimeId, f.RuntimeVersionId, f.RuntimeFingerprint, ct)).Descriptor.Fingerprint);
        }
        finally
        {
            await firstLease.DisposeAsync();
            if (secondLease is not null) await secondLease.DisposeAsync();
            else
            {
                try { await using var abandoned = await waiting; }
                catch (Exception) when (ct.IsCancellationRequested) { }
            }
        }
    });

    [Fact]
    public Task PostgreSql_journal_waits_for_runtime_fence_then_stale_token_rolls_back_and_retry_executes_once() => RunAsync(async (f, ct) =>
    {
        var invocationLease = await f.SeedJournalAsync(ct);
        await using var runtime = f.OpenTenant();
        await using var runtimeLease = await f.AcquireAsync(runtime, ct);
        await using var journalDb = f.OpenTenant();
        await journalDb.Database.OpenConnectionAsync(ct);
        var pid = ((NpgsqlConnection)journalDb.Database.GetDbConnection()).ProcessID;
        var journal = new ArtimationInvocationJournalTenantService(f.Authority, TimeProvider.System);
        var admission = journal.StartAsync(journalDb, f.Target, invocationLease, new("root", "root"), ct);
        try
        {
            await f.WaitForBlockingAsync(pid, ct);
            Assert.False(admission.IsCompleted);
            var connection = await runtime.ArtimationConnections.SingleAsync(value => value.Id == f.RuntimeId, ct);
            connection.ConcurrencyToken = Guid.NewGuid();
            await runtime.SaveChangesAsync(ct);
            await runtimeLease.CommitAsync(ct);
            var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() => admission.WaitAsync(TimeSpan.FromSeconds(15), ct));
            Assert.Equal("artimation.invocation.concurrency", error.Code);
            Assert.Empty(journalDb.ChangeTracker.Entries());
            Assert.Null(journalDb.Database.CurrentTransaction);
            await using (var failed = f.OpenTenant())
            {
                Assert.Empty(await failed.ArtimationActionInvocations.ToArrayAsync(ct));
                Assert.Empty(await failed.ArtimationInvocationEvents.ToArrayAsync(ct));
            }
            await using var retryDb = f.OpenTenant();
            var receipt = await journal.StartAsync(retryDb, f.Target, invocationLease, new("root", "root"), ct);
            Assert.Equal(ArtimationInvocationDispositions.Execute, receipt.Disposition);
            var replay = await journal.StartAsync(retryDb, f.Target, invocationLease, new("root", "root"), ct);
            Assert.Equal(ArtimationInvocationDispositions.InProgress, replay.Disposition);
            Assert.Equal(receipt.InvocationId, replay.InvocationId);
            await using var restart = f.OpenTenant();
            Assert.Equal(receipt.InvocationId, (await restart.ArtimationActionInvocations.SingleAsync(ct)).Id);
            Assert.Equal(1, (await restart.ArtimationInvocationEvents.SingleAsync(ct)).SequenceNumber);
            Assert.Equal(f.Target, (await restart.ArtimationJobs.SingleAsync(ct)).TargetOrganizationId);
        }
        finally
        {
            await runtimeLease.DisposeAsync();
            if (!admission.IsCompleted)
            {
                try { await admission; }
                catch (ArtimationJobTenantException) { }
                catch (Exception) when (ct.IsCancellationRequested) { }
            }
        }
    });

    private sealed class CommitFailureInterceptor : DbTransactionInterceptor
    {
        public bool Armed { get; set; }
        public override ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction, TransactionEventData eventData,
            InterceptionResult result, CancellationToken cancellationToken = default)
        {
            if (Armed) throw new InvalidOperationException("Synthetic owned commit failure.");
            return new(result);
        }
    }

    private sealed partial class Fixture : IAsyncDisposable
    {
        private readonly TemporaryDatabase _central;
        private readonly TemporaryDatabase _tenant;
        public Guid Target { get; } = Guid.NewGuid();
        public Guid DirectoryTenant { get; } = Guid.NewGuid();
        public Guid ClientId { get; } = Guid.NewGuid();
        public Guid SourceId { get; } = Guid.NewGuid();
        public Guid SourceVersionId { get; } = Guid.NewGuid();
        public Guid IdentityProviderId { get; } = Guid.NewGuid();
        public Guid AnchorId { get; private set; }
        public Guid RuntimeId { get; private set; }
        public Guid RuntimeVersionId { get; private set; }
        public string RuntimeFingerprint { get; private set; } = string.Empty;
        public ControlPlaneFactory ControlPlanes { get; }
        public RuntimeTenantFactory RuntimeTenants { get; }
        public ArtimationConnectionExecutionAuthority Authority { get; }
        private Fixture(TemporaryDatabase central, TemporaryDatabase tenant)
        {
            _central = central; _tenant = tenant;
            ControlPlanes = new(central.Options<ArtyDbContext>());
            RuntimeTenants = new(Target, tenant.Options<TenantDbContext>());
            Authority = new(ControlPlanes, RuntimeTenants);
        }
        public static async Task<Fixture> CreateAsync(CancellationToken ct)
        {
            var central = await TemporaryDatabase.CreateAsync("arty_241g_src_c_", ct);
            TemporaryDatabase? tenant = null;
            try
            {
                tenant = await TemporaryDatabase.CreateAsync("arty_241g_src_t_", ct);
                var fixture = new Fixture(central, tenant);
                await fixture.InitializeAsync(ct);
                return fixture;
            }
            catch
            {
                try { if (tenant is not null) await tenant.DisposeAsync(); }
                finally { await central.DisposeAsync(); }
                throw;
            }
        }
        public TenantDbContext OpenTenant(IInterceptor? interceptor = null)
        {
            var options = new DbContextOptionsBuilder<TenantDbContext>().UseNpgsql(_tenant.ConnectionString);
            if (interceptor is not null) options.AddInterceptors(interceptor);
            return new(options.Options);
        }
        public Task<ArtimationConnectionAuthorityLease> AcquireAsync(TenantDbContext db, CancellationToken ct) =>
            Authority.AcquireAsync(db, Target, RuntimeId, RuntimeVersionId, RuntimeFingerprint, ct);
        public Task<NpgsqlConnection> OpenConnectionAsync(bool tenant, CancellationToken ct) =>
            (tenant ? _tenant : _central).OpenAsync(ct);
        public ArtimationAuditEvent Audit(string eventType) => new()
        {
            EventType = eventType, ConnectionId = RuntimeId, ConnectionVersionId = RuntimeVersionId,
            UserId = Guid.NewGuid(), ActorOrganizationId = Target, TargetOrganizationId = Target,
            AccessPath = "DirectMember", MetadataJson = "{}", OccurredAtUtc = DateTime.UtcNow
        };
        public async Task WaitForBlockingAsync(int backendPid, CancellationToken ct)
        {
            await using var observer = await _central.OpenAsync(ct);
            await using var command = observer.CreateCommand();
            command.CommandTimeout = 15;
            command.CommandText = "SELECT cardinality(pg_blocking_pids(@pid))";
            command.Parameters.AddWithValue("pid", backendPid);
            var until = DateTime.UtcNow.AddSeconds(15);
            while (DateTime.UtcNow < until)
            {
                if (Convert.ToInt32(await command.ExecuteScalarAsync(ct)) > 0) return;
                await Task.Delay(25, ct);
            }
            Assert.Fail("The competing backend did not wait on the production authority row fence.");
        }

        private async Task InitializeAsync(CancellationToken ct)
        {
            await using var tenant = OpenTenant();
            await tenant.Database.MigrateAsync(ct);
            await using var central = new ArtyDbContext(_central.Options<ArtyDbContext>());
            // Minimal faithful consumption schema: mapped scalar columns, nullability, primary/alternate/unique keys,
            // and foreign keys among these prior central consumption tables. No central migration-chain claim,
            // role assignment, source approval, production database, or external credential is involved.
            await CreateCentralConsumptionSchemaAsync(central, ct);
            var now = DateTime.UtcNow;
            var issuer = $"https://login.microsoftonline.com/{DirectoryTenant:D}/v2.0";
            var anchorDraft = ArtimationGovernanceRules.NormalizeConnectionDraft("microsoft.graph", new(
                "Commercial", ArtimationAuthenticationModes.ApplicationOAuth, "secretref:keyvault:synthetic-approval",
                ["graph.microsoft.com", "login.microsoftonline.com"], [], [], [],
                JsonSerializer.Serialize(new { directoryTenantId = DirectoryTenant, clientId = ClientId })));
            var anchor = new ArtimationConnection
            {
                TargetOrganizationId = Target, Key = "approved-anchor", ServiceType = "microsoft.graph",
                Status = ArtimationConnectionStatuses.Active, CurrentPublishedVersionNumber = 1
            };
            AnchorId = anchor.Id;
            var anchorVersion = Version(anchor, anchorDraft);
            tenant.AddRange(anchor, anchorVersion);
            await tenant.SaveChangesAsync(ct);
            central.AddRange(
                new Organization { Id = Target, Name = "Synthetic acceptance", Slug = "synthetic-" + Target.ToString("N"), IsActive = true },
                new OrganizationIdentityProvider
                {
                    Id = IdentityProviderId, OrganizationId = Target, ProviderType = IdentityProviderType.MicrosoftEntra,
                    Issuer = issuer, ExternalTenantId = DirectoryTenant.ToString("D"), IsEnabled = true, RequireSso = true
                },
                new ApplicationUserSyncSource
                {
                    Id = SourceId, TargetOrganizationId = Target, IdentityProviderId = IdentityProviderId,
                    EnterpriseApplicationId = Guid.NewGuid(), CurrentVersionNumber = 1,
                    ConcurrencyToken = Guid.NewGuid(), CreatedAtUtc = now, UpdatedAtUtc = now
                },
                new ApplicationUserSyncSourceVersion
                {
                    Id = SourceVersionId, SourceId = SourceId, TargetOrganizationId = Target, VersionNumber = 1,
                    IdempotencyKey = Guid.NewGuid(), RequestFingerprint = ArtimationFingerprint.ComputeObject(new { Target, SourceId }),
                    IsEnabled = true, ConnectionId = anchor.Id, ConnectionVersionId = anchorVersion.Id,
                    ConnectionFingerprint = anchorVersion.Fingerprint, DirectoryTenantId = DirectoryTenant,
                    AuthorityIssuer = issuer, ServicePrincipalId = Guid.NewGuid(), ApplicationName = "Approved synthetic application",
                    AssignmentRequired = true, InitialRoleId = Guid.NewGuid(), InitialRoleName = "Synthetic approved role",
                    RolePermissionsFingerprint = ArtimationFingerprint.ComputeObject(Array.Empty<string>()),
                    AssignmentPreviewCompletedAtUtc = now, ApprovedByUserId = Guid.NewGuid(), ActorOrganizationId = Target,
                    AccessPath = "DirectMember", Reason = "Synthetic prior approval evidence.", CreatedAtUtc = now
                });
            await central.SaveChangesAsync(ct);
            var runtime = new ArtimationConnection
            {
                TargetOrganizationId = Target, Key = "admitted-runtime", ServiceType = "microsoft.graph",
                Status = ArtimationConnectionStatuses.Active, CurrentPublishedVersionNumber = 1
            };
            RuntimeId = runtime.Id;
            // Use the production source reader and server-derived draft rather than fake liveness/provenance.
            var approved = await Authority.RequireSourceAsync(tenant, Target, SourceId, SourceVersionId, runtime.Id, ct);
            var runtimeVersion = Version(runtime, ArtimationGovernanceRules.NormalizeConnectionDraft(runtime.ServiceType, approved.ToDraft()));
            RuntimeVersionId = runtimeVersion.Id;
            RuntimeFingerprint = runtimeVersion.Fingerprint;
            tenant.AddRange(runtime, runtimeVersion);
            await tenant.SaveChangesAsync(ct);
            var verified = await Authority.RequireAsync(tenant, Target, RuntimeId, RuntimeVersionId, RuntimeFingerprint, ct);
            Assert.Equal(SourceVersionId, verified.SourceAdmission!.SourceVersionId);
        }
        private static ArtimationConnectionVersion Version(ArtimationConnection connection, ArtimationConnectionVersionDraft draft) => new()
        {
            ArtimationConnectionId = connection.Id, Connection = connection, VersionNumber = 1,
            CloudEnvironment = draft.CloudEnvironment, AuthenticationMode = draft.AuthenticationMode,
            CredentialReference = draft.CredentialReference, ApprovedHostsJson = JsonSerializer.Serialize(draft.ApprovedHosts),
            ApprovedScopesJson = JsonSerializer.Serialize(draft.ApprovedScopes), ApprovedFileRootsJson = JsonSerializer.Serialize(draft.ApprovedFileRoots),
            ApprovedRegistryRootsJson = JsonSerializer.Serialize(draft.ApprovedRegistryRoots), MetadataJson = draft.MetadataJson,
            Fingerprint = ArtimationFingerprint.ComputeConnection(connection.ServiceType, draft)
        };
        public async Task<ArtimationInvocationLease> SeedJournalAsync(CancellationToken ct)
        {
            await using var db = OpenTenant();
            var now = DateTime.UtcNow;
            var compiled = ArtimationWorkflowCompiler.CompileForPublication(ArtimationWorkflowSchemaVersions.Graph,
                """{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"action","actionType":"windows.system-info","actionVersion":1}]}""",
                ArtimationRunnerTypes.Windows, "microsoft.graph");
            var planJson = ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(compiled.Plan, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
            var artifact = new ArtifactDefinition
            {
                Key = "source-admission-journal", SourceType = "Customer", SourceOrganizationId = Target,
                Status = "Published", CurrentPublishedVersionNumber = 1
            };
            var artifactVersion = new ArtifactDefinitionVersion
            {
                ArtifactDefinitionId = artifact.Id, Definition = artifact, VersionNumber = 1, Name = "Synthetic journal evidence",
                ArtifactType = "Evidence", RequirementLevel = "Required", CollectionMethod = "Automated",
                Fingerprint = ArtimationFingerprint.ComputeObject(new { artifact.Id, Target })
            };
            var binding = new ArtimationExecutionBinding
            {
                ExecutionId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(), RequestedByUserId = Guid.NewGuid(),
                ActorOrganizationId = Target, TargetOrganizationId = Target, AccessPath = "DirectMember",
                ArtifactDefinitionId = artifact.Id, ArtifactDefinitionVersionId = artifactVersion.Id,
                ArtifactDefinitionFingerprint = artifactVersion.Fingerprint, ArtifactMappingFingerprint = ArtimationFingerprint.ComputeObject(Array.Empty<string>()),
                ArtimationDefinitionId = Guid.NewGuid(), ArtimationVersionId = Guid.NewGuid(), RecipeSourceType = "Organization",
                RecipeOwnerOrganizationId = Target, RecipeFingerprint = ArtimationFingerprint.ComputeObject(compiled.NormalizedRecipeJson),
                ExecutablePlanSchemaVersion = compiled.Plan.PlanSchemaVersion, ExecutablePlanJson = planJson,
                ExecutablePlanFingerprint = compiled.Plan.Fingerprint, WorkflowCompatibilityMode = compiled.Plan.CompatibilityMode,
                RunnerType = ArtimationRunnerTypes.Windows, ServiceType = "microsoft.graph", ConnectionId = RuntimeId,
                ConnectionVersionId = RuntimeVersionId, ConnectionFingerprint = RuntimeFingerprint, CloudEnvironment = "Commercial",
                DestinationProfileFingerprint = ArtimationFingerprint.ComputeObject(new { RuntimeId }),
                BindingFingerprint = ArtimationFingerprint.ComputeObject(new { Target, RuntimeId, RuntimeVersionId }), AuthorizedAtUtc = now
            };
            var job = new ArtimationJob
            {
                ExecutionBindingId = binding.Id, ExecutionBinding = binding, ExecutionId = binding.ExecutionId,
                CorrelationId = binding.CorrelationId, TargetOrganizationId = Target, IdempotencyKey = "source-journal-" + Guid.NewGuid().ToString("N"),
                BindingFingerprint = binding.BindingFingerprint, ExecutablePlanSchemaVersion = compiled.Plan.PlanSchemaVersion,
                ExecutablePlanJson = planJson, ExecutablePlanFingerprint = compiled.Plan.Fingerprint,
                WorkflowCompatibilityMode = compiled.Plan.CompatibilityMode, RunnerType = binding.RunnerType, CloudEnvironment = binding.CloudEnvironment,
                State = "Running", AttemptCount = 1, TimeoutSeconds = 600, CreatedAtUtc = now, QueuedAtUtc = now, StartedAtUtc = now
            };
            var attempt = new ArtimationJobAttempt
            {
                JobId = job.Id, Job = job, AttemptNumber = 1, RunnerInstanceId = Guid.NewGuid(),
                RunnerApplicationVersion = "synthetic.acceptance", RunnerBuildSha256 = ArtimationFingerprint.ComputeObject(new { RuntimeId }),
                State = "Running", LeaseAcquiredAtUtc = now, LeaseExpiresAtUtc = now.AddMinutes(5), LastHeartbeatAtUtc = now, StartedAtUtc = now
            };
            db.AddRange(artifact, artifactVersion, binding, job, attempt);
            await db.SaveChangesAsync(ct);
            return new(job.Id, attempt.Id, attempt.RunnerInstanceId, attempt.LeaseToken);
        }

        private static async Task CreateCentralConsumptionSchemaAsync(ArtyDbContext db, CancellationToken ct)
        {
            var types = new[] { typeof(Organization), typeof(OrganizationIdentityProvider), typeof(ApplicationUserSyncSource), typeof(ApplicationUserSyncSourceVersion), typeof(ArtimationRunnerRegistration), typeof(ArtimationRunnerCapacityLease) };
            foreach (var type in types)
            {
                var entity = db.Model.FindEntityType(type)!;
                var table = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());
                var columns = entity.GetProperties().Select(property =>
                    $"{Quote(property.GetColumnName(table)!)} {property.GetColumnType() ?? property.GetRelationalTypeMapping().StoreType}" +
                    (property.IsNullable ? string.Empty : " NOT NULL")).ToList();
                columns.Add("PRIMARY KEY (" + string.Join(",", entity.FindPrimaryKey()!.Properties.Select(property => Quote(property.GetColumnName(table)!))) + ")");
                foreach (var key in entity.GetKeys().Where(value => value != entity.FindPrimaryKey()))
                    columns.Add("UNIQUE (" + string.Join(",", key.Properties.Select(property => Quote(property.GetColumnName(table)!))) + ")");
                foreach (var index in entity.GetIndexes().Where(value => value.IsUnique))
                    columns.Add("UNIQUE (" + string.Join(",", index.Properties.Select(property => Quote(property.GetColumnName(table)!))) + ")");
                foreach (var foreignKey in entity.GetForeignKeys().Where(value => types.Contains(value.PrincipalEntityType.ClrType)))
                {
                    var principal = StoreObjectIdentifier.Table(foreignKey.PrincipalEntityType.GetTableName()!, foreignKey.PrincipalEntityType.GetSchema());
                    columns.Add("FOREIGN KEY (" + string.Join(",", foreignKey.Properties.Select(property => Quote(property.GetColumnName(table)!))) +
                        ") REFERENCES " + Quote(principal.Name) + " (" + string.Join(",", foreignKey.PrincipalKey.Properties.Select(property => Quote(property.GetColumnName(principal)!))) + ") ON DELETE RESTRICT");
                }
                await db.Database.ExecuteSqlRawAsync($"CREATE TABLE {Quote(table.Name)} ({string.Join(",", columns)})", ct);
            }
        }
        private static string Quote(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";
        public async ValueTask DisposeAsync()
        {
            try { await _tenant.DisposeAsync(); }
            finally { await _central.DisposeAsync(); }
        }
    }

    private sealed partial class ControlPlaneFactory(DbContextOptions<ArtyDbContext> options) : IArtimationConnectionControlPlaneScopeFactory
    {
        private int _openCount;
        public int OpenCount => Volatile.Read(ref _openCount);
        public async Task<ArtimationConnectionControlPlaneScope> OpenAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await BeforeOpenAsync(cancellationToken);
            Interlocked.Increment(ref _openCount);
            var db = new ArtyDbContext(options);
            return new ArtimationConnectionControlPlaneScope(db, db);
        }
    }
    private sealed class RuntimeTenantFactory(Guid target, DbContextOptions<TenantDbContext> options) : IArtimationConnectionRuntimeTenantScopeFactory
    {
        public List<Guid> RequestedTargets { get; } = [];
        public Task<ArtimationConnectionRuntimeTenantScope> OpenAsync(Guid targetOrganizationId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Assert.Equal(target, targetOrganizationId);
            RequestedTargets.Add(targetOrganizationId);
            var db = new TenantDbContext(options);
            return Task.FromResult(new ArtimationConnectionRuntimeTenantScope(db, db));
        }
    }
    private sealed class TemporaryDatabase(string admin, string name, string connectionString) : IAsyncDisposable
    {
        public string ConnectionString => connectionString;
        public DbContextOptions<T> Options<T>() where T : DbContext => new DbContextOptionsBuilder<T>().UseNpgsql(connectionString).Options;
        public static async Task<TemporaryDatabase> CreateAsync(string prefix, CancellationToken ct)
        {
            var source = Environment.GetEnvironmentVariable("ARTY_STEP240EB2C3_POSTGRES");
            Assert.False(string.IsNullOrWhiteSpace(source), "Configured local PostgreSQL acceptance connection is required.");
            var name = prefix + Guid.NewGuid().ToString("N");
            var admin = new NpgsqlConnectionStringBuilder(source) { Database = "postgres", Pooling = false, Timeout = 15, CommandTimeout = 15 }.ConnectionString;
            var test = new NpgsqlConnectionStringBuilder(source) { Database = name, Pooling = false, Timeout = 15, CommandTimeout = 15 }.ConnectionString;
            var database = new TemporaryDatabase(admin, name, test);
            try
            {
                await using var connection = new NpgsqlConnection(admin);
                await connection.OpenAsync(ct);
                await using var command = connection.CreateCommand();
                command.CommandText = $"""CREATE DATABASE "{name}" """;
                await command.ExecuteNonQueryAsync(ct);
                return database;
            }
            catch { await database.DisposeAsync(); throw; }
        }
        public async Task<NpgsqlConnection> OpenAsync(CancellationToken ct)
        {
            var connection = new NpgsqlConnection(connectionString);
            try { await connection.OpenAsync(ct); return connection; }
            catch { await connection.DisposeAsync(); throw; }
        }
        public async ValueTask DisposeAsync()
        {
            using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await using var connection = new NpgsqlConnection(admin);
            await connection.OpenAsync(cleanup.Token);
            await using var command = connection.CreateCommand();
            command.CommandTimeout = 15;
            command.CommandText = $"""DROP DATABASE IF EXISTS "{name}" WITH (FORCE)""";
            await command.ExecuteNonQueryAsync(cleanup.Token);
        }
    }
}
