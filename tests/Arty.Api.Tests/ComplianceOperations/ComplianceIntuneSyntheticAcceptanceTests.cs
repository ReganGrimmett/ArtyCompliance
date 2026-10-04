using System.IO.Compression;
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
using Arty.Application.ComplianceOperations;
using Arty.Application.Artimation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;
/*
 * STEP240QE_INTUNE_SYNTHETIC_END_TO_END_ACCEPTANCE
 *
 * Governed package generation -> administrator callback ->
 * explicit independent Microsoft Graph validation -> canonical
 * Artimation publication -> Intune Data Source binding ->
 * managed-device and detected-application collection.
 */

public sealed class
    ComplianceIntuneSyntheticAcceptanceTests
{
    [Fact]
    public async Task
        Package_callback_independent_activation_then_collection_uses_canonical_binding()
    {
        await using var scenario =
            await SyntheticScenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();
        /*
         * STEP240QE_PACKAGE_ACCEPTANCE
         *
         * Generate and inspect the real governed onboarding package
         * before simulating the administrator callback.
         */
        var package =
            new ComplianceIntuneOnboardingPackageService()
                .Build(
                    issue);

        Assert.NotEmpty(
            package.Content);

        Assert.Equal(
            issue.Enrollment.EnrollmentId,
            package.EnrollmentId);

        Assert.Equal(
            issue.Enrollment.ExpiresAtUtc,
            package.ExpiresAtUtc);

        Assert.StartsWith(
            "Arty_Intune_Onboarding_",
            package.FileName);

        Assert.EndsWith(
            ".zip",
            package.FileName);

        Assert.Matches(
            "^[0-9a-fA-F]{64}$",
            package.Sha256);

        using (
            var packageStream =
                new MemoryStream(
                    package.Content,
                    writable:
                        false))
        using (
            var archive =
                new ZipArchive(
                    packageStream,
                    ZipArchiveMode.Read))
        {
            Assert.Equal(
                new[]
                {
                    "Connect-ArtyIntune.ps1",
                    "README.txt",
                    "arty-intune-enrollment.json"
                },
                archive.Entries
                    .Select(
                        value =>
                            value.FullName)
                    .OrderBy(
                        value =>
                            value,
                        StringComparer.Ordinal)
                    .ToArray());

            var packageText =
                string.Join(
                    "\n",
                    archive.Entries
                        .Select(
                            entry =>
                            {
                                using var reader =
                                    new StreamReader(
                                        entry.Open(),
                                        Encoding.UTF8);

                                return reader.ReadToEnd();
                            }));

            Assert.DoesNotContain(
                SyntheticScenario
                    .SyntheticSecretValue,
                packageText,
                StringComparison.Ordinal);

            Assert.DoesNotContain(
                SyntheticScenario
                    .SourceCredentialReference,
                packageText,
                StringComparison.Ordinal);
        }

        Assert.Equal(
            ComplianceIntuneConnectionEnrollmentStatuses
                .Pending,
            issue.Enrollment.Status);

        await scenario.AssertNoIntuneBindingAsync();

        var submitted =
            await scenario.SubmitAsync(
                issue);

        /*
         * The administrator callback is deliberately only a claim.
         * No Intune token/API operation or canonical connection
         * publication is permitted during callback completion.
         */
        Assert.Equal(
            ComplianceIntuneConnectionEnrollmentStatuses
                .Submitted,
            submitted.Status);

        Assert.True(
            submitted.IsCurrent);

        Assert.Null(
            submitted.IntuneConnectionId);

        Assert.Null(
            submitted.IntuneConnectionVersionId);

        Assert.Equal(
            0,
            scenario.TokenProvider.RequestCount);

        Assert.Equal(
            0,
            scenario.Handler.RequestCount);

        await scenario.AssertNoIntuneBindingAsync();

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
            ComplianceIntuneConnectionEnrollmentStatuses
                .Activated,
            activated.Status);

        Assert.False(
            activated.IsCurrent);

        Assert.True(
            activated.IntuneConnectionId.HasValue);

        Assert.True(
            activated.IntuneConnectionVersionId.HasValue);

        Assert.Equal(
            1,
            scenario.TokenProvider.RequestCount);

        Assert.Equal(
            1,
            scenario.Handler.RequestCount);

        Assert.Equal(
            new Uri(
                "https://graph.microsoft.com/v1.0/deviceManagement/managedDevices?$top=1&$select=id"),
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
         * credential reference. It does not create a Intune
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
            ComplianceIntuneConnectionEnrollmentRules.RequiredManagedDevicesPermission,
            Assert.Single(
                tokenRequest.RequiredPermissions));

        scenario.TenantDb.ChangeTracker.Clear();

        var intuneConnection =
            await scenario.TenantDb
                .ArtimationConnections
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            activated
                                .IntuneConnectionId
                                .Value);

        Assert.Equal(
            scenario.TargetOrganizationId,
            intuneConnection.TargetOrganizationId);

        Assert.Equal(
            "compliance.intune.graph",
            intuneConnection.Key);

        Assert.Equal(
            ComplianceMicrosoftRuntimeRules.MicrosoftGraphServiceType,
            intuneConnection.ServiceType);

        Assert.Equal(
            "Active",
            intuneConnection.Status);

        Assert.Equal(
            1,
            intuneConnection
                .CurrentPublishedVersionNumber);

        var intuneVersion =
            await scenario.TenantDb
                .ArtimationConnectionVersions
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            activated
                                .IntuneConnectionVersionId
                                .Value &&
                        value.ArtimationConnectionId ==
                            intuneConnection.Id);

        Assert.Equal(
            1,
            intuneVersion.VersionNumber);

        Assert.Equal(
            "Commercial",
            intuneVersion.CloudEnvironment);

        Assert.Equal(
            "ApplicationOAuth",
            intuneVersion.AuthenticationMode);

        Assert.Equal(
            SyntheticScenario
                .SourceCredentialReference,
            intuneVersion.CredentialReference);

        Assert.Equal(
            ComplianceIntuneConnectionEnrollmentRules.RequiredManagedDevicesPermission,
            Assert.Single(
                JsonSerializer.Deserialize<string[]>(
                    intuneVersion.ApprovedScopesJson)
                ??
                Array.Empty<string>()));

        Assert.DoesNotContain(
            SyntheticScenario
                .SyntheticSecretValue,
            intuneVersion.MetadataJson,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            SyntheticScenario
                .SyntheticSecretValue,
            intuneVersion.CredentialReference,
            StringComparison.Ordinal);

        var resolved =
            await new
                ComplianceMicrosoftConnectionTenantService()
                .ResolveAsync(
                    scenario.TenantDb,
                    scenario.TargetOrganizationId,
                    intuneConnection.Id,
                    intuneVersion.Id);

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

        var intuneRule =
            Assert.Single(
                dataSources.Sources,
                value =>
                    string.Equals(
                        value.SourceKey,
                        ComplianceOperationsSourceKeys
                            .Intune,
                        StringComparison.Ordinal));

        Assert.Equal(
            intuneConnection.Id,
            intuneRule.ConnectionId);

        Assert.Equal(
            intuneVersion.Id,
            intuneRule.ConnectionVersionId);

        /*
         * STEP240QE_CANONICAL_INVENTORY_ASSERTIONS
         *
         * Activation is not sufficient until the exact bound connection
         * successfully executes both Intune collectors and persists the
         * resulting device/software inventory.
         */
        var collection =
            await scenario.CollectAsync();

        Assert.Equal(
            ComplianceOperationsSyncRunStatuses
                .Succeeded,
            collection.Devices.Status);

        Assert.Equal(
            ComplianceOperationsSyncRunStatuses
                .Succeeded,
            collection.Software.Status);

        Assert.Equal(
            ComplianceOperationsSyncScopes
                .Devices,
            collection.Devices.ScopeKey);

        Assert.Equal(
            ComplianceOperationsSyncScopes
                .Software,
            collection.Software.ScopeKey);

        Assert.Equal(
            intuneConnection.Id,
            collection.Devices.ConnectionId);

        Assert.Equal(
            intuneVersion.Id,
            collection.Devices.ConnectionVersionId);

        Assert.Equal(
            intuneConnection.Id,
            collection.Software.ConnectionId);

        Assert.Equal(
            intuneVersion.Id,
            collection.Software.ConnectionVersionId);

        scenario.TenantDb.ChangeTracker.Clear();

        var device =
            Assert.Single(
                await scenario.TenantDb
                    .Set<ComplianceDevice>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                scenario.TargetOrganizationId &&
                            !value.IsDeleted)
                    .ToArrayAsync());

        Assert.Equal(
            "Windows",
            device.OperatingSystem);

        var product =
            Assert.Single(
                await scenario.TenantDb
                    .Set<ComplianceSoftwareProduct>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                scenario.TargetOrganizationId &&
                            !value.IsDeleted)
                    .ToArrayAsync());

        Assert.Equal(
            "Synthetic App",
            product.DisplayName);

        var version =
            Assert.Single(
                await scenario.TenantDb
                    .Set<ComplianceSoftwareVersion>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                scenario.TargetOrganizationId &&
                            !value.IsDeleted)
                    .ToArrayAsync());

        Assert.Equal(
            product.Id,
            version.ComplianceSoftwareProductId);

        Assert.Equal(
            "1.2.3",
            version.DisplayVersion);

        var installation =
            Assert.Single(
                await scenario.TenantDb
                    .Set<ComplianceSoftwareInstallation>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                scenario.TargetOrganizationId &&
                            value.IsCurrent)
                    .ToArrayAsync());

        Assert.Equal(
            device.Id,
            installation.ComplianceDeviceId);

        Assert.Equal(
            product.Id,
            installation.ComplianceSoftwareProductId);

        Assert.Equal(
            version.Id,
            installation.ComplianceSoftwareVersionId);

        Assert.Equal(
            ComplianceOperationsSourceKeys
                .Intune,
            installation.SourceKey);

        Assert.Contains(
            scenario.Handler.RequestUris,
            value =>
                value.AbsoluteUri.Contains(
                    "/v1.0/deviceManagement/managedDevices?$select=",
                    StringComparison.Ordinal));

        Assert.Contains(
            scenario.Handler.RequestUris,
            value =>
                value.AbsoluteUri.Contains(
                    "/v1.0/deviceManagement/detectedApps?$select=",
                    StringComparison.Ordinal));

        Assert.Contains(
            scenario.Handler.RequestUris,
            value =>
                value.AbsoluteUri.Contains(
                    "/v1.0/deviceManagement/detectedApps/app-1/managedDevices?$select=",
                    StringComparison.Ordinal));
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
            "synthetic.intune.token.failure";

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
                ComplianceIntuneConnectionEnrollmentException>(
                    () =>
                        scenario.ActivateAsync(
                            submitted));

        Assert.Equal(
            StatusCodes.Status502BadGateway,
            exception.StatusCode);

        Assert.Equal(
            "compliance.intune.enrollment.validation_failed",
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
                    ComplianceIntuneConnectionEnrollment>()
                .AsNoTracking()
                .SingleAsync();

        Assert.Equal(
            ComplianceIntuneConnectionEnrollmentStatuses
                .Submitted,
            persisted.Status);

        Assert.True(
            persisted.IsCurrent);

        Assert.Null(
            persisted.IntuneConnectionId);

        Assert.Null(
            persisted.IntuneConnectionVersionId);

        await scenario.AssertNoIntuneBindingAsync();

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
        Microsoft_Graph_authorization_failure_keeps_Submitted_state_and_unbound()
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
                ComplianceIntuneConnectionEnrollmentException>(
                    () =>
                        scenario.ActivateAsync(
                            submitted));

        Assert.Equal(
            StatusCodes.Status502BadGateway,
            exception.StatusCode);

        Assert.Equal(
            "compliance.intune.enrollment.validation_failed",
            exception.Code);

        Assert.Equal(
            1,
            scenario.TokenProvider.RequestCount);

        Assert.Equal(
            1,
            scenario.Handler.RequestCount);

        Assert.Equal(
            new Uri(
                "https://graph.microsoft.com/v1.0/deviceManagement/managedDevices?$top=1&$select=id"),
            scenario.Handler.LastRequestUri);

        scenario.TenantDb.ChangeTracker.Clear();

        var persisted =
            await scenario.TenantDb
                .Set<
                    ComplianceIntuneConnectionEnrollment>()
                .AsNoTracking()
                .SingleAsync();

        Assert.Equal(
            ComplianceIntuneConnectionEnrollmentStatuses
                .Submitted,
            persisted.Status);

        Assert.True(
            persisted.IsCurrent);

        Assert.Null(
            persisted.IntuneConnectionId);

        Assert.Null(
            persisted.IntuneConnectionVersionId);

        await scenario.AssertNoIntuneBindingAsync();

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
            "compliance.microsoft.graph.authorization_rejected",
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
                ComplianceIntuneConnectionEnrollmentException>(
                    () =>
                        scenario.ActivateAsync(
                            stale));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "compliance.intune.enrollment.concurrency",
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
                    ComplianceIntuneConnectionEnrollment>()
                .AsNoTracking()
                .SingleAsync();

        Assert.Equal(
            ComplianceIntuneConnectionEnrollmentStatuses
                .Submitted,
            persisted.Status);

        Assert.True(
            persisted.IsCurrent);

        await scenario.AssertNoIntuneBindingAsync();
    }

    private sealed class SyntheticScenario
        : IAsyncDisposable
    {
        public const string SourceCredentialReference =
            "secretref:env:ARTY_STEP240Q_SYNTHETIC_SECRET";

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
            ComplianceIntuneConnectionEnrollmentTenantService
                enrollmentService,
            SyntheticTokenProvider tokenProvider,
            SyntheticIntuneHandler handler,
            ComplianceIntuneConnectionActivationTenantService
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
            ComplianceIntuneConnectionEnrollmentTenantService
            EnrollmentService { get; }

        public SyntheticTokenProvider
            TokenProvider { get; }

        public SyntheticIntuneHandler
            Handler { get; }

        public
            ComplianceIntuneConnectionActivationTenantService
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

            sourceConnectionVersion.Fingerprint = ArtimationFingerprint.ComputeConnection(
                sourceConnection.ServiceType,
                ArtimationGovernanceRules.NormalizeConnectionDraft(sourceConnection.ServiceType,
                    new ArtimationConnectionVersionDraft(sourceConnectionVersion.CloudEnvironment,
                        sourceConnectionVersion.AuthenticationMode, sourceConnectionVersion.CredentialReference,
                        ArtimationGovernanceRules.DeserializeStringArray(sourceConnectionVersion.ApprovedHostsJson),
                        ArtimationGovernanceRules.DeserializeStringArray(sourceConnectionVersion.ApprovedScopesJson),
                        ArtimationGovernanceRules.DeserializeStringArray(sourceConnectionVersion.ApprovedFileRootsJson),
                        ArtimationGovernanceRules.DeserializeStringArray(sourceConnectionVersion.ApprovedRegistryRootsJson),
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
                        "Step 240Q synthetic Intune acceptance.",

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
                    ComplianceIntuneConnectionEnrollmentTenantService(
                        controlDb,
                        new FixedInstanceIdentity(
                            instanceId),
                        enrollmentSecurity);

            var tokenProvider =
                new SyntheticTokenProvider(
                    tokenFailureCode);

            var handler =
                new SyntheticIntuneHandler(
                    apiStatusCode);

            var apiClient =
                new ComplianceMicrosoftGraphClient(
                    new SingleHttpClientFactory(
                        handler),
                    tokenProvider);

            var activationService =
                new
                    ComplianceIntuneConnectionActivationTenantService(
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
            ComplianceIntuneConnectionEnrollmentIssue>
            IssueAsync()
        {
            return EnrollmentService.IssueAsync(
                TenantDb,
                new
                    IssueComplianceIntuneConnectionEnrollmentCommand(
                        TargetOrganizationId,
                        SourceId,
                        ActorUserId,
                        TargetOrganizationId,
                        "DirectMember",
                        null,
                        null));
        }

        public Task<
            ComplianceIntuneConnectionEnrollmentState>
            SubmitAsync(
                ComplianceIntuneConnectionEnrollmentIssue
                    issue)
        {
            return EnrollmentService.CompleteAsync(
                TenantDb,
                new
                    CompleteComplianceIntuneConnectionEnrollmentCommand(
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
                            ComplianceIntuneConnectionEnrollmentRules
                                .RequiredManagedDevicesPermission
                        }));
        }

        public Task<
            ComplianceIntuneConnectionEnrollmentState>
            ActivateAsync(
                ComplianceIntuneConnectionEnrollmentState
                    state)
        {
            return ActivationService.ActivateAsync(
                TenantDb,
                new
                    ActivateComplianceIntuneConnectionEnrollmentCommand(
                        TargetOrganizationId,
                        state.EnrollmentId,
                        state.ConcurrencyToken,
                        ActorUserId,
                        TargetOrganizationId,
                        "DirectMember",
                        null,
                        null));
        }

        /*
         * STEP240QE_ACTIVATED_COLLECTION
         *
         * Execute the production Intune coordinator with the exact
         * connection/version published and bound during activation.
         */
        public Task<ComplianceIntuneInventorySyncResult>
            CollectAsync()
        {
            var graph =
                new ComplianceMicrosoftGraphClient(
                    new SingleHttpClientFactory(
                        Handler),
                    TokenProvider);

            var coordinator =
                new ComplianceIntuneInventorySyncCoordinatorTenantService(
                    new ComplianceMicrosoftInventoryOrchestratorTenantService(
                        new ComplianceMicrosoftConnectionTenantService()),
                    new ComplianceIntuneDevicesCollector(
                        graph),
                    new ComplianceIntuneSoftwareCollector(
                        graph));

            return coordinator.ExecuteAsync(
                TenantDb,
                new ComplianceIntuneInventorySyncCommand(
                    TargetOrganizationId,
                    ComplianceOperationsSyncModes.Full,
                    "step240qe-" +
                        Guid.NewGuid()
                            .ToString(
                                "N"),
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
            AssertNoIntuneBindingAsync()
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
                                value.Key ==
                                    "compliance.intune.graph"
                            )));

            var dataSources =
                await GetDataSourcesAsync();

            var intune =
                Assert.Single(
                    dataSources.Sources,
                    value =>
                        string.Equals(
                            value.SourceKey,
                            ComplianceOperationsSourceKeys
                                .Intune,
                            StringComparison.Ordinal));

            Assert.Null(
                intune.ConnectionId);

            Assert.Null(
                intune.ConnectionVersionId);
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
                        "step240pe-intune-tenant-" +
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
                        "step240pe-intune-control-" +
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
        : IComplianceIntuneConnectionEnrollmentSecurity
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
        : IComplianceMicrosoftAccessTokenProvider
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

        public ComplianceMicrosoftTokenRequest?
            LastRequest { get; private set; }

        public Task<string> GetAccessTokenAsync(
            ComplianceMicrosoftTokenRequest request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            ArgumentNullException.ThrowIfNull(
                request);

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
                    "Synthetic Microsoft Graph token acquisition failed.");
            }

            return Task.FromResult(
                "synthetic-intune-access-token");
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
                ComplianceMicrosoftGraphClient
                    .HttpClientName,
                name);

            return new HttpClient(
                _handler,
                disposeHandler:
                    false);
        }
    }

    private sealed class
        SyntheticIntuneHandler
        : HttpMessageHandler
    {
        private const string DeviceId =
            "11111111-1111-4111-8111-111111111111";

        private const string EntraDeviceId =
            "22222222-2222-4222-8222-222222222222";

        private readonly HttpStatusCode
            _statusCode;

        private readonly List<Uri>
            _requestUris =
                new();

        public SyntheticIntuneHandler(
            HttpStatusCode statusCode)
        {
            _statusCode =
                statusCode;
        }

        public int RequestCount { get; private set; }

        public IReadOnlyList<Uri> RequestUris =>
            _requestUris;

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

            var uri =
                request.RequestUri ??
                throw new InvalidOperationException(
                    "Synthetic Microsoft Graph request URI is required.");

            RequestCount++;

            LastRequestUri =
                uri;

            _requestUris.Add(
                uri);

            LastAuthorizationScheme =
                request.Headers.Authorization
                    ?.Scheme;

            LastAuthorizationParameter =
                request.Headers.Authorization
                    ?.Parameter;

            if (
                _statusCode !=
                    HttpStatusCode.OK)
            {
                return Task.FromResult(
                    JsonResponse(
                        _statusCode,
                        """
                        {
                          "error": {
                            "code": "SyntheticForbidden",
                            "message": "Synthetic Microsoft Graph authorization failure."
                          }
                        }
                        """));
            }

            var absolute =
                uri.AbsoluteUri;

            if (
                absolute.Contains(
                    "/v1.0/deviceManagement/managedDevices?$top=1&$select=id",
                    StringComparison.Ordinal))
            {
                return Task.FromResult(
                    JsonResponse(
                        HttpStatusCode.OK,
                        """
                        {
                          "value": []
                        }
                        """));
            }

            /*             * STEP240QE_DEVICE_DETAIL_ROUTE             *             * The production Intune device collector performs a second,             * single-object Graph request for hardware/detail enrichment             * after the managedDevices collection page is enumerated.             */            if (                absolute.Contains(                    "/v1.0/deviceManagement/managedDevices/" +                        DeviceId,                    StringComparison.Ordinal))            {                return Task.FromResult(                    JsonResponse(                        HttpStatusCode.OK,                        $$"""                        {                          "id": "{{DeviceId}}",                          "deviceName": "LAPTOP-01",                          "managedDeviceName": "Managed Laptop",                          "operatingSystem": "Windows",                          "osVersion": "11.0.26100",                          "manufacturer": "Contoso",                          "model": "SecureBook",                          "serialNumber": "SERIAL-001",                          "azureADDeviceId": "{{EntraDeviceId}}",                          "isEncrypted": true,                          "complianceState": "compliant",                          "lastSyncDateTime": "2026-09-27T02:00:00Z",                          "userPrincipalName": "synthetic.user@example.test",                          "userDisplayName": "Synthetic User",                          "emailAddress": "synthetic.user@example.test",                          "managedDeviceOwnerType": "company",                          "managementAgent": "mdm",                          "managementState": "managed",                          "deviceEnrollmentType": "userEnrollment",                          "deviceRegistrationState": "registered",                          "wiFiMacAddress": "00-11-22-33-44-55",                          "ethernetMacAddress": "00-11-22-33-44-66",                          "totalStorageSpaceInBytes": 512000000000,                          "freeStorageSpaceInBytes": 256000000000,                          "physicalMemoryInBytes": 17179869184,                          "hardwareInformation": {                            "serialNumber": "SERIAL-001",                            "manufacturer": "Contoso",                            "model": "SecureBook",                            "totalStorageSpace": 512000000000,                            "freeStorageSpace": 256000000000                          }                        }                        """));            }            if (
                absolute.Contains(
                    "/v1.0/deviceManagement/managedDevices?$select=",
                    StringComparison.Ordinal))
            {
                return Task.FromResult(
                    JsonResponse(
                        HttpStatusCode.OK,
                        $$"""
                        {
                          "value": [
                            {
                              "id": "{{DeviceId}}",
                              "deviceName": "LAPTOP-01",
                              "managedDeviceName": "Managed Laptop",
                              "operatingSystem": "Windows",
                              "osVersion": "11.0.26100",
                              "manufacturer": "Contoso",
                              "model": "SecureBook",
                              "serialNumber": "SERIAL-001",
                              "azureADDeviceId": "{{EntraDeviceId}}",
                              "isEncrypted": true,
                              "complianceState": "compliant",
                              "lastSyncDateTime": "2026-09-27T02:00:00Z"
                            }
                          ]
                        }
                        """));
            }

            if (
                absolute.Contains(
                    "/v1.0/deviceManagement/detectedApps?$select=",
                    StringComparison.Ordinal))
            {
                return Task.FromResult(
                    JsonResponse(
                        HttpStatusCode.OK,
                        """
                        {
                          "value": [
                            {
                              "id": "app-1",
                              "displayName": "Synthetic App",
                              "version": "1.2.3",
                              "publisher": "Synthetic Publisher",
                              "platform": "windows",
                              "deviceCount": 1
                            }
                          ]
                        }
                        """));
            }

            if (
                absolute.Contains(
                    "/v1.0/deviceManagement/detectedApps/app-1/managedDevices?$select=",
                    StringComparison.Ordinal))
            {
                return Task.FromResult(
                    JsonResponse(
                        HttpStatusCode.OK,
                        $$"""
                        {
                          "value": [
                            {
                              "id": "{{DeviceId}}",
                              "azureADDeviceId": "{{EntraDeviceId}}",
                              "serialNumber": "SERIAL-001"
                            }
                          ]
                        }
                        """));
            }

            return Task.FromResult(
                JsonResponse(
                    HttpStatusCode.BadRequest,
                    """
                    {
                      "error": {
                        "code": "UnknownSyntheticGraphRoute",
                        "message": "Unexpected synthetic Microsoft Graph route."
                      }
                    }
                    """));
        }

        private static HttpResponseMessage JsonResponse(
            HttpStatusCode statusCode,
            string json)
        {
            return new HttpResponseMessage(
                statusCode)
            {
                Content =
                    new StringContent(
                        json,
                        Encoding.UTF8,
                        "application/json")
            };
        }
    }
}