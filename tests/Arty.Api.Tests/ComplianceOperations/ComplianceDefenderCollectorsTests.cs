using Arty.Application.ComplianceOperations;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceDefenderCollectorsTests
{
    [Fact]
    public void Machines_collector_declares_Defender_device_snapshot_contract()
    {
        var collector =
            MachinesCollector(
                out _,
                EmptyCollection());

        Assert.Equal(
            ComplianceOperationsSourceKeys.Defender,
            collector.SourceKey);

        Assert.Equal(
            ComplianceOperationsSyncScopes.Devices,
            collector.ScopeKey);

        Assert.Contains(
            ComplianceDefenderRuntimeRules
                .ApplicationPermissionMachineRead,
            collector.RequiredPermissions);

        Assert.Contains(
            ComplianceOperationsSourceObjectKinds.Device,
            collector.SnapshotObjectKinds);

        Assert.True(
            collector.ShouldReconcileSnapshot(
                ComplianceOperationsSyncModes.Full));

        Assert.True(
            collector.ShouldReconcileSnapshot(
                ComplianceOperationsSyncModes.Manual));

        Assert.False(
            collector.ShouldReconcileSnapshot(
                ComplianceOperationsSyncModes.Delta));
    }

    [Fact]
    public async Task Machines_collector_maps_machine_to_canonical_device_payload()
    {
        var aadDeviceId =
            Guid.NewGuid();

        var collector =
            MachinesCollector(
                out var handler,
                $$"""
                {
                  "value": [
                    {
                      "id": "AABBCCDDEEFF00112233445566778899AABBCCDD",
                      "computerDnsName": "ws01.contoso.example",
                      "osPlatform": "Windows11",
                      "version": "10.0.26100",
                      "osBuild": 26100,
                      "aadDeviceId": "{{aadDeviceId:D}}",
                      "lastSeen": "2026-09-15T16:00:00Z"
                    }
                  ]
                }
                """);

        var sink =
            new CapturingSink();

        await collector.CollectAsync(
            Context(
                sink,
                ComplianceOperationsSyncModes.Full));

        var observation =
            Assert.Single(
                sink.Observations);

        Assert.Equal(
            ComplianceOperationsSourceObjectKinds.Device,
            observation.ObjectKind);

        Assert.Equal(
            "AABBCCDDEEFF00112233445566778899AABBCCDD",
            observation.SourceObjectId);

        var payload =
            Deserialize<
                ComplianceDeviceObservationPayload>(
                    observation.NormalizedPayloadJson);

        Assert.Equal(
            "ws01.contoso.example",
            payload.DisplayName);

        Assert.Equal(
            "ws01.contoso.example",
            payload.HostName);

        Assert.Equal(
            "Windows11",
            payload.OperatingSystem);

        Assert.Equal(
            "10.0.26100",
            payload.OperatingSystemVersion);

        Assert.Null(
            payload.ComplianceState);

        Assert.Null(
            payload.EncryptionState);

        Assert.Contains(
            payload.Identifiers,
            value =>
                value.Kind ==
                    ComplianceOperationsDeviceIdentifierKinds
                        .DefenderMachineId &&
                value.Value ==
                    "AABBCCDDEEFF00112233445566778899AABBCCDD");

        Assert.Contains(
            payload.Identifiers,
            value =>
                value.Kind ==
                    ComplianceOperationsDeviceIdentifierKinds
                        .EntraDeviceId &&
                value.Value ==
                    aadDeviceId.ToString("D"));

        Assert.Single(
            handler.Requests);

        Assert.Contains(
            "/api/machines",
            handler.Requests[0],
            StringComparison.Ordinal);

        Assert.Contains(
            "$top=10000",
            handler.Requests[0],
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Machines_collector_captures_source_time_and_noncanonical_health_metadata()
    {
        var collector =
            MachinesCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "machine-health",
                      "computerDnsName": "health01.example",
                      "firstSeen": "2026-09-01T10:00:00Z",
                      "lastSeen": "2026-09-15T12:34:56Z",
                      "osPlatform": "Windows11",
                      "osBuild": 26100,
                      "healthStatus": "Active",
                      "riskScore": "High",
                      "exposureLevel": "Medium",
                      "onboardingStatus": "Onboarded",
                      "deviceValue": "High",
                      "osArchitecture": "64-bit",
                      "rbacGroupName": "Tier-0"
                    }
                  ]
                }
                """);

        var sink =
            new CapturingSink();

        await collector.CollectAsync(
            Context(
                sink,
                ComplianceOperationsSyncModes.Manual));

        var observation =
            Assert.Single(
                sink.Observations);

        Assert.Equal(
            DateTime.Parse(
                    "2026-09-15T12:34:56Z")
                .ToUniversalTime(),
            observation.SourceModifiedAtUtc);

        using var metadata =
            JsonDocument.Parse(
                observation.TechnicalMetadataJson);

        Assert.Equal(
            "Active",
            metadata.RootElement
                .GetProperty(
                    "healthStatus")
                .GetString());

        Assert.Equal(
            "High",
            metadata.RootElement
                .GetProperty(
                    "riskScore")
                .GetString());

        Assert.Equal(
            "Medium",
            metadata.RootElement
                .GetProperty(
                    "exposureLevel")
                .GetString());

        var payload =
            Deserialize<
                ComplianceDeviceObservationPayload>(
                    observation.NormalizedPayloadJson);

        Assert.Null(
            payload.ComplianceState);
    }

    [Fact]
    public async Task Machines_collector_paginates_only_governed_Defender_links()
    {
        var collector =
            MachinesCollector(
                out var handler,
                """
                {
                  "@odata.nextLink": "https://api.security.microsoft.com/api/machines?$skip=1",
                  "value": [
                    {
                      "id": "machine-one",
                      "computerDnsName": "one.example"
                    }
                  ]
                }
                """,
                """
                {
                  "value": [
                    {
                      "id": "machine-two",
                      "computerDnsName": "two.example"
                    }
                  ]
                }
                """);

        var sink =
            new CapturingSink();

        await collector.CollectAsync(
            Context(
                sink,
                ComplianceOperationsSyncModes.Full));

        Assert.Equal(
            2,
            sink.Observations.Count);

        Assert.Equal(
            2,
            handler.Requests.Count);

        Assert.All(
            handler.Requests,
            request =>
                Assert.StartsWith(
                    "https://api.security.microsoft.com/api/",
                    request,
                    StringComparison.Ordinal));
    }

    [Fact]
    public async Task Machines_collector_rejects_delta_mode()
    {
        var collector =
            MachinesCollector(
                out var handler,
                EmptyCollection());

        var sink =
            new CapturingSink();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        collector.CollectAsync(
                            Context(
                                sink,
                                ComplianceOperationsSyncModes.Delta)));

        Assert.Equal(
            "compliance.defender.snapshot_mode_required",
            exception.Code);

        Assert.Empty(
            handler.Requests);
    }

    [Fact]
    public async Task Machines_collector_rejects_missing_machine_id()
    {
        var collector =
            MachinesCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "computerDnsName": "missing-id.example"
                    }
                  ]
                }
                """);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        collector.CollectAsync(
                            Context(
                                new CapturingSink(),
                                ComplianceOperationsSyncModes.Full)));

        Assert.Equal(
            "compliance.defender.machine.id_required",
            exception.Code);
    }

    [Fact]
    public async Task Machines_collector_rejects_invalid_Entra_device_identifier()
    {
        var collector =
            MachinesCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "machine-invalid-aad",
                      "computerDnsName": "invalid-aad.example",
                      "aadDeviceId": "not-a-guid"
                    }
                  ]
                }
                """);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        collector.CollectAsync(
                            Context(
                                new CapturingSink(),
                                ComplianceOperationsSyncModes.Full)));

        Assert.Equal(
            "compliance.defender.machine.aad_device_id_invalid",
            exception.Code);
    }

    [Fact]
    public async Task Machines_collector_rejects_cross_host_next_link()
    {
        var collector =
            MachinesCollector(
                out _,
                """
                {
                  "@odata.nextLink": "https://example.com/api/machines?$skip=1",
                  "value": []
                }
                """);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        collector.CollectAsync(
                            Context(
                                new CapturingSink(),
                                ComplianceOperationsSyncModes.Full)));

        Assert.Equal(
            "compliance.defender.api.uri_denied",
            exception.Code);
    }

    [Fact]
    public async Task Machines_collector_rejects_pagination_cycle()
    {
        var collector =
            MachinesCollector(
                out var handler,
                """
                {
                  "@odata.nextLink": "https://api.security.microsoft.com/api/machines?$top=10000",
                  "value": []
                }
                """);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        collector.CollectAsync(
                            Context(
                                new CapturingSink(),
                                ComplianceOperationsSyncModes.Full)));

        Assert.Equal(
            "compliance.defender.pagination.cycle",
            exception.Code);

        Assert.Single(
            handler.Requests);
    }

    [Fact]
    public void Coordinator_maps_delta_intent_to_full_and_rejects_event_mode()
    {
        var method =
            typeof(
                ComplianceDefenderInventorySyncCoordinatorTenantService)
                .GetMethod(
                    "EffectiveSnapshotMode",
                    BindingFlags.NonPublic |
                    BindingFlags.Static) ??
            throw new InvalidOperationException(
                "EffectiveSnapshotMode was not found.");

        var delta =
            method.Invoke(
                null,
                new object[]
                {
                    ComplianceOperationsSyncModes.Delta
                });

        Assert.Equal(
            ComplianceOperationsSyncModes.Full,
            delta);

        var manual =
            method.Invoke(
                null,
                new object[]
                {
                    ComplianceOperationsSyncModes.Manual
                });

        Assert.Equal(
            ComplianceOperationsSyncModes.Manual,
            manual);

        var wrapper =
            Assert.Throws<
                TargetInvocationException>(
                    () =>
                        method.Invoke(
                            null,
                            new object[]
                            {
                                ComplianceOperationsSyncModes.Event
                            }));

        var runtime =
            Assert.IsType<
                ComplianceMicrosoftRuntimeException>(
                    wrapper.InnerException);

        Assert.Equal(
            "compliance.defender.sync.mode_invalid",
            runtime.Code);
    }

    [Fact]
    public void Defender_orchestrator_preserves_validated_ingestion_lifecycle_algorithm()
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
                    "ComplianceDefenderInventoryOrchestratorTenantService"
                ),
                (
                    "ComplianceMicrosoftConnectionTenantService",
                    "ComplianceDefenderConnectionTenantService"
                ),
                (
                    "ComplianceMicrosoftSyncCommand",
                    "ComplianceDefenderSyncCommand"
                ),
                (
                    "ComplianceMicrosoftSyncResult",
                    "ComplianceDefenderSyncResult"
                ),
                (
                    "IComplianceMicrosoftInventoryCollector",
                    "IComplianceDefenderInventoryCollector"
                ),
                (
                    "ComplianceMicrosoftResolvedConnection",
                    "ComplianceDefenderResolvedConnection"
                ),
                (
                    "ComplianceMicrosoftRuntimeRules",
                    "ComplianceDefenderRuntimeRules"
                ),
                (
                    "ComplianceMicrosoftCollectorContext",
                    "ComplianceDefenderCollectorContext"
                ),
                (
                    "ComplianceMicrosoftCollectorResult",
                    "ComplianceDefenderCollectorResult"
                ),
                (
                    "IComplianceMicrosoftSnapshotReconciliationCollector",
                    "IComplianceDefenderSnapshotReconciliationCollector"
                ),
                (
                    "compliance.microsoft.",
                    "compliance.defender."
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
                "ComplianceDefenderInventoryOrchestratorTenantService.cs");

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
            "concurrent_start",
            actual,
            StringComparison.Ordinal);

        Assert.Contains(
            "FailSyncRunAsync",
            actual,
            StringComparison.Ordinal);
    }

    private static ComplianceDefenderMachinesCollector
        MachinesCollector(
            out QueueHandler handler,
            params string[] responses)
    {
        return new(
            Api(
                out handler,
                responses));
    }

    private static ComplianceDefenderApiClient Api(
        out QueueHandler handler,
        params string[] responses)
    {
        handler =
            new QueueHandler(
                responses.Length == 0
                    ? new[]
                    {
                        EmptyCollection()
                    }
                    : responses);

        return new(
            new FakeHttpClientFactory(
                handler),
            new FakeTokenProvider());
    }

    private static ComplianceDefenderCollectorContext
        Context(
            IComplianceMicrosoftObservationSink sink,
            string mode)
    {
        var connection =
            Connection();

        return new(
            connection,
            new ComplianceMicrosoftExecutionContext(
                connection.TargetOrganizationId,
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

    private static ComplianceDefenderResolvedConnection
        Connection()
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
                "https://api.security.microsoft.com"),
            new Uri(
                "https://api.securitycenter.microsoft.com"),
            new Uri(
                "https://login.microsoftonline.com"),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "secretref:test",
            [
                "api.security.microsoft.com",
                "api.securitycenter.microsoft.com",
                "login.microsoftonline.com"
            ],
            [
                "Machine.Read.All"
            ]);
    }

    private static T Deserialize<T>(
        string json)
    {
        return JsonSerializer.Deserialize<T>(
                   json,
                   new JsonSerializerOptions
                   {
                       PropertyNameCaseInsensitive =
                           true
                   }) ??
               throw new InvalidOperationException(
                   "Payload deserialization failed.");
    }

    private static string EmptyCollection() =>
        """{"value":[]}""";

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    FindRepositoryRoot()
                }
                .Concat(
                    segments)
                .ToArray()));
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
        : IComplianceDefenderAccessTokenProvider
    {
        public Task<string> GetAccessTokenAsync(
            ComplianceDefenderTokenRequest request,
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
                    "No synthetic Defender response remains.");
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