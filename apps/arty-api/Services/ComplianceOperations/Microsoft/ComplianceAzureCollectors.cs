using Arty.Application.ComplianceOperations;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Microsoft.AspNetCore.Http;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed class ComplianceAzureResourceObservationPayload
{
    public string ResourceId { get; set; } =
        string.Empty;

    public string Name { get; set; } =
        string.Empty;

    public string ResourceType { get; set; } =
        string.Empty;

    public Guid SubscriptionId { get; set; }

    public string? ResourceGroupName { get; set; }

    public string? Location { get; set; }

    public string? Kind { get; set; }

    public string? ManagedBy { get; set; }

    public string? ProvisioningState { get; set; }

    public string? SkuName { get; set; }

    public string? SkuTier { get; set; }

    public string? IdentityType { get; set; }

    public Guid? IdentityPrincipalId { get; set; }

    public IReadOnlyList<string> TagKeys { get; set; } =
        Array.Empty<string>();

    public DateTime? CreatedAtSourceUtc { get; set; }

    public DateTime? ChangedAtSourceUtc { get; set; }
}

public sealed class ComplianceAzureRoleAssignmentObservationPayload
{
    public string AssignmentId { get; set; } =
        string.Empty;

    public string? AssignmentName { get; set; }

    public Guid SubscriptionId { get; set; }

    public Guid PrincipalId { get; set; }

    public string? PrincipalType { get; set; }

    public string RoleDefinitionId { get; set; } =
        string.Empty;

    public string RoleStableKey { get; set; } =
        string.Empty;

    public string Scope { get; set; } =
        string.Empty;

    public string ScopeType { get; set; } =
        string.Empty;

    public string? ScopeDisplayName { get; set; }

    public string? Description { get; set; }

    public string? Condition { get; set; }

    public string? ConditionVersion { get; set; }

    public DateTime? CreatedOnUtc { get; set; }

    public DateTime? UpdatedOnUtc { get; set; }
}

internal static class ComplianceAzureCollectorSupport
{
    private const int MaximumPages =
        5000;

    private static readonly JsonSerializerOptions
        JsonOptions =
            new()
            {
                PropertyNamingPolicy =
                    JsonNamingPolicy.CamelCase,

                PropertyNameCaseInsensitive =
                    false
            };

    public static void RequireSnapshotMode(
        string mode)
    {
        if (
            string.Equals(
                mode,
                ComplianceOperationsSyncModes.Full,
                StringComparison.Ordinal) ||
            string.Equals(
                mode,
                ComplianceOperationsSyncModes.Manual,
                StringComparison.Ordinal))
        {
            return;
        }

        throw Failure(
            StatusCodes.Status422UnprocessableEntity,
            "compliance.azure.snapshot_mode_required",
            "Azure Resource Manager inventory requires a Full or Manual snapshot synchronization.");
    }

    public static Uri ApiUri(
        ComplianceAzureResolvedConnection connection,
        string relativeUri)
    {
        ArgumentNullException.ThrowIfNull(
            connection);

        if (
            string.IsNullOrWhiteSpace(
                relativeUri) ||
            !relativeUri.StartsWith(
                "/subscriptions/",
                StringComparison.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status500InternalServerError,
                "compliance.azure.arm.relative_uri_invalid",
                "Azure Resource Manager relative API URI is invalid.");
        }

        var uri =
            new Uri(
                connection.ApiRoot.AbsoluteUri
                    .TrimEnd('/') +
                relativeUri,
                UriKind.Absolute);

        ComplianceAzureRuntimeRules
            .ValidateApiUri(
                uri,
                connection);

        return uri;
    }

