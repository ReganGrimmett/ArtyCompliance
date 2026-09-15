using Arty.Application.ComplianceOperations;
using Arty.Application.Integrations.SharePoint;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceSharePointAccessCollectorsTests
{
    private static readonly Guid DirectoryTenantId =
        Guid.Parse(
            "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private static readonly Guid ClientId =
        Guid.Parse(
            "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private static readonly Guid UserId =
        Guid.Parse(
            "cccccccc-cccc-cccc-cccc-cccccccccccc");

    private static readonly Guid GroupId =
        Guid.Parse(
            "dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public void Catalog_declares_source_only_SharePoint_permission_kind()
    {
        Assert.Equal(
            "SharePointPermission",
            ComplianceOperationsSourceObjectKinds
                .SharePointPermission);
    }

    [Fact]
    public void Runtime_enforces_exact_configured_site_and_library_paths()
    {
        var connection =
            Connection();

        ComplianceSharePointRuntimeRules
            .ValidateGraphUri(
                ComplianceSharePointRuntimeRules
                    .BuildSiteGrantPermissionsUri(
                        connection),
                connection,
                ComplianceSharePointGraphRequestKind
                    .SiteGrantPermissions);

        ComplianceSharePointRuntimeRules
            .ValidateGraphUri(
                ComplianceSharePointRuntimeRules
                    .BuildLibraryPermissionsUri(
                        connection),
                connection,
                ComplianceSharePointGraphRequestKind
                    .LibraryPermissions);

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceSharePointRuntimeRules
                            .ValidateGraphUri(
                                new Uri(
                                    "https://graph.microsoft.com/v1.0/drives/another-drive/root/permissions"),
                                connection,
                                ComplianceSharePointGraphRequestKind
                                    .LibraryPermissions));

        Assert.Equal(
            "compliance.sharepoint.graph.uri_denied",
            exception.Code);
    }

    [Fact]
    public void Runtime_token_requires_Sites_Selected_and_rejects_broad_role()
    {
        var connection =
            Connection();

        ComplianceSharePointRuntimeRules
            .ValidateAccessToken(
                Jwt(
                    DirectoryTenantId,
                    "Sites.Selected"),
                connection,
                [
                    "Sites.Selected"
                ]);

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceSharePointRuntimeRules
                            .ValidateAccessToken(
                                Jwt(
                                    DirectoryTenantId,
                                    "Sites.Selected",
                                    "Sites.Read.All"),
                                connection,
                                [
                                    "Sites.Selected"
                                ]));

        Assert.Contains(
            "permission_too_broad",
            exception.Code,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Collector_declares_snapshot_contract()
    {
        var collector =
            Collector(
                out _,
                FullControlGrant(),
                EmptyPage());

        Assert.Equal(
            ComplianceOperationsSourceKeys
                .SharePoint,
            collector.SourceKey);

        Assert.Equal(
            ComplianceOperationsSyncScopes
                .SharePointAccess,
            collector.ScopeKey);

        Assert.Contains(
            ComplianceOperationsSourceObjectKinds
                .SharePointPermission,
            collector.SnapshotObjectKinds);

        Assert.Contains(
            ComplianceOperationsSourceObjectKinds
                .SharePointAccess,
            collector.SnapshotObjectKinds);
    }

    [Fact]
    public async Task Collector_maps_Entra_user_and_group_and_preserves_raw_permission()
    {
        var collector =
            Collector(
                out _,
                FullControlGrant(),
                $$"""
                {
                  "value": [
                    {
                      "id": "permission-01",
                      "roles": ["read", "write"],
                      "grantedToV2": {
                        "user": {
                          "id": "{{UserId:D}}",
                          "displayName": "User"
                        },
                        "siteUser": {
                          "id": "4",
                          "loginName": "user@contoso.com"
                        }
                      },
                      "grantedToIdentitiesV2": [
                        {
                          "group": {
                            "id": "{{GroupId:D}}",
                            "displayName": "Security Group"
                          }
                        }
                      ]
                    }
                  ]
                }
                """);

        var sink =
            new CapturingSink();

        await collector.CollectAsync(
            Context(
                sink));

        Assert.Equal(
            3,
            sink.Observations.Count);

        Assert.Single(
            sink.Observations,
            value =>
                value.ObjectKind ==
                    ComplianceOperationsSourceObjectKinds
                        .SharePointPermission);

        var accesses =
            sink.Observations
                .Where(
                    value =>
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .SharePointAccess)
                .ToArray();

        Assert.Equal(
            2,
            accesses.Length);

        var principals =
            accesses
                .Select(
                    value =>
                        Deserialize<
                            ComplianceSharePointAccessObservationPayload>(
                                value.NormalizedPayloadJson))
                .ToArray();

        Assert.Contains(
            principals,
            value =>
                value.PrincipalKind ==
                    ComplianceOperationsPrincipalKinds.User &&
                value.PrincipalSourceObjectId ==
                    UserId.ToString("D"));

        Assert.Contains(
            principals,
            value =>
                value.PrincipalKind ==
                    ComplianceOperationsPrincipalKinds.Group &&
                value.PrincipalSourceObjectId ==
                    GroupId.ToString("D"));

        Assert.All(
            principals,
            value =>
            {
                Assert.Equal(
                    ComplianceOperationsSharePointResourceKinds
                        .Library,
                    value.ResourceKind);

                Assert.Equal(
                    "drive-id",
                    value.SourceResourceId);
            });
    }

    [Fact]
    public async Task SharePoint_native_group_is_retained_without_Entra_coercion()
    {
        var collector =
            Collector(
                out _,
                FullControlGrant(),
                """
                {
                  "value": [
                    {
                      "id": "permission-site-group",
                      "roles": ["read"],
                      "grantedToV2": {
                        "sharePointGroup": {
                          "id": "sp-group-guid",
                          "principalId": "7",
                          "title": "Site Members"
                        }
                      }
                    }
                  ]
                }
                """);

        var sink =
            new CapturingSink();

        await collector.CollectAsync(
            Context(
                sink));

        var raw =
            Assert.Single(
                sink.Observations);

        Assert.Equal(
            ComplianceOperationsSourceObjectKinds
                .SharePointPermission,
            raw.ObjectKind);

        Assert.DoesNotContain(
            ComplianceOperationsSourceObjectKinds
                .SharePointAccess,
            sink.Observations.Select(
                value =>
                    value.ObjectKind));
    }

    [Fact]
    public async Task Raw_permission_payload_does_not_persist_share_or_invitation_secrets()
    {
        var collector =
            Collector(
                out _,
                FullControlGrant(),
                """
                {
                  "value": [
                    {
                      "id": "permission-link",
                      "roles": ["read"],
                      "shareId": "secret-share-token",
                      "link": {
                        "type": "view",
                        "scope": "anonymous",
                        "webUrl": "https://example.invalid/secret-link"
                      },
                      "invitation": {
                        "email": "sensitive@example.invalid",
                        "signInRequired": true
                      }
                    }
                  ]
                }
                """);

        var sink =
            new CapturingSink();

        await collector.CollectAsync(
            Context(
                sink));

        var raw =
            Assert.Single(
                sink.Observations);

        Assert.DoesNotContain(
            "secret-share-token",
            raw.NormalizedPayloadJson,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "secret-link",
            raw.NormalizedPayloadJson,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "sensitive@example.invalid",
            raw.NormalizedPayloadJson,
            StringComparison.Ordinal);

        var payload =
            Deserialize<
                ComplianceSharePointPermissionObservationPayload>(
                    raw.NormalizedPayloadJson);

        Assert.Equal(
            "view",
            payload.LinkType);

        Assert.Equal(
            "anonymous",
            payload.LinkScope);

        Assert.True(
            payload.HasInvitation);
    }

    [Fact]
    public async Task Collector_requires_authoritative_selected_site_grant()
    {
        var collector =
            Collector(
                out _,
                $$"""
                {
                  "value": [
                    {
                      "id": "grant-read",
                      "roles": ["read"],
                      "grantedToIdentitiesV2": [
                        {
                          "application": {
                            "id": "{{ClientId:D}}"
                          }
                        }
                      ]
                    }
                  ]
                }
                """,
                EmptyPage());

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        collector.CollectAsync(
                            Context(
                                new CapturingSink())));

        Assert.Equal(
            "compliance.sharepoint.site_grant_insufficient",
            exception.Code);
    }

    [Fact]
    public async Task Collector_rejects_non_library_root_scope()
    {
        var collector =
            Collector(
                out _,
                Connection(
                    rootItemId:
                        "folder-item"),
                FullControlGrant(),
                EmptyPage());

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        collector.CollectAsync(
                            Context(
                                new CapturingSink(),
                                connection:
                                    Connection(
                                        rootItemId:
                                            "folder-item"))));

        Assert.Equal(
            "compliance.sharepoint.library_root_required",
            exception.Code);
    }

    [Fact]
    public async Task Collector_rejects_delta_mode_directly()
    {
        var collector =
            Collector(
                out var handler,
                FullControlGrant(),
                EmptyPage());

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        collector.CollectAsync(
                            Context(
                                new CapturingSink(),
                                ComplianceOperationsSyncModes
                                    .Delta)));

        Assert.Equal(
            "compliance.sharepoint.snapshot_mode_required",
            exception.Code);

        Assert.Empty(
            handler.Requests);
    }

    [Fact]
    public async Task Library_permission_paging_cannot_escape_configured_drive()
    {
        var collector =
            Collector(
                out _,
                FullControlGrant(),
                """
                {
                  "value": [],
                  "@odata.nextLink": "https://graph.microsoft.com/v1.0/drives/other-drive/root/permissions?$skiptoken=next"
                }
                """);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        collector.CollectAsync(
                            Context(
                                new CapturingSink())));

        Assert.Equal(
            "compliance.sharepoint.graph.uri_denied",
            exception.Code);
    }

    [Fact]
    public void Coordinator_maps_delta_intent_to_full_and_rejects_event()
    {
        var method =
            typeof(
                ComplianceSharePointInventorySyncCoordinatorTenantService)
                .GetMethod(
                    "EffectiveSnapshotMode",
                    BindingFlags.NonPublic |
                    BindingFlags.Static) ??
            throw new InvalidOperationException(
                "EffectiveSnapshotMode was not found.");

        Assert.Equal(
            ComplianceOperationsSyncModes.Full,
            method.Invoke(
                null,
                [
                    ComplianceOperationsSyncModes.Delta
                ]));

        var wrapper =
            Assert.Throws<
                TargetInvocationException>(
                    () =>
                        method.Invoke(
                            null,
                            [
                                ComplianceOperationsSyncModes.Event
                            ]));

        var runtime =
            Assert.IsType<
                ComplianceMicrosoftRuntimeException>(
                    wrapper.InnerException);

        Assert.Equal(
            "compliance.sharepoint.sync.mode_invalid",
            runtime.Code);
    }

    [Fact]
    public void SharePoint_orchestrator_preserves_validated_ingestion_lifecycle()
    {
        var microsoft =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftInventoryOrchestratorTenantService.cs");

        var expected =
            microsoft;

        var replacements =
            new[]
            {
                (
                    "ComplianceMicrosoftInventoryOrchestratorTenantService",
                    "ComplianceSharePointInventoryOrchestratorTenantService"
                ),
                (
                    "ComplianceMicrosoftConnectionTenantService",
                    "ComplianceSharePointConnectionTenantService"
                ),
                (
                    "ComplianceMicrosoftSyncCommand",
                    "ComplianceSharePointSyncCommand"
                ),
                (
                    "ComplianceMicrosoftSyncResult",
                    "ComplianceSharePointSyncResult"
                ),
                (
                    "IComplianceMicrosoftInventoryCollector",
                    "IComplianceSharePointInventoryCollector"
                ),
                (
                    "ComplianceMicrosoftResolvedConnection",
                    "ComplianceSharePointResolvedConnection"
                ),
                (
                    "ComplianceMicrosoftRuntimeRules",
                    "ComplianceSharePointRuntimeRules"
                ),
                (
                    "ComplianceMicrosoftCollectorContext",
                    "ComplianceSharePointCollectorContext"
                ),
                (
                    "ComplianceMicrosoftCollectorResult",
                    "ComplianceSharePointCollectorResult"
                ),
                (
                    "IComplianceMicrosoftSnapshotReconciliationCollector",
                    "IComplianceSharePointSnapshotReconciliationCollector"
                ),
                (
                    "compliance.microsoft.",
                    "compliance.sharepoint."
                )
            };

        foreach (var replacement in replacements)
        {
            expected =
                expected.Replace(
                    replacement.Item1,
                    replacement.Item2,
                    StringComparison.Ordinal);
        }

        var actual =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceSharePointInventoryOrchestratorTenantService.cs");

        Assert.Equal(
            expected,
            actual);

        Assert.Contains(
            "ReconcileMissingSnapshotBindingsAsync",
            actual,
            StringComparison.Ordinal);

        Assert.Contains(
            "idempotency_binding_mismatch",
            actual,
            StringComparison.Ordinal);

        Assert.Contains(
            "FailSyncRunAsync",
            actual,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Source_only_permission_kind_is_retained_unbound()
    {
        await using var db =
            CreateDb();

        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var result =
            await service.AcceptObservationAsync(
                new(
                    Guid.NewGuid(),
                    ComplianceOperationsSourceKeys.SharePoint,
                    DirectoryTenantId.ToString("D"),
                    ComplianceOperationsSourceObjectKinds.SharePointPermission,
                    "sharepoint-permission:test",
                    "step240dg7b-permission",
                    """
                    {
                      "permissionId": "permission-01",
                      "siteId": "site",
                      "driveId": "drive",
                      "rootItemId": "root",
                      "roles": ["read"]
                    }
                    """));

        Assert.Null(
            result.CanonicalObjectId);

        var binding =
            Assert.Single(
                await db
                    .Set<ComplianceSourceBinding>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsSourceBindingStates
                .Unbound,
            binding.BindingState);

        Assert.Single(
            await db
                .Set<ComplianceSourceObservation>()
                .ToArrayAsync());
    }

    private static ComplianceSharePointAccessCollector
        Collector(
            out QueueHandler handler,
            params string[] responses) =>
        Collector(
            out handler,
            Connection(),
            responses);

    private static ComplianceSharePointAccessCollector
        Collector(
            out QueueHandler handler,
            ComplianceSharePointResolvedConnection connection,
            params string[] responses)
    {
        handler =
            new QueueHandler(
                responses);

        var client =
            new ComplianceSharePointGraphClient(
                new FakeHttpClientFactory(
                    handler),
                new FakeTokenProvider());

        return new(
            client);
    }

    private static ComplianceSharePointCollectorContext
        Context(
            IComplianceMicrosoftObservationSink sink,
            string mode =
                ComplianceOperationsSyncModes.Full,
            ComplianceSharePointResolvedConnection? connection = null)
    {
        var resolved =
            connection ??
            Connection();

        return new(
            resolved,
            new ComplianceMicrosoftExecutionContext(
                resolved.TargetOrganizationId,
                null,
                null,
                null,
                null,
                null),
            mode,
            null,
            null,
            Guid.NewGuid(),
            sink);
    }

    private static ComplianceSharePointResolvedConnection
        Connection(
            string rootItemId = "root")
    {
        var profile =
            new SharePointConnectionProfile(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                1,
                "Commercial",
                "ApplicationOAuth",
                new Uri(
                    "https://graph.microsoft.com"),
                new Uri(
                    "https://login.microsoftonline.com"),
                DirectoryTenantId,
                ClientId,
                "contoso.sharepoint.com,site-collection,web",
                "drive-id",
                rootItemId,
                "Sites.Selected",
                new string(
                    'a',
                    64));

        return new(
            profile,
            "secretref:test",
            [
                "graph.microsoft.com",
                "login.microsoftonline.com"
            ],
            [
                "Sites.Selected"
            ]);
    }

    private static string FullControlGrant() =>
        $$"""
        {
          "value": [
            {
              "id": "site-grant",
              "roles": ["fullcontrol"],
              "grantedToIdentitiesV2": [
                {
                  "application": {
                    "id": "{{ClientId:D}}"
                  }
                }
              ]
            }
          ]
        }
        """;

    private static string EmptyPage() =>
        """{"value":[]}""";

    private static T Deserialize<T>(
        string json) =>
        JsonSerializer.Deserialize<T>(
            json,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive =
                    true
            }) ??
        throw new InvalidOperationException(
            "Payload deserialization failed.");

    private static string Jwt(
        Guid tenantId,
        params string[] roles)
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
                            tenantId.ToString("D"),

                        aud =
                            ComplianceSharePointRuntimeRules
                                .MicrosoftGraphApplicationId,

                        exp =
                            DateTimeOffset.UtcNow
                                .AddHours(1)
                                .ToUnixTimeSeconds(),

                        roles
                    }));

        return
            $"{header}.{payload}.signature";
    }

    private static string Base64Url(
        string value) =>
        Convert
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

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240dg7b-" +
                    Guid.NewGuid().ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static string ReadRepositoryFile(
        params string[] segments) =>
        File.ReadAllText(
            Path.Combine(
                new[]
                {
                    FindRepositoryRoot()
                }
                .Concat(
                    segments)
                .ToArray()));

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

    private sealed class CapturingSink
        : IComplianceMicrosoftObservationSink
    {
        public List<ComplianceMicrosoftObservationEnvelope>
            Observations { get; } =
            [];

        public Task AcceptAsync(
            ComplianceMicrosoftObservationEnvelope observation,
            CancellationToken cancellationToken = default)
        {
            Observations.Add(
                observation);

            return Task.CompletedTask;
        }
    }

    private sealed class FakeTokenProvider
        : IComplianceSharePointAccessTokenProvider
    {
        public Task<string> GetAccessTokenAsync(
            ComplianceSharePointTokenRequest request,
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
        private readonly Queue<string>
            _responses;

        public QueueHandler(
            IEnumerable<string> responses)
        {
            _responses =
                new Queue<string>(
                    responses);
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

            if (_responses.Count == 0)
            {
                throw new InvalidOperationException(
                    "No synthetic SharePoint response remains.");
            }

            return Task.FromResult(
                new HttpResponseMessage(
                    HttpStatusCode.OK)
                {
                    Content =
                        new StringContent(
                            _responses.Dequeue(),
                            Encoding.UTF8,
                            "application/json")
                });
        }
    }
}