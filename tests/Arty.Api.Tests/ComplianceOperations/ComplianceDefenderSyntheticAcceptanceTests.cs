using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Artimation;
using Arty.Application.ComplianceOperations;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceDefenderSyntheticAcceptanceTests
{
    [Fact]
    public async Task
        Callback_submission_then_independent_proof_activates_canonical_binding()
    {
        await using var scenario =
            await SyntheticScenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        Assert.Equal(
            ComplianceDefenderConnectionEnrollmentStatuses
                .Pending,
            issue.Enrollment.Status);

        await scenario.AssertNoDefenderBindingAsync();

        var submitted =
            await scenario.SubmitAsync(
                issue);

        /*
         * The administrator callback is deliberately only a claim.
         * No Defender token/API operation or canonical connection
         * publication is permitted during callback completion.
         */
        Assert.Equal(
            ComplianceDefenderConnectionEnrollmentStatuses
                .Submitted,
            submitted.Status);

        Assert.True(
            submitted.IsCurrent);

        Assert.Null(
            submitted.DefenderConnectionId);

        Assert.Null(
            submitted.DefenderConnectionVersionId);

        Assert.Equal(
            0,
            scenario.TokenProvider.RequestCount);

        Assert.Equal(
            0,
            scenario.Handler.RequestCount);

        await scenario.AssertNoDefenderBindingAsync();

        var callbackAudit =
            await scenario.AuditEventTypesAsync();

        Assert.Contains(
            "artimation.connection.enrollment.issued",
            callbackAudit);

        Assert.Contains(
            "artimation.connection.enrollment.submitted",
            callbackAudit);

        Assert.DoesNotContain(
            "artimation.connection.enrollment.validated",
            callbackAudit);

        Assert.DoesNotContain(
            "artimation.connection.enrollment.activated",
            callbackAudit);

        var activated =
            await scenario.ActivateAsync(
                submitted);

        Assert.Equal(
            ComplianceDefenderConnectionEnrollmentStatuses
                .Activated,
            activated.Status);

        Assert.False(
            activated.IsCurrent);

        Assert.True(
            activated.DefenderConnectionId.HasValue);

        Assert.True(
            activated.DefenderConnectionVersionId.HasValue);

        Assert.Equal(
            1,
            scenario.TokenProvider.RequestCount);

        Assert.Equal(
            1,
            scenario.Handler.RequestCount);

        Assert.Equal(
            new Uri(
                "https://api.security.microsoft.com/api/machines?$top=1"),
            scenario.Handler.LastRequestUri);

        Assert.Equal(
            "Bearer",
            scenario.Handler.LastAuthorizationScheme);

        Assert.False(
            string.IsNullOrWhiteSpace(
                scenario.Handler
                    .LastAuthorizationParameter));

        Assert.NotNull(
            scenario.TokenProvider.LastRequest);

        var tokenRequest =
            scenario.TokenProvider.LastRequest!;

        Assert.Equal(
            scenario.TargetOrganizationId,
            tokenRequest.Connection
                .TargetOrganizationId);

        /*
         * The independent proof deliberately uses the existing
         * Microsoft Graph / Entra connection identity and opaque
         * credential reference. It does not create a Defender
         * credential or copy secret bytes.
         */
        Assert.Equal(
            scenario.SourceConnectionId,
            tokenRequest.Connection.ConnectionId);

        Assert.Equal(
            scenario.SourceConnectionVersionId,
            tokenRequest.Connection
                .ConnectionVersionId);

        Assert.Equal(
            SyntheticScenario
                .SourceCredentialReference,
            tokenRequest.Connection
                .CredentialReference);

        Assert.Equal(
            ComplianceDefenderRuntimeRules
                .ApplicationPermissionMachineRead,
            Assert.Single(
                tokenRequest.RequiredPermissions));

        scenario.TenantDb.ChangeTracker.Clear();

        var defenderConnection =
            await scenario.TenantDb
                .ArtimationConnections
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            activated
                                .DefenderConnectionId
                                .Value);

        Assert.Equal(
            scenario.TargetOrganizationId,
            defenderConnection.TargetOrganizationId);

        Assert.Equal(
            "compliance.defender.endpoint",
            defenderConnection.Key);

        Assert.Equal(
            ComplianceDefenderRuntimeRules
                .ServiceType,
            defenderConnection.ServiceType);

        Assert.Equal(
            "Active",
            defenderConnection.Status);

        Assert.Equal(
            1,
            defenderConnection
                .CurrentPublishedVersionNumber);

        var defenderVersion =
            await scenario.TenantDb
                .ArtimationConnectionVersions
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            activated
                                .DefenderConnectionVersionId
                                .Value &&
                        value.ArtimationConnectionId ==
                            defenderConnection.Id);

        Assert.Equal(
            1,
            defenderVersion.VersionNumber);

        Assert.Equal(
            "Commercial",
            defenderVersion.CloudEnvironment);

        Assert.Equal(
            "ApplicationOAuth",
            defenderVersion.AuthenticationMode);

        Assert.Equal(
            SyntheticScenario
                .SourceCredentialReference,
            defenderVersion.CredentialReference);

        Assert.Equal(
            ComplianceDefenderRuntimeRules
                .ApplicationPermissionMachineRead,
            Assert.Single(
                JsonSerializer.Deserialize<string[]>(
                    defenderVersion.ApprovedScopesJson)
                ??
                Array.Empty<string>()));

        Assert.DoesNotContain(
            SyntheticScenario
                .SyntheticSecretValue,
            defenderVersion.MetadataJson,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            SyntheticScenario
                .SyntheticSecretValue,
            defenderVersion.CredentialReference,
            StringComparison.Ordinal);

        var resolved =
            await new
                ComplianceDefenderConnectionTenantService()
                .ResolveAsync(
                    scenario.TenantDb,
                    scenario.TargetOrganizationId,
                    defenderConnection.Id,
                    defenderVersion.Id);

        Assert.Equal(
            scenario.DirectoryTenantId,
            resolved.DirectoryTenantId);

        Assert.Equal(
            scenario.ClientId,
            resolved.ClientId);

        Assert.Equal(
            SyntheticScenario
                .SourceCredentialReference,
            resolved.CredentialReference);

        var dataSources =
            await scenario.GetDataSourcesAsync();

        var defenderRule =
            Assert.Single(
                dataSources.Sources,
                value =>
                    string.Equals(
                        value.SourceKey,
                        ComplianceOperationsSourceKeys
                            .Defender,
                        StringComparison.Ordinal));

        Assert.Equal(
            defenderConnection.Id,
            defenderRule.ConnectionId);

        Assert.Equal(
            defenderVersion.Id,
            defenderRule.ConnectionVersionId);

        var audit =
            await scenario.AuditEventTypesAsync();

        Assert.Contains(
            "artimation.connection.enrollment.submitted",
            audit);

        Assert.Contains(
            "artimation.connection.enrollment.validated",
            audit);

        Assert.Contains(
            "artimation.connection.enrollment.activated",
            audit);
    }

    [Fact]
    public async Task
        Token_proof_failure_keeps_Submitted_state_and_creates_no_binding()
    {
        const string runtimeFailureCode =
            "synthetic.defender.token.failure";

        await using var scenario =
            await SyntheticScenario.CreateAsync(
                tokenFailureCode:
                    runtimeFailureCode);

        var issue =
            await scenario.IssueAsync();

        var submitted =
            await scenario.SubmitAsync(
                issue);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceDefenderConnectionEnrollmentException>(
                    () =>
                        scenario.ActivateAsync(
                            submitted));

        Assert.Equal(
            StatusCodes.Status502BadGateway,
            exception.StatusCode);

        Assert.Equal(
            "compliance.defender.enrollment.validation_failed",
            exception.Code);

        Assert.Equal(
            1,
            scenario.TokenProvider.RequestCount);

        Assert.Equal(
            0,
            scenario.Handler.RequestCount);

        scenario.TenantDb.ChangeTracker.Clear();

        var persisted =
            await scenario.TenantDb
                .Set<
                    ComplianceDefenderConnectionEnrollment>()
                .AsNoTracking()
                .SingleAsync();

        Assert.Equal(
            ComplianceDefenderConnectionEnrollmentStatuses
                .Submitted,
            persisted.Status);

        Assert.True(
            persisted.IsCurrent);

        Assert.Null(
            persisted.DefenderConnectionId);

        Assert.Null(
            persisted.DefenderConnectionVersionId);

        await scenario.AssertNoDefenderBindingAsync();

        var audits =
            await scenario.TenantDb
                .Set<ArtimationAuditEvent>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            scenario.TargetOrganizationId)
                .ToArrayAsync();

        var failed =
            Assert.Single(
                audits,
                value =>
                    value.EventType ==
                        "artimation.connection.enrollment.validation_failed");

        Assert.Contains(
            runtimeFailureCode,
            failed.MetadataJson,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            audits,
            value =>
                value.EventType ==
                    "artimation.connection.enrollment.validated");

        Assert.DoesNotContain(
            audits,
            value =>
                value.EventType ==
                    "artimation.connection.enrollment.activated");
    }

    [Fact]
    public async Task
        Defender_api_authorization_failure_keeps_Submitted_state_and_unbound()
    {
        await using var scenario =
            await SyntheticScenario.CreateAsync(
                apiStatusCode:
                    HttpStatusCode.Forbidden);

        var issue =
            await scenario.IssueAsync();

        var submitted =
            await scenario.SubmitAsync(
                issue);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceDefenderConnectionEnrollmentException>(
                    () =>
                        scenario.ActivateAsync(
                            submitted));

        Assert.Equal(
            StatusCodes.Status502BadGateway,
            exception.StatusCode);

        Assert.Equal(
            "compliance.defender.enrollment.validation_failed",
            exception.Code);

        Assert.Equal(
            1,
            scenario.TokenProvider.RequestCount);

        Assert.Equal(
            1,
            scenario.Handler.RequestCount);

        Assert.Equal(
            new Uri(
                "https://api.security.microsoft.com/api/machines?$top=1"),
            scenario.Handler.LastRequestUri);

        scenario.TenantDb.ChangeTracker.Clear();

        var persisted =
            await scenario.TenantDb
                .Set<
                    ComplianceDefenderConnectionEnrollment>()
                .AsNoTracking()
                .SingleAsync();

        Assert.Equal(
            ComplianceDefenderConnectionEnrollmentStatuses
                .Submitted,
            persisted.Status);

        Assert.True(
            persisted.IsCurrent);

        Assert.Null(
            persisted.DefenderConnectionId);

        Assert.Null(
            persisted.DefenderConnectionVersionId);

        await scenario.AssertNoDefenderBindingAsync();

        var failed =
            Assert.Single(
                await scenario.TenantDb
                    .Set<ArtimationAuditEvent>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                scenario
                                    .TargetOrganizationId &&
                            value.EventType ==
                                "artimation.connection.enrollment.validation_failed")
                    .ToArrayAsync());

        Assert.Contains(
            "compliance.defender.api.authorization_rejected",
            failed.MetadataJson,
            StringComparison.Ordinal);

        var audit =
            await scenario.AuditEventTypesAsync();

        Assert.DoesNotContain(
            "artimation.connection.enrollment.validated",
            audit);

        Assert.DoesNotContain(
            "artimation.connection.enrollment.activated",
            audit);
    }

    [Fact]
    public async Task
        Stale_activation_concurrency_fails_before_token_or_api_execution()
    {
        await using var scenario =
            await SyntheticScenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        var submitted =
            await scenario.SubmitAsync(
                issue);

        var stale =
            submitted with
            {
                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var exception =
            await Assert.ThrowsAsync<
                ComplianceDefenderConnectionEnrollmentException>(
                    () =>
                        scenario.ActivateAsync(
                            stale));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "compliance.defender.enrollment.concurrency",
            exception.Code);

        Assert.Equal(
            0,
            scenario.TokenProvider.RequestCount);

        Assert.Equal(
            0,
            scenario.Handler.RequestCount);

        scenario.TenantDb.ChangeTracker.Clear();

        var persisted =
            await scenario.TenantDb
                .Set<
                    ComplianceDefenderConnectionEnrollment>()
                .AsNoTracking()
                .SingleAsync();

        Assert.Equal(
            ComplianceDefenderConnectionEnrollmentStatuses
                .Submitted,
            persisted.Status);

        Assert.True(
            persisted.IsCurrent);

        await scenario.AssertNoDefenderBindingAsync();
    }

    private sealed class SyntheticScenario
        : IAsyncDisposable
    {
        public const string SourceCredentialReference =
            "secretref:env:ARTY_STEP240P_SYNTHETIC_SECRET";

        public const string SyntheticSecretValue =
            "synthetic-secret-value-must-never-persist";

        private SyntheticScenario(
            ArtyDbContext controlDb,
            TenantDbContext tenantDb,
            Guid targetOrganizationId,
            Guid instanceId,
            Guid actorUserId,
            Guid identityProviderId,
            Guid enterpriseApplicationId,
            Guid directoryTenantId,
            Guid clientId,
            Guid servicePrincipalId,
            Guid runtimeServicePrincipalId,
            Guid sourceId,
            Guid sourceConnectionId,
            Guid sourceConnectionVersionId,
            ComplianceDefenderConnectionEnrollmentTenantService
                enrollmentService,
            SyntheticTokenProvider tokenProvider,
            SyntheticDefenderHandler handler,
            ComplianceDefenderConnectionActivationTenantService
                activationService)
        {
            ControlDb =
                controlDb;

            TenantDb =
                tenantDb;

            TargetOrganizationId =
                targetOrganizationId;

            InstanceId =
                instanceId;

            ActorUserId =
                actorUserId;

            IdentityProviderId =
                identityProviderId;

            EnterpriseApplicationId =
                enterpriseApplicationId;

            DirectoryTenantId =
                directoryTenantId;

            ClientId =
                clientId;

            ServicePrincipalId =
                servicePrincipalId;

            RuntimeServicePrincipalId =
                runtimeServicePrincipalId;

            SourceId =
                sourceId;

            SourceConnectionId =
                sourceConnectionId;

            SourceConnectionVersionId =
                sourceConnectionVersionId;

            EnrollmentService =
                enrollmentService;

            TokenProvider =
                tokenProvider;

            Handler =
                handler;

            ActivationService =
                activationService;
        }

        public ArtyDbContext ControlDb { get; }

        public TenantDbContext TenantDb { get; }

        public Guid TargetOrganizationId { get; }

        public Guid InstanceId { get; }

        public Guid ActorUserId { get; }

        public Guid IdentityProviderId { get; }

        public Guid EnterpriseApplicationId { get; }

        public Guid DirectoryTenantId { get; }

        public Guid ClientId { get; }

        public Guid ServicePrincipalId { get; }

        public Guid RuntimeServicePrincipalId { get; }

        public Guid SourceId { get; }

        public Guid SourceConnectionId { get; }

        public Guid SourceConnectionVersionId { get; }

        public
            ComplianceDefenderConnectionEnrollmentTenantService
            EnrollmentService { get; }

        public SyntheticTokenProvider
            TokenProvider { get; }

        public SyntheticDefenderHandler
            Handler { get; }

        public
            ComplianceDefenderConnectionActivationTenantService
            ActivationService { get; }

        public static async Task<SyntheticScenario>
            CreateAsync(
                HttpStatusCode apiStatusCode =
                    HttpStatusCode.OK,
                string? tokenFailureCode = null)
        {
            var controlDb =
                CreateControlDb();

            var tenantDb =
                CreateTenantDb();

            var target =
                Guid.NewGuid();

            var instanceId =
                Guid.NewGuid();

            var actorUserId =
                Guid.NewGuid();

            var identityProviderId =
                Guid.NewGuid();

            var enterpriseApplicationId =
                Guid.NewGuid();

            var directoryTenantId =
                Guid.NewGuid();

            var clientId =
                Guid.NewGuid();

            var servicePrincipalId =
                Guid.NewGuid();

            var runtimeServicePrincipalId =
                Guid.NewGuid();

            var sourceId =
                Guid.NewGuid();

            var sourceConnection =
                new ArtimationConnection
                {
                    Id =
                        Guid.NewGuid(),

                    TargetOrganizationId =
                        target,

                    Key =
                        "step240p.synthetic.graph",

                    ServiceType =
                        "microsoft.graph",

                    Status =
                        "Active",

                    CurrentPublishedVersionNumber =
                        1,

                    ConcurrencyToken =
                        Guid.NewGuid(),

                    CreatedByUserId =
                        actorUserId,

                    UpdatedByUserId =
                        actorUserId,

                    CreatedAtUtc =
                        DateTime.UtcNow,

                    UpdatedAtUtc =
                        DateTime.UtcNow
                };

            var sourceConnectionVersion =
                new ArtimationConnectionVersion
                {
                    Id =
                        Guid.NewGuid(),

                    ArtimationConnectionId =
                        sourceConnection.Id,

                    VersionNumber =
                        1,

                    CloudEnvironment =
                        "Commercial",

                    AuthenticationMode =
                        "ApplicationOAuth",

                    CredentialReference =
                        SourceCredentialReference,

                    ApprovedHostsJson =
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
                                directoryTenantId,
                                clientId
                            }),

                    PublishedByUserId =
                        actorUserId,

                    PublishedAtUtc =
                        DateTime.UtcNow,

                    Connection =
                        sourceConnection
                };

            sourceConnectionVersion.Fingerprint =
                ArtimationFingerprint.ComputeConnection(
                    sourceConnection.ServiceType,
                    ArtimationGovernanceRules.NormalizeConnectionDraft(
                        sourceConnection.ServiceType,
                        new ArtimationConnectionVersionDraft(
                            sourceConnectionVersion.CloudEnvironment,
                            sourceConnectionVersion.AuthenticationMode,
                            sourceConnectionVersion.CredentialReference,
                            JsonSerializer.Deserialize<string[]>(
                                sourceConnectionVersion.ApprovedHostsJson)!,
                            JsonSerializer.Deserialize<string[]>(
                                sourceConnectionVersion.ApprovedScopesJson)!,
                            JsonSerializer.Deserialize<string[]>(
                                sourceConnectionVersion.ApprovedFileRootsJson)!,
                            JsonSerializer.Deserialize<string[]>(
                                sourceConnectionVersion.ApprovedRegistryRootsJson)!,
                            sourceConnectionVersion.MetadataJson)));

            sourceConnection.Versions.Add(
                sourceConnectionVersion);

            tenantDb.AddRange(
                sourceConnection,
                sourceConnectionVersion);

            await tenantDb.SaveChangesAsync();

            var source =
                new ApplicationUserSyncSource
                {
                    Id =
                        sourceId,

                    TargetOrganizationId =
                        target,

                    IdentityProviderId =
                        identityProviderId,

                    EnterpriseApplicationId =
                        enterpriseApplicationId,

                    CurrentVersionNumber =
                        1,

                    ConcurrencyToken =
                        Guid.NewGuid(),

                    CreatedAtUtc =
                        DateTime.UtcNow,

                    UpdatedAtUtc =
                        DateTime.UtcNow
                };

            var sourceVersion =
                new ApplicationUserSyncSourceVersion
                {
                    Id =
                        Guid.NewGuid(),

                    SourceId =
                        source.Id,

                    TargetOrganizationId =
                        target,

                    VersionNumber =
                        1,

                    IdempotencyKey =
                        Guid.NewGuid(),

                    RequestFingerprint =
                        new string(
                            'a',
                            64),

                    IsEnabled =
                        true,

                    ConnectionId =
                        sourceConnection.Id,

                    ConnectionVersionId =
                        sourceConnectionVersion.Id,

                    ConnectionFingerprint =
                        sourceConnectionVersion.Fingerprint,

                    DirectoryTenantId =
                        directoryTenantId,

                    AuthorityIssuer =
                        $"https://login.microsoftonline.com/{directoryTenantId:D}/v2.0",

                    ServicePrincipalId =
                        servicePrincipalId,

                    ApplicationName =
                        "Arty Compliance",

                    AssignmentRequired =
                        false,

                    InitialRoleId =
                        Guid.NewGuid(),

                    InitialRoleName =
                        "Administrator",

                    RolePermissionsFingerprint =
                        new string(
                            'b',
                            64),

                    AssignmentPreviewCompletedAtUtc =
                        DateTime.UtcNow,

                    ApprovedByUserId =
                        actorUserId,

                    ActorOrganizationId =
                        target,

                    AccessPath =
                        "DirectMember",

                    Reason =
                        "Step 240P synthetic Defender acceptance.",

                    CreatedAtUtc =
                        DateTime.UtcNow
                };

            controlDb.Set<
                    ApplicationUserSyncSource>()
                .Add(
                    source);

            controlDb.Set<
                    ApplicationUserSyncSourceVersion>()
                .Add(
                    sourceVersion);

            await controlDb.SaveChangesAsync();

            var enrollmentSecurity =
                new FixedEnrollmentSecurity();

            var enrollmentService =
                new
                    ComplianceDefenderConnectionEnrollmentTenantService(
                        controlDb,
                        new FixedInstanceIdentity(
                            instanceId),
                        enrollmentSecurity);

            var tokenProvider =
                new SyntheticTokenProvider(
                    tokenFailureCode);

            var handler =
                new SyntheticDefenderHandler(
                    apiStatusCode);

            var apiClient =
                new ComplianceDefenderApiClient(
                    new SingleHttpClientFactory(
                        handler),
                    tokenProvider);

            var activationService =
                new
                    ComplianceDefenderConnectionActivationTenantService(
                        apiClient);

            return new(
                controlDb,
                tenantDb,
                target,
                instanceId,
                actorUserId,
                identityProviderId,
                enterpriseApplicationId,
                directoryTenantId,
                clientId,
                servicePrincipalId,
                runtimeServicePrincipalId,
                sourceId,
                sourceConnection.Id,
                sourceConnectionVersion.Id,
                enrollmentService,
                tokenProvider,
                handler,
                activationService);
        }

        public Task<
            ComplianceDefenderConnectionEnrollmentIssue>
            IssueAsync()
        {
            return EnrollmentService.IssueAsync(
                TenantDb,
                new
                    IssueComplianceDefenderConnectionEnrollmentCommand(
                        TargetOrganizationId,
                        SourceId,
                        ActorUserId,
                        TargetOrganizationId,
                        "DirectMember",
                        null,
                        null));
        }

        public Task<
            ComplianceDefenderConnectionEnrollmentState>
            SubmitAsync(
                ComplianceDefenderConnectionEnrollmentIssue
                    issue)
        {
            return EnrollmentService.CompleteAsync(
                TenantDb,
                new
                    CompleteComplianceDefenderConnectionEnrollmentCommand(
                        TargetOrganizationId,
                        issue.Enrollment.EnrollmentId,
                        issue.EnrollmentToken,
                        InstanceId,
                        DirectoryTenantId,
                        ClientId,
                        EnterpriseApplicationId,
                        RuntimeServicePrincipalId,
                        issue.Enrollment.CloudEnvironment,
                        issue.Enrollment.PackageFingerprint,
                        issue.Enrollment.ExpiresAtUtc,
                        new[]
                        {
                            ComplianceDefenderConnectionEnrollmentRules
                                .RequiredMachinePermission
                        }));
        }

        public Task<
            ComplianceDefenderConnectionEnrollmentState>
            ActivateAsync(
                ComplianceDefenderConnectionEnrollmentState
                    state)
        {
            return ActivationService.ActivateAsync(
                TenantDb,
                new
                    ActivateComplianceDefenderConnectionEnrollmentCommand(
                        TargetOrganizationId,
                        state.EnrollmentId,
                        state.ConcurrencyToken,
                        ActorUserId,
                        TargetOrganizationId,
                        "DirectMember",
                        null,
                        null));
        }

        public async Task<
            ComplianceDataSourcesConfiguration>
            GetDataSourcesAsync()
        {
            var section =
                await new
                    ComplianceOperationsSettingsTenantService(
                        TenantDb)
                    .GetSectionAsync(
                        TargetOrganizationId,
                        ComplianceOperationsSettingsSectionKeys
                            .DataSources,
                        "Data Sources");

            return section.Configuration
                .Deserialize<
                    ComplianceDataSourcesConfiguration>(
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions)
                ??
                throw new InvalidOperationException(
                    "Synthetic Data Sources configuration could not be deserialized.");
        }

        public async Task
            AssertNoDefenderBindingAsync()
        {
            TenantDb.ChangeTracker.Clear();

            Assert.False(
                await TenantDb
                    .ArtimationConnections
                    .AsNoTracking()
                    .AnyAsync(
                        value =>
                            value.TargetOrganizationId ==
                                TargetOrganizationId &&
                            (
                                value.ServiceType ==
                                    ComplianceDefenderRuntimeRules
                                        .ServiceType ||
                                value.Key ==
                                    "compliance.defender.endpoint"
                            )));

            var dataSources =
                await GetDataSourcesAsync();

            var defender =
                Assert.Single(
                    dataSources.Sources,
                    value =>
                        string.Equals(
                            value.SourceKey,
                            ComplianceOperationsSourceKeys
                                .Defender,
                            StringComparison.Ordinal));

            Assert.Null(
                defender.ConnectionId);

            Assert.Null(
                defender.ConnectionVersionId);
        }

        public async Task<string[]>
            AuditEventTypesAsync()
        {
            TenantDb.ChangeTracker.Clear();

            return await TenantDb
                .Set<ArtimationAuditEvent>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            TargetOrganizationId)
                .Select(
                    value =>
                        value.EventType)
                .ToArrayAsync();
        }

        public async ValueTask DisposeAsync()
        {
            Handler.Dispose();

            await TenantDb.DisposeAsync();

            await ControlDb.DisposeAsync();
        }

        private static TenantDbContext
            CreateTenantDb()
        {
            var options =
                new DbContextOptionsBuilder<
                        TenantDbContext>()
                    .UseInMemoryDatabase(
                        "step240pe-defender-tenant-" +
                        Guid.NewGuid()
                            .ToString("N"))
                    .Options;

            return new TenantDbContext(
                options);
        }

        private static ArtyDbContext
            CreateControlDb()
        {
            var options =
                new DbContextOptionsBuilder<
                        ArtyDbContext>()
                    .UseInMemoryDatabase(
                        "step240pe-defender-control-" +
                        Guid.NewGuid()
                            .ToString("N"))
                    .Options;

            return new ArtyDbContext(
                options);
        }
    }

    private sealed class
        FixedInstanceIdentity
        : IComplianceConnectionBootstrapInstanceIdentity
    {
        private readonly
            ComplianceConnectionBootstrapInstanceDescriptor
            _descriptor;

        public FixedInstanceIdentity(
            Guid instanceId)
        {
            _descriptor =
                new(
                    instanceId,
                    new Uri(
                        "https://arty-synthetic.example.test"));
        }

        public
            ComplianceConnectionBootstrapInstanceDescriptor
            Get() =>
                _descriptor;
    }

    private sealed class
        FixedEnrollmentSecurity
        : IComplianceDefenderConnectionEnrollmentSecurity
    {
        public Task<string>
            CreatePackageSignatureAsync(
                Guid artyInstanceId,
                Guid targetOrganizationId,
                Guid enrollmentId,
                string packageFingerprint,
                DateTime expiresAtUtc,
                CancellationToken cancellationToken = default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            return Task.FromResult(
                new string(
                    'c',
                    64));
        }

        public Task<bool>
            ValidatePackageSignatureAsync(
                Guid artyInstanceId,
                Guid targetOrganizationId,
                Guid enrollmentId,
                string packageFingerprint,
                DateTime expiresAtUtc,
                string? suppliedSignature,
                CancellationToken cancellationToken = default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            return Task.FromResult(
                string.Equals(
                    suppliedSignature,
                    new string(
                        'c',
                        64),
                    StringComparison.Ordinal));
        }
    }

    private sealed class
        SyntheticTokenProvider
        : IComplianceDefenderAccessTokenProvider
    {
        private readonly string?
            _failureCode;

        public SyntheticTokenProvider(
            string? failureCode)
        {
            _failureCode =
                failureCode;
        }

        public int RequestCount { get; private set; }

        public ComplianceDefenderTokenRequest?
            LastRequest { get; private set; }

        public Task<string>
            GetAccessTokenAsync(
                ComplianceDefenderTokenRequest request,
                CancellationToken cancellationToken = default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            RequestCount++;

            LastRequest =
                request;

            if (
                !string.IsNullOrWhiteSpace(
                    _failureCode))
            {
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status502BadGateway,
                    _failureCode,
                    "Synthetic Defender token acquisition failed.");
            }

            var token =
                Jwt(
                    request.Connection.DirectoryTenantId,
                    request.Connection.TokenResourceRoot
                        .AbsoluteUri
                        .TrimEnd('/'),
                    request.RequiredPermissions);

            /*
             * Keep the synthetic provider honest: the fake token must
             * satisfy the same tenant/audience/expiration/application-
             * role policy used by the production token provider.
             */
            ComplianceDefenderRuntimeRules
                .ValidateAccessToken(
                    token,
                    request.Connection,
                    request.RequiredPermissions);

            return Task.FromResult(
                token);
        }

        private static string Jwt(
            Guid tenantId,
            string audience,
            IReadOnlyCollection<string> roles)
        {
            var header =
                JsonSerializer.Serialize(
                    new
                    {
                        alg =
                            "none",

                        typ =
                            "JWT"
                    });

            var payload =
                JsonSerializer.Serialize(
                    new
                    {
                        tid =
                            tenantId.ToString(
                                "D"),

                        aud =
                            audience,

                        exp =
                            DateTimeOffset.UtcNow
                                .AddHours(
                                    1)
                                .ToUnixTimeSeconds(),

                        roles =
                            roles.ToArray()
                    });

            return
                $"{Base64Url(header)}.{Base64Url(payload)}.";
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
    }

    private sealed class
        SingleHttpClientFactory
        : IHttpClientFactory
    {
        private readonly HttpMessageHandler
            _handler;

        public SingleHttpClientFactory(
            HttpMessageHandler handler)
        {
            _handler =
                handler ??
                throw new ArgumentNullException(
                    nameof(handler));
        }

        public HttpClient CreateClient(
            string name)
        {
            Assert.Equal(
                ComplianceDefenderApiClient
                    .HttpClientName,
                name);

            return new HttpClient(
                _handler,
                disposeHandler:
                    false);
        }
    }

    private sealed class
        SyntheticDefenderHandler
        : HttpMessageHandler
    {
        private readonly HttpStatusCode
            _statusCode;

        public SyntheticDefenderHandler(
            HttpStatusCode statusCode)
        {
            _statusCode =
                statusCode;
        }

        public int RequestCount { get; private set; }

        public Uri? LastRequestUri { get; private set; }

        public string?
            LastAuthorizationScheme { get; private set; }

        public string?
            LastAuthorizationParameter { get; private set; }

        protected override Task<HttpResponseMessage>
            SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            RequestCount++;

            LastRequestUri =
                request.RequestUri;

            LastAuthorizationScheme =
                request.Headers.Authorization
                    ?.Scheme;

            LastAuthorizationParameter =
                request.Headers.Authorization
                    ?.Parameter;

            var response =
                new HttpResponseMessage(
                    _statusCode);

            response.Content =
                new StringContent(
                    _statusCode ==
                        HttpStatusCode.OK
                        ? """{"value":[]}"""
                        : """
                          {
                            "error": {
                              "code": "SyntheticForbidden",
                              "message": "Synthetic Defender authorization failure."
                            }
                          }
                          """,
                    Encoding.UTF8,
                    "application/json");

            return Task.FromResult(
                response);
        }
    }
}