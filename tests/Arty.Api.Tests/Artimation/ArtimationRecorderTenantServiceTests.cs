using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRecorderTenantServiceTests
{
    [Fact]
    public async Task Process_restart_preserves_receipts_and_compiles_without_overwriting_Recipe()
    {
        await using var fixture = await Fixture.CreateAsync();
        var initial = await fixture.Service.StartAsync(fixture.Command);
        var action = Action(1);
        var appended = await fixture.Service.AppendAsync(initial.SessionId, initial.ConcurrencyToken, action, fixture.Actor);
        Assert.Equal(fixture.Definition.ConcurrencyToken, initial.Context.DraftConcurrencyToken);
        await using var restart = fixture.Open();
        var service = new ArtimationRecorderTenantService(restart, fixture.Clock);
        var recovered = await service.GetAsync(initial.SessionId, fixture.Actor);
        Assert.Equal(appended.ConcurrencyToken, recovered.ConcurrencyToken);
        Assert.Equal(appended.Snapshot.Entries[0], recovered.Snapshot.Entries[0]);
        var retry = await service.AppendAsync(initial.SessionId, initial.ConcurrencyToken, action, fixture.Actor);
        Assert.Equal(recovered.ConcurrencyToken, retry.ConcurrencyToken);
        Assert.Equal(2, await restart.ArtimationAuditEvents.CountAsync());
        var complete = await service.CompleteAsync(initial.SessionId, recovered.ConcurrencyToken, fixture.Actor);
        Assert.Equal("Completed", complete.State);
        Assert.True(complete.Snapshot.Stopped);
        Assert.NotEqual(recovered.ConcurrencyToken, complete.ConcurrencyToken);
        var compiled = ArtimationWorkflowCompiler.CompileForPublication(ArtimationWorkflowSchemaVersions.Graph,
            complete.CompiledRecipeJson!, ArtimationRunnerTypes.Web, "portal");
        _ = ArtimationSchedulingModel.Create(compiled.Plan);
        Assert.Null((await restart.ArtimationDefinitions.SingleAsync()).DraftRecipeJson);
        Assert.Equal(fixture.Command.ExpectedRecipeConcurrencyToken,
            (await restart.ArtimationDefinitions.SingleAsync()).ConcurrencyToken);
        await using var finalRestart = fixture.Open();
        Assert.Equal(complete.CompiledRecipeJson, (await new ArtimationRecorderTenantService(finalRestart, fixture.Clock)
            .GetAsync(initial.SessionId, fixture.Actor)).CompiledRecipeJson);
        Assert.Equal(3, await finalRestart.ArtimationAuditEvents.CountAsync());
    }

    [Theory]
    [InlineData(ArtimationRecipeSourceTypes.Organization)]
    [InlineData(ArtimationRecipeSourceTypes.Provider)]
    public async Task Direct_owner_authoring_is_admitted_without_delegated_customer_context(string source)
    {
        await using var fixture = await Fixture.CreateAsync(source: source);
        var state = await fixture.Service.StartAsync(fixture.Command);
        Assert.Equal(fixture.Actor.TargetOrganizationId, state.Context.RecipeOwnerOrganizationId);
        Assert.Equal(state.Context.TargetOrganizationId, state.Context.ActorOrganizationId);
        Assert.Equal(fixture.Actor.UserId, state.Context.ActorUserId);
        Assert.Equal(fixture.Version.Fingerprint, state.Context.ConnectionFingerprint);
        Assert.Equal(0, state.Context.CreatedAtUtc.Ticks % 10);
        Assert.Equal(15, (state.Context.ExpiresAtUtc - state.Context.CreatedAtUtc).TotalMinutes);
        var repeated = await fixture.Service.StartAsync(fixture.Command);
        Assert.Equal(state.ConcurrencyToken, repeated.ConcurrencyToken);
        Assert.Single(await fixture.Db.ArtimationAuditEvents.ToArrayAsync());
    }

    [Fact]
    public async Task Normal_recorder_start_resolves_the_single_compatible_saved_Connection()
    {
        await using var fixture = await Fixture.CreateAsync();
        fixture.Definition.DraftRecipeJson = JsonSerializer.Serialize(new ArtimationRecipeDraft(
            "Recorded", null, ArtimationWorkflowSchemaVersions.Graph, ArtimationRunnerTypes.Web,
            "portal", "{}", ["Commercial"], ["portal.example.test"]),
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        await fixture.Db.SaveChangesAsync();

        var state = await fixture.Service.StartAsync(fixture.Command with
        {
            ConnectionId = null,
            ConnectionVersionId = null
        });

        Assert.Equal(fixture.Connection.Id, state.Context.ConnectionId);
        Assert.Equal(fixture.Version.Id, state.Context.ConnectionVersionId);
    }

    [Fact]
    public async Task Normal_recorder_start_fails_closed_when_more_than_one_Connection_is_compatible()
    {
        await using var fixture = await Fixture.CreateAsync();
        fixture.Definition.DraftRecipeJson = JsonSerializer.Serialize(new ArtimationRecipeDraft(
            "Recorded", null, ArtimationWorkflowSchemaVersions.Graph, ArtimationRunnerTypes.Web,
            "portal", "{}", ["Commercial"], ["portal.example.test"]),
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var second = new ArtimationConnection
        {
            TargetOrganizationId = fixture.Actor.TargetOrganizationId,
            Key = "second-compatible-connection",
            ServiceType = "portal",
            Status = ArtimationConnectionStatuses.Active,
            CurrentPublishedVersionNumber = 1
        };
        var secondVersion = new ArtimationConnectionVersion
        {
            ArtimationConnectionId = second.Id,
            Connection = second,
            VersionNumber = 1,
            CloudEnvironment = fixture.Version.CloudEnvironment,
            AuthenticationMode = fixture.Version.AuthenticationMode,
            ApprovedHostsJson = fixture.Version.ApprovedHostsJson,
            MetadataJson = fixture.Version.MetadataJson,
            Fingerprint = fixture.Version.Fingerprint
        };
        fixture.Db.AddRange(second, secondVersion);
        await fixture.Db.SaveChangesAsync();

        var error = await Assert.ThrowsAsync<ArtimationPolicyException>(() => fixture.Service.StartAsync(
            fixture.Command with { ConnectionId = null, ConnectionVersionId = null }));
        Assert.Equal("artimation.artifact.connection_unavailable", error.Code);
        Assert.Empty(await fixture.Db.ArtimationRecordingSessions.ToArrayAsync());
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("user")]
    [InlineData("provider")]
    [InlineData("grant")]
    [InlineData("no-user")]
    public async Task Other_owner_user_or_access_path_cannot_read_append_complete_or_cancel(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync();
        var state = await fixture.Service.StartAsync(fixture.Command);
        var actor = mutation switch
        {
            "owner" => fixture.Actor with { ActorOrganizationId = Guid.NewGuid(), TargetOrganizationId = Guid.NewGuid() },
            "user" => fixture.Actor with { UserId = Guid.NewGuid() },
            "provider" => fixture.Actor with { ActorOrganizationId = Guid.NewGuid(), AccessPath = "ProviderDelegated", AccessGrantId = Guid.NewGuid() },
            "grant" => fixture.Actor with { AccessPath = "ExternalGrant", AccessGrantId = Guid.NewGuid() },
            "no-user" => fixture.Actor with { UserId = null },
            _ => throw new InvalidOperationException()
        };
        await Assert.ThrowsAnyAsync<Exception>(() => fixture.Service.GetAsync(state.SessionId, actor));
        await Assert.ThrowsAnyAsync<Exception>(() => fixture.Service.AppendAsync(state.SessionId, state.ConcurrencyToken, Action(1), actor));
        await Assert.ThrowsAnyAsync<Exception>(() => fixture.Service.CompleteAsync(state.SessionId, state.ConcurrencyToken, actor));
        await Assert.ThrowsAnyAsync<Exception>(() => fixture.Service.CancelAsync(state.SessionId, state.ConcurrencyToken, actor));
        Assert.Single(await fixture.Db.ArtimationAuditEvents.ToArrayAsync());
        Assert.Empty((await fixture.Service.GetAsync(state.SessionId, fixture.Actor)).Snapshot.Entries);
    }

    [Theory]
    [InlineData("recipe-owner")]
    [InlineData("recipe-retired")]
    [InlineData("recipe-system")]
    [InlineData("connection-owner")]
    [InlineData("connection-retired")]
    [InlineData("connection-version")]
    [InlineData("connection-hash")]
    [InlineData("connection-metadata")]
    [InlineData("draft-runner")]
    [InlineData("draft-service")]
    [InlineData("draft-cloud")]
    [InlineData("draft-hosts")]
    public async Task Admission_rejects_cross_target_retired_tampered_or_incompatible_source(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync(mutation);
        var error = await Assert.ThrowsAnyAsync<Exception>(() => fixture.Service.StartAsync(fixture.Command));
        Assert.True(error is ArtimationValidationException or ArtimationNotFoundException);
        Assert.Empty(await fixture.Db.ArtimationRecordingSessions.ToArrayAsync());
        Assert.Empty(await fixture.Db.ArtimationAuditEvents.ToArrayAsync());
    }

    [Theory]
    [InlineData("request")]
    [InlineData("recipe")]
    [InlineData("draft-token")]
    [InlineData("connection")]
    [InlineData("version")]
    public async Task Frontend_identifiers_cannot_expand_server_admission(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync();
        var command = mutation switch
        {
            "request" => fixture.Command with { RequestId = Guid.Empty },
            "recipe" => fixture.Command with { RecipeDefinitionId = Guid.NewGuid() },
            "draft-token" => fixture.Command with { ExpectedRecipeConcurrencyToken = Guid.NewGuid() },
            "connection" => fixture.Command with { ConnectionId = Guid.NewGuid() },
            "version" => fixture.Command with { ConnectionVersionId = Guid.NewGuid() },
            _ => throw new InvalidOperationException()
        };
        var error = await Assert.ThrowsAnyAsync<Exception>(() => fixture.Service.StartAsync(command));
        Assert.True(error is ArtimationValidationException or ArtimationNotFoundException or ArtimationConcurrencyException);
        Assert.Empty(await fixture.Db.ArtimationRecordingSessions.ToArrayAsync());
    }

    [Fact]
    public async Task Active_session_blocks_second_start_and_expired_session_is_audited_before_replacement()
    {
        await using var fixture = await Fixture.CreateAsync();
        var state = await fixture.Service.StartAsync(fixture.Command);
        var next = fixture.Command with { RequestId = Guid.NewGuid() };
        await Assert.ThrowsAsync<ArtimationConcurrencyException>(() => fixture.Service.StartAsync(next));
        fixture.Clock.Now = state.Context.ExpiresAtUtc;
        Assert.Equal("Expired", (await fixture.Service.GetAsync(state.SessionId, fixture.Actor)).State);
        await Assert.ThrowsAsync<ArtimationValidationException>(() =>
            fixture.Service.AppendAsync(state.SessionId, state.ConcurrencyToken, Action(1), fixture.Actor));
        var replacement = await fixture.Service.StartAsync(next);
        Assert.Equal("Recording", replacement.State);
        Assert.Equal("Cancelled", (await fixture.Service.GetAsync(state.SessionId, fixture.Actor)).State);
        Assert.Contains(await fixture.Db.ArtimationAuditEvents.ToArrayAsync(), value => value.EventType == "artimation.recording.expired");
    }

    [Fact]
    public async Task Changed_draft_or_connection_revocation_blocks_events_but_allows_empty_cancellation()
    {
        await using var fixture = await Fixture.CreateAsync();
        var state = await fixture.Service.StartAsync(fixture.Command);
        fixture.Definition.ConcurrencyToken = Guid.NewGuid();
        fixture.Connection.Status = ArtimationConnectionStatuses.Retired;
        await fixture.Db.SaveChangesAsync();
        await Assert.ThrowsAnyAsync<Exception>(() =>
            fixture.Service.AppendAsync(state.SessionId, state.ConcurrencyToken, Action(1), fixture.Actor));
        var cancelled = await fixture.Service.CancelAsync(state.SessionId, state.ConcurrencyToken, fixture.Actor);
        Assert.Equal("Cancelled", cancelled.State);
        Assert.Empty(cancelled.Snapshot.Entries);
        Assert.Null(cancelled.CompiledRecipeJson);
        await Assert.ThrowsAsync<ArtimationConcurrencyException>(() =>
            fixture.Service.CancelAsync(state.SessionId, cancelled.ConcurrencyToken, fixture.Actor));
    }

    [Theory]
    [InlineData("changed-retry")]
    [InlineData("stale-token")]
    [InlineData("sequence")]
    [InlineData("literal-form-value")]
    public async Task Unsafe_or_conflicting_events_never_enter_durable_state(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync();
        var state = await fixture.Service.StartAsync(fixture.Command);
        var first = Action(1);
        var current = await fixture.Service.AppendAsync(state.SessionId, state.ConcurrencyToken, first, fixture.Actor);
        var action = mutation switch
        {
            "changed-retry" => first with { InputsJson = """{"selector":"#changed"}""" },
            "sequence" => Action(3),
            "literal-form-value" => new(Guid.NewGuid(), 2, "browser.fill", """{"selector":"#password","value":"sensitive-sentinel"}"""),
            _ => Action(2)
        };
        var token = mutation == "stale-token" ? state.ConcurrencyToken : current.ConcurrencyToken;
        var error = await Assert.ThrowsAsync<ArtimationValidationException>(() =>
            fixture.Service.AppendAsync(state.SessionId, token, action, fixture.Actor));
        Assert.DoesNotContain("sensitive-sentinel", error.Message);
        Assert.Single((await fixture.Service.GetAsync(state.SessionId, fixture.Actor)).Snapshot.Entries);
        Assert.Equal(2, await fixture.Db.ArtimationAuditEvents.CountAsync());
        Assert.DoesNotContain("sensitive-sentinel", (await fixture.Db.ArtimationRecordingSessions.SingleAsync()).SnapshotJson);
    }

    [Fact]
    public async Task Concurrent_recorder_commands_and_stale_Recipe_edit_are_fenced()
    {
        await using var fixture = await Fixture.CreateAsync();
        var state = await fixture.Service.StartAsync(fixture.Command);
        await using var stale = fixture.Open();
        var staleRow = await stale.ArtimationRecordingSessions.SingleAsync();
        var staleRecipe = await stale.ArtimationDefinitions.SingleAsync();
        await stale.ArtimationConnectionVersions.Include(value => value.Connection).SingleAsync();
        await fixture.Service.AppendAsync(state.SessionId, state.ConcurrencyToken, Action(1), fixture.Actor);
        await Assert.ThrowsAsync<ArtimationConcurrencyException>(() =>
            new ArtimationRecorderTenantService(stale, fixture.Clock).AppendAsync(
                state.SessionId, state.ConcurrencyToken, Action(1), fixture.Actor));
        await using var staleEdit = fixture.Open();
        var recipe = await staleEdit.ArtimationDefinitions.SingleAsync();
        var current = await fixture.Service.GetAsync(state.SessionId, fixture.Actor);
        await fixture.Service.AppendAsync(state.SessionId, current.ConcurrencyToken, Action(2), fixture.Actor);
        recipe.Status = ArtimationLifecycleStatuses.Retired;
        recipe.ConcurrencyToken = Guid.NewGuid();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => staleEdit.SaveChangesAsync());
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("context")]
    [InlineData("previous-event")]
    [InlineData("delete")]
    [InlineData("terminal")]
    public async Task EF_guards_preserve_immutable_owner_history_and_terminal_state(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync();
        var state = await fixture.Service.StartAsync(fixture.Command);
        state = await fixture.Service.AppendAsync(state.SessionId, state.ConcurrencyToken, Action(1), fixture.Actor);
        if (mutation == "terminal")
            state = await fixture.Service.CancelAsync(state.SessionId, state.ConcurrencyToken, fixture.Actor);
        var row = await fixture.Db.ArtimationRecordingSessions.SingleAsync();
        switch (mutation)
        {
            case "owner": row.OwnerOrganizationId = Guid.NewGuid(); break;
            case "context": row.ContextJson = "{}"; break;
            case "previous-event":
                var entry = state.Snapshot.Entries[0];
                var modified = state.Snapshot with
                {
                    ConcurrencyToken = Guid.NewGuid(),
                    Entries = [entry with { Action = entry.Action with { InputsJson = """{"selector":"#changed"}""" } }]
                };
                row.SnapshotJson = JsonSerializer.Serialize(modified);
                row.SnapshotFingerprint = ArtimationFingerprint.ComputeObject(modified);
                row.ConcurrencyToken = modified.ConcurrencyToken;
                break;
            case "delete": fixture.Db.Remove(row); break;
            case "terminal": row.UpdatedAtUtc = row.UpdatedAtUtc.AddSeconds(1); break;
        }
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Db.SaveChangesAsync());
    }

    internal static ArtimationRecordedAction Action(int sequence) =>
        new(Guid.NewGuid(), sequence, "browser.click", """{"selector":"#go"}""");

    internal sealed class Clock : TimeProvider
    {
        public DateTime Now { get; set; } = new(2026, 10, 3, 12, 0, 0, DateTimeKind.Utc);
        public override DateTimeOffset GetUtcNow() => new(Now);
    }

    internal sealed class Fixture : IAsyncDisposable
    {
        public required TenantDbContext Db { get; init; }
        public required DbContextOptions<TenantDbContext> Options { get; init; }
        public required ArtimationDefinition Definition { get; init; }
        public required ArtimationConnection Connection { get; init; }
        public required ArtimationConnectionVersion Version { get; init; }
        public required ArtimationActorContext Actor { get; init; }
        public required StartArtimationRecordingCommand Command { get; init; }
        public Clock Clock { get; } = new();
        public ArtimationRecorderTenantService Service => new(Db, Clock);
        public TenantDbContext Open() => new(Options);
        public static async Task<Fixture> CreateAsync(string? mutation = null,
            string source = ArtimationRecipeSourceTypes.Organization, DbContextOptions<TenantDbContext>? options = null)
        {
            options ??= new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options;
            var db = new TenantDbContext(options);
            var owner = Guid.NewGuid();
            var actor = new ArtimationActorContext(Guid.NewGuid(), owner, owner, "DirectMember", null, null);
            var definition = new ArtimationDefinition { Key = "recorded-recipe", SourceType = source, OwnerOrganizationId = owner };
            var draft = ArtimationGovernanceRules.NormalizeConnectionDraft("portal", new(
                "Commercial", ArtimationAuthenticationModes.None, null, ["portal.example.test"], [], [], [], "{}"));
            var connection = new ArtimationConnection
            {
                TargetOrganizationId = owner, Key = "recorded-connection", ServiceType = "portal",
                Status = ArtimationConnectionStatuses.Active, CurrentPublishedVersionNumber = 1
            };
            var version = new ArtimationConnectionVersion
            {
                ArtimationConnectionId = connection.Id, Connection = connection, VersionNumber = 1,
                CloudEnvironment = draft.CloudEnvironment, AuthenticationMode = draft.AuthenticationMode,
                ApprovedHostsJson = JsonSerializer.Serialize(draft.ApprovedHosts), MetadataJson = draft.MetadataJson,
                Fingerprint = ArtimationFingerprint.ComputeConnection("portal", draft)
            };
            switch (mutation)
            {
                case "recipe-owner": definition.OwnerOrganizationId = Guid.NewGuid(); break;
                case "recipe-retired": definition.Status = ArtimationLifecycleStatuses.Retired; break;
                case "recipe-system": definition.SourceType = ArtimationRecipeSourceTypes.Arty; definition.OwnerOrganizationId = null; break;
                case "connection-owner": connection.TargetOrganizationId = Guid.NewGuid(); break;
                case "connection-retired": connection.Status = ArtimationConnectionStatuses.Retired; break;
                case "connection-version": connection.CurrentPublishedVersionNumber = 2; break;
                case "connection-hash": version.Fingerprint = new('a', 64); break;
                case "connection-metadata": version.MetadataJson = """{"changed":true}"""; break;
                case "draft-runner":
                case "draft-service":
                case "draft-cloud":
                case "draft-hosts":
                    var recipe = new ArtimationRecipeDraft("Recorded", null, ArtimationWorkflowSchemaVersions.Graph,
                        mutation == "draft-runner" ? ArtimationRunnerTypes.Windows : ArtimationRunnerTypes.Web,
                        mutation == "draft-service" ? "entra" : "portal", "{}",
                        [mutation == "draft-cloud" ? "GCC" : "Commercial"],
                        [mutation == "draft-hosts" ? "other.example.test" : "portal.example.test"]);
                    definition.DraftRecipeJson = JsonSerializer.Serialize(recipe, new JsonSerializerOptions(JsonSerializerDefaults.Web));
                    break;
            }
            db.AddRange(definition, connection, version);
            await db.SaveChangesAsync();
            return new()
            {
                Db = db, Options = options, Definition = definition, Connection = connection, Version = version, Actor = actor,
                Command = new(Guid.NewGuid(), definition.Id, definition.ConcurrencyToken, connection.Id, version.Id, actor)
            };
        }
        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}
