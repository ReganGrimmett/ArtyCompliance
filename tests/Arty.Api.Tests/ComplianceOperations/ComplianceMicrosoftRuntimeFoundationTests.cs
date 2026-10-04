using Arty.Application.Artimation;
using Arty.Application.ComplianceOperations;
using Microsoft.AspNetCore.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceMicrosoftRuntimeFoundationTests
{
    [Fact]
    public void Data_source_defaults_omit_unconfigured_connection_identity()
    {
        var json =
            ComplianceOperationsSettingsDefaults
                .GetConfigurationJson(
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources);

        Assert.DoesNotContain(
            "\"connectionId\"",
            json,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "\"connectionVersionId\"",
            json,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Data_source_schema_accepts_complete_connection_pair()
    {
        var connectionId =
            Guid.NewGuid();

        var versionId =
            Guid.NewGuid();

        var configuration =
            Configuration(
                connectionId,
                versionId);

        var normalized =
            Normalize(
                configuration);

        Assert.Contains(
            connectionId.ToString("D"),
            normalized.ConfigurationJson,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            versionId.ToString("D"),
            normalized.ConfigurationJson,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Data_source_schema_rejects_partial_connection_pair()
    {
        var configuration =
            Configuration(
                Guid.NewGuid(),
                null);

        var exception =
            Assert.Throws<
                ComplianceOperationsSettingsValidationException>(
                    () =>
                        Normalize(
                            configuration));

        Assert.Equal(
            "compliance.settings.data_sources.connection_pair_invalid",
            exception.Code);
    }

    [Fact]
    public void Cloud_profiles_preserve_commercial_GCC_and_GCC_High_boundaries()
    {
        var commercial =
            ComplianceMicrosoftRuntimeRules
                .ResolveCloud(
                    "Commercial");

        var gcc =
            ComplianceMicrosoftRuntimeRules
                .ResolveCloud(
                    "GCC");

        var high =
            ComplianceMicrosoftRuntimeRules
                .ResolveCloud(
                    "GCCHigh");

        Assert.Equal(
            "graph.microsoft.com",
            commercial.GraphRoot.Host);

        Assert.Equal(
            "login.microsoftonline.com",
            commercial.AuthorityRoot.Host);

        Assert.Equal(
            "graph.microsoft.com",
            gcc.GraphRoot.Host);

        Assert.Equal(
            "login.microsoftonline.com",
            gcc.AuthorityRoot.Host);

        Assert.Equal(
            "graph.microsoft.us",
            high.GraphRoot.Host);

        Assert.Equal(
            "login.microsoftonline.us",
            high.AuthorityRoot.Host);
    }

    [Fact]
    public void Unsupported_Microsoft_cloud_fails_closed()
    {
        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceMicrosoftRuntimeRules
                            .ResolveCloud(
                                "UnknownCloud"));

        Assert.Equal(
            "compliance.microsoft.cloud.unsupported",
            exception.Code);
    }

    [Fact]
    public void Graph_URI_guard_rejects_cross_host_and_non_v1_paths()
    {
        var connection =
            ResolvedConnection(
                [
                    "User.Read.All"
                ]);

        var offHost =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceMicrosoftRuntimeRules
                            .ValidateGraphUri(
                                new Uri(
                                    "https://example.com/v1.0/users"),
                                connection));

        Assert.Equal(
            "compliance.microsoft.graph.uri_denied",
            offHost.Code);

        var beta =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceMicrosoftRuntimeRules
                            .ValidateGraphUri(
                                new Uri(
                                    "https://graph.microsoft.com/beta/users"),
                                connection));

        Assert.Equal(
            "compliance.microsoft.graph.uri_denied",
            beta.Code);
    }

    [Fact]
    public void Required_permissions_must_be_approved_by_connection_version()
    {
        var connection =
            ResolvedConnection(
                [
                    "User.Read.All"
                ]);

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceMicrosoftRuntimeRules
                            .NormalizeRequiredPermissions(
                                connection,
                                [
                                    "Group.Read.All"
                                ]));

        Assert.Equal(
            "compliance.microsoft.permission.not_approved",
            exception.Code);
    }

    [Fact]
    public void Token_guard_accepts_expected_tenant_audience_and_roles()
    {
        var connection =
            ResolvedConnection(
                [
                    "User.Read.All"
                ]);

        ComplianceMicrosoftRuntimeRules
            .ValidateAccessToken(
                Jwt(
                    connection.DirectoryTenantId,
                    [
                        "User.Read.All"
                    ]),
                connection,
                [
                    "User.Read.All"
                ]);
    }

    [Fact]
    public void Token_guard_rejects_wrong_directory_tenant()
    {
        var connection =
            ResolvedConnection(
                [
                    "User.Read.All"
                ]);

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceMicrosoftRuntimeRules
                            .ValidateAccessToken(
                                Jwt(
                                    Guid.NewGuid(),
                                    [
                                        "User.Read.All"
                                    ]),
                                connection,
                                [
                                    "User.Read.All"
                                ]));

        Assert.Equal(
            "compliance.microsoft.token.tenant_mismatch",
            exception.Code);
    }

    [Fact]
    public void Token_guard_rejects_missing_required_application_role()
    {
        var connection =
            ResolvedConnection(
                [
                    "User.Read.All",
                    "Group.Read.All"
                ]);

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceMicrosoftRuntimeRules
                            .ValidateAccessToken(
                                Jwt(
                                    connection.DirectoryTenantId,
                                    [
                                        "User.Read.All"
                                    ]),
                                connection,
                                [
                                    "Group.Read.All"
                                ]));

        Assert.Equal(
            "compliance.microsoft.token.permission_missing",
            exception.Code);
    }

    [Fact]
    public async Task Connection_service_resolves_only_opaque_target_owned_current_version()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            await SeedConnectionAsync(
                db,
                target);

        var service =
            new ComplianceMicrosoftConnectionTenantService();

        var resolved =
            await service.ResolveAsync(
                db,
                target,
                fixture.Connection.Id,
                fixture.Version.Id);

        Assert.Equal(
            target,
            resolved.TargetOrganizationId);

        Assert.Equal(
            fixture.DirectoryTenantId,
            resolved.DirectoryTenantId);

        Assert.Equal(
            fixture.ClientId,
            resolved.ClientId);

        Assert.Equal(
            "secretref:env:ARTY_TEST_GRAPH_SECRET",
            resolved.CredentialReference);

        Assert.Equal(
            fixture.Version.Id,
            resolved.ConnectionVersionId);
    }

    [Fact]
    public async Task Connection_service_rejects_non_Graph_service_type()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            await SeedConnectionAsync(
                db,
                target,
                "other.service");

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        new ComplianceMicrosoftConnectionTenantService()
                            .ResolveAsync(
                                db,
                                target,
                                fixture.Connection.Id,
                                fixture.Version.Id));

        Assert.Equal(
            "compliance.microsoft.connection.service_invalid",
            exception.Code);
    }

    [Fact]
    public async Task Connection_service_requires_cloud_Graph_and_authority_hosts()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            await SeedConnectionAsync(
                db,
                target,
                approvedHostsJson:
                    """["graph.microsoft.com"]""");

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        new ComplianceMicrosoftConnectionTenantService()
                            .ResolveAsync(
                                db,
                                target,
                                fixture.Connection.Id,
                                fixture.Version.Id));

        Assert.Equal(
            "compliance.microsoft.connection.authority_host_denied",
            exception.Code);
    }

    [Fact]
    public async Task Connection_service_rejects_target_mismatch()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            await SeedConnectionAsync(
                db,
                target);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        new ComplianceMicrosoftConnectionTenantService()
                            .ResolveAsync(
                                db,
                                Guid.NewGuid(),
                                fixture.Connection.Id,
                                fixture.Version.Id));

        Assert.Equal(
            "compliance.microsoft.connection.not_executable",
            exception.Code);
    }

    [Fact]
    public async Task User_delta_without_activity_preserves_authoritative_signin_history()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var authority =
            Guid.NewGuid().ToString("D");

        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var firstSignIn =
            new DateTime(
                2026,
                9,
                18,
                14,
                0,
                0,
                DateTimeKind.Utc);

        var firstNonInteractive =
            new DateTime(
                2026,
                9,
                19,
                3,
                30,
                0,
                DateTimeKind.Utc);

        _ =
            await service.AcceptObservationAsync(
                new AcceptComplianceSourceObservationCommand(
                    target,
                    ComplianceOperationsSourceKeys.Entra,
                    authority,
                    ComplianceOperationsSourceObjectKinds.User,
                    "user-activity-preservation",
                    "activity-preservation:1",
                    JsonSerializer.Serialize(
                        new ComplianceUserObservationPayload
                        {
                            DisplayName =
                                "Activity Preservation User",

                            UserPrincipalName =
                                "activity-preservation@example.invalid",

                            UserType =
                                "Member",

                            Status =
                                "Enabled",

                            LastSignInAtUtc =
                                firstSignIn,

                            LastNonInteractiveSignInAtUtc =
                                firstNonInteractive,

                            SignInActivityObserved =
                                true,

                            ServiceAccountSignalsObserved =
                                false
                        })));

        var before =
            Assert.Single(
                await db
                    .Set<ComplianceUser>()
                    .AsNoTracking()
                    .ToArrayAsync());

        _ =
            await service.AcceptObservationAsync(
                new AcceptComplianceSourceObservationCommand(
                    target,
                    ComplianceOperationsSourceKeys.Entra,
                    authority,
                    ComplianceOperationsSourceObjectKinds.User,
                    "user-activity-preservation",
                    "activity-preservation:2",
                    JsonSerializer.Serialize(
                        new ComplianceUserObservationPayload
                        {
                            DisplayName =
                                "Activity Preservation User",

                            UserPrincipalName =
                                "activity-preservation@example.invalid",

                            UserType =
                                "Member",

                            Status =
                                "Enabled",

                            SignInActivityObserved =
                                false,

                            ServiceAccountSignalsObserved =
                                false
                        })));

        var after =
            Assert.Single(
                await db
                    .Set<ComplianceUser>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            firstSignIn,
            after.LastSignInAtUtc);

        Assert.Equal(
            firstNonInteractive,
            after.LastNonInteractiveSignInAtUtc);

        Assert.Equal(
            before.Version,
            after.Version);
    }

    [Fact]
    public async Task Orchestrator_uses_configured_connection_and_completes_canonical_ingestion()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            await SeedConnectionAsync(
                db,
                target);

        await ConfigureSourceAsync(
            db,
            target,
            fixture.Connection.Id,
            fixture.Version.Id);

        var collector =
            new FakeCollector();

        var result =
            await new
                ComplianceMicrosoftInventoryOrchestratorTenantService(
                    new ComplianceMicrosoftConnectionTenantService())
                .ExecuteAsync(
                    db,
                    new ComplianceMicrosoftSyncCommand(
                        target,
                        "Entra",
                        ComplianceOperationsSyncModes.Delta,
                        "step240dg2-success"),
                    collector);

        Assert.Equal(
            ComplianceOperationsSyncRunStatuses.Succeeded,
            result.Status);

        Assert.False(
            result.WasReplay);

        Assert.Equal(
            fixture.Connection.Id,
            result.ConnectionId);

        Assert.Equal(
            fixture.Version.Id,
            result.ConnectionVersionId);

        Assert.Single(
            await db
                .Set<ComplianceUser>()
                .ToListAsync());

        var cursor =
            Assert.Single(
                await db
                    .Set<ComplianceSourceSyncCursor>()
                    .ToListAsync());

        Assert.Equal(
            "MicrosoftGraphDeltaLink",
            cursor.CursorKind);

        Assert.Contains(
            "$deltatoken=",
            cursor.CursorValue,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Orchestrator_failure_marks_source_failed_without_clearing_canonical_inventory()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            await SeedConnectionAsync(
                db,
                target);

        await ConfigureSourceAsync(
            db,
            target,
            fixture.Connection.Id,
            fixture.Version.Id);

        var orchestrator =
            new ComplianceMicrosoftInventoryOrchestratorTenantService(
                new ComplianceMicrosoftConnectionTenantService());

        _ =
            await orchestrator.ExecuteAsync(
                db,
                new ComplianceMicrosoftSyncCommand(
                    target,
                    "Entra",
                    ComplianceOperationsSyncModes.Full,
                    "step240dg2-prime"),
                new FakeCollector());

        await Assert.ThrowsAsync<
            ComplianceMicrosoftRuntimeException>(
                () =>
                    orchestrator.ExecuteAsync(
                        db,
                        new ComplianceMicrosoftSyncCommand(
                            target,
                            "Entra",
                            ComplianceOperationsSyncModes.Full,
                            "step240dg2-failure"),
                        new FakeCollector(
                            shouldFail:
                                true)));

        Assert.Single(
            await db
                .Set<ComplianceUser>()
                .ToListAsync());

        var failed =
            await db
                .Set<ComplianceSourceSyncRun>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.IdempotencyKey ==
                            "step240dg2-failure");

        Assert.Equal(
            ComplianceOperationsSyncRunStatuses.Failed,
            failed.Status);
    }

    [Fact]
    public async Task Orchestrator_partial_snapshot_preserves_inventory_and_reconciliation_authority()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            await SeedConnectionAsync(
                db,
                target);

        await ConfigureSourceAsync(
            db,
            target,
            fixture.Connection.Id,
            fixture.Version.Id);

        var orchestrator =
            new ComplianceMicrosoftInventoryOrchestratorTenantService(
                new ComplianceMicrosoftConnectionTenantService());

        _ =
            await orchestrator.ExecuteAsync(
                db,
                new ComplianceMicrosoftSyncCommand(
                    target,
                    "Entra",
                    ComplianceOperationsSyncModes.Full,
                    "step240mfr6-prime"),
                new FakeSnapshotCollector(
                    emitObservation:
                        true));

        var baselineHealth =
            await db
                .Set<ComplianceSourceHealth>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.TargetOrganizationId ==
                            target &&
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys.Entra);

        Assert.True(
            baselineHealth.LastReconciliationAtUtc.HasValue);

        var baselineReconciliation =
            baselineHealth.LastReconciliationAtUtc;

        var result =
            await orchestrator.ExecuteAsync(
                db,
                new ComplianceMicrosoftSyncCommand(
                    target,
                    "Entra",
                    ComplianceOperationsSyncModes.Full,
                    "step240mfr6-partial"),
                new FakeSnapshotCollector(
                    emitObservation:
                        false,
                    snapshotAuthoritative:
                        false,
                    capabilityLimitationCode:
                        "compliance.entra.pim.license_required"));

        Assert.Equal(
            "compliance.entra.pim.license_required",
            result.CapabilityLimitationCode);

        var user =
            Assert.Single(
                await db
                    .Set<ComplianceUser>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.False(
            user.IsDeleted);

        var afterHealth =
            await db
                .Set<ComplianceSourceHealth>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.TargetOrganizationId ==
                            target &&
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys.Entra);

        Assert.Equal(
            baselineReconciliation,
            afterHealth.LastReconciliationAtUtc);

        Assert.True(
            afterHealth.LastSuccessfulSyncAtUtc.HasValue);
    }

    [Fact]
    public async Task Orchestrator_requires_target_configured_connection_before_starting_run()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        new
                            ComplianceMicrosoftInventoryOrchestratorTenantService(
                                new ComplianceMicrosoftConnectionTenantService())
                            .ExecuteAsync(
                                db,
                                new ComplianceMicrosoftSyncCommand(
                                    target,
                                    "Entra",
                                    ComplianceOperationsSyncModes.Full,
                                    "step240dg2-unconfigured"),
                                new FakeCollector()));

        Assert.Equal(
            "compliance.microsoft.source.not_configured",
            exception.Code);

        Assert.Empty(
            await db
                .Set<ComplianceSourceSyncRun>()
                .ToListAsync());
    }

    [Fact]
    public void Program_registers_generic_Compliance_Microsoft_runtime()
    {
        var source =
            File.ReadAllText(
                Path.Combine(
                    FindRepositoryRoot(),
                    "apps",
                    "arty-api",
                    "Program.cs"));

        Assert.Contains(
            "IComplianceMicrosoftAccessTokenProvider",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "MsalComplianceMicrosoftAccessTokenProvider",
            source,
            StringComparison.Ordinal);

        var compactSource =
            Regex.Replace(
                source,
                @"\s+",
                string.Empty);

        Assert.Contains(
            "ComplianceMicrosoftGraphClient.HttpClientName",
            compactSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceMicrosoftInventoryOrchestratorTenantService",
            source,
            StringComparison.Ordinal);
    }

    private static ComplianceOperationsSettingsNormalizedSection
        Normalize(
            ComplianceDataSourcesConfiguration configuration)
    {
        var element =
            JsonSerializer.SerializeToElement(
                configuration,
                ComplianceOperationsSettingsDefaults
                    .JsonOptions);

        return ComplianceOperationsSettingsSchema
            .Normalize(
                ComplianceOperationsSettingsSectionKeys
                    .DataSources,
                element);
    }

    private static ComplianceDataSourcesConfiguration
        Configuration(
            Guid? connectionId,
            Guid? connectionVersionId)
    {
        return new()
        {
            Sources =
                ComplianceOperationsSettingsDefaults
                    .SourceKeys
                    .Select(
                        source =>
                            new ComplianceDataSourceRule
                            {
                                SourceKey =
                                    source,

                                IsVisible =
                                    true,

                                ConnectionId =
                                    source == "Entra"
                                        ? connectionId
                                        : null,

                                ConnectionVersionId =
                                    source == "Entra"
                                        ? connectionVersionId
                                        : null
                            })
                    .ToList()
        };
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240dg2-" +
                    Guid.NewGuid().ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static async Task<ConnectionFixture>
        SeedConnectionAsync(
            TenantDbContext db,
            Guid target,
            string serviceType = "microsoft.graph",
            string? approvedHostsJson = null)
    {
        var userId =
            Guid.NewGuid();

        var directoryTenantId =
            Guid.NewGuid();

        var clientId =
            Guid.NewGuid();

        var connection =
            new ArtimationConnection
            {
                TargetOrganizationId =
                    target,

                Key =
                    "step240dg2.microsoft",

                ServiceType =
                    serviceType,

                Status =
                    "Active",

                CurrentPublishedVersionNumber =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedByUserId =
                    userId,

                UpdatedByUserId =
                    userId,

                CreatedAtUtc =
                    DateTime.UtcNow,

                UpdatedAtUtc =
                    DateTime.UtcNow
            };

        var version =
            new ArtimationConnectionVersion
            {
                ArtimationConnectionId =
                    connection.Id,

                VersionNumber =
                    1,

                CloudEnvironment =
                    "Commercial",

                AuthenticationMode =
                    "ApplicationOAuth",

                CredentialReference =
                    "secretref:env:ARTY_TEST_GRAPH_SECRET",

                ApprovedHostsJson =
                    approvedHostsJson ??
                    """["graph.microsoft.com","login.microsoftonline.com"]""",

                ApprovedScopesJson =
                    """["User.Read.All","Group.Read.All"]""",

                ApprovedFileRootsJson =
                    "[]",

                ApprovedRegistryRootsJson =
                    "[]",

                MetadataJson =
                    JsonSerializer.Serialize(
                        new
                        {
                            directoryTenantId =
                                directoryTenantId,

                            clientId =
                                clientId
                        }),

                PublishedByUserId =
                    userId,

                PublishedAtUtc =
                    DateTime.UtcNow
            };

        version.Fingerprint =
            ArtimationFingerprint.ComputeConnection(
                connection.ServiceType,
                ArtimationGovernanceRules.NormalizeConnectionDraft(
                    connection.ServiceType,
                    new ArtimationConnectionVersionDraft(
                        version.CloudEnvironment,
                        version.AuthenticationMode,
                        version.CredentialReference,
                        JsonSerializer.Deserialize<string[]>(
                            version.ApprovedHostsJson)!,
                        JsonSerializer.Deserialize<string[]>(
                            version.ApprovedScopesJson)!,
                        JsonSerializer.Deserialize<string[]>(
                            version.ApprovedFileRootsJson)!,
                        JsonSerializer.Deserialize<string[]>(
                            version.ApprovedRegistryRootsJson)!,
                        version.MetadataJson)));

        db.ArtimationConnections.Add(
            connection);

        db.ArtimationConnectionVersions.Add(
            version);

        await db.SaveChangesAsync();

        return new(
            connection,
            version,
            directoryTenantId,
            clientId);
    }

    private static async Task ConfigureSourceAsync(
        TenantDbContext db,
        Guid target,
        Guid connectionId,
        Guid connectionVersionId)
    {
        var normalized =
            Normalize(
                Configuration(
                    connectionId,
                    connectionVersionId));

        var user =
            Guid.NewGuid();

        db.Set<ComplianceOperationsSettingsSection>()
            .Add(
                new ComplianceOperationsSettingsSection
                {
                    TargetOrganizationId =
                        target,

                    SectionKey =
                        ComplianceOperationsSettingsSectionKeys
                            .DataSources,

                    SchemaVersion =
                        1,

                    ConfigurationJson =
                        normalized.ConfigurationJson,

                    Version =
                        1,

                    CreatedByUserId =
                        user,

                    UpdatedByUserId =
                        user,

                    CreatedAtUtc =
                        DateTime.UtcNow,

                    UpdatedAtUtc =
                        DateTime.UtcNow,

                    ConcurrencyToken =
                        Guid.NewGuid()
                });

        await db.SaveChangesAsync();
    }

    private static ComplianceMicrosoftResolvedConnection
        ResolvedConnection(
            IReadOnlyList<string> approvedScopes)
    {
        return new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            1,
            "Commercial",
            "ApplicationOAuth",
            new string(
                'a',
                64),
            new Uri(
                "https://graph.microsoft.com"),
            new Uri(
                "https://login.microsoftonline.com"),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "secretref:env:ARTY_TEST_GRAPH_SECRET",
            [
                "graph.microsoft.com",
                "login.microsoftonline.com"
            ],
            approvedScopes);
    }

    private static string Jwt(
        Guid directoryTenantId,
        IReadOnlyCollection<string> roles)
    {
        var header =
            Base64Url(
                """{"alg":"none","typ":"JWT"}""");

        var payload =
            Base64Url(
                JsonSerializer.Serialize(
                    new
                    {
                        tid =
                            directoryTenantId
                                .ToString("D"),

                        aud =
                            ComplianceMicrosoftRuntimeRules
                                .MicrosoftGraphApplicationId,

                        roles,

                        exp =
                            DateTimeOffset.UtcNow
                                .AddHours(1)
                                .ToUnixTimeSeconds()
                    }));

        return
            $"{header}.{payload}.signature";
    }

    private static string Base64Url(
        string value)
    {
        return Convert
            .ToBase64String(
                Encoding.UTF8.GetBytes(
                    value))
            .TrimEnd('=')
            .Replace(
                '+',
                '-')
            .Replace(
                '/',
                '_');
    }

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "shared")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }

    private sealed record ConnectionFixture(
        ArtimationConnection Connection,
        ArtimationConnectionVersion Version,
        Guid DirectoryTenantId,
        Guid ClientId);

    private sealed class FakeSnapshotCollector
        : IComplianceMicrosoftInventoryCollector,
          IComplianceMicrosoftSnapshotReconciliationCollector
    {
        private readonly bool
            _emitObservation;

        private readonly bool
            _snapshotAuthoritative;

        private readonly string?
            _capabilityLimitationCode;

        public FakeSnapshotCollector(
            bool emitObservation,
            bool snapshotAuthoritative = true,
            string? capabilityLimitationCode = null)
        {
            _emitObservation =
                emitObservation;

            _snapshotAuthoritative =
                snapshotAuthoritative;

            _capabilityLimitationCode =
                capabilityLimitationCode;
        }

        public string SourceKey =>
            ComplianceOperationsSourceKeys.Entra;

        public string ScopeKey =>
            ComplianceOperationsSyncScopes.Users;

        public IReadOnlyCollection<string>
            RequiredPermissions =>
            [
                "User.Read.All"
            ];

        public IReadOnlyCollection<string>
            SnapshotObjectKinds =>
            [
                ComplianceOperationsSourceObjectKinds.User
            ];

        public bool ShouldReconcileSnapshot(
            string mode) =>
            mode is
                ComplianceOperationsSyncModes.Full or
                ComplianceOperationsSyncModes.Manual;

        public async Task<ComplianceMicrosoftCollectorResult>
            CollectAsync(
                ComplianceMicrosoftCollectorContext context,
                CancellationToken cancellationToken = default)
        {
            if (_emitObservation)
            {
                await context.Sink.AcceptAsync(
                    new ComplianceMicrosoftObservationEnvelope(
                        ComplianceOperationsSourceObjectKinds.User,
                        "step240mfr6-snapshot-user",
                        "step240mfr6-snapshot-user:" +
                            context.SyncRunId.ToString("N"),
                        JsonSerializer.Serialize(
                            new ComplianceUserObservationPayload
                            {
                                DisplayName =
                                    "Step 240M R6 Snapshot User",

                                UserPrincipalName =
                                    "step240mfr6@example.invalid",

                                ServiceAccountSignalsObserved =
                                    false
                            })),
                    cancellationToken);
            }

            return new(
                SnapshotAuthoritative:
                    _snapshotAuthoritative,
                CapabilityLimitationCode:
                    _capabilityLimitationCode);
        }
    }

    private sealed class FakeCollector
        : IComplianceMicrosoftInventoryCollector
    {
        private readonly bool
            _shouldFail;

        public FakeCollector(
            bool shouldFail = false)
        {
            _shouldFail =
                shouldFail;
        }

        public string SourceKey =>
            "Entra";

        public string ScopeKey =>
            "tenant";

        public IReadOnlyCollection<string>
            RequiredPermissions =>
            [
                "User.Read.All"
            ];

        public async Task<ComplianceMicrosoftCollectorResult>
            CollectAsync(
                ComplianceMicrosoftCollectorContext context,
                CancellationToken cancellationToken = default)
        {
            if (_shouldFail)
            {
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status502BadGateway,
                    "compliance.microsoft.test.failure",
                    "Synthetic Microsoft collector failure.");
            }

            await context.Sink.AcceptAsync(
                new ComplianceMicrosoftObservationEnvelope(
                    ComplianceOperationsSourceObjectKinds
                        .User,

                    "step240dg2-user",

                    "step240dg2-user-observation",

                    JsonSerializer.Serialize(
                        new ComplianceUserObservationPayload
                        {
                            DisplayName =
                                "Step 240D G2 User",

                            UserPrincipalName =
                                "step240dg2@example.invalid"
                        })),
                cancellationToken);

            return new(
                "MicrosoftGraphDeltaLink",
                "https://graph.microsoft.com/v1.0/users/delta?$deltatoken=step240dg2");
        }
    }
}
