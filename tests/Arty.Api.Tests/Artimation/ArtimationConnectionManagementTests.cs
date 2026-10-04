using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationConnectionManagementTests
{
    [Fact]
    public async Task Delegated_target_reads_and_historical_versions_redact_credentials_and_identity_metadata()
    {
        await using var fixture = await Fixture.CreateAsync();
        var trustedDraft = Draft() with
        {
            AuthenticationMode = ArtimationAuthenticationModes.ApplicationOAuth,
            CredentialReference = "secretref:keyvault:credential-sentinel",
            MetadataJson = """{"tenantId":"identity-sentinel","captureRegion":"metadata-sentinel"}"""
        };
        var first = await fixture.PublishAsync(trustedDraft);
        var second = await fixture.PublishAsync(trustedDraft with { ApprovedScopes = ["Policy.Read.All"] });
        await fixture.PublishAsync(Draft(), fixture.ForeignConnection.Id, fixture.ForeignActor);
        var auditCount = await fixture.Db.ArtimationAuditEvents.CountAsync();
        await using var restarted = fixture.Open();
        var service = new ArtimationConnectionTenantService(restarted);
        var actor = fixture.ProviderActor;
        Assert.NotEqual(actor.ActorOrganizationId, actor.TargetOrganizationId);
        var list = await service.ListAsync(fixture.Owner, actor);
        Assert.Equal(1, list.TotalCount);
        var listed = Assert.Single(list.Items);
        Assert.Equal(fixture.Connection.Id, listed.Id);
        Assert.Equal(fixture.Owner, listed.TargetOrganizationId);
        var detail = await service.GetAsync(fixture.Owner, fixture.Connection.Id, actor);
        Assert.Equal(listed, detail);
        Assert.Equal(2, detail.CurrentPublishedVersionNumber);
        var history = await service.HistoryAsync(fixture.Owner, fixture.Connection.Id, actor);
        Assert.Equal(2, history.TotalCount);
        Assert.Equal(new[] { 2, 1 }, history.Items.Select(value => value.VersionNumber));
        var historical = await service.GetVersionAsync(fixture.Owner, fixture.Connection.Id, first.ConnectionVersionId, actor);
        AssertSameVersion(first, historical);
        AssertSameVersion(second, history.Items[0]);
        var json = JsonSerializer.Serialize(new { list, detail, history, historical });
        Assert.DoesNotContain("credential-sentinel", json);
        Assert.DoesNotContain("identity-sentinel", json);
        Assert.DoesNotContain("metadata-sentinel", json);
        Assert.DoesNotContain("CredentialReference", json);
        Assert.DoesNotContain("MetadataJson", json);
        Assert.DoesNotContain(fixture.ForeignConnection.Id.ToString(), json);
        Assert.Equal(auditCount, await restarted.ArtimationAuditEvents.CountAsync());
        Assert.False(restarted.ChangeTracker.HasChanges());
    }

    [Fact]
    public async Task Filtered_pages_are_stable_target_scoped_and_report_server_counts()
    {
        await using var fixture = await Fixture.CreateAsync();
        var first = await fixture.Service.CreateAsync(new(fixture.Owner, "alpha-one", "portal", fixture.Actor));
        var second = await fixture.Service.CreateAsync(new(fixture.Owner, "alpha-two", "portal", fixture.Actor));
        await fixture.PublishAsync(Draft(), first.Id);
        await fixture.PublishAsync(Draft(), second.Id);
        var secondCurrent = await fixture.Service.GetAsync(fixture.Owner, second.Id, fixture.Actor);
        await fixture.Service.ChangeStatusAsync(new(second.Id, secondCurrent.ConcurrencyToken,
            ArtimationConnectionStatuses.Disabled, fixture.Actor));
        await fixture.Service.CreateAsync(new(fixture.Owner, "zeta", "microsoft.graph", fixture.Actor));
        var audits = await fixture.Db.ArtimationAuditEvents.CountAsync();
        var page = await fixture.Service.ListAsync(fixture.Owner, fixture.Actor, take: 1, query: "ALPHA");
        Assert.Equal(2, page.TotalCount);
        Assert.Equal(0, page.Skip);
        Assert.Equal(1, page.Take);
        Assert.Equal(first.Id, Assert.Single(page.Items).Id);
        var next = await fixture.Service.ListAsync(fixture.Owner, fixture.Actor, skip: 1, take: 1, query: "alpha");
        Assert.Equal(2, next.TotalCount);
        Assert.Equal(second.Id, Assert.Single(next.Items).Id);
        await using var restarted = fixture.Open();
        var repeated = await new ArtimationConnectionTenantService(restarted)
            .ListAsync(fixture.Owner, fixture.ProviderActor, take: 1, query: "alpha");
        Assert.Equal(page.Items.ToArray(), repeated.Items.ToArray());
        var disabled = await fixture.Service.ListAsync(fixture.Owner, fixture.Actor, status: "disabled");
        Assert.Equal(second.Id, Assert.Single(disabled.Items).Id);
        var graph = await fixture.Service.ListAsync(fixture.Owner, fixture.Actor, serviceType: "MICROSOFT.GRAPH");
        Assert.Equal("zeta", Assert.Single(graph.Items).Key);
        var portal = await fixture.Service.ListAsync(fixture.Owner, fixture.Actor, serviceType: "portal");
        Assert.Equal(3, portal.TotalCount);
        var beyond = await fixture.Service.ListAsync(fixture.Owner, fixture.Actor, skip: 20, take: 1);
        Assert.Equal(4, beyond.TotalCount);
        Assert.Empty(beyond.Items);
        Assert.Equal(audits, await fixture.Db.ArtimationAuditEvents.CountAsync());
    }

    [Fact]
    public async Task Disabled_connection_history_remains_readable_while_only_current_active_version_can_execute()
    {
        await using var fixture = await Fixture.CreateAsync();
        var first = await fixture.PublishAsync(Draft());
        var middle = await fixture.PublishAsync(Draft() with { ApprovedHosts = ["second.example.test"] });
        var latest = await fixture.PublishAsync(Draft() with { ApprovedHosts = ["third.example.test"] });
        var page = await fixture.Service.HistoryAsync(fixture.Owner, fixture.Connection.Id, fixture.Actor, skip: 1, take: 1);
        Assert.Equal(3, page.TotalCount);
        AssertSameVersion(middle, Assert.Single(page.Items));
        var current = await fixture.Service.GetExecutableVersionAsync(fixture.Connection.Id, latest.ConnectionVersionId, fixture.Owner);
        AssertSameVersion(latest, current);
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => fixture.Service.GetExecutableVersionAsync(
            fixture.Connection.Id, first.ConnectionVersionId, fixture.Owner));
        var state = await fixture.Service.GetAsync(fixture.Owner, fixture.Connection.Id, fixture.Actor);
        await fixture.Service.ChangeStatusAsync(new(fixture.Connection.Id, state.ConcurrencyToken,
            ArtimationConnectionStatuses.Disabled, fixture.Actor));
        var history = await fixture.Service.HistoryAsync(fixture.Owner, fixture.Connection.Id, fixture.ProviderActor);
        Assert.Equal(new[] { 3, 2, 1 }, history.Items.Select(value => value.VersionNumber));
        AssertSameVersion(first, await fixture.Service.GetVersionAsync(fixture.Owner, fixture.Connection.Id,
            first.ConnectionVersionId, fixture.ProviderActor));
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => fixture.Service.GetExecutableVersionAsync(
            fixture.Connection.Id, latest.ConnectionVersionId, fixture.Owner));
    }

    [Theory]
    [InlineData("list-skip")]
    [InlineData("list-zero")]
    [InlineData("list-large")]
    [InlineData("query")]
    [InlineData("status")]
    [InlineData("service")]
    [InlineData("history-skip")]
    [InlineData("history-large")]
    public async Task Invalid_read_bounds_and_filters_fail_without_writes(string invalid)
    {
        await using var fixture = await Fixture.CreateAsync();
        var audits = await fixture.Db.ArtimationAuditEvents.CountAsync();
        Func<Task> request = invalid switch
        {
            "list-skip" => () => fixture.Service.ListAsync(fixture.Owner, fixture.Actor, skip: -1),
            "list-zero" => () => fixture.Service.ListAsync(fixture.Owner, fixture.Actor, take: 0),
            "list-large" => () => fixture.Service.ListAsync(fixture.Owner, fixture.Actor, take: 101),
            "query" => () => fixture.Service.ListAsync(fixture.Owner, fixture.Actor, query: new string('x', 257)),
            "status" => () => fixture.Service.ListAsync(fixture.Owner, fixture.Actor, status: "Unrecognized"),
            "service" => () => fixture.Service.ListAsync(fixture.Owner, fixture.Actor, serviceType: "invalid/service"),
            "history-skip" => () => fixture.Service.HistoryAsync(fixture.Owner, fixture.Connection.Id, fixture.Actor, skip: -1),
            "history-large" => () => fixture.Service.HistoryAsync(fixture.Owner, fixture.Connection.Id, fixture.Actor, take: 101),
            _ => throw new InvalidOperationException()
        };
        var error = await Assert.ThrowsAnyAsync<Exception>(request);
        Assert.True(error is ArtimationPolicyException or ArtimationValidationException);
        Assert.Equal(audits, await fixture.Db.ArtimationAuditEvents.CountAsync());
        Assert.Empty(await fixture.Db.ArtimationConnectionVersions.ToArrayAsync());
        Assert.False(fixture.Db.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData("list")]
    [InlineData("detail")]
    [InlineData("history")]
    [InlineData("version")]
    [InlineData("configuration")]
    [InlineData("publication")]
    public async Task Actor_target_mismatch_cannot_read_validate_or_publish_into_another_target(string operation)
    {
        await using var fixture = await Fixture.CreateAsync();
        var foreignVersion = await fixture.PublishAsync(Draft(), fixture.ForeignConnection.Id, fixture.ForeignActor);
        var before = await fixture.Db.ArtimationAuditEvents.CountAsync();
        Func<Task> request = operation switch
        {
            "list" => () => fixture.Service.ListAsync(fixture.ForeignOwner, fixture.Actor),
            "detail" => () => fixture.Service.GetAsync(fixture.ForeignOwner, fixture.ForeignConnection.Id, fixture.Actor),
            "history" => () => fixture.Service.HistoryAsync(fixture.ForeignOwner, fixture.ForeignConnection.Id, fixture.Actor),
            "version" => () => fixture.Service.GetVersionAsync(fixture.ForeignOwner, fixture.ForeignConnection.Id,
                foreignVersion.ConnectionVersionId, fixture.Actor),
            "configuration" => () => fixture.Service.ValidateConfigurationAsync(fixture.ForeignOwner,
                fixture.ForeignConnection.Id, Draft(), fixture.Actor),
            "publication" => () => fixture.Service.PublishPublicVersionAsync(fixture.ForeignOwner,
                new(fixture.ForeignConnection.Id, Guid.NewGuid(), Draft(), fixture.Actor)),
            _ => throw new InvalidOperationException()
        };
        await Assert.ThrowsAsync<ArtimationValidationException>(request);
        Assert.Equal(before, await fixture.Db.ArtimationAuditEvents.CountAsync());
        Assert.Single(await fixture.Db.ArtimationConnectionVersions.ToArrayAsync());
        Assert.False(fixture.Db.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData("detail")]
    [InlineData("history")]
    [InlineData("version")]
    [InlineData("configuration")]
    [InlineData("publication")]
    public async Task Foreign_connection_and_version_identifiers_are_unavailable_in_the_authorized_target(string operation)
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.PublishAsync(Draft());
        var foreign = await fixture.PublishAsync(Draft(), fixture.ForeignConnection.Id, fixture.ForeignActor);
        var audits = await fixture.Db.ArtimationAuditEvents.CountAsync();
        Func<Task> request = operation switch
        {
            "detail" => () => fixture.Service.GetAsync(fixture.Owner, fixture.ForeignConnection.Id, fixture.ProviderActor),
            "history" => () => fixture.Service.HistoryAsync(fixture.Owner, fixture.ForeignConnection.Id, fixture.ProviderActor),
            "version" => () => fixture.Service.GetVersionAsync(fixture.Owner, fixture.Connection.Id,
                foreign.ConnectionVersionId, fixture.ProviderActor),
            "configuration" => () => fixture.Service.ValidateConfigurationAsync(fixture.Owner,
                fixture.ForeignConnection.Id, Draft(), fixture.ProviderActor),
            "publication" => () => fixture.Service.PublishPublicVersionAsync(fixture.Owner,
                new(fixture.ForeignConnection.Id, Guid.NewGuid(), Draft(), fixture.ProviderActor)),
            _ => throw new InvalidOperationException()
        };
        await Assert.ThrowsAsync<ArtimationNotFoundException>(request);
        Assert.Equal(audits, await fixture.Db.ArtimationAuditEvents.CountAsync());
        Assert.Equal(2, await fixture.Db.ArtimationConnectionVersions.CountAsync());
        Assert.False(fixture.Db.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData("empty-actor")]
    [InlineData("direct-foreign")]
    [InlineData("direct-grant")]
    [InlineData("provider-self")]
    [InlineData("provider-no-grant")]
    [InlineData("external")]
    public async Task Invalid_access_path_context_cannot_list_target_connections(string invalid)
    {
        await using var fixture = await Fixture.CreateAsync();
        var actor = invalid switch
        {
            "empty-actor" => fixture.Actor with { ActorOrganizationId = Guid.Empty },
            "direct-foreign" => fixture.Actor with { ActorOrganizationId = fixture.ForeignOwner },
            "direct-grant" => fixture.Actor with { AccessGrantId = Guid.NewGuid() },
            "provider-self" => fixture.ProviderActor with { ActorOrganizationId = fixture.Owner },
            "provider-no-grant" => fixture.ProviderActor with { AccessGrantId = null },
            "external" => fixture.Actor with { AccessPath = "ExternalGrant", AccessGrantId = Guid.NewGuid() },
            _ => throw new InvalidOperationException()
        };
        await Assert.ThrowsAsync<ArtimationValidationException>(() => fixture.Service.ListAsync(fixture.Owner, actor));
    }

    [Theory]
    [InlineData("hash-syntax")]
    [InlineData("hash-content")]
    [InlineData("hosts")]
    [InlineData("scopes")]
    [InlineData("file-roots")]
    [InlineData("registry-roots")]
    [InlineData("metadata")]
    [InlineData("credential")]
    [InlineData("cloud")]
    [InlineData("malformed-json")]
    public async Task Corrupted_imported_version_cannot_be_read_as_trusted_history_or_authorize_execution(string corruption)
    {
        await using var fixture = await Fixture.CreateAsync();
        var versionId = await fixture.SeedCorruptedVersionAsync(corruption);
        var audits = await fixture.Db.ArtimationAuditEvents.CountAsync();
        await using var restarted = fixture.Open();
        var service = new ArtimationConnectionTenantService(restarted);
        Func<Task>[] reads =
        [
            () => service.GetVersionAsync(fixture.Owner, fixture.Connection.Id, versionId, fixture.ProviderActor),
            () => service.HistoryAsync(fixture.Owner, fixture.Connection.Id, fixture.Actor),
            () => service.GetExecutableVersionAsync(fixture.Connection.Id, versionId, fixture.Owner)
        ];
        foreach (var read in reads)
        {
            var error = await Assert.ThrowsAnyAsync<Exception>(read);
            Assert.True(error is ArtimationPolicyException or ArtimationValidationException);
            Assert.DoesNotContain("tampered-metadata-sentinel", error.Message);
        }
        Assert.Equal(audits, await restarted.ArtimationAuditEvents.CountAsync());
        Assert.Single(await restarted.ArtimationConnectionVersions.ToArrayAsync());
        Assert.False(restarted.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Configuration_validation_is_explicitly_not_connectivity_and_has_no_persistence_side_effects(bool delegated)
    {
        await using var fixture = await Fixture.CreateAsync();
        var actor = delegated ? fixture.ProviderActor : fixture.Actor;
        var draft = Draft() with { ApprovedHosts = ["PORTAL.EXAMPLE.TEST", "portal.example.test"] };
        var audits = await fixture.Db.ArtimationAuditEvents.CountAsync();
        var result = await fixture.Service.ValidateConfigurationAsync(fixture.Owner, fixture.Connection.Id, draft, actor);
        Assert.Equal(fixture.Connection.Id, result.ConnectionId);
        Assert.True(result.ConfigurationValid);
        Assert.Equal("ConnectivityNotTested", result.ConnectivityStatus);
        Assert.Equal(ArtimationFingerprint.ComputeConnection("portal",
            ArtimationGovernanceRules.NormalizeConnectionDraft("portal", draft)), result.Fingerprint);
        await using var verify = fixture.Open();
        var row = await verify.ArtimationConnections.SingleAsync(value => value.Id == fixture.Connection.Id);
        Assert.Equal(ArtimationConnectionStatuses.Draft, row.Status);
        Assert.Equal(fixture.Connection.ConcurrencyToken, row.ConcurrencyToken);
        Assert.Null(row.CurrentPublishedVersionNumber);
        Assert.Empty(await verify.ArtimationConnectionVersions.ToArrayAsync());
        Assert.Equal(audits, await verify.ArtimationAuditEvents.CountAsync());
        Assert.False(fixture.Db.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData("Commercial")]
    [InlineData("GCC")]
    [InlineData("GCCHigh")]
    public async Task Public_none_publication_preserves_immutable_configuration_for_supported_clouds(string cloud)
    {
        await using var fixture = await Fixture.CreateAsync();
        var draft = Draft() with { CloudEnvironment = cloud, MetadataJson = """{"captureRegion":"header"}""" };
        var validated = await fixture.Service.ValidateConfigurationAsync(fixture.Owner, fixture.Connection.Id,
            draft, fixture.ProviderActor);
        var published = await fixture.Service.PublishPublicVersionAsync(fixture.Owner,
            new(fixture.Connection.Id, fixture.Connection.ConcurrencyToken, draft, fixture.ProviderActor));
        Assert.Equal(validated.Fingerprint, published.Fingerprint);
        Assert.Equal(cloud, published.CloudEnvironment);
        Assert.Equal(ArtimationAuthenticationModes.None, published.AuthenticationMode);
        await using var restart = fixture.Open();
        var version = await restart.ArtimationConnectionVersions.SingleAsync();
        Assert.Null(version.CredentialReference);
        Assert.Equal(published.ConnectionVersionId, version.Id);
        Assert.Equal(published.Fingerprint, version.Fingerprint);
        Assert.Equal(1, version.VersionNumber);
        var audit = Assert.Single(await restart.ArtimationAuditEvents.Where(value =>
            value.EventType == "artimation.connection.version_published").ToArrayAsync());
        Assert.Equal(fixture.ProviderActor.ActorOrganizationId, audit.ActorOrganizationId);
        Assert.Equal(fixture.Owner, audit.TargetOrganizationId);
        Assert.Equal(fixture.ProviderActor.AccessGrantId, audit.AccessGrantId);
        AssertSameVersion(published, await new ArtimationConnectionTenantService(restart)
            .GetExecutableVersionAsync(fixture.Connection.Id, version.Id, fixture.Owner));
    }

    [Theory]
    [InlineData("ApplicationOAuth")]
    [InlineData("DelegatedOAuth")]
    [InlineData("Certificate")]
    [InlineData("ManagedIdentity")]
    [InlineData("WindowsIntegrated")]
    [InlineData("ApiKey")]
    [InlineData("Interactive")]
    [InlineData("opaque-reference")]
    [InlineData("raw-secret")]
    [InlineData("empty-reference")]
    [InlineData("whitespace-reference")]
    [InlineData("nested-tenant")]
    [InlineData("nested-client")]
    [InlineData("nested-source")]
    [InlineData("nested-secret")]
    [InlineData("secretref-value")]
    public async Task Public_configuration_and_publication_cannot_supply_credentials_or_identity_authority(string unsafeInput)
    {
        await using var fixture = await Fixture.CreateAsync();
        var draft = unsafeInput switch
        {
            "opaque-reference" => Draft() with { CredentialReference = "secretref:keyvault:credential-sentinel" },
            "raw-secret" => Draft() with { CredentialReference = "sensitive-sentinel" },
            "empty-reference" => Draft() with { CredentialReference = "" },
            "whitespace-reference" => Draft() with { CredentialReference = " " },
            "nested-tenant" => Draft() with { MetadataJson = """{"settings":[{"tenantId":"identity-sentinel"}]}""" },
            "nested-client" => Draft() with { MetadataJson = """{"settings":{"clientId":"identity-sentinel"}}""" },
            "nested-source" => Draft() with { MetadataJson = """{"settings":{"sourceConnectionId":"identity-sentinel"}}""" },
            "nested-secret" => Draft() with { MetadataJson = """{"settings":{"password":"sensitive-sentinel"}}""" },
            "secretref-value" => Draft() with { MetadataJson = """{"settings":{"note":"secretref:keyvault:credential-sentinel"}}""" },
            _ => Draft() with { AuthenticationMode = unsafeInput, CredentialReference = "secretref:keyvault:credential-sentinel" }
        };
        var audits = await fixture.Db.ArtimationAuditEvents.CountAsync();
        Func<Task>[] requests =
        [
            () => fixture.Service.ValidateConfigurationAsync(fixture.Owner, fixture.Connection.Id, draft, fixture.ProviderActor),
            () => fixture.Service.PublishPublicVersionAsync(fixture.Owner,
                new(fixture.Connection.Id, fixture.Connection.ConcurrencyToken, draft, fixture.ProviderActor))
        ];
        foreach (var request in requests)
        {
            var error = await Assert.ThrowsAnyAsync<Exception>(request);
            Assert.True(error is ArtimationPolicyException or ArtimationValidationException);
            Assert.DoesNotContain("sensitive-sentinel", error.Message);
            Assert.DoesNotContain("credential-sentinel", error.Message);
            Assert.DoesNotContain("identity-sentinel", error.Message);
        }
        await using var verify = fixture.Open();
        var row = await verify.ArtimationConnections.SingleAsync(value => value.Id == fixture.Connection.Id);
        Assert.Equal(ArtimationConnectionStatuses.Draft, row.Status);
        Assert.Equal(fixture.Connection.ConcurrencyToken, row.ConcurrencyToken);
        Assert.Null(row.CurrentPublishedVersionNumber);
        Assert.Empty(await verify.ArtimationConnectionVersions.ToArrayAsync());
        Assert.Equal(audits, await verify.ArtimationAuditEvents.CountAsync());
        Assert.False(fixture.Db.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData("Commercial")]
    [InlineData("GCC")]
    [InlineData("GCCHigh")]
    public async Task Trusted_internal_publication_retains_approved_authentication_and_identity_metadata(string cloud)
    {
        await using var fixture = await Fixture.CreateAsync();
        var draft = Draft() with
        {
            CloudEnvironment = cloud,
            AuthenticationMode = ArtimationAuthenticationModes.ApplicationOAuth,
            CredentialReference = "secretref:keyvault:approved-source",
            ApprovedScopes = ["Policy.Read.All"],
            MetadataJson = """{"tenantId":"4d0e6f70-a84e-42ca-a790-143bb1f7032a","clientId":"9ee574b9-d501-4d7c-a0a9-5d38c42d4c95"}"""
        };
        var published = await fixture.PublishAsync(draft);
        await using var restart = fixture.Open();
        var persisted = await restart.ArtimationConnectionVersions.SingleAsync();
        Assert.Equal(draft.CredentialReference, persisted.CredentialReference);
        Assert.Equal(cloud, persisted.CloudEnvironment);
        Assert.Equal(ArtimationAuthenticationModes.ApplicationOAuth, persisted.AuthenticationMode);
        Assert.Equal(ArtimationFingerprint.ComputeConnection("portal",
            ArtimationGovernanceRules.NormalizeConnectionDraft("portal", draft)), persisted.Fingerprint);
        AssertSameVersion(published, await new ArtimationConnectionTenantService(restart)
            .GetExecutableVersionAsync(fixture.Connection.Id, published.ConnectionVersionId, fixture.Owner));
    }

    [Fact]
    public async Task Stale_public_publication_cannot_add_a_version_or_audit()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.Service.PublishPublicVersionAsync(fixture.Owner,
            new(fixture.Connection.Id, fixture.Connection.ConcurrencyToken, Draft(), fixture.Actor));
        var audits = await fixture.Db.ArtimationAuditEvents.CountAsync();
        await Assert.ThrowsAsync<ArtimationConcurrencyException>(() => fixture.Service.PublishPublicVersionAsync(fixture.Owner,
            new(fixture.Connection.Id, fixture.Connection.ConcurrencyToken, Draft(), fixture.Actor)));
        Assert.Single(await fixture.Db.ArtimationConnectionVersions.ToArrayAsync());
        Assert.Equal(audits, await fixture.Db.ArtimationAuditEvents.CountAsync());
        Assert.False(fixture.Db.ChangeTracker.HasChanges());
    }

    private static void AssertSameVersion(ArtimationConnectionVersionDescriptor expected,
        ArtimationConnectionVersionDescriptor actual) =>
        Assert.Equal(JsonSerializer.Serialize(expected), JsonSerializer.Serialize(actual));
    private static ArtimationConnectionVersionDraft Draft() => new("Commercial", ArtimationAuthenticationModes.None,
        null, ["portal.example.test"], [], [], [], "{}");

    private sealed class Fixture : IAsyncDisposable
    {
        public required TenantDbContext Db { get; init; }
        public required DbContextOptions<TenantDbContext> Options { get; init; }
        public required Guid Owner { get; init; }
        public required Guid ForeignOwner { get; init; }
        public required ArtimationActorContext Actor { get; init; }
        public required ArtimationActorContext ForeignActor { get; init; }
        public required ArtimationActorContext ProviderActor { get; init; }
        public required ArtimationConnectionState Connection { get; init; }
        public required ArtimationConnectionState ForeignConnection { get; init; }
        public ArtimationConnectionTenantService Service => new(Db);
        public TenantDbContext Open() => new(Options);
        public static async Task<Fixture> CreateAsync()
        {
            var options = new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options;
            var db = new TenantDbContext(options);
            var owner = Guid.NewGuid();
            var foreignOwner = Guid.NewGuid();
            var actor = new ArtimationActorContext(Guid.NewGuid(), owner, owner, "DirectMember", null, null);
            var foreignActor = new ArtimationActorContext(Guid.NewGuid(), foreignOwner, foreignOwner, "DirectMember", null, null);
            var provider = new ArtimationActorContext(Guid.NewGuid(), Guid.NewGuid(), owner, "ProviderDelegated", "Operator", Guid.NewGuid());
            var service = new ArtimationConnectionTenantService(db);
            var connection = await service.CreateAsync(new(owner, "initial", "portal", actor));
            var foreign = await service.CreateAsync(new(foreignOwner, "initial", "portal", foreignActor));
            return new()
            {
                Db = db, Options = options, Owner = owner, ForeignOwner = foreignOwner, Actor = actor,
                ForeignActor = foreignActor, ProviderActor = provider, Connection = connection, ForeignConnection = foreign
            };
        }
        public async Task<ArtimationConnectionVersionDescriptor> PublishAsync(ArtimationConnectionVersionDraft draft,
            Guid? connectionId = null, ArtimationActorContext? actor = null)
        {
            var row = await Db.ArtimationConnections.SingleAsync(value => value.Id == (connectionId ?? Connection.Id));
            return await Service.PublishVersionAsync(new(row.Id, row.ConcurrencyToken, draft, actor ?? Actor));
        }
        public async Task<Guid> SeedCorruptedVersionAsync(string corruption)
        {
            // Simulate an invalid imported/restored stored record without weakening EF's immutable-version guard.
            var normalized = ArtimationGovernanceRules.NormalizeConnectionDraft("portal", Draft());
            var row = await Db.ArtimationConnections.SingleAsync(value => value.Id == Connection.Id);
            var version = new ArtimationConnectionVersion
            {
                ArtimationConnectionId = row.Id, Connection = row, VersionNumber = 1,
                CloudEnvironment = normalized.CloudEnvironment, AuthenticationMode = normalized.AuthenticationMode,
                CredentialReference = normalized.CredentialReference,
                ApprovedHostsJson = JsonSerializer.Serialize(normalized.ApprovedHosts),
                ApprovedScopesJson = JsonSerializer.Serialize(normalized.ApprovedScopes),
                ApprovedFileRootsJson = JsonSerializer.Serialize(normalized.ApprovedFileRoots),
                ApprovedRegistryRootsJson = JsonSerializer.Serialize(normalized.ApprovedRegistryRoots),
                MetadataJson = normalized.MetadataJson, Fingerprint = ArtimationFingerprint.ComputeConnection("portal", normalized)
            };
            switch (corruption)
            {
                case "hash-syntax": version.Fingerprint = "not-a-hash"; break;
                case "hash-content": version.Fingerprint = new(version.Fingerprint[0] == 'a' ? 'b' : 'a', 64); break;
                case "hosts": version.ApprovedHostsJson = """["foreign.example.test"]"""; break;
                case "scopes": version.ApprovedScopesJson = """["Unauthorized.Scope"]"""; break;
                case "file-roots": version.ApprovedFileRootsJson = """["C:/foreign"]"""; break;
                case "registry-roots": version.ApprovedRegistryRootsJson = """["HKLM/foreign"]"""; break;
                case "metadata": version.MetadataJson = """{"region":"tampered-metadata-sentinel"}"""; break;
                case "credential": version.CredentialReference = "secretref:keyvault:changed"; break;
                case "cloud": version.CloudEnvironment = "GCC"; break;
                case "malformed-json": version.ApprovedHostsJson = "{"; break;
                default: throw new InvalidOperationException();
            }
            row.Status = ArtimationConnectionStatuses.Active;
            row.CurrentPublishedVersionNumber = 1;
            row.ConcurrencyToken = Guid.NewGuid();
            Db.ArtimationConnectionVersions.Add(version);
            await Db.SaveChangesAsync();
            return version.Id;
        }
        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}