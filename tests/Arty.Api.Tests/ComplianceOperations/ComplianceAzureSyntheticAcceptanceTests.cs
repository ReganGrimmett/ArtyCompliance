using System.IO.Compression;
using System.Net;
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

/*
 * STEP240RD2_AZURE_SYNTHETIC_LIFECYCLE_ACCEPTANCE
 *
 * Real lifecycle under synthetic Microsoft/Azure boundaries:
 *
 * package issuance
 * -> signed administrator callback
 * -> Submitted only
 * -> independent ARM ApplicationOAuth token proof
 * -> runtime service-principal identity binding
 * -> subscription resource read
 * -> direct Reader role-assignment proof
 * -> canonical compliance.azure.arm publication
 * -> canonical Azure Data Source binding.
 */
public sealed class
    ComplianceAzureSyntheticAcceptanceTests
{
    [Fact]
    public async Task
        Package_callback_independent_ARM_proof_activates_canonical_binding()
    {
        await using var scenario =
            await SyntheticScenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        Assert.Equal(
            ComplianceAzureConnectionEnrollmentStatuses
                .Pending,
            issue.Enrollment.Status);

        /*
         * Exercise the real governed ZIP generator before callback.
         */
        var package =
            new ComplianceAzureOnboardingPackageService()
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
            "Arty_Azure_Onboarding_",
            package.FileName);

        Assert.EndsWith(
            ".zip",
            package.FileName);

        using (
            var stream =
                new MemoryStream(
                    package.Content,
                    writable:
                        false))
        using (
            var archive =
                new ZipArchive(
                    stream,
                    ZipArchiveMode.Read))
        {
            Assert.Equal(
                new[]
                {
                    "Connect-ArtyAzure.ps1",
                    "README.txt",
                    "arty-azure-enrollment.json"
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

        await scenario.AssertNoAzureBindingAsync();

        var submitted =
            await scenario.SubmitAsync(
                issue);

        /*
         * Administrator callback is evidence only.
         * It may not acquire tokens or activate the connection.
         */
        Assert.Equal(
            ComplianceAzureConnectionEnrollmentStatuses
                .Submitted,
            submitted.Status);

        Assert.True(
            submitted.IsCurrent);

        Assert.Equal(
            scenario.RuntimeServicePrincipalId,
            submitted.ObservedServicePrincipalId);

        Assert.Equal(
            Guid.Parse(
                ComplianceAzureConnectionEnrollmentRules
                    .ReaderRoleDefinitionId),
            submitted.ObservedReaderRoleDefinitionId);

        Assert.Equal(
            new[]
            {
                scenario.SubscriptionId
            },
            submitted.SelectedSubscriptionIds);

        Assert.Null(
            submitted.AzureConnectionId);

        Assert.Null(
            submitted.AzureConnectionVersionId);

        Assert.Equal(
            0,
            scenario.TokenProvider.RequestCount);

        Assert.Equal(
            0,
            scenario.Handler.RequestCount);

        await scenario.AssertNoAzureBindingAsync();

        var activated =
            await scenario.ActivateAsync(
                submitted);

        Assert.Equal(
            ComplianceAzureConnectionEnrollmentStatuses
                .Activated,
            activated.Status);

        Assert.False(
            activated.IsCurrent);

        Assert.True(
            activated.AzureConnectionId.HasValue);

        Assert.True(
            activated.AzureConnectionVersionId.HasValue);

        /*
         * One explicit identity-binding token request plus ARM
         * resource/role requests. Do not couple this test to a future
         * safe token-cache optimization; require at least the initial
         * independent proof.
         */
        Assert.True(
            scenario.TokenProvider.RequestCount >=
                1);

        Assert.Equal(
            2,
            scenario.Handler.RequestCount);

        Assert.Contains(
            scenario.Handler.RequestUris,
            value =>
                value.AbsolutePath.Contains(
                    $"/subscriptions/{scenario.SubscriptionId:D}/resources",
                    StringComparison.Ordinal));

        Assert.Contains(
            scenario.Handler.RequestUris,
            value =>
                value.AbsolutePath.Contains(
                    "/providers/Microsoft.Authorization/roleAssignments",
                    StringComparison.Ordinal));

        Assert.All(
            scenario.Handler.AuthorizationSchemes,
            value =>
                Assert.Equal(
                    "Bearer",
                    value));

        var firstTokenRequest =
            scenario.TokenProvider
                .Requests[0];

        Assert.Equal(
            scenario.TargetOrganizationId,
            firstTokenRequest.Connection
                .TargetOrganizationId);

        Assert.Equal(
            scenario.SourceConnectionId,
            firstTokenRequest.Connection
                .ConnectionId);

        Assert.Equal(
            scenario.SourceConnectionVersionId,
            firstTokenRequest.Connection
                .ConnectionVersionId);

        Assert.Equal(
            SyntheticScenario
                .SourceCredentialReference,
            firstTokenRequest.Connection
                .CredentialReference);

        Assert.Equal(
            2,
            firstTokenRequest.RequiredActions.Count);

        Assert.Contains(
            ComplianceAzureRuntimeRules
                .ResourceReadAction,
            firstTokenRequest.RequiredActions);

        Assert.Contains(
            ComplianceAzureRuntimeRules
                .RoleAssignmentsReadAction,
            firstTokenRequest.RequiredActions);

        scenario.TenantDb.ChangeTracker.Clear();

        var azureConnection =
            await scenario.TenantDb
                .ArtimationConnections
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            activated
                                .AzureConnectionId
                                .Value);

        Assert.Equal(
            scenario.TargetOrganizationId,
            azureConnection.TargetOrganizationId);

        Assert.Equal(
            ComplianceAzureConnectionEnrollmentRules
                .ConnectionKey,
            azureConnection.Key);

        Assert.Equal(
            ComplianceAzureRuntimeRules
                .ServiceType,
            azureConnection.ServiceType);

        Assert.Equal(
            "Active",
            azureConnection.Status);

        var azureVersion =
            await scenario.TenantDb
                .ArtimationConnectionVersions
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            activated
                                .AzureConnectionVersionId
                                .Value &&
                        value.ArtimationConnectionId ==
                            azureConnection.Id);

        Assert.Equal(
            "Commercial",
            azureVersion.CloudEnvironment);

        Assert.Equal(
            "ApplicationOAuth",
            azureVersion.AuthenticationMode);

        Assert.Equal(
            SyntheticScenario
                .SourceCredentialReference,
            azureVersion.CredentialReference);

        var approvedActions =
            JsonSerializer.Deserialize<string[]>(
                azureVersion.ApprovedScopesJson)
            ??
            Array.Empty<string>();

        Assert.Equal(
            2,
            approvedActions.Length);

        Assert.Contains(
            ComplianceAzureRuntimeRules
                .ResourceReadAction,
            approvedActions);

        Assert.Contains(
            ComplianceAzureRuntimeRules
                .RoleAssignmentsReadAction,
            approvedActions);

        Assert.DoesNotContain(
            SyntheticScenario
                .SyntheticSecretValue,
            azureVersion.MetadataJson,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            SyntheticScenario
                .SyntheticSecretValue,
            azureVersion.CredentialReference,
            StringComparison.Ordinal);

        var resolved =
            await new
                ComplianceAzureConnectionTenantService()
                .ResolveAsync(
                    scenario.TenantDb,
                    scenario.TargetOrganizationId,
                    azureConnection.Id,
                    azureVersion.Id);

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

        Assert.Equal(
            new[]
            {
                scenario.SubscriptionId
            },
            resolved.SubscriptionIds);

        var dataSources =
            await scenario.GetDataSourcesAsync();

        var azureRule =
            Assert.Single(
                dataSources.Sources.Where(
                    value =>
                        string.Equals(
                            value.SourceKey,
                            ComplianceOperationsSourceKeys
                                .Azure,
                            StringComparison.Ordinal)));

        Assert.Equal(
            azureConnection.Id,
            azureRule.ConnectionId);

        Assert.Equal(
            azureVersion.Id,
            azureRule.ConnectionVersionId);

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
            "synthetic.azure.token.failure";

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
                ComplianceAzureConnectionEnrollmentException>(
                    () =>
                        scenario.ActivateAsync(
                            submitted));

        Assert.Equal(
            StatusCodes.Status502BadGateway,
            exception.StatusCode);

        Assert.Equal(
            "compliance.azure.enrollment.validation_failed",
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
                    ComplianceAzureConnectionEnrollment>()
                .AsNoTracking()
                .SingleAsync();

        Assert.Equal(
            ComplianceAzureConnectionEnrollmentStatuses
                .Submitted,
            persisted.Status);

        Assert.True(
            persisted.IsCurrent);

        Assert.Null(
            persisted.AzureConnectionId);

        Assert.Null(
            persisted.AzureConnectionVersionId);

        await scenario.AssertNoAzureBindingAsync();

        var audit =
            await scenario.AuditEventTypesAsync();

        Assert.Contains(
            "artimation.connection.enrollment.validation_failed",
            audit);

        Assert.DoesNotContain(
            "artimation.connection.enrollment.validated",
            audit);

        Assert.DoesNotContain(
            "artimation.connection.enrollment.activated",
            audit);
    }

    [Fact]
    public async Task
        ARM_authorization_failure_keeps_Submitted_state_and_unbound()
    {
        await using var scenario =
            await SyntheticScenario.CreateAsync(
                armStatusCode:
                    HttpStatusCode.Forbidden);

        var issue =
            await scenario.IssueAsync();

        var submitted =
            await scenario.SubmitAsync(
                issue);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceAzureConnectionEnrollmentException>(
                    () =>
                        scenario.ActivateAsync(
                            submitted));

        Assert.Equal(
            StatusCodes.Status502BadGateway,
            exception.StatusCode);

        Assert.Equal(
            "compliance.azure.enrollment.validation_failed",
            exception.Code);

        Assert.True(
            scenario.TokenProvider.RequestCount >=
                1);

        Assert.Equal(
            1,
            scenario.Handler.RequestCount);

        scenario.TenantDb.ChangeTracker.Clear();

        var persisted =
            await scenario.TenantDb
                .Set<
                    ComplianceAzureConnectionEnrollment>()
                .AsNoTracking()
                .SingleAsync();

        Assert.Equal(
            ComplianceAzureConnectionEnrollmentStatuses
                .Submitted,
            persisted.Status);

        Assert.True(
            persisted.IsCurrent);

        Assert.Null(
            persisted.AzureConnectionId);

        Assert.Null(
            persisted.AzureConnectionVersionId);

        await scenario.AssertNoAzureBindingAsync();

        var audit =
            await scenario.AuditEventTypesAsync();

        Assert.Contains(
            "artimation.connection.enrollment.validation_failed",
            audit);

        Assert.DoesNotContain(
            "artimation.connection.enrollment.validated",
            audit);

        Assert.DoesNotContain(
            "artimation.connection.enrollment.activated",
            audit);
    }

    [Fact]
    public async Task
        Stale_activation_concurrency_fails_before_token_or_ARM_execution()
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
                ComplianceAzureConnectionEnrollmentException>(
                    () =>
                        scenario.ActivateAsync(
                            stale));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "compliance.azure.enrollment.concurrency",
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
                    ComplianceAzureConnectionEnrollment>()
                .AsNoTracking()
                .SingleAsync();

        Assert.Equal(
            ComplianceAzureConnectionEnrollmentStatuses
                .Submitted,
            persisted.Status);

        Assert.True(
            persisted.IsCurrent);

        await scenario.AssertNoAzureBindingAsync();
    }

    private sealed class SyntheticScenario
        : IAsyncDisposable
    {
        public const string SourceCredentialReference =
            "secretref:env:ARTY_STEP240R_SYNTHETIC_SECRET";

        public const string SyntheticSecretValue =
            "synthetic-azure-secret-must-never-persist";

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
            Guid subscriptionId,
            Guid sourceId,
            Guid sourceConnectionId,
            Guid sourceConnectionVersionId,
            ComplianceAzureConnectionEnrollmentTenantService
                enrollmentService,
            SyntheticAzureTokenProvider tokenProvider,
            SyntheticAzureHandler handler,
            ComplianceAzureConnectionActivationTenantService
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

            SubscriptionId =
                subscriptionId;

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

        /*
         * Source/provenance Enterprise Application service principal.
         */
        public Guid ServicePrincipalId { get; }

        /*
         * Actual credential-bearing ApplicationOAuth runtime SP.
         * Deliberately distinct from provenance.
         */
        public Guid RuntimeServicePrincipalId { get; }

        public Guid SubscriptionId { get; }

        public Guid SourceId { get; }

        public Guid SourceConnectionId { get; }

        public Guid SourceConnectionVersionId { get; }

        public
            ComplianceAzureConnectionEnrollmentTenantService
            EnrollmentService { get; }

        public SyntheticAzureTokenProvider
            TokenProvider { get; }

        public SyntheticAzureHandler
            Handler { get; }

        public
            ComplianceAzureConnectionActivationTenantService
            ActivationService { get; }

        public static async Task<SyntheticScenario>
            CreateAsync(
                HttpStatusCode armStatusCode =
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

            var subscriptionId =
                Guid.NewGuid();

            Assert.NotEqual(
                servicePrincipalId,
                runtimeServicePrincipalId);

            var sourceId =
                Guid.NewGuid();

            /*
             * Canonical existing Microsoft ApplicationOAuth credential
             * authority. Azure onboarding must reuse this opaque secretref.
             */
            var sourceConnection =
                new ArtimationConnection
                {
                    Id =
                        Guid.NewGuid(),

                    TargetOrganizationId =
                        target,

                    Key =
                        "step240rd.synthetic.graph",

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
                        JsonSerializer.Serialize(
                            new[]
                            {
                                "graph.microsoft.com",
                                "login.microsoftonline.com"
                            }),
                    ApprovedScopesJson =
                        "[]",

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

            var sourceDraft =
                ArtimationGovernanceRules.NormalizeConnectionDraft(
                    sourceConnection.ServiceType,
                    new ArtimationConnectionVersionDraft(
                        sourceConnectionVersion.CloudEnvironment,
                        sourceConnectionVersion.AuthenticationMode,
                        sourceConnectionVersion.CredentialReference,
                        ArtimationGovernanceRules.DeserializeStringArray(sourceConnectionVersion.ApprovedHostsJson),
                        ArtimationGovernanceRules.DeserializeStringArray(sourceConnectionVersion.ApprovedScopesJson),
                        ArtimationGovernanceRules.DeserializeStringArray(sourceConnectionVersion.ApprovedFileRootsJson),
                        ArtimationGovernanceRules.DeserializeStringArray(sourceConnectionVersion.ApprovedRegistryRootsJson),
                        sourceConnectionVersion.MetadataJson));
            sourceConnectionVersion.Fingerprint =
                ArtimationFingerprint.ComputeConnection(sourceConnection.ServiceType, sourceDraft);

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
                        "Step 240R synthetic Azure acceptance.",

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
                    ComplianceAzureConnectionEnrollmentTenantService(
                        controlDb,
                        new FixedInstanceIdentity(
                            instanceId),
                        enrollmentSecurity);

            var tokenProvider =
                new SyntheticAzureTokenProvider(
                    tokenFailureCode,
                    runtimeServicePrincipalId);

            var handler =
                new SyntheticAzureHandler(
                    armStatusCode,
                    subscriptionId,
                    runtimeServicePrincipalId);

            var arm =
                new ComplianceAzureResourceManagerClient(
                    new SingleHttpClientFactory(
                        handler),
                    tokenProvider);

            var activationService =
                new
                    ComplianceAzureConnectionActivationTenantService(
                        tokenProvider,
                        arm);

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
                subscriptionId,
                sourceId,
                sourceConnection.Id,
                sourceConnectionVersion.Id,
                enrollmentService,
                tokenProvider,
                handler,
                activationService);
        }

        public Task<
            ComplianceAzureConnectionEnrollmentIssue>
            IssueAsync()
        {
            return EnrollmentService.IssueAsync(
                TenantDb,
                new
                    IssueComplianceAzureConnectionEnrollmentCommand(
                        TargetOrganizationId,
                        SourceId,
                        ActorUserId,
                        TargetOrganizationId,
                        "DirectMember",
                        null,
                        null));
        }

        public Task<
            ComplianceAzureConnectionEnrollmentState>
            SubmitAsync(
                ComplianceAzureConnectionEnrollmentIssue
                    issue)
        {
            return EnrollmentService.CompleteAsync(
                TenantDb,
                new
                    CompleteComplianceAzureConnectionEnrollmentCommand(
                        TargetOrganizationId,
                        issue.Enrollment.EnrollmentId,
                        issue.EnrollmentToken,
                        InstanceId,
                        DirectoryTenantId,
                        ClientId,
                        EnterpriseApplicationId,
                        RuntimeServicePrincipalId,
                        Guid.Parse(
                            ComplianceAzureConnectionEnrollmentRules
                                .ReaderRoleDefinitionId),
                        issue.Enrollment.CloudEnvironment,
                        issue.Enrollment.PackageFingerprint,
                        issue.Enrollment.ExpiresAtUtc,
                        new[]
                        {
                            SubscriptionId
                        },
                        ComplianceAzureConnectionEnrollmentRules
                            .RequiredActions
                            .ToArray()));
        }

        public Task<
            ComplianceAzureConnectionEnrollmentState>
            ActivateAsync(
                ComplianceAzureConnectionEnrollmentState
                    state)
        {
            return ActivationService.ActivateAsync(
                TenantDb,
                new
                    ActivateComplianceAzureConnectionEnrollmentCommand(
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
            AssertNoAzureBindingAsync()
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
                            value.Key ==
                                ComplianceAzureConnectionEnrollmentRules
                                    .ConnectionKey));

            var dataSources =
                await GetDataSourcesAsync();

            var azure =
                Assert.Single(
                    dataSources.Sources.Where(
                        value =>
                            string.Equals(
                                value.SourceKey,
                                ComplianceOperationsSourceKeys
                                    .Azure,
                                StringComparison.Ordinal)));

            Assert.Null(
                azure.ConnectionId);

            Assert.Null(
                azure.ConnectionVersionId);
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
                        "step240rd-azure-tenant-" +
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
                        "step240rd-azure-control-" +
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
        : IComplianceAzureConnectionEnrollmentSecurity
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
        SyntheticAzureTokenProvider
        : IComplianceAzureAccessTokenProvider
    {
        private readonly string?
            _failureCode;

        private readonly Guid
            _runtimeServicePrincipalId;

        private readonly List<
            ComplianceAzureTokenRequest>
            _requests =
                new();

        public SyntheticAzureTokenProvider(
            string? failureCode,
            Guid runtimeServicePrincipalId)
        {
            _failureCode =
                failureCode;

            _runtimeServicePrincipalId =
                runtimeServicePrincipalId;
        }

        public int RequestCount =>
            _requests.Count;

        public IReadOnlyList<
            ComplianceAzureTokenRequest>
            Requests =>
                _requests;

        public Task<string>
            GetAccessTokenAsync(
                ComplianceAzureTokenRequest request,
                CancellationToken cancellationToken = default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            ArgumentNullException.ThrowIfNull(
                request);

            _requests.Add(
                request);

            if (
                !string.IsNullOrWhiteSpace(
                    _failureCode))
            {
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status502BadGateway,
                    _failureCode,
                    "Synthetic Azure Resource Manager token acquisition failed.");
            }

            var token =
                Jwt(
                    request.Connection.DirectoryTenantId,
                    request.Connection.TokenResourceRoot
                        .AbsoluteUri
                        .TrimEnd('/'),
                    request.Connection.ClientId,
                    _runtimeServicePrincipalId);

            /*
             * Production validation enforces tenant, audience,
             * expiration, and approved ARM action boundaries.
             */
            ComplianceAzureRuntimeRules
                .ValidateAccessToken(
                    token,
                    request.Connection,
                    request.RequiredActions);

            return Task.FromResult(
                token);
        }

        private static string Jwt(
            Guid tenantId,
            string audience,
            Guid clientId,
            Guid objectId)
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

                        appid =
                            clientId.ToString(
                                "D"),

                        oid =
                            objectId.ToString(
                                "D")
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
                ComplianceAzureResourceManagerClient
                    .HttpClientName,
                name);

            return new HttpClient(
                _handler,
                disposeHandler:
                    false);
        }
    }

    private sealed class
        SyntheticAzureHandler
        : HttpMessageHandler
    {
        private readonly HttpStatusCode
            _statusCode;

        private readonly Guid
            _subscriptionId;

        private readonly Guid
            _runtimeServicePrincipalId;

        private readonly List<Uri>
            _requestUris =
                new();

        private readonly List<string?>
            _authorizationSchemes =
                new();

        public SyntheticAzureHandler(
            HttpStatusCode statusCode,
            Guid subscriptionId,
            Guid runtimeServicePrincipalId)
        {
            _statusCode =
                statusCode;

            _subscriptionId =
                subscriptionId;

            _runtimeServicePrincipalId =
                runtimeServicePrincipalId;
        }

        public int RequestCount =>
            _requestUris.Count;

        public IReadOnlyList<Uri>
            RequestUris =>
                _requestUris;

        public IReadOnlyList<string?>
            AuthorizationSchemes =>
                _authorizationSchemes;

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
                    "Synthetic ARM request URI is required.");

            _requestUris.Add(
                uri);

            _authorizationSchemes.Add(
                request.Headers.Authorization
                    ?.Scheme);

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
                            "code": "SyntheticAuthorizationFailed",
                            "message": "Synthetic Azure Resource Manager authorization failure."
                          }
                        }
                        """));
            }

            if (
                uri.AbsolutePath.Equals(
                    $"/subscriptions/{_subscriptionId:D}/resources",
                    StringComparison.OrdinalIgnoreCase))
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

            if (
                uri.AbsolutePath.Equals(
                    $"/subscriptions/{_subscriptionId:D}/providers/Microsoft.Authorization/roleAssignments",
                    StringComparison.OrdinalIgnoreCase))
            {
                var scope =
                    $"/subscriptions/{_subscriptionId:D}";

                var readerRole =
                    $"{scope}/providers/Microsoft.Authorization/roleDefinitions/{ComplianceAzureConnectionEnrollmentRules.ReaderRoleDefinitionId}";

                var payload =
                    JsonSerializer.Serialize(
                        new
                        {
                            value =
                                new[]
                                {
                                    new
                                    {
                                        id =
                                            $"{scope}/providers/Microsoft.Authorization/roleAssignments/{Guid.NewGuid():D}",

                                        properties =
                                            new
                                            {
                                                principalId =
                                                    _runtimeServicePrincipalId
                                                        .ToString(
                                                            "D"),

                                                roleDefinitionId =
                                                    readerRole,

                                                scope
                                            }
                                    }
                                }
                        });

                return Task.FromResult(
                    JsonResponse(
                        HttpStatusCode.OK,
                        payload));
            }

            return Task.FromResult(
                JsonResponse(
                    HttpStatusCode.BadRequest,
                    """
                    {
                      "error": {
                        "code": "UnknownSyntheticArmRoute",
                        "message": "Synthetic acceptance received an unexpected ARM route."
                      }
                    }
                    """));
        }

        private static HttpResponseMessage
            JsonResponse(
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