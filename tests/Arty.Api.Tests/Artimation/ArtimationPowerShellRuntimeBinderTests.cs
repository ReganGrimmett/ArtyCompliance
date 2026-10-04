using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Secrets;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Windows;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationPowerShellRuntimeBinderTests
{
    [Fact]
    public async Task Provider_script_is_bound_to_exact_pinned_owner_and_connection()
    {
        await using var fixture =
            await Fixture.CreateAsync(
                ArtimationRecipeSourceTypes.Provider);

        var result =
            await fixture.Binder.BindAsync(
                fixture.Db,
                fixture.Lease,
                fixture.Request());

        Assert.NotNull(
            result.PowerShell);

        Assert.Equal(
            fixture.Connection.Id,
            result.PowerShell!.ConnectionId);

        Assert.Equal(
            fixture.ConnectionVersion.Id,
            result.PowerShell.ConnectionVersionId);

        Assert.Equal(
            fixture.ScriptOwner,
            result.PowerShell
                .ScriptOwnerOrganizationId);

        Assert.Equal(
            fixture.ScriptVersionId,
            result.PowerShell.ScriptVersionId);
    }

    [Fact]
    public async Task Credential_is_resolved_only_from_pinned_connection_reference()
    {
        await using var fixture =
            await Fixture.CreateAsync(
                ArtimationRecipeSourceTypes.Provider);

        var result =
            await fixture.Binder.BindAsync(
                fixture.Db,
                fixture.Lease,
                fixture.Request());

        Assert.Equal(
            fixture.ConnectionVersion
                .CredentialReference,
            fixture.SecretResolver.LastReference);

        var environment =
            Assert.Single(
                result.PowerShell!
                    .EnvironmentVariables);

        Assert.Equal(
            "ARTY_SECRET_CREDENTIAL",
            environment.Name);

        Assert.Equal(
            "resolved-target-secret",
            environment.Value);

        Assert.True(
            environment.Sensitive);
    }

    [Fact]
    public async Task Different_provider_script_owner_is_denied()
    {
        await using var fixture =
            await Fixture.CreateAsync(
                ArtimationRecipeSourceTypes.Provider);

        var request =
            fixture.Request(
                scriptOwnerOrganizationId:
                    Guid.NewGuid());

        await Assert.ThrowsAsync<
            ArtimationJobTenantException>(
                () =>
                    fixture.Binder.BindAsync(
                        fixture.Db,
                        fixture.Lease,
                        request));
    }

    [Fact]
    public async Task Organization_script_must_belong_to_target()
    {
        await using var fixture =
            await Fixture.CreateAsync(
                ArtimationRecipeSourceTypes.Organization);

        var accepted =
            await fixture.Binder.BindAsync(
                fixture.Db,
                fixture.Lease,
                fixture.Request(
                    scriptOwnerOrganizationId:
                        fixture.Target));

        Assert.Equal(
            fixture.Target,
            accepted.PowerShell!
                .ScriptOwnerOrganizationId);

        var denied =
            fixture.Request(
                scriptOwnerOrganizationId:
                    Guid.NewGuid());

        await Assert.ThrowsAsync<
            ArtimationJobTenantException>(
                () =>
                    fixture.Binder.BindAsync(
                        fixture.Db,
                        fixture.Lease,
                        denied));
    }

    [Fact]
    public async Task Stale_connection_fingerprint_is_denied()
    {
        await using var fixture =
            await Fixture.CreateAsync(
                ArtimationRecipeSourceTypes.Provider,
                bindingConnectionFingerprint:
                    new string('b', 64));

        await Assert.ThrowsAsync<
            ArtimationJobTenantException>(
                () =>
                    fixture.Binder.BindAsync(
                        fixture.Db,
                        fixture.Lease,
                        fixture.Request()));
    }

    [Fact]
    public async Task Unknown_script_parameter_is_denied()
    {
        await using var fixture =
            await Fixture.CreateAsync(
                ArtimationRecipeSourceTypes.Provider);

        var request =
            fixture.Request(
                parameters:
                    new
                    {
                        TenantId =
                            Guid.NewGuid(),
                        Unexpected =
                            "value"
                    });

        await Assert.ThrowsAsync<
            ArtimationJobTenantException>(
                () =>
                    fixture.Binder.BindAsync(
                        fixture.Db,
                        fixture.Lease,
                        request));
    }

    [Fact]
    public async Task Local_resource_connection_is_denied()
    {
        await using var fixture =
            await Fixture.CreateAsync(
                ArtimationRecipeSourceTypes.Provider,
                approvedFileRoots:
                    new[]
                    {
                        @"C:\Sensitive"
                    });

        var request =
            fixture.Request() with
            {
                AllowedFileRoots =
                    new[]
                    {
                        @"C:\Sensitive"
                    }
            };

        var exception =
            await Assert.ThrowsAsync<
                ArtimationJobTenantException>(
                    () =>
                        fixture.Binder.BindAsync(
                            fixture.Db,
                            fixture.Lease,
                            request));

        Assert.Equal(
            "artimation.script.runtime.local_resource_isolation_unavailable",
            exception.Code);
    }

    [Fact]
    public async Task Secret_resolution_failure_is_generic_and_fail_closed()
    {
        await using var fixture =
            await Fixture.CreateAsync(
                ArtimationRecipeSourceTypes.Provider,
                failSecret:
                    true);

        var exception =
            await Assert.ThrowsAsync<
                ArtimationJobTenantException>(
                    () =>
                        fixture.Binder.BindAsync(
                            fixture.Db,
                            fixture.Lease,
                            fixture.Request()));

        Assert.Equal(
            503,
            exception.StatusCode);

        Assert.Equal(
            "artimation.script.runtime.credential_unavailable",
            exception.Code);

        Assert.DoesNotContain(
            fixture.ConnectionVersion
                .CredentialReference!,
            exception.Message,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ArtimationRecipeSourceTypes.Provider, false)]
    [InlineData(ArtimationRecipeSourceTypes.Organization, false)]
    [InlineData(ArtimationRecipeSourceTypes.Provider, true)]
    [InlineData(ArtimationRecipeSourceTypes.Organization, true)]
    public async Task Scheduled_script_inputs_preserve_runtime_target_authority(string sourceType, bool wrongTarget)
    {
        await using var fixture = await Fixture.CreateAsync(sourceType);
        var recipe = JsonSerializer.Serialize(new
        {
            graphVersion = ArtimationWorkflowSchemaVersions.Graph,
            entryNodeId = "collect",
            variables = new[] { new { name = "tenant", type = "string", required = true } },
            outputs = Array.Empty<object>(),
            nodes = new[]
            {
                new
                {
                    id = "collect", type = "action", actionType = "script.powershell", actionVersion = 1,
                    scriptOwnerOrganizationId = fixture.ScriptOwner,
                    scriptDefinitionId = fixture.ScriptDefinitionId,
                    scriptVersionId = fixture.ScriptVersionId,
                    parameters = new { TenantId = "{{variables.tenant}}" }
                }
            }
        });
        var compiled = ArtimationWorkflowCompiler.CompileForPublication(
            ArtimationWorkflowSchemaVersions.Graph, recipe, ArtimationRunnerTypes.Windows, "entra");
        var now = DateTime.UtcNow;
        var invocation = Assert.Single(ArtimationWorkflowScheduler.PlanNext(
            ArtimationSchedulingModel.Create(compiled.Plan),
            JsonSerializer.Serialize(new { tenant = fixture.Target }), [], now, now).Actions);
        var request = fixture.Request() with
        {
            InputsJson = invocation.InputsJson,
            TargetOrganizationId = wrongTarget ? Guid.NewGuid() : fixture.Target
        };
        if (wrongTarget)
        {
            await Assert.ThrowsAsync<ArtimationJobTenantException>(
                () => fixture.Binder.BindAsync(fixture.Db, fixture.Lease, request));
            Assert.Null(fixture.SecretResolver.LastReference);
            return;
        }
        var admitted = await fixture.Binder.BindAsync(fixture.Db, fixture.Lease, request);
        Assert.Equal(fixture.Target, admitted.TargetOrganizationId);
        Assert.Equal(fixture.ScriptOwner, admitted.PowerShell!.ScriptOwnerOrganizationId);
        Assert.Equal(fixture.ScriptVersionId, admitted.PowerShell.ScriptVersionId);
        Assert.Equal(fixture.ConnectionVersion.Id, admitted.PowerShell.ConnectionVersionId);
        Assert.Equal(JsonSerializer.Serialize(fixture.Target), Assert.Single(admitted.PowerShell.Parameters).ValueJson);
    }
    private sealed class Fixture
        : IAsyncDisposable
    {
        private Fixture()
        {
        }

        public required TenantDbContext Db { get; init; }

        public required ArtimationInvocationLease Lease { get; init; }

        public required Guid Target { get; init; }

        public required Guid Actor { get; init; }

        public required Guid ScriptOwner { get; init; }

        public required Guid ScriptDefinitionId { get; init; }

        public required Guid ScriptVersionId { get; init; }

        public required ArtimationConnection Connection { get; init; }

        public required ArtimationConnectionVersion
            ConnectionVersion { get; init; }

        public required ArtimationExecutionBinding
            ExecutionBinding { get; init; }

        public required FakeSecretResolver
            SecretResolver { get; init; }

        public required ArtimationPowerShellRuntimeBinder
            Binder { get; init; }

        public static async Task<Fixture>
            CreateAsync(
                string sourceType,
                bool failSecret = false,
                string? bindingConnectionFingerprint = null,
                IReadOnlyList<string>? approvedFileRoots = null,
                IReadOnlyList<string>? approvedRegistryRoots = null)
        {
            var options =
                new DbContextOptionsBuilder<
                        TenantDbContext>()
                    .UseInMemoryDatabase(
                        Guid.NewGuid()
                            .ToString("N"))
                    .Options;

            var db =
                new TenantDbContext(
                    options);

            var target =
                Guid.NewGuid();

            var actor =
                sourceType ==
                    ArtimationRecipeSourceTypes.Provider
                    ? Guid.NewGuid()
                    : target;

            var owner =
                sourceType ==
                    ArtimationRecipeSourceTypes.Provider
                    ? actor
                    : target;

            var connection =
                new ArtimationConnection
                {
                    TargetOrganizationId =
                        target,
                    Key =
                        "entra-runtime",
                    ServiceType =
                        "entra",
                    Status =
                        ArtimationConnectionStatuses.Active,
                    CurrentPublishedVersionNumber =
                        1,
                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            var connectionVersion =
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
                        "secretref:test:target",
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
                        JsonSerializer.Serialize(
                            approvedRegistryRoots ??
                            Array.Empty<string>()),
                    MetadataJson =
                        "{}",
                    Fingerprint =
                        Hash('c'),
                    PublishedAtUtc =
                        DateTime.UtcNow
                };

            connectionVersion.Fingerprint = ArtimationFingerprint.ComputeConnection(connection.ServiceType,
                ArtimationGovernanceRules.NormalizeConnectionDraft(connection.ServiceType, new(
                    connectionVersion.CloudEnvironment, connectionVersion.AuthenticationMode, connectionVersion.CredentialReference,
                    ArtimationGovernanceRules.DeserializeStringArray(connectionVersion.ApprovedHostsJson),
                    ArtimationGovernanceRules.DeserializeStringArray(connectionVersion.ApprovedScopesJson),
                    ArtimationGovernanceRules.DeserializeStringArray(connectionVersion.ApprovedFileRootsJson),
                    ArtimationGovernanceRules.DeserializeStringArray(connectionVersion.ApprovedRegistryRootsJson),
                    connectionVersion.MetadataJson)));
            var execution =
                Guid.NewGuid();

            var recipeDefinition =
                Guid.NewGuid();

            var recipeVersion =
                Guid.NewGuid();

            var binding =
                new ArtimationExecutionBinding
                {
                    ExecutionId =
                        execution,
                    CorrelationId =
                        Guid.NewGuid(),
                    ActorOrganizationId =
                        actor,
                    TargetOrganizationId =
                        target,
                    AccessPath =
                        sourceType ==
                            ArtimationRecipeSourceTypes.Provider
                            ? "ProviderDelegated"
                            : "DirectMember",
                    ArtimationDefinitionId =
                        recipeDefinition,
                    ArtimationVersionId =
                        recipeVersion,
                    RecipeSourceType =
                        sourceType,
                    RecipeOwnerOrganizationId =
                        owner,
                    RecipeFingerprint =
                        Hash('d'),
                    RunnerType =
                        ArtimationRunnerTypes.Windows,
                    ServiceType =
                        "entra",
                    ConnectionId =
                        connection.Id,
                    ConnectionVersionId =
                        connectionVersion.Id,
                    ConnectionFingerprint =
                        bindingConnectionFingerprint ??
                        connectionVersion.Fingerprint,
                    CloudEnvironment =
                        connectionVersion.CloudEnvironment,
                    DestinationProfileFingerprint =
                        Hash('e'),
                    BindingFingerprint =
                        Hash('f'),
                    ArtifactDefinitionId =
                        Guid.NewGuid(),
                    ArtifactDefinitionVersionId =
                        Guid.NewGuid()
                };

            db.AddRange(
                connection,
                connectionVersion,
                binding);

            await db.SaveChangesAsync();

            var scriptDefinition =
                Guid.NewGuid();

            var scriptVersion =
                Guid.NewGuid();

            var source =
                ScriptSource(
                    owner,
                    sourceType,
                    scriptDefinition,
                    scriptVersion);

            var sourceResolver =
                new FakeScriptSourceResolver(
                    source);

            var secretResolver =
                new FakeSecretResolver(
                    failSecret);

            return new Fixture
            {
                Db =
                    db,
                Lease = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()),
                Target =
                    target,
                Actor =
                    actor,
                ScriptOwner =
                    owner,
                ScriptDefinitionId =
                    scriptDefinition,
                ScriptVersionId =
                    scriptVersion,
                Connection =
                    connection,
                ConnectionVersion =
                    connectionVersion,
                ExecutionBinding =
                    binding,
                SecretResolver =
                    secretResolver,
                Binder =
                    new ArtimationPowerShellRuntimeBinder(
                        sourceResolver,
                        secretResolver)
            };
        }

        public ArtimationNativeActionRequest
            Request(
                Guid? scriptOwnerOrganizationId = null,
                object? parameters = null)
        {
            var input =
                JsonSerializer.Serialize(
                    new
                    {
                        scriptOwnerOrganizationId =
                            scriptOwnerOrganizationId ??
                            ScriptOwner,
                        scriptDefinitionId =
                            ScriptDefinitionId,
                        scriptVersionId =
                            ScriptVersionId,
                        parameters =
                            parameters ??
                            new
                            {
                                TenantId =
                                    Guid.NewGuid()
                            }
                    });

            return new(
                Guid.NewGuid(),
                Guid.NewGuid(),
                ExecutionBinding.ExecutionId,
                Lease.AttemptId,
                Lease.RunnerInstanceId,
                ExecutionBinding.ActorOrganizationId,
                Target,
                null,
                ExecutionBinding.ArtimationDefinitionId,
                ExecutionBinding.ArtimationVersionId,
                "script.powershell",
                1,
                input,
                120,
                DateTime.UtcNow.AddMinutes(2),
                new[]
                {
                    "graph.microsoft.com",
                    "login.microsoftonline.com"
                },
                Array.Empty<string>(),
                Array.Empty<string>());
        }

        public ValueTask DisposeAsync() =>
            Db.DisposeAsync();

        private static ArtimationScriptPublishedSourceState
            ScriptSource(
                Guid owner,
                string sourceType,
                Guid definition,
                Guid version)
        {
            const string content =
                "param([guid]$TenantId)`n";

            var contentHash =
                Convert.ToHexString(
                        SHA256.HashData(
                            Encoding.UTF8.GetBytes(
                                content)))
                    .ToLowerInvariant();

            return new(
                new ArtimationScriptPublishedVersionState(
                    definition,
                    version,
                    1,
                    "entra-users-export",
                    sourceType,
                    owner,
                    "Entra Users Export",
                    null,
                    ArtimationScriptRuntimeEngines
                        .WindowsPowerShell51,
                    contentHash,
                    Hash('b'),
                    Hash('a'),
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    DateTime.UtcNow,
                    new[]
                    {
                        new ArtimationScriptParameterDefinition(
                            "TenantId",
                            ArtimationScriptParameterValueTypes.Guid,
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
                    }),
                content);
        }

        private static string Hash(
            char value) =>
            new(value, 64);
    }

    private sealed class FakeScriptSourceResolver
        : IArtimationPublishedScriptRuntimeSourceResolver
    {
        private readonly ArtimationScriptPublishedSourceState
            _source;

        public FakeScriptSourceResolver(
            ArtimationScriptPublishedSourceState source)
        {
            _source =
                source;
        }

        public Task<ArtimationScriptPublishedSourceState>
            ResolveAsync(
                TenantDbContext targetDb,
                Guid targetOrganizationId,
                ArtimationInvocationLease lease,
                ArtimationNativeActionRequest request,
                CancellationToken cancellationToken = default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            return Task.FromResult(
                _source);
        }

        public Task RequireDeliveryAsync(
            TenantDbContext targetDb,
            Guid targetOrganizationId,
            ArtimationInvocationLease lease,
            ArtimationNativeActionRequest request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSecretResolver
        : ISecretReferenceResolver
    {
        private readonly bool _fail;

        public FakeSecretResolver(
            bool fail)
        {
            _fail =
                fail;
        }

        public string? LastReference
        {
            get;
            private set;
        }

        public Task<string> ResolveAsync(
            string secretReference,
            CancellationToken cancellationToken = default)
        {
            LastReference =
                secretReference;

            if (_fail)
            {
                throw new SecretReferenceResolutionException(
                    "secret.test.unavailable",
                    "test secret unavailable");
            }

            return Task.FromResult(
                "resolved-target-secret");
        }
    }
}