    public static async Task WalkCollectionAsync(
        ComplianceAzureResourceManagerClient api,
        ComplianceAzureResolvedConnection connection,
        IReadOnlyCollection<string> actions,
        ComplianceMicrosoftExecutionContext execution,
        Uri startUri,
        Func<JsonElement, CancellationToken, Task> handler,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(
            api);

        ArgumentNullException.ThrowIfNull(
            connection);

        ArgumentNullException.ThrowIfNull(
            actions);

        ArgumentNullException.ThrowIfNull(
            execution);

        ArgumentNullException.ThrowIfNull(
            startUri);

        ArgumentNullException.ThrowIfNull(
            handler);

        var current =
            startUri;

        var visited =
            new HashSet<string>(
                StringComparer.Ordinal);

        for (
            var pageNumber = 1;
            pageNumber <= MaximumPages;
            pageNumber++)
        {
            if (
                !visited.Add(
                    current.AbsoluteUri))
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.azure.pagination.cycle",
                    "Azure Resource Manager returned a repeated continuation URI.");
            }

            var page =
                await api.GetPageAsync(
                    connection,
                    actions,
                    execution,
                    current,
                    cancellationToken);

            foreach (var item in page.Items)
            {
                await handler(
                    item,
                    cancellationToken);
            }

            if (page.NextLink is null)
            {
                return;
            }

            current =
                page.NextLink;
        }

        throw Failure(
            StatusCodes.Status503ServiceUnavailable,
            "compliance.azure.pagination.limit_exceeded",
            "Azure Resource Manager exceeded the permitted collection-page limit.");
    }

    public static ComplianceMicrosoftObservationEnvelope
        Observation(
            string objectKind,
            string sourceObjectId,
            object normalizedPayload,
            object technicalMetadata,
            DateTime? sourceModifiedAtUtc,
            string idempotencyPrefix)
    {
        if (
            string.IsNullOrWhiteSpace(
                objectKind) ||
            string.IsNullOrWhiteSpace(
                sourceObjectId) ||
            string.IsNullOrWhiteSpace(
                idempotencyPrefix))
        {
            throw Failure(
                StatusCodes.Status500InternalServerError,
                "compliance.azure.observation.identity_invalid",
                "Azure observation identity is invalid.");
        }

        var payloadJson =
            JsonSerializer.Serialize(
                normalizedPayload,
                JsonOptions);

        var metadataJson =
            JsonSerializer.Serialize(
                technicalMetadata,
                JsonOptions);

        var sourceVersion =
            sourceModifiedAtUtc?
                .ToString(
                    "O",
                    CultureInfo.InvariantCulture);

        var identity =
            string.Join(
                "\n",
                objectKind,
                sourceObjectId.Trim(),
                payloadJson,
                metadataJson,
                sourceVersion ??
                    string.Empty);

        var hash =
            Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        identity)))
                .ToLowerInvariant();

        return new(
            objectKind,
            sourceObjectId.Trim(),
            $"{idempotencyPrefix}:{hash}",
            payloadJson,
            metadataJson,
            SourceEventId:
                null,
            SourceVersion:
                sourceVersion,
            SourceModifiedAtUtc:
                sourceModifiedAtUtc,
            ObservedAtUtc:
                DateTime.UtcNow,
            IsDeleted:
                false);
    }

    public static string RequiredString(
        JsonElement element,
        string propertyName,
        string code,
        string message,
        int maximumLength = 1000)
    {
        var value =
            OptionalString(
                element,
                propertyName,
                maximumLength);

        if (value is not null)
        {
            return value;
        }

        throw Failure(
            StatusCodes.Status502BadGateway,
            code,
            message);
    }

    public static string? OptionalString(
        JsonElement element,
        string propertyName,
        int maximumLength = 4000)
    {
        if (
            !element.TryGetProperty(
                propertyName,
                out var property) ||
            property.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        if (
            property.ValueKind !=
                JsonValueKind.String)
        {
            throw InvalidResponse(
                propertyName);
        }

        var value =
            property.GetString()?
                .Trim();

        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            return null;
        }

        if (value.Length > maximumLength)
        {
            throw InvalidResponse(
                propertyName);
        }

        return value;
    }

    public static string? OptionalNestedString(
        JsonElement element,
        string objectPropertyName,
        string valuePropertyName,
        int maximumLength = 4000)
    {
        if (
            !element.TryGetProperty(
                objectPropertyName,
                out var nested) ||
            nested.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        if (
            nested.ValueKind !=
                JsonValueKind.Object)
        {
            throw InvalidResponse(
                objectPropertyName);
        }

        return OptionalString(
            nested,
            valuePropertyName,
            maximumLength);
    }

    public static DateTime? OptionalUtc(
        JsonElement element,
        string propertyName)
    {
        var value =
            OptionalString(
                element,
                propertyName,
                100);

        if (value is null)
        {
            return null;
        }

        if (
            !DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal |
                DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            throw InvalidResponse(
                propertyName);
        }

        return parsed.UtcDateTime;
    }

    public static Guid RequiredGuid(
        JsonElement element,
        string propertyName,
        string code,
        string message)
    {
        var value =
            RequiredString(
                element,
                propertyName,
                code,
                message,
                100);

        if (
            !Guid.TryParse(
                value,
                out var parsed) ||
            parsed ==
                Guid.Empty)
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                code,
                message);
        }

        return parsed;
    }

    public static Guid? OptionalNestedGuid(
        JsonElement element,
        string objectPropertyName,
        string valuePropertyName)
    {
        var value =
            OptionalNestedString(
                element,
                objectPropertyName,
                valuePropertyName,
                100);

        if (value is null)
        {
            return null;
        }

        if (
            !Guid.TryParse(
                value,
                out var parsed) ||
            parsed ==
                Guid.Empty)
        {
            throw InvalidResponse(
                $"{objectPropertyName}.{valuePropertyName}");
        }

        return parsed;
    }

    public static IReadOnlyList<string> TagKeys(
        JsonElement element)
    {
        if (
            !element.TryGetProperty(
                "tags",
                out var tags) ||
            tags.ValueKind ==
                JsonValueKind.Null)
        {
            return Array.Empty<string>();
        }

        if (
            tags.ValueKind !=
                JsonValueKind.Object)
        {
            throw InvalidResponse(
                "tags");
        }

        var values =
            new List<string>();

        foreach (var property in tags.EnumerateObject())
        {
            var key =
                property.Name.Trim();

            if (
                string.IsNullOrWhiteSpace(
                    key) ||
                key.Length > 256)
            {
                throw InvalidResponse(
                    "tags");
            }

            values.Add(
                key);
        }

        if (values.Count > 256)
        {
            throw InvalidResponse(
                "tags");
        }

        return values
            .Distinct(
                StringComparer.Ordinal)
            .OrderBy(
                value =>
                    value,
                StringComparer.Ordinal)
            .ToArray();
    }

    public static Guid SubscriptionFromResourceId(
        string resourceId)
    {
        var segments =
            resourceId
                .Split(
                    '/',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries);

        if (
            segments.Length < 2 ||
            !string.Equals(
                segments[0],
                "subscriptions",
                StringComparison.OrdinalIgnoreCase) ||
            !Guid.TryParse(
                segments[1],
                out var subscriptionId) ||
            subscriptionId ==
                Guid.Empty)
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.azure.resource.id_invalid",
                "Azure resource returned an invalid subscription-scoped resource ID.");
        }

        return subscriptionId;
    }

    public static string? ResourceGroupName(
        string resourceId)
    {
        var segments =
            resourceId
                .Split(
                    '/',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries);

        for (
            var index = 0;
            index < segments.Length - 1;
            index++)
        {
            if (
                string.Equals(
                    segments[index],
                    "resourceGroups",
                    StringComparison.OrdinalIgnoreCase))
            {
                return segments[index + 1];
            }
        }

        return null;
    }

    public static string RoleStableKey(
        string roleDefinitionId)
    {
        var segments =
            roleDefinitionId
                .Split(
                    '/',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries);

        if (
            segments.Length == 0 ||
            !Guid.TryParse(
                segments[^1],
                out var roleId) ||
            roleId ==
                Guid.Empty)
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.azure.role_assignment.role_definition_invalid",
                "Azure role assignment returned an invalid role definition ID.");
        }

        return
            $"azure-rbac:{roleId:D}";
    }

    public static string ScopeType(
        string scope)
    {
        var segments =
            scope
                .Split(
                    '/',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries);

        if (
            segments.Length >= 4 &&
            string.Equals(
                segments[0],
                "providers",
                StringComparison.OrdinalIgnoreCase) &&
            string.Equals(
                segments[1],
                "Microsoft.Management",
                StringComparison.OrdinalIgnoreCase) &&
            string.Equals(
                segments[2],
                "managementGroups",
                StringComparison.OrdinalIgnoreCase))
        {
            return "ManagementGroup";
        }

        if (
            segments.Length >= 2 &&
            string.Equals(
                segments[0],
                "subscriptions",
                StringComparison.OrdinalIgnoreCase))
        {
            if (segments.Length == 2)
            {
                return "Subscription";
            }

            for (
                var index = 2;
                index < segments.Length - 1;
                index++)
            {
                if (
                    string.Equals(
                        segments[index],
                        "resourceGroups",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return
                        segments.Length ==
                            index + 2
                            ? "ResourceGroup"
                            : "Resource";
                }
            }

            return "Resource";
        }

        return "Scope";
    }

    public static string? ScopeDisplayName(
        string scope)
    {
        var segments =
            scope
                .Split(
                    '/',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries);

        if (segments.Length == 0)
        {
            return null;
        }

        for (
            var index = 0;
            index < segments.Length - 1;
            index++)
        {
            if (
                string.Equals(
                    segments[index],
                    "resourceGroups",
                    StringComparison.OrdinalIgnoreCase))
            {
                return segments[index + 1];
            }
        }

        return segments[^1];
    }

    public static ComplianceMicrosoftRuntimeException
        Failure(
            int statusCode,
            string code,
            string message) =>
        new(
            statusCode,
            code,
            message);

    private static ComplianceMicrosoftRuntimeException
        InvalidResponse(
            string propertyName) =>
        Failure(
            StatusCodes.Status502BadGateway,
            "compliance.azure.arm.response_invalid",
            $"Azure Resource Manager property '{propertyName}' is invalid.");
}

