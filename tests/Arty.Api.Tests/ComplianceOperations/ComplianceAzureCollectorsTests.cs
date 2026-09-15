using Arty.Application.ComplianceOperations;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceAzureCollectorsTests
{
    private static readonly Guid SubscriptionId =
        Guid.Parse(
            "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public void Source_catalog_declares_Azure_resource_and_RBAC_snapshot_kinds()
    {
        Assert.Equal(
            "AzureResource",
            ComplianceOperationsSourceObjectKinds
                .AzureResource);

        Assert.Equal(
            "AzureRoleAssignment",
            ComplianceOperationsSourceObjectKinds
                .AzureRoleAssignment);

        Assert.Equal(
            "AzureResources",
            ComplianceOperationsSyncScopes
                .AzureResources);
    }

    [Fact]
    public void Resources_collector_declares_Azure_snapshot_contract()
    {
        var collector =
            ResourcesCollector(
                out _,
                EmptyCollection());

        Assert.Equal(
            ComplianceOperationsSourceKeys.Azure,
            collector.SourceKey);

        Assert.Equal(
            ComplianceOperationsSyncScopes.AzureResources,
            collector.ScopeKey);

        Assert.Contains(
            ComplianceAzureRuntimeRules
                .ResourceReadAction,
            collector.RequiredActions);

        Assert.Contains(
            ComplianceOperationsSourceObjectKinds
                .AzureResource,
            collector.SnapshotObjectKinds);

        Assert.Contains(
            ComplianceOperationsSourceObjectKinds
                .Device,
            collector.SnapshotObjectKinds);
    }

    [Fact]
    public async Task Resources_collector_retains_resources_and_projects_virtual_machines_as_devices()
    {
        var identityPrincipalId =
            Guid.NewGuid();

        var collector =
            ResourcesCollector(
                out var handler,
                $$"""
                {
                  "value": [
                    {
                      "id": "/subscriptions/{{SubscriptionId:D}}/resourceGroups/rg-app/providers/Microsoft.Storage/storageAccounts/storage01",
                      "name": "storage01",
                      "type": "Microsoft.Storage/storageAccounts",
                      "location": "eastus",
                      "changedTime": "2026-09-15T16:30:00Z",
                      "createdTime": "2026-08-01T10:00:00Z",
                      "provisioningState": "Succeeded",
                      "tags": {
                        "Environment": "Production",
                        "Owner": "Security"
                      },
                      "sku": {
                        "name": "Standard_LRS",
                        "tier": "Standard"
                      },
                      "identity": {
                        "type": "SystemAssigned",
                        "principalId": "{{identityPrincipalId:D}}"
                      }
                    },
                    {
                      "id": "/subscriptions/{{SubscriptionId:D}}/resourceGroups/rg-compute/providers/Microsoft.Compute/virtualMachines/vm01",
                      "name": "vm01",
                      "type": "Microsoft.Compute/virtualMachines",
                      "location": "eastus2",
                      "changedTime": "2026-09-15T16:45:00Z",
                      "provisioningState": "Succeeded"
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
            3,
            sink.Observations.Count);

        var resourceObservations =
            sink.Observations
                .Where(
                    value =>
                        value.ObjectKind ==
                        ComplianceOperationsSourceObjectKinds
                            .AzureResource)
                .ToArray();

        Assert.Equal(
            2,
            resourceObservations.Length);

        var storage =
            resourceObservations.Single(
                value =>
                    value.SourceObjectId.EndsWith(
                        "/storageAccounts/storage01",
                        StringComparison.Ordinal));

        var storagePayload =
            Deserialize<
                ComplianceAzureResourceObservationPayload>(
                    storage.NormalizedPayloadJson);

        Assert.Equal(
            SubscriptionId,
            storagePayload.SubscriptionId);

        Assert.Equal(
            "rg-app",
            storagePayload.ResourceGroupName);

        Assert.Contains(
            "Environment",
            storagePayload.TagKeys);

        Assert.Contains(
            "Owner",
            storagePayload.TagKeys);

        Assert.DoesNotContain(
            "Production",
            storage.NormalizedPayloadJson,
            StringComparison.Ordinal);

        Assert.Equal(
            identityPrincipalId,
            storagePayload.IdentityPrincipalId);

        var device =
            Assert.Single(
                sink.Observations,
                value =>
                    value.ObjectKind ==
                    ComplianceOperationsSourceObjectKinds
                        .Device);

        var devicePayload =
            Deserialize<
                ComplianceDeviceObservationPayload>(
                    device.NormalizedPayloadJson);

        Assert.Equal(
            "vm01",
            devicePayload.DisplayName);

        Assert.Contains(
            devicePayload.Identifiers,
            value =>
                value.Kind ==
                    ComplianceOperationsDeviceIdentifierKinds
                        .AzureResourceId &&
                value.Value.EndsWith(
                    "/virtualMachines/vm01",
                    StringComparison.Ordinal));

        Assert.Single(
            handler.Requests);

        Assert.Contains(
            "api-version=2021-04-01",
            handler.Requests[0],
            StringComparison.Ordinal);

        Assert.Contains(
            "$expand=createdTime,changedTime,provisioningState",
            handler.Requests[0],
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Resources_collector_rejects_resource_from_another_subscription()
    {
        var collector =
            ResourcesCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "/subscriptions/bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm01",
                      "name": "vm01",
                      "type": "Microsoft.Compute/virtualMachines"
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
            "compliance.azure.resource.subscription_mismatch",
            exception.Code);
    }

    [Fact]
    public async Task Resources_collector_paginates_governed_ARM_links()
    {
        var collector =
            ResourcesCollector(
                out var handler,
                $$"""
                {
                  "value": [],
                  "nextLink": "https://management.azure.com/subscriptions/{{SubscriptionId:D}}/resources?api-version=2021-04-01&$skiptoken=next"
                }
                """,
                EmptyCollection());

        await collector.CollectAsync(
            Context(
                new CapturingSink(),
                ComplianceOperationsSyncModes.Full));

        Assert.Equal(
            2,
            handler.Requests.Count);

        Assert.All(
            handler.Requests,
            request =>
                Assert.StartsWith(
                    "https://management.azure.com/subscriptions/",
                    request,
                    StringComparison.Ordinal));
    }

    [Fact]
    public void Role_assignments_collector_declares_Azure_RBAC_snapshot_contract()
    {
        var collector =
            RoleAssignmentsCollector(
                out _,
                EmptyCollection());

        Assert.Equal(
            ComplianceOperationsSourceKeys.Azure,
            collector.SourceKey);

        Assert.Equal(
            ComplianceOperationsSyncScopes.PrivilegedAccess,
            collector.ScopeKey);

        Assert.Contains(
            ComplianceAzureRuntimeRules
                .RoleAssignmentsReadAction,
            collector.RequiredActions);

        Assert.Contains(
            ComplianceOperationsSourceObjectKinds
                .AzureRoleAssignment,
            collector.SnapshotObjectKinds);
    }

    [Fact]
    public async Task Role_assignments_collector_preserves_user_assignment_scope_and_role_identity()
    {
        var principalId =
            Guid.NewGuid();

        var roleId =
            Guid.NewGuid();

        var assignmentId =
            Guid.NewGuid();

        var collector =
            RoleAssignmentsCollector(
                out _,
                $$"""
                {
                  "value": [
                    {
                      "id": "/subscriptions/{{SubscriptionId:D}}/resourceGroups/rg-security/providers/Microsoft.Authorization/roleAssignments/{{assignmentId:D}}",
                      "name": "{{assignmentId:D}}",
                      "type": "Microsoft.Authorization/roleAssignments",
                      "properties": {
                        "principalId": "{{principalId:D}}",
                        "principalType": "User",
                        "roleDefinitionId": "/subscriptions/{{SubscriptionId:D}}/providers/Microsoft.Authorization/roleDefinitions/{{roleId:D}}",
                        "scope": "/subscriptions/{{SubscriptionId:D}}/resourceGroups/rg-security",
                        "description": "Security operations assignment",
                        "condition": "@Resource[Microsoft.Storage/storageAccounts:name] StringEqualsIgnoreCase 'evidence'",
                        "conditionVersion": "2.0",
                        "createdOn": "2026-09-01T12:00:00Z",
                        "updatedOn": "2026-09-15T14:00:00Z"
                      }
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
            ComplianceOperationsSourceObjectKinds
                .AzureRoleAssignment,
            observation.ObjectKind);

        var payload =
            Deserialize<
                ComplianceAzureRoleAssignmentObservationPayload>(
                    observation.NormalizedPayloadJson);

        Assert.Equal(
            principalId,
            payload.PrincipalId);

        Assert.Equal(
            "User",
            payload.PrincipalType);

        Assert.Equal(
            $"azure-rbac:{roleId:D}",
            payload.RoleStableKey);

        Assert.Equal(
            "ResourceGroup",
            payload.ScopeType);

        Assert.Equal(
            "rg-security",
            payload.ScopeDisplayName);

        Assert.Equal(
            DateTime.Parse(
                    "2026-09-15T14:00:00Z")
                .ToUniversalTime(),
            observation.SourceModifiedAtUtc);
    }

    [Fact]
    public async Task Role_assignments_collector_retains_group_and_service_principal_without_user_coercion()
    {
        var groupId =
            Guid.NewGuid();

        var servicePrincipalId =
            Guid.NewGuid();

        var roleId =
            Guid.NewGuid();

        var collector =
            RoleAssignmentsCollector(
                out _,
                $$"""
                {
                  "value": [
                    {
                      "id": "/subscriptions/{{SubscriptionId:D}}/providers/Microsoft.Authorization/roleAssignments/11111111-1111-1111-1111-111111111111",
                      "properties": {
                        "principalId": "{{groupId:D}}",
                        "principalType": "Group",
                        "roleDefinitionId": "/subscriptions/{{SubscriptionId:D}}/providers/Microsoft.Authorization/roleDefinitions/{{roleId:D}}",
                        "scope": "/subscriptions/{{SubscriptionId:D}}"
                      }
                    },
                    {
                      "id": "/subscriptions/{{SubscriptionId:D}}/providers/Microsoft.Authorization/roleAssignments/22222222-2222-2222-2222-222222222222",
                      "properties": {
                        "principalId": "{{servicePrincipalId:D}}",
                        "principalType": "ServicePrincipal",
                        "roleDefinitionId": "/subscriptions/{{SubscriptionId:D}}/providers/Microsoft.Authorization/roleDefinitions/{{roleId:D}}",
                        "scope": "/subscriptions/{{SubscriptionId:D}}"
                      }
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

        Assert.All(
            sink.Observations,
            value =>
                Assert.Equal(
                    ComplianceOperationsSourceObjectKinds
                        .AzureRoleAssignment,
                    value.ObjectKind));

        var principalTypes =
            sink.Observations
                .Select(
                    value =>
                        Deserialize<
                            ComplianceAzureRoleAssignmentObservationPayload>(
                                value.NormalizedPayloadJson)
                            .PrincipalType)
                .ToArray();

        Assert.Contains(
            "Group",
            principalTypes);

        Assert.Contains(
            "ServicePrincipal",
            principalTypes);
    }

    [Fact]
    public async Task Role_assignments_collector_rejects_invalid_principal_identity()
    {
        var roleId =
            Guid.NewGuid();

        var collector =
            RoleAssignmentsCollector(
                out _,
                $$"""
                {
                  "value": [
                    {
                      "id": "/subscriptions/{{SubscriptionId:D}}/providers/Microsoft.Authorization/roleAssignments/33333333-3333-3333-3333-333333333333",
                      "properties": {
                        "principalId": "not-a-guid",
                        "principalType": "User",
                        "roleDefinitionId": "/subscriptions/{{SubscriptionId:D}}/providers/Microsoft.Authorization/roleDefinitions/{{roleId:D}}",
                        "scope": "/subscriptions/{{SubscriptionId:D}}"
                      }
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
            "compliance.azure.role_assignment.principal_invalid",
            exception.Code);
    }

    [Fact]
    public async Task Azure_collectors_reject_delta_mode_directly()
    {
        var resources =
            ResourcesCollector(
                out var resourcesHandler,
                EmptyCollection());

        var rbac =
            RoleAssignmentsCollector(
                out var rbacHandler,
                EmptyCollection());

        var sink =
            new CapturingSink();

        var resourceException =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        resources.CollectAsync(
                            Context(
                                sink,
                                ComplianceOperationsSyncModes.Delta)));

        Assert.Equal(
            "compliance.azure.snapshot_mode_required",
            resourceException.Code);

        var rbacException =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        rbac.CollectAsync(
                            Context(
                                sink,
                                ComplianceOperationsSyncModes.Delta)));

        Assert.Equal(
            "compliance.azure.snapshot_mode_required",
            rbacException.Code);

        Assert.Empty(
            resourcesHandler.Requests);

        Assert.Empty(
            rbacHandler.Requests);
    }

    [Fact]
    public void Coordinator_maps_delta_intent_to_full_and_rejects_event_mode()
    {
        var method =
            typeof(
                ComplianceAzureInventorySyncCoordinatorTenantService)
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
            "compliance.azure.sync.mode_invalid",
            runtime.Code);
    }

    [Fact]
    public void Azure_orchestrator_preserves_validated_ingestion_lifecycle_algorithm()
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
                    "ComplianceAzureInventoryOrchestratorTenantService"
                ),
                (
                    "ComplianceMicrosoftConnectionTenantService",
                    "ComplianceAzureConnectionTenantService"
                ),
                (
                    "ComplianceMicrosoftSyncCommand",
                    "ComplianceAzureSyncCommand"
                ),
                (
                    "ComplianceMicrosoftSyncResult",
                    "ComplianceAzureSyncResult"
                ),
                (
                    "IComplianceMicrosoftInventoryCollector",
                    "IComplianceAzureInventoryCollector"
                ),
                (
                    "ComplianceMicrosoftResolvedConnection",
                    "ComplianceAzureResolvedConnection"
                ),
                (
                    "ComplianceMicrosoftRuntimeRules",
                    "ComplianceAzureRuntimeRules"
                ),
                (
                    "ComplianceMicrosoftCollectorContext",
                    "ComplianceAzureCollectorContext"
                ),
                (
                    "ComplianceMicrosoftCollectorResult",
                    "ComplianceAzureCollectorResult"
                ),
                (
                    "IComplianceMicrosoftSnapshotReconciliationCollector",
                    "IComplianceAzureSnapshotReconciliationCollector"
                ),
                (
                    "NormalizeRequiredPermissions",
                    "NormalizeRequiredActions"
                ),
                (
                    "RequiredPermissions",
                    "RequiredActions"
                ),
                (
                    "compliance.microsoft.",
                    "compliance.azure."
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
                "ComplianceAzureInventoryOrchestratorTenantService.cs");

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

    [Fact]
    public async Task Canonical_ingestion_retains_new_Azure_source_kinds_as_unbound_lineage()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var authority =
            Guid.NewGuid()
                .ToString("D");

        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        await service.AcceptObservationAsync(
            new(
                target,
                ComplianceOperationsSourceKeys.Azure,
                authority,
                ComplianceOperationsSourceObjectKinds.AzureResource,
                $"/subscriptions/{SubscriptionId:D}/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/st01",
                "step240dg6d-resource",
                """
                {
                  "resourceId": "/subscriptions/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/st01",
                  "name": "st01",
                  "resourceType": "Microsoft.Storage/storageAccounts"
                }
                """));

        await service.AcceptObservationAsync(
            new(
                target,
                ComplianceOperationsSourceKeys.Azure,
                authority,
                ComplianceOperationsSourceObjectKinds.AzureRoleAssignment,
                $"/subscriptions/{SubscriptionId:D}/providers/Microsoft.Authorization/roleAssignments/44444444-4444-4444-4444-444444444444",
                "step240dg6d-rbac",
                """
                {
                  "assignmentId": "/subscriptions/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/providers/Microsoft.Authorization/roleAssignments/44444444-4444-4444-4444-444444444444",
                  "principalId": "55555555-5555-5555-5555-555555555555",
                  "roleStableKey": "azure-rbac:66666666-6666-6666-6666-666666666666"
                }
                """));

        var bindings =
            await db
                .Set<ComplianceSourceBinding>()
                .OrderBy(
                    value =>
                        value.ObjectKind)
                .ToArrayAsync();

        Assert.Equal(
            2,
            bindings.Length);

        Assert.All(
            bindings,
            value =>
            {
                Assert.Equal(
                    ComplianceOperationsSourceBindingStates.Unbound,
                    value.BindingState);

                Assert.Null(
                    value.CanonicalObjectId);
            });

        Assert.Equal(
            2,
            await db
                .Set<ComplianceSourceObservation>()
                .CountAsync());
    }

    private static ComplianceAzureResourcesCollector
        ResourcesCollector(
            out QueueHandler handler,
            params string[] responses)
    {
        return new(
            Api(
                out handler,
                responses));
    }

    private static ComplianceAzureRoleAssignmentsCollector
        RoleAssignmentsCollector(
            out QueueHandler handler,
            params string[] responses)
    {
        return new(
            Api(
                out handler,
                responses));
    }

    private static ComplianceAzureResourceManagerClient Api(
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

    private static ComplianceAzureCollectorContext Context(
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

    private static ComplianceAzureResolvedConnection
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
                SubscriptionId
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

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240dg6d-" +
                    Guid.NewGuid().ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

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
                    "No synthetic Azure response remains.");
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