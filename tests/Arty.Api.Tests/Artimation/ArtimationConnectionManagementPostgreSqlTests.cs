using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Technologies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationConnectionManagementPostgreSqlTests
{
    private static bool Required => Environment.GetEnvironmentVariable("ARTY_REQUIRE_POSTGRES_REGRESSION") == "1";

    [Fact]
    public async Task PostgreSql_duplicate_target_key_race_rolls_back_losing_connection_and_audit()
    {
        if (!Required) return;
        await using var database = await ArtimationRecorderPostgreSqlTests.Database.CreateAsync();
        var actor = DelegatedActor();
        var gate = new ConcurrentSaveGate(2);
        var options = new DbContextOptionsBuilder<TenantDbContext>(database.Options).AddInterceptors(gate).Options;
        await using var firstDb = new TenantDbContext(options);
        await using var secondDb = new TenantDbContext(options);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var command = new CreateArtimationConnectionCommand(actor.TargetOrganizationId, "graph", "microsoft.graph", actor);
        var first = CaptureAsync(new ArtimationConnectionTenantService(firstDb).CreateAsync(command, deadline.Token));
        var second = CaptureAsync(new ArtimationConnectionTenantService(secondDb).CreateAsync(command, deadline.Token));
        try
        {
            await gate.WaitForAllAsync();
            // Both requests passed the preliminary duplicate query before either can commit.
            Assert.Single(firstDb.ChangeTracker.Entries<ArtimationConnection>());
            Assert.Single(secondDb.ChangeTracker.Entries<ArtimationConnection>());
            Assert.Single(firstDb.ChangeTracker.Entries<ArtimationAuditEvent>());
            Assert.Single(secondDb.ChangeTracker.Entries<ArtimationAuditEvent>());
            await using (var beforeCommit = new TenantDbContext(database.Options))
            {
                Assert.Empty(await beforeCommit.ArtimationConnections.ToArrayAsync());
                Assert.Empty(await beforeCommit.ArtimationAuditEvents.ToArrayAsync());
            }

            gate.Release();
            var results = await Task.WhenAll(first, second);
            var committed = Assert.Single(results, value => value.Error is null).Value!;
            Assert.IsType<ArtimationConcurrencyException>(Assert.Single(results, value => value.Error is not null).Error);
            var losingDb = results[0].Error is not null ? firstDb : secondDb;
            Assert.Empty(losingDb.ChangeTracker.Entries());
            // Reusing the losing context must not retry a failed connection or its audit.
            await losingDb.SaveChangesAsync();

            await using var restart = new TenantDbContext(database.Options);
            var row = await restart.ArtimationConnections.SingleAsync();
            Assert.Equal(committed.Id, row.Id);
            Assert.Equal(actor.TargetOrganizationId, row.TargetOrganizationId);
            Assert.Equal("graph", row.Key);
            Assert.Equal("microsoft.graph", row.ServiceType);
            Assert.Equal(actor.UserId, row.CreatedByUserId);
            Assert.Equal(DateTimeKind.Utc, row.CreatedAtUtc.Kind);
            Assert.Empty(await restart.ArtimationConnectionVersions.ToArrayAsync());
            var audit = await restart.ArtimationAuditEvents.SingleAsync();
            Assert.Equal("artimation.connection.created", audit.EventType);
            Assert.Equal(row.Id, audit.ConnectionId);
            Assert.Null(audit.ConnectionVersionId);
            AssertAuditActor(actor, audit);
            Assert.Equal(committed, await new ArtimationConnectionTenantService(restart)
                .GetAsync(actor.TargetOrganizationId, committed.Id, actor));
        }
        finally
        {
            gate.Release();
            await Task.WhenAll(first, second);
        }
    }

    [Fact]
    public async Task PostgreSql_concurrent_publication_commits_one_immutable_version_and_matching_audit()
    {
        if (!Required) return;
        await using var database = await ArtimationRecorderPostgreSqlTests.Database.CreateAsync();
        var actor = DelegatedActor();
        ArtimationConnectionState created;
        await using (var seed = new TenantDbContext(database.Options))
            created = await new ArtimationConnectionTenantService(seed).CreateAsync(
                new(actor.TargetOrganizationId, "graph", "microsoft.graph", actor));
        var gate = new ConcurrentSaveGate(2);
        var options = new DbContextOptionsBuilder<TenantDbContext>(database.Options).AddInterceptors(gate).Options;
        await using var firstDb = new TenantDbContext(options);
        await using var secondDb = new TenantDbContext(options);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var firstDraft = Draft("first");
        var secondDraft = Draft("second");
        var first = CaptureAsync(new ArtimationConnectionTenantService(firstDb).PublishVersionAsync(
            new(created.Id, created.ConcurrencyToken, firstDraft, actor), deadline.Token));
        var second = CaptureAsync(new ArtimationConnectionTenantService(secondDb).PublishVersionAsync(
            new(created.Id, created.ConcurrencyToken, secondDraft, actor), deadline.Token));
        try
        {
            await gate.WaitForAllAsync();
            var firstCandidate = Assert.Single(firstDb.ChangeTracker.Entries<ArtimationConnectionVersion>()).Entity.Id;
            var secondCandidate = Assert.Single(secondDb.ChangeTracker.Entries<ArtimationConnectionVersion>()).Entity.Id;
            Assert.NotEqual(firstCandidate, secondCandidate);
            await using (var beforeCommit = new TenantDbContext(database.Options))
            {
                Assert.Empty(await beforeCommit.ArtimationConnectionVersions.ToArrayAsync());
                Assert.Equal(1, await beforeCommit.ArtimationAuditEvents.CountAsync());
            }

            gate.Release();
            var results = await Task.WhenAll(first, second);
            var committed = Assert.Single(results, value => value.Error is null).Value!;
            Assert.IsType<ArtimationConcurrencyException>(Assert.Single(results, value => value.Error is not null).Error);
            var losingDb = results[0].Error is not null ? firstDb : secondDb;
            var losingVersionId = results[0].Error is not null ? firstCandidate : secondCandidate;
            var committedDraft = results[0].Error is null ? firstDraft : secondDraft;
            Assert.Empty(losingDb.ChangeTracker.Entries());
            await losingDb.SaveChangesAsync();

            await using var restart = new TenantDbContext(database.Options);
            var version = await restart.ArtimationConnectionVersions.SingleAsync();
            Assert.Equal(committed.ConnectionVersionId, version.Id);
            Assert.NotEqual(losingVersionId, version.Id);
            Assert.Equal(created.Id, version.ArtimationConnectionId);
            Assert.Equal(1, version.VersionNumber);
            Assert.Equal(committed.Fingerprint, version.Fingerprint);
            Assert.Equal(committedDraft.CredentialReference, version.CredentialReference);
            Assert.Equal(actor.UserId, version.PublishedByUserId);
            Assert.Equal(DateTimeKind.Utc, version.PublishedAtUtc.Kind);
            using (var metadata = JsonDocument.Parse(version.MetadataJson))
            using (var expectedMetadata = JsonDocument.Parse(committedDraft.MetadataJson))
                Assert.Equal(expectedMetadata.RootElement.GetProperty("label").GetString(),
                    metadata.RootElement.GetProperty("label").GetString());
            var connection = await restart.ArtimationConnections.SingleAsync();
            Assert.Equal(ArtimationConnectionStatuses.Active, connection.Status);
            Assert.Equal(1, connection.CurrentPublishedVersionNumber);
            Assert.NotEqual(created.ConcurrencyToken, connection.ConcurrencyToken);
            Assert.Equal(2, await restart.ArtimationAuditEvents.CountAsync());
            var publicationAudit = await restart.ArtimationAuditEvents.SingleAsync(value =>
                value.EventType == "artimation.connection.version_published");
            Assert.Equal(created.Id, publicationAudit.ConnectionId);
            Assert.Equal(version.Id, publicationAudit.ConnectionVersionId);
            AssertAuditActor(actor, publicationAudit);
            Assert.DoesNotContain("secretref:", publicationAudit.MetadataJson);
            Assert.DoesNotContain("private-configuration-", publicationAudit.MetadataJson);

            var service = new ArtimationConnectionTenantService(restart);
            AssertDescriptor(committed, await service.GetVersionAsync(actor.TargetOrganizationId,
                created.Id, committed.ConnectionVersionId, actor));
            AssertDescriptor(committed, await service.GetExecutableVersionAsync(created.Id,
                committed.ConnectionVersionId, actor.TargetOrganizationId));
            Assert.Equal(connection.ConcurrencyToken,
                (await service.GetAsync(actor.TargetOrganizationId, created.Id, actor)).ConcurrencyToken);
        }
        finally
        {
            gate.Release();
            await Task.WhenAll(first, second);
        }
    }

    [Fact]
    public async Task PostgreSql_status_race_and_fresh_read_reject_stale_token_and_preserve_exact_redacted_history()
    {
        if (!Required) return;
        await using var database = await ArtimationRecorderPostgreSqlTests.Database.CreateAsync();
        var actor = DelegatedActor();
        ArtimationConnectionState current;
        ArtimationConnectionVersionDescriptor historical;
        ArtimationConnectionVersionDescriptor latest;
        string[] immutableSnapshots;
        await using (var seed = new TenantDbContext(database.Options))
        {
            var service = new ArtimationConnectionTenantService(seed);
            var created = await service.CreateAsync(new(actor.TargetOrganizationId, "graph", "microsoft.graph", actor));
            historical = await service.PublishVersionAsync(new(created.Id, created.ConcurrencyToken, Draft("first"), actor));
            current = await service.GetAsync(actor.TargetOrganizationId, created.Id, actor);
            latest = await service.PublishVersionAsync(new(created.Id, current.ConcurrencyToken, Draft("second"), actor));
            current = await service.GetAsync(actor.TargetOrganizationId, created.Id, actor);
            seed.ChangeTracker.Clear();
            immutableSnapshots = (await seed.ArtimationConnectionVersions.AsNoTracking()
                .OrderBy(value => value.VersionNumber).ToArrayAsync()).Select(VersionSnapshot).ToArray();
        }
        var gate = new ConcurrentSaveGate(2);
        var options = new DbContextOptionsBuilder<TenantDbContext>(database.Options).AddInterceptors(gate).Options;
        await using var firstDb = new TenantDbContext(options);
        await using var secondDb = new TenantDbContext(options);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var first = CaptureAsync(new ArtimationConnectionTenantService(firstDb).ChangeStatusAsync(
            new(current.Id, current.ConcurrencyToken, ArtimationConnectionStatuses.Disabled, actor), deadline.Token));
        var second = CaptureAsync(new ArtimationConnectionTenantService(secondDb).ChangeStatusAsync(
            new(current.Id, current.ConcurrencyToken, ArtimationConnectionStatuses.Retired, actor), deadline.Token));
        try
        {
            await gate.WaitForAllAsync();
            gate.Release();
            var results = await Task.WhenAll(first, second);
            var committed = Assert.Single(results, value => value.Error is null).Value!;
            Assert.IsType<ArtimationConcurrencyException>(Assert.Single(results, value => value.Error is not null).Error);
            var losingDb = results[0].Error is not null ? firstDb : secondDb;
            Assert.Empty(losingDb.ChangeTracker.Entries());
            var losingService = new ArtimationConnectionTenantService(losingDb);
            var refreshed = await losingService.GetAsync(actor.TargetOrganizationId, current.Id, actor);
            Assert.Equal(committed, refreshed);
            Assert.NotEqual(current.ConcurrencyToken, refreshed.ConcurrencyToken);
            await Assert.ThrowsAsync<ArtimationConcurrencyException>(() => losingService.ChangeStatusAsync(
                new(current.Id, current.ConcurrencyToken, ArtimationConnectionStatuses.Disabled, actor)));
            Assert.Empty(losingDb.ChangeTracker.Entries());
            await losingDb.SaveChangesAsync();

            await using var restart = new TenantDbContext(database.Options);
            var service = new ArtimationConnectionTenantService(restart);
            Assert.Equal(committed, await service.GetAsync(actor.TargetOrganizationId, current.Id, actor));
            Assert.Equal(immutableSnapshots, (await restart.ArtimationConnectionVersions.AsNoTracking()
                .OrderBy(value => value.VersionNumber).ToArrayAsync()).Select(VersionSnapshot).ToArray());
            Assert.Equal(4, await restart.ArtimationAuditEvents.CountAsync());
            var statusAudit = await restart.ArtimationAuditEvents.SingleAsync(value =>
                value.EventType == "artimation.connection.status_changed");
            Assert.Equal(current.Id, statusAudit.ConnectionId);
            Assert.Null(statusAudit.ConnectionVersionId);
            AssertAuditActor(actor, statusAudit);
            using (var metadata = JsonDocument.Parse(statusAudit.MetadataJson))
                Assert.Equal(committed.Status, metadata.RootElement.GetProperty("status").GetString());

            // Historical management reads remain exact after a new version and a disabling/retiring status change.
            AssertDescriptor(historical, await service.GetVersionAsync(actor.TargetOrganizationId,
                current.Id, historical.ConnectionVersionId, actor));
            AssertDescriptor(latest, await service.GetVersionAsync(actor.TargetOrganizationId,
                current.Id, latest.ConnectionVersionId, actor));
            var history = await service.HistoryAsync(actor.TargetOrganizationId, current.Id, actor);
            Assert.Equal(current.Id, history.ConnectionId);
            Assert.Equal(2, history.TotalCount);
            Assert.Equal(new[] { latest.ConnectionVersionId, historical.ConnectionVersionId },
                history.Items.Select(value => value.ConnectionVersionId));
            AssertDescriptor(latest, history.Items[0]);
            AssertDescriptor(historical, history.Items[1]);
            var responseJson = JsonSerializer.Serialize(history, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            Assert.DoesNotContain("credentialReference", responseJson);
            Assert.DoesNotContain("secretref:", responseJson);
            Assert.DoesNotContain("metadataJson", responseJson);
            Assert.DoesNotContain("private-configuration-", responseJson);
            var denied = await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.GetExecutableVersionAsync(
                current.Id, historical.ConnectionVersionId, actor.TargetOrganizationId));
            Assert.Equal("artimation.connection.not_current", denied.Code);
            denied = await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.GetExecutableVersionAsync(
                current.Id, latest.ConnectionVersionId, actor.TargetOrganizationId));
            Assert.Equal("artimation.connection.not_current", denied.Code);
            var foreignOrganization = Guid.NewGuid();
            var foreignActor = new ArtimationActorContext(Guid.NewGuid(), foreignOrganization,
                foreignOrganization, "DirectMember", null, null);
            await Assert.ThrowsAsync<ArtimationNotFoundException>(() => service.GetAsync(foreignOrganization, current.Id, foreignActor));
            await Assert.ThrowsAsync<ArtimationNotFoundException>(() => service.GetVersionAsync(foreignOrganization,
                current.Id, historical.ConnectionVersionId, foreignActor));
            await Assert.ThrowsAsync<ArtimationNotFoundException>(() => service.HistoryAsync(foreignOrganization, current.Id, foreignActor));
            Assert.Equal(4, await restart.ArtimationAuditEvents.CountAsync());
        }
        finally
        {
            gate.Release();
            await Task.WhenAll(first, second);
        }
    }

    private static ArtimationActorContext DelegatedActor() =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "ProviderDelegated", null, Guid.NewGuid());

    private static ArtimationConnectionVersionDraft Draft(string label) =>
        new(TechnologyCloudEnvironments.Commercial, ArtimationAuthenticationModes.ApplicationOAuth,
            "secretref:keyvault:graph-" + label, ["portal.example.test"], ["Policy.Read.All"], [], [],
            JsonSerializer.Serialize(new { label = "private-configuration-" + label }));

    private static void AssertAuditActor(ArtimationActorContext actor, ArtimationAuditEvent audit)
    {
        Assert.Equal(actor.UserId, audit.UserId);
        Assert.Equal(actor.ActorOrganizationId, audit.ActorOrganizationId);
        Assert.Equal(actor.TargetOrganizationId, audit.TargetOrganizationId);
        Assert.NotEqual(audit.ActorOrganizationId, audit.TargetOrganizationId);
        Assert.Equal(actor.AccessPath, audit.AccessPath);
        Assert.Equal(actor.AccessGrantId, audit.AccessGrantId);
        Assert.Equal(DateTimeKind.Utc, audit.OccurredAtUtc.Kind);
    }

    private static void AssertDescriptor(ArtimationConnectionVersionDescriptor expected,
        ArtimationConnectionVersionDescriptor actual)
    {
        Assert.Equal(expected.ConnectionId, actual.ConnectionId);
        Assert.Equal(expected.ConnectionVersionId, actual.ConnectionVersionId);
        Assert.Equal(expected.TargetOrganizationId, actual.TargetOrganizationId);
        Assert.Equal(expected.VersionNumber, actual.VersionNumber);
        Assert.Equal(expected.ServiceType, actual.ServiceType);
        Assert.Equal(expected.CloudEnvironment, actual.CloudEnvironment);
        Assert.Equal(expected.AuthenticationMode, actual.AuthenticationMode);
        Assert.Equal(expected.Fingerprint, actual.Fingerprint);
        Assert.Equal(expected.ApprovedHosts, actual.ApprovedHosts);
        Assert.Equal(expected.ApprovedScopes, actual.ApprovedScopes);
        Assert.Equal(expected.ApprovedFileRoots, actual.ApprovedFileRoots);
        Assert.Equal(expected.ApprovedRegistryRoots, actual.ApprovedRegistryRoots);
        var responseJson = JsonSerializer.Serialize(actual, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.DoesNotContain("credentialReference", responseJson);
        Assert.DoesNotContain("secretref:", responseJson);
        Assert.DoesNotContain("metadataJson", responseJson);
        Assert.DoesNotContain("private-configuration-", responseJson);
    }

    private static string VersionSnapshot(ArtimationConnectionVersion version) => JsonSerializer.Serialize(new
    {
        version.Id,
        version.ArtimationConnectionId,
        version.VersionNumber,
        version.CloudEnvironment,
        version.AuthenticationMode,
        version.CredentialReference,
        version.ApprovedHostsJson,
        version.ApprovedScopesJson,
        version.ApprovedFileRootsJson,
        version.ApprovedRegistryRootsJson,
        version.MetadataJson,
        version.Fingerprint,
        version.PublishedByUserId,
        version.PublishedAtUtc
    });

    private static async Task<WriteOutcome<T>> CaptureAsync<T>(Task<T> operation)
    {
        try { return new(await operation, null); }
        catch (Exception exception) { return new(default, exception); }
    }

    private sealed record WriteOutcome<T>(T? Value, Exception? Error);

    private sealed class ConcurrentSaveGate(int participants) : SaveChangesInterceptor
    {
        private int _arrivals;
        private readonly TaskCompletionSource<bool> _allEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task WaitForAllAsync() => _allEntered.Task.WaitAsync(TimeSpan.FromSeconds(15));
        public void Release() => _released.TrySetResult(true);
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _arrivals) == participants) _allEntered.TrySetResult(true);
            await _released.Task.WaitAsync(cancellationToken);
            return result;
        }
    }
}