public sealed class ComplianceAzureResourcesCollector
    : IComplianceAzureInventoryCollector,
      IComplianceAzureSnapshotReconciliationCollector
{
    private static readonly IReadOnlyCollection<string>
        Required =
            Array.AsReadOnly(
                new[]
                {
                    ComplianceAzureRuntimeRules
                        .ResourceReadAction
                });

    private static readonly IReadOnlyCollection<string>
        SnapshotKinds =
            Array.AsReadOnly(
                new[]
                {
                    ComplianceOperationsSourceObjectKinds
                        .AzureResource,

                    ComplianceOperationsSourceObjectKinds
                        .Device
                });

    private readonly ComplianceAzureResourceManagerClient
        _api;

    public ComplianceAzureResourcesCollector(
        ComplianceAzureResourceManagerClient api)
    {
        _api =
            api ??
            throw new ArgumentNullException(
                nameof(api));
    }

    public string SourceKey =>
        ComplianceOperationsSourceKeys.Azure;

    public string ScopeKey =>
        ComplianceOperationsSyncScopes.AzureResources;

    public IReadOnlyCollection<string>
        RequiredActions =>
        Required;

    public IReadOnlyCollection<string>
        SnapshotObjectKinds =>
        SnapshotKinds;

    public bool ShouldReconcileSnapshot(
        string mode) =>
        string.Equals(
            mode,
            ComplianceOperationsSyncModes.Full,
            StringComparison.Ordinal) ||
        string.Equals(
            mode,
            ComplianceOperationsSyncModes.Manual,
            StringComparison.Ordinal);

    public async Task<ComplianceAzureCollectorResult>
        CollectAsync(
            ComplianceAzureCollectorContext context,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            context);

        ComplianceAzureCollectorSupport
            .RequireSnapshotMode(
                context.Mode);

        foreach (
            var subscriptionId
            in context.Connection.SubscriptionIds)
        {
            var start =
                ComplianceAzureCollectorSupport
                    .ApiUri(
                        context.Connection,
                        $"/subscriptions/{subscriptionId:D}/resources?api-version={ComplianceAzureRuntimeRules.ResourcesApiVersion}&$expand=createdTime,changedTime,provisioningState");

            await ComplianceAzureCollectorSupport
                .WalkCollectionAsync(
                    _api,
                    context.Connection,
                    RequiredActions,
                    context.Execution,
                    start,
                    async (
                        resource,
                        token) =>
                    {
                        await AcceptResourceAsync(
                            context,
                            subscriptionId,
                            resource,
                            token);
                    },
                    cancellationToken);
        }

        return new();
    }

    private static async Task AcceptResourceAsync(
        ComplianceAzureCollectorContext context,
        Guid requestedSubscriptionId,
        JsonElement resource,
        CancellationToken cancellationToken)
    {
        var resourceId =
            ComplianceAzureCollectorSupport
                .RequiredString(
                    resource,
                    "id",
                    "compliance.azure.resource.id_required",
                    "Azure resource omitted its resource ID.");

        var resourceSubscriptionId =
            ComplianceAzureCollectorSupport
                .SubscriptionFromResourceId(
                    resourceId);

        if (
            resourceSubscriptionId !=
                requestedSubscriptionId)
        {
            throw ComplianceAzureCollectorSupport
                .Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.azure.resource.subscription_mismatch",
                    "Azure resource ID does not match the governed subscription being collected.");
        }

        var name =
            ComplianceAzureCollectorSupport
                .RequiredString(
                    resource,
                    "name",
                    "compliance.azure.resource.name_required",
                    "Azure resource omitted its name.",
                    500);

        var resourceType =
            ComplianceAzureCollectorSupport
                .RequiredString(
                    resource,
                    "type",
                    "compliance.azure.resource.type_required",
                    "Azure resource omitted its resource type.",
                    500);

        var changedAt =
            ComplianceAzureCollectorSupport
                .OptionalUtc(
                    resource,
                    "changedTime");

        var payload =
            new ComplianceAzureResourceObservationPayload
            {
                ResourceId =
                    resourceId,

                Name =
                    name,

                ResourceType =
                    resourceType,

                SubscriptionId =
                    resourceSubscriptionId,

                ResourceGroupName =
                    ComplianceAzureCollectorSupport
                        .ResourceGroupName(
                            resourceId),

                Location =
                    ComplianceAzureCollectorSupport
                        .OptionalString(
                            resource,
                            "location",
                            300),

                Kind =
                    ComplianceAzureCollectorSupport
                        .OptionalString(
                            resource,
                            "kind",
                            500),

                ManagedBy =
                    ComplianceAzureCollectorSupport
                        .OptionalString(
                            resource,
                            "managedBy",
                            1000),

                ProvisioningState =
                    ComplianceAzureCollectorSupport
                        .OptionalString(
                            resource,
                            "provisioningState",
                            300),

                SkuName =
                    ComplianceAzureCollectorSupport
                        .OptionalNestedString(
                            resource,
                            "sku",
                            "name",
                            300),

                SkuTier =
                    ComplianceAzureCollectorSupport
                        .OptionalNestedString(
                            resource,
                            "sku",
                            "tier",
                            300),

                IdentityType =
                    ComplianceAzureCollectorSupport
                        .OptionalNestedString(
                            resource,
                            "identity",
                            "type",
                            300),

                IdentityPrincipalId =
                    ComplianceAzureCollectorSupport
                        .OptionalNestedGuid(
                            resource,
                            "identity",
                            "principalId"),

                TagKeys =
                    ComplianceAzureCollectorSupport
                        .TagKeys(
                            resource),

                CreatedAtSourceUtc =
                    ComplianceAzureCollectorSupport
                        .OptionalUtc(
                            resource,
                            "createdTime"),

                ChangedAtSourceUtc =
                    changedAt
            };

        var metadata =
            new
            {
                azureResourceSource =
                    "resources-list",

                subscriptionId =
                    resourceSubscriptionId
            };

        await context.Sink.AcceptAsync(
            ComplianceAzureCollectorSupport
                .Observation(
                    ComplianceOperationsSourceObjectKinds
                        .AzureResource,
                    resourceId,
                    payload,
                    metadata,
                    changedAt,
                    "azure-resource"),
            cancellationToken);

        if (
            !string.Equals(
                resourceType,
                "Microsoft.Compute/virtualMachines",
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var device =
            new ComplianceDeviceObservationPayload
            {
                DisplayName =
                    name,

                HostName =
                    null,

                OperatingSystem =
                    null,

                OperatingSystemVersion =
                    null,

                Manufacturer =
                    null,

                Model =
                    null,

                SerialNumber =
                    null,

                HardwareUuid =
                    null,

                FirmwareVersion =
                    null,

                ComplianceState =
                    null,

                EncryptionState =
                    null,

                Identifiers =
                    new List<
                        ComplianceDeviceIdentifierObservationPayload>
                    {
                        new()
                        {
                            Kind =
                                ComplianceOperationsDeviceIdentifierKinds
                                    .AzureResourceId,

                            Value =
                                resourceId
                        }
                    }
            };

        var deviceMetadata =
            new
            {
                azureResourceId =
                    resourceId,

                resourceType,

                subscriptionId =
                    resourceSubscriptionId,

                resourceGroupName =
                    payload.ResourceGroupName,

                location =
                    payload.Location,

                provisioningState =
                    payload.ProvisioningState
            };

        await context.Sink.AcceptAsync(
            ComplianceAzureCollectorSupport
                .Observation(
                    ComplianceOperationsSourceObjectKinds
                        .Device,
                    resourceId,
                    device,
                    deviceMetadata,
                    changedAt,
                    "azure-device"),
            cancellationToken);
    }
}

