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
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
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

    private sealed partial class Fixture : IAsyncDisposable
    {
        private readonly TemporaryDatabase _central;
        private readonly TemporaryDatabase _tenant;
        public Guid Target { get; } = Guid.NewGuid();
        public Guid ForeignTarget { get; } = Guid.NewGuid();
        public Guid ActorOrganizationId { get; } = Guid.NewGuid();
        public Guid AccessGrantId { get; } = Guid.NewGuid();
        public Guid UserId { get; } = Guid.NewGuid();
        public Guid ArtifactId { get; private set; }
        public Guid ArtifactVersionId { get; private set; }
        internal Guid? EvidenceAssessmentId { get; set; }
        internal string CaptureRunnerType { get; private set; } = ArtimationRunnerTypes.Windows;
        public Guid RecipeId { get; private set; }
        public Guid RecipeVersionId { get; private set; }
        public Guid LegacyId { get; private set; }
        public Guid LegacyVersionId { get; private set; }
        public string LegacyFingerprint { get; private set; } = string.Empty;
        public Guid DirectoryTenant { get; } = Guid.NewGuid();
        public Guid ClientId { get; } = Guid.NewGuid();
        public Guid SourceId { get; } = Guid.NewGuid();
        public Guid SourceVersionId { get; } = Guid.NewGuid();
        public Guid IdentityProviderId { get; } = Guid.NewGuid();
        public Guid AnchorId { get; private set; }
        public Guid RuntimeId { get; private set; }
        public Guid RuntimeVersionId { get; private set; }
        public string RuntimeFingerprint { get; private set; } = string.Empty;
        public ActiveSecurityContext Current => new(UserId, Target, ActorOrganizationId, null, AccessPath.ProviderDelegated,
            AccessDesignation.Consultant, AccessGrantId, new HashSet<string>
            { ArtyPermissions.Artimation.Collection.Collect, ArtyPermissions.Artimation.Automation.View,
                ArtyPermissions.Artimation.Connection.View, ArtyPermissions.Artifact.View }.Concat(LiveScript is null ? Array.Empty<string>() : new[] { ArtyPermissions.Artimation.Script.View, ArtyPermissions.Artimation.Script.Execute }).Concat(EvidenceAssessmentId.HasValue ? new[] { ArtyPermissions.Assessment.View } : Array.Empty<string>()).ToHashSet());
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
            var central = await TemporaryDatabase.CreateAsync("arty_241g_run_c_", ct);
            TemporaryDatabase? tenant = null;
            try
            {
                tenant = await TemporaryDatabase.CreateAsync("arty_241g_run_t_", ct);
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
        public ArtimationRunAdmissionService Service() => new(Authority,
            new ArtimationPublishedRecipeAdmissionResolver(ControlPlanes, RuntimeTenants), new ArtimationJobTenantService(Authority));
        public AdmitManualArtimationRunCommand Command(string key, bool legacy = false) => new(
            ArtifactId, ArtifactVersionId, legacy ? LegacyId : RuntimeId, legacy ? LegacyVersionId : RuntimeVersionId,
            EvidenceAssessmentId, key, MaxAttempts: 2, RetryBaseDelaySeconds: 5, TimeoutSeconds: 120);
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
                new Organization { Id = ForeignTarget, Name = "Synthetic foreign target", Slug = "foreign-" + ForeignTarget.ToString("N"), IsActive = true },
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
            await SeedManualArtifactAsync(tenant, ct);
        }
        private async Task SeedManualArtifactAsync(TenantDbContext db, CancellationToken ct, string? graph = null)
        {
            var author = new ArtimationActorContext(UserId, Target, Target, "DirectMember", null, null);
            var recipes = new ArtimationRecipeTenantService(db, graph is null ? null : OutputProtector);
            var created = await recipes.CreateAsync(new("manual-admission-recipe" + (graph is null ? "" : "-output"), ArtimationRecipeSourceTypes.Organization,
                Target, Target, author), ct);
            var saved = await recipes.SaveDraftAsync(new(created.Id, created.ConcurrencyToken,
                new("Manual admission evidence", null, ArtimationWorkflowSchemaVersions.Graph,
                    CaptureRunnerType, "microsoft.graph",
                    graph ?? """{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"action","actionType":"windows.system-info","actionVersion":1}]}""",
                    ["Commercial"], ["graph.microsoft.com"]), author), ct);
            var recipe = await recipes.PublishAsync(new(created.Id, saved.ConcurrencyToken, author), ct);
            RecipeId = recipe.ArtimationDefinitionId;
            RecipeVersionId = recipe.ArtimationVersionId;
            var draft = new ArtifactDefinitionDraft("Synthetic manual evidence", null, "evidence",
                ArtifactRequirementLevels.Required, ArtifactCollectionMethods.Automatic, null, "{}", null, null,
                RecipeId, RecipeVersionId, null, null, [], []);
            var validation = ArtifactDefinitionValidator.Validate(draft);
            Assert.True(validation.IsValid, string.Join(",", validation.Errors.Select(value => value.Code)));
            var artifact = new ArtifactDefinition
            {
                Key = "manual-admission-artifact" + (graph is null ? "" : "-output"), SourceType = ArtifactDefinitionSourceTypes.Customer,
                SourceOrganizationId = Target, Status = "Published", CurrentPublishedVersionNumber = 1
            };
            var version = new ArtifactDefinitionVersion
            {
                ArtifactDefinitionId = artifact.Id, Definition = artifact, VersionNumber = 1, Name = draft.Name,
                ArtifactType = draft.ArtifactType, RequirementLevel = draft.RequirementLevel,
                CollectionMethod = draft.CollectionMethod, ExpectedEvidenceMetadataJson = draft.ExpectedEvidenceMetadataJson,
                ArtimationDefinitionId = RecipeId, ArtimationVersionId = RecipeVersionId,
                Fingerprint = ArtifactDefinitionFingerprint.Compute(draft), PublishedByUserId = UserId
            };
            ArtifactId = artifact.Id; ArtifactVersionId = version.Id;
            var legacy = new ArtimationConnection
            {
                TargetOrganizationId = Target, Key = "legacy-manual-runtime" + (graph is null ? "" : "-output"), ServiceType = "microsoft.graph",
                Status = ArtimationConnectionStatuses.Active, CurrentPublishedVersionNumber = 1
            };
            var legacyDraft = ArtimationGovernanceRules.NormalizeConnectionDraft(legacy.ServiceType,
                new("Commercial", ArtimationAuthenticationModes.None, null, ["graph.microsoft.com"], [], [], [], "{}"));
            var legacyVersion = Version(legacy, legacyDraft);
            LegacyId = legacy.Id; LegacyVersionId = legacyVersion.Id; LegacyFingerprint = legacyVersion.Fingerprint;
            db.AddRange(artifact, version, legacy, legacyVersion,
                new ArtifactDefinitionApplicabilityRule { ArtifactDefinitionVersionId = version.Id });
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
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
        private static async Task CreateCentralConsumptionSchemaAsync(ArtyDbContext db, CancellationToken ct)
        {
            var types = new[] { typeof(Organization), typeof(OrganizationIdentityProvider), typeof(ApplicationUserSyncSource), typeof(ApplicationUserSyncSourceVersion) };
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
                var createTable = $"CREATE TABLE {Quote(table.Name)} ({string.Join(",", columns)})";
                await db.Database.ExecuteSqlRawAsync(createTable, ct);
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
        public Task<ArtimationConnectionControlPlaneScope> OpenAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Interlocked.Increment(ref _openCount);
            var db = new ArtyDbContext(options);
            return Task.FromResult(new ArtimationConnectionControlPlaneScope(db, db));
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
