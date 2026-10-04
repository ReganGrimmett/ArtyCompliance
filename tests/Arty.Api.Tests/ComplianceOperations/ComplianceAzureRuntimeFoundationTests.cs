using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceAzureRuntimeFoundationTests
{
    [Fact]
    public void Cloud_profiles_are_specific_and_unsupported_clouds_fail_closed()
    {
        var commercial =
            ComplianceAzureRuntimeRules
                .ResolveCloud(
                    "Commercial");

        Assert.Equal(
            "management.azure.com",
            commercial.ApiRoot.Host);

        Assert.Equal(
            "login.microsoftonline.com",
            commercial.AuthorityRoot.Host);

        var gcc =
            ComplianceAzureRuntimeRules
                .ResolveCloud(
                    "GCC");

        Assert.Equal(
            "management.azure.com",
            gcc.ApiRoot.Host);

        var gccHigh =
            ComplianceAzureRuntimeRules
                .ResolveCloud(
                    "GCCHigh");

        Assert.Equal(
            "management.usgovcloudapi.net",
            gccHigh.ApiRoot.Host);

        Assert.Equal(
            "login.microsoftonline.us",
            gccHigh.AuthorityRoot.Host);

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceAzureRuntimeRules
                            .ResolveCloud(
                                "Unknown"));

        Assert.Equal(
            "compliance.azure.cloud.unsupported",
            exception.Code);
    }

    [Fact]
    public void Arm_uri_guard_accepts_governed_subscription_and_rejects_cross_host()
    {
        var connection =
            ResolvedConnection();

        ComplianceAzureRuntimeRules
            .ValidateApiUri(
                new Uri(
                    "https://management.azure.com/subscriptions/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/resources?api-version=2021-04-01"),
                connection);

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceAzureRuntimeRules
                            .ValidateApiUri(
                                new Uri(
                                    "https://example.com/subscriptions/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/resources?api-version=2021-04-01"),
                                connection));

        Assert.Equal(
            "compliance.azure.arm.uri_denied",
            exception.Code);
    }

    [Fact]
    public void Required_rbac_actions_must_be_explicitly_approved()
    {
        var connection =
            ResolvedConnection();

        var required =
            ComplianceAzureRuntimeRules
                .NormalizeRequiredActions(
                    connection,
                    new[]
                    {
                        ComplianceAzureRuntimeRules
                            .ResourceReadAction,
                        ComplianceAzureRuntimeRules
                            .RoleAssignmentsReadAction
                    });

        Assert.Equal(
            2,
            required.Count);

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceAzureRuntimeRules
                            .NormalizeRequiredActions(
                                connection,
                                new[]
                                {
                                    "Microsoft.Compute/virtualMachines/write"
                                }));

        Assert.Equal(
            "compliance.azure.action.denied",
            exception.Code);
    }

    [Fact]
    public void Arm_token_accepts_expected_tenant_and_audience_without_oauth_roles_claim()
    {
        var connection =
            ResolvedConnection();

        var token =
            Jwt(
                connection.DirectoryTenantId,
                connection.TokenResourceRoot.AbsoluteUri);

        ComplianceAzureRuntimeRules
            .ValidateAccessToken(
                token,
                connection,
                new[]
                {
                    ComplianceAzureRuntimeRules
                        .ResourceReadAction
                });
    }

    [Fact]
    public void Arm_token_rejects_graph_audience()
    {
        var connection =
            ResolvedConnection();

        var token =
            Jwt(
                connection.DirectoryTenantId,
                "00000003-0000-0000-c000-000000000000");

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceAzureRuntimeRules
                            .ValidateAccessToken(
                                token,
                                connection,
                                new[]
                                {
                                    ComplianceAzureRuntimeRules
                                        .ResourceReadAction
                                }));

        Assert.Equal(
            "compliance.azure.token.audience_mismatch",
            exception.Code);
    }

    [Fact]
    public void Arm_token_rejects_wrong_tenant()
    {
        var connection =
            ResolvedConnection();

        var token =
            Jwt(
                Guid.NewGuid(),
                connection.TokenResourceRoot.AbsoluteUri);

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceAzureRuntimeRules
                            .ValidateAccessToken(
                                token,
                                connection,
                                new[]
                                {
                                    ComplianceAzureRuntimeRules
                                        .ResourceReadAction
                                }));

        Assert.Equal(
            "compliance.azure.token.tenant_mismatch",
            exception.Code);
    }

    [Fact]
    public async Task Connection_resolves_governed_subscriptions_and_arm_boundary()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var subscriptionId =
            Guid.NewGuid();

        var fixture =
            await SeedConnectionAsync(
                db,
                target,
                ComplianceAzureRuntimeRules
                    .ServiceType,
                new[]
                {
                    subscriptionId
                });

        var service =
            new ComplianceAzureConnectionTenantService();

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
            "management.azure.com",
            resolved.ApiRoot.Host);

        Assert.Equal(
            subscriptionId,
            Assert.Single(
                resolved.SubscriptionIds));
    }

    [Fact]
    public async Task Connection_rejects_non_azure_service_type()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            await SeedConnectionAsync(
                db,
                target,
                "microsoft.graph",
                new[]
                {
                    Guid.NewGuid()
                });

        var service =
            new ComplianceAzureConnectionTenantService();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        service.ResolveAsync(
                            db,
                            target,
                            fixture.Connection.Id,
                            fixture.Version.Id));

        Assert.Equal(
            "compliance.azure.connection.service_invalid",
            exception.Code);
    }

    [Fact]
    public async Task Connection_requires_explicit_subscription_ids()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            await SeedConnectionAsync(
                db,
                target,
                ComplianceAzureRuntimeRules
                    .ServiceType,
                subscriptionIds:
                    null);

        var service =
            new ComplianceAzureConnectionTenantService();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        service.ResolveAsync(
                            db,
                            target,
                            fixture.Connection.Id,
                            fixture.Version.Id));

        Assert.Equal(
            "compliance.azure.connection.subscriptions_required",
            exception.Code);
    }

    [Fact]
    public async Task Arm_client_parses_and_governs_next_link()
    {
        var connection =
            ResolvedConnection();

        var handler =
            new QueueHandler(
                """
                {
                  "value": [
                    {
                      "id": "/subscriptions/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm01",
                      "name": "vm01",
                      "type": "Microsoft.Compute/virtualMachines"
                    }
                  ],
                  "nextLink": "https://management.azure.com/subscriptions/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/resources?api-version=2021-04-01&$skiptoken=next"
                }
                """);

        var client =
            new ComplianceAzureResourceManagerClient(
                new FakeHttpClientFactory(
                    handler),
                new FakeTokenProvider());

        var page =
            await client.GetPageAsync(
                connection,
                new[]
                {
                    ComplianceAzureRuntimeRules
                        .ResourceReadAction
                },
                Execution(
                    connection),
                new Uri(
                    "https://management.azure.com/subscriptions/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/resources?api-version=2021-04-01"));

        Assert.Single(
            page.Items);

        Assert.NotNull(
            page.NextLink);

        Assert.Equal(
            "management.azure.com",
            page.NextLink!.Host);

        Assert.Single(
            handler.Requests);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240dg6b-" +
                    Guid.NewGuid().ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static async Task<ConnectionFixture>
        SeedConnectionAsync(
            TenantDbContext db,
            Guid target,
            string serviceType,
            IReadOnlyCollection<Guid>? subscriptionIds)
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
                    "step240dg6b.azure." +
                    Guid.NewGuid().ToString("N"),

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

        object metadata =
            subscriptionIds is null
                ? new
                {
                    directoryTenantId,
                    clientId
                }
                : new
                {
                    directoryTenantId,
                    clientId,
                    subscriptionIds =
                        subscriptionIds
                            .Select(
                                value =>
                                    value.ToString("D"))
                            .ToArray()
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
                    "secretref:env:ARTY_TEST_AZURE_SECRET",

                ApprovedHostsJson =
                    """
                    [
                      "management.azure.com",
                      "login.microsoftonline.com"
                    ]
                    """,

                ApprovedScopesJson =
                    """
                    [
                      "Microsoft.Resources/subscriptions/resources/read",
                      "Microsoft.Authorization/roleAssignments/read"
                    ]
                    """,

                ApprovedFileRootsJson =
                    "[]",

                ApprovedRegistryRootsJson =
                    "[]",

                MetadataJson =
                    JsonSerializer.Serialize(
                        metadata),

                PublishedByUserId =
                    userId,

                PublishedAtUtc =
                    DateTime.UtcNow
            };

        var draft =
            ArtimationGovernanceRules.NormalizeConnectionDraft(
                connection.ServiceType,
                new ArtimationConnectionVersionDraft(
                    version.CloudEnvironment,
                    version.AuthenticationMode,
                    version.CredentialReference,
                    ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedHostsJson),
                    ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedScopesJson),
                    ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedFileRootsJson),
                    ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedRegistryRootsJson),
                    version.MetadataJson));
        version.Fingerprint = ArtimationFingerprint.ComputeConnection(connection.ServiceType, draft);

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

    private static ComplianceAzureResolvedConnection
        ResolvedConnection()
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
                "https://management.azure.com"),
            new Uri(
                "https://management.azure.com"),
            new Uri(
                "https://login.microsoftonline.com"),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "secretref:test",
            [
                "management.azure.com",
                "login.microsoftonline.com"
            ],
            [
                ComplianceAzureRuntimeRules
                    .ResourceReadAction,

                ComplianceAzureRuntimeRules
                    .RoleAssignmentsReadAction
            ],
            [
                Guid.Parse(
                    "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")
            ]);
    }

    private static ComplianceMicrosoftExecutionContext
        Execution(
            ComplianceAzureResolvedConnection connection) =>
        new(
            connection.TargetOrganizationId,
            null,
            null,
            null,
            null,
            null);

    private static string Jwt(
        Guid directoryTenantId,
        string audience)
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
                            audience,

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

    private sealed record ConnectionFixture(
        ArtimationConnection Connection,
        ArtimationConnectionVersion Version,
        Guid DirectoryTenantId,
        Guid ClientId);

    private sealed class FakeTokenProvider
        : IComplianceAzureAccessTokenProvider
    {
        public Task<string> GetAccessTokenAsync(
            ComplianceAzureTokenRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(
                "synthetic-token");
    }

    private sealed class FakeHttpClientFactory
        : IHttpClientFactory
    {
        private readonly HttpMessageHandler
            _handler;

        public FakeHttpClientFactory(
            HttpMessageHandler handler)
        {
            _handler =
                handler;
        }

        public HttpClient CreateClient(
            string name) =>
            new(
                _handler,
                disposeHandler:
                    false);
    }

    private sealed class QueueHandler
        : HttpMessageHandler
    {
        private readonly string
            _response;

        public QueueHandler(
            string response)
        {
            _response =
                response;
        }

        public List<string>
            Requests { get; } =
            [];

        protected override Task<HttpResponseMessage>
            SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
        {
            Requests.Add(
                request.RequestUri?
                    .AbsoluteUri ??
                string.Empty);

            return Task.FromResult(
                new HttpResponseMessage(
                    HttpStatusCode.OK)
                {
                    Content =
                        new StringContent(
                            _response,
                            Encoding.UTF8,
                            "application/json")
                });
        }
    }
}