public sealed class ComplianceAzureRoleAssignmentsCollector
    : IComplianceAzureInventoryCollector,
      IComplianceAzureSnapshotReconciliationCollector
{
    private static readonly IReadOnlyCollection<string>
        Required =
            Array.AsReadOnly(
                new[]
                {
                    ComplianceAzureRuntimeRules
                        .RoleAssignmentsReadAction
                });

    private static readonly IReadOnlyCollection<string>
        SnapshotKinds =
            Array.AsReadOnly(
                new[]
                {
                    ComplianceOperationsSourceObjectKinds
                        .AzureRoleAssignment
                });

    private readonly ComplianceAzureResourceManagerClient
        _api;

    public ComplianceAzureRoleAssignmentsCollector(
        ComplianceAzureResourceManagerClient api)
    {
        _api =
            api ??
            throw new ArgumentNullException(
                nameof(api));
    }

    public string SourceKey =>
        ComplianceOperationsSourceKeys.Azure;

    public string ScopeKey =>
        ComplianceOperationsSyncScopes.PrivilegedAccess;

    public IReadOnlyCollection<string>
        RequiredActions =>
        Required;

    public IReadOnlyCollection<string>
        SnapshotObjectKinds =>
        SnapshotKinds;

    public bool ShouldReconcileSnapshot(
        string mode) =>
        string.Equals(
            mode,
            ComplianceOperationsSyncModes.Full,
            StringComparison.Ordinal) ||
        string.Equals(
            mode,
            ComplianceOperationsSyncModes.Manual,
            StringComparison.Ordinal);

    public async Task<ComplianceAzureCollectorResult>
        CollectAsync(
            ComplianceAzureCollectorContext context,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            context);

        ComplianceAzureCollectorSupport
            .RequireSnapshotMode(
                context.Mode);

        foreach (
            var subscriptionId
            in context.Connection.SubscriptionIds)
        {
            var start =
                ComplianceAzureCollectorSupport
                    .ApiUri(
                        context.Connection,
                        $"/subscriptions/{subscriptionId:D}/providers/Microsoft.Authorization/roleAssignments?api-version={ComplianceAzureRuntimeRules.RoleAssignmentsApiVersion}");

            await ComplianceAzureCollectorSupport
                .WalkCollectionAsync(
                    _api,
                    context.Connection,
                    RequiredActions,
                    context.Execution,
                    start,
                    async (
                        assignment,
                        token) =>
                    {
                        await AcceptAssignmentAsync(
                            context,
                            subscriptionId,
                            assignment,
                            token);
                    },
                    cancellationToken);
        }

        return new();
    }

    private static async Task AcceptAssignmentAsync(
        ComplianceAzureCollectorContext context,
        Guid subscriptionId,
        JsonElement assignment,
        CancellationToken cancellationToken)
    {
        var assignmentId =
            ComplianceAzureCollectorSupport
                .RequiredString(
                    assignment,
                    "id",
                    "compliance.azure.role_assignment.id_required",
                    "Azure role assignment omitted its assignment ID.");

        if (
            !assignment.TryGetProperty(
                "properties",
                out var properties) ||
            properties.ValueKind !=
                JsonValueKind.Object)
        {
            throw ComplianceAzureCollectorSupport
                .Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.azure.role_assignment.properties_required",
                    "Azure role assignment omitted its properties.");
        }

        var principalId =
            ComplianceAzureCollectorSupport
                .RequiredGuid(
                    properties,
                    "principalId",
                    "compliance.azure.role_assignment.principal_invalid",
                    "Azure role assignment returned an invalid principal ID.");

        var roleDefinitionId =
            ComplianceAzureCollectorSupport
                .RequiredString(
                    properties,
                    "roleDefinitionId",
                    "compliance.azure.role_assignment.role_definition_required",
                    "Azure role assignment omitted its role definition ID.");

        var scope =
            ComplianceAzureCollectorSupport
                .RequiredString(
                    properties,
                    "scope",
                    "compliance.azure.role_assignment.scope_required",
                    "Azure role assignment omitted its assignment scope.");

        var updatedOn =
            ComplianceAzureCollectorSupport
                .OptionalUtc(
                    properties,
                    "updatedOn");

        var createdOn =
            ComplianceAzureCollectorSupport
                .OptionalUtc(
                    properties,
                    "createdOn");

        var payload =
            new ComplianceAzureRoleAssignmentObservationPayload
            {
                AssignmentId =
                    assignmentId,

                AssignmentName =
                    ComplianceAzureCollectorSupport
                        .OptionalString(
                            assignment,
                            "name",
                            500),

                SubscriptionId =
                    subscriptionId,

                PrincipalId =
                    principalId,

                PrincipalType =
                    ComplianceAzureCollectorSupport
                        .OptionalString(
                            properties,
                            "principalType",
                            200),

                RoleDefinitionId =
                    roleDefinitionId,

                RoleStableKey =
                    ComplianceAzureCollectorSupport
                        .RoleStableKey(
                            roleDefinitionId),

                Scope =
                    scope,

                ScopeType =
                    ComplianceAzureCollectorSupport
                        .ScopeType(
                            scope),

                ScopeDisplayName =
                    ComplianceAzureCollectorSupport
                        .ScopeDisplayName(
                            scope),

                Description =
                    ComplianceAzureCollectorSupport
                        .OptionalString(
                            properties,
                            "description",
                            4000),

                Condition =
                    ComplianceAzureCollectorSupport
                        .OptionalString(
                            properties,
                            "condition",
                            12000),

                ConditionVersion =
                    ComplianceAzureCollectorSupport
                        .OptionalString(
                            properties,
                            "conditionVersion",
                            100),

                CreatedOnUtc =
                    createdOn,

                UpdatedOnUtc =
                    updatedOn
            };

        var metadata =
            new
            {
                azureResourceSource =
                    "role-assignments",

                subscriptionId
            };

        await context.Sink.AcceptAsync(
            ComplianceAzureCollectorSupport
                .Observation(
                    ComplianceOperationsSourceObjectKinds
                        .AzureRoleAssignment,
                    assignmentId,
                    payload,
                    metadata,
                    updatedOn ??
                        createdOn,
                    "azure-rbac"),
            cancellationToken);
    }
}

public sealed record ComplianceAzureInventorySyncCommand(
    Guid TargetOrganizationId,
    string Mode,
    string IdempotencyKey,
    Guid? RequestedByUserId = null,
    Guid? ActorOrganizationId = null,
    string? AccessPath = null,
    string? Designation = null,
    Guid? AccessGrantId = null);

public sealed record ComplianceAzureInventorySyncResult(
    ComplianceAzureSyncResult Resources,
    ComplianceAzureSyncResult RoleAssignments,
    string RequestedMode,
    string EffectiveMode);

public sealed class
    ComplianceAzureInventorySyncCoordinatorTenantService
{
    private readonly
        ComplianceAzureInventoryOrchestratorTenantService
        _orchestrator;

    private readonly ComplianceAzureResourcesCollector
        _resources;

    private readonly ComplianceAzureRoleAssignmentsCollector
        _roleAssignments;

    public ComplianceAzureInventorySyncCoordinatorTenantService(
        ComplianceAzureInventoryOrchestratorTenantService orchestrator,
        ComplianceAzureResourcesCollector resources,
        ComplianceAzureRoleAssignmentsCollector roleAssignments)
    {
        _orchestrator =
            orchestrator ??
            throw new ArgumentNullException(
                nameof(orchestrator));

        _resources =
            resources ??
            throw new ArgumentNullException(
                nameof(resources));

        _roleAssignments =
            roleAssignments ??
            throw new ArgumentNullException(
                nameof(roleAssignments));
    }

    public async Task<ComplianceAzureInventorySyncResult>
        ExecuteAsync(
            TenantDbContext db,
            ComplianceAzureInventorySyncCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            command);

        if (
            command.TargetOrganizationId ==
                Guid.Empty)
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.azure.sync.target_required",
                "Target Organization is required.");
        }

        if (
            string.IsNullOrWhiteSpace(
                command.IdempotencyKey) ||
            command.IdempotencyKey.Trim().Length >
                170)
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.azure.sync.idempotency_invalid",
                "Azure synchronization idempotency key is invalid.");
        }

        var effectiveMode =
            EffectiveSnapshotMode(
                command.Mode);

        var prefix =
            command.IdempotencyKey.Trim();

        var resources =
            await _orchestrator.ExecuteAsync(
                db,
                new ComplianceAzureSyncCommand(
                    command.TargetOrganizationId,
                    ComplianceOperationsSourceKeys
                        .Azure,
                    effectiveMode,
                    $"{prefix}:resources",
                    command.RequestedByUserId,
                    command.ActorOrganizationId,
                    command.AccessPath,
                    command.Designation,
                    command.AccessGrantId),
                _resources,
                cancellationToken);

        var roleAssignments =
            await _orchestrator.ExecuteAsync(
                db,
                new ComplianceAzureSyncCommand(
                    command.TargetOrganizationId,
                    ComplianceOperationsSourceKeys
                        .Azure,
                    effectiveMode,
                    $"{prefix}:rbac",
                    command.RequestedByUserId,
                    command.ActorOrganizationId,
                    command.AccessPath,
                    command.Designation,
                    command.AccessGrantId),
                _roleAssignments,
                cancellationToken);

        return new(
            resources,
            roleAssignments,
            command.Mode,
            effectiveMode);
    }

    private static string EffectiveSnapshotMode(
        string mode) =>
        mode switch
        {
            ComplianceOperationsSyncModes.Full =>
                ComplianceOperationsSyncModes.Full,

            ComplianceOperationsSyncModes.Manual =>
                ComplianceOperationsSyncModes.Manual,

            /*
             * ARM resource and RBAC list operations are snapshot
             * contracts, not durable delta-feed contracts.
             */
            ComplianceOperationsSyncModes.Delta =>
                ComplianceOperationsSyncModes.Full,

            _ =>
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status422UnprocessableEntity,
                    "compliance.azure.sync.mode_invalid",
                    "Azure synchronization supports Full, Manual, or Delta intent.")
        };
}