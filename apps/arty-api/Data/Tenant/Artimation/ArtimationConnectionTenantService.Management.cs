using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationConnectionTenantService
{
    private const int MaximumManagementPageSize = 100;
    private const int MaximumManagementQueryLength = 256;

    private static readonly IReadOnlyList<string> ManagementStatuses =
        new[]
        {
            ArtimationConnectionStatuses.Draft,
            ArtimationConnectionStatuses.Active,
            ArtimationConnectionStatuses.Disabled,
            ArtimationConnectionStatuses.Retired
        };

    public async Task<ArtimationConnectionListResult> ListAsync(
        Guid targetOrganizationId,
        ArtimationActorContext actor,
        int skip = 0,
        int take = 25,
        string? query = null,
        string? status = null,
        string? serviceType = null,
        CancellationToken cancellationToken = default)
    {
        ArtimationGovernanceRules.ValidateExecutionActor(actor, targetOrganizationId);
        ValidateManagementPage(skip, take);

        var search = NormalizeManagementQuery(query);
        var selectedStatus = NormalizeManagementStatus(status);
        var selectedService = string.IsNullOrWhiteSpace(serviceType)
            ? null
            : ArtimationGovernanceRules.NormalizeServiceType(serviceType);
        var connections = _db.ArtimationConnections.AsNoTracking()
            .Where(value => value.TargetOrganizationId == targetOrganizationId);

        if (search is not null)
        {
            connections = connections.Where(value =>
                value.Key.Contains(search) || value.ServiceType.Contains(search));
        }
        if (selectedStatus is not null)
        {
            connections = connections.Where(value => value.Status == selectedStatus);
        }
        if (selectedService is not null)
        {
            connections = connections.Where(value => value.ServiceType == selectedService);
        }

        var totalCount = await connections.CountAsync(cancellationToken);
        var items = await connections.OrderBy(value => value.Key)
            .ThenBy(value => value.Id).Skip(skip).Take(take)
            .ToArrayAsync(cancellationToken);
        return new(skip, take, totalCount, items.Select(State).ToArray());
    }

    public async Task<ArtimationConnectionState> GetAsync(
        Guid targetOrganizationId,
        Guid connectionId,
        ArtimationActorContext actor,
        CancellationToken cancellationToken = default)
    {
        var connection = await GetScopedConnectionAsync(
            targetOrganizationId, connectionId, actor, cancellationToken);
        return State(connection);
    }

    public async Task<ArtimationConnectionVersionListResult> HistoryAsync(
        Guid targetOrganizationId,
        Guid connectionId,
        ArtimationActorContext actor,
        int skip = 0,
        int take = 25,
        CancellationToken cancellationToken = default)
    {
        ValidateManagementPage(skip, take);
        var connection = await GetScopedConnectionAsync(
            targetOrganizationId, connectionId, actor, cancellationToken);
        var versions = _db.ArtimationConnectionVersions.AsNoTracking()
            .Where(value => value.ArtimationConnectionId == connection.Id);
        var totalCount = await versions.CountAsync(cancellationToken);
        var items = await versions.OrderByDescending(value => value.VersionNumber)
            .ThenBy(value => value.Id).Skip(skip).Take(take)
            .ToArrayAsync(cancellationToken);
        return new(connection.Id, skip, take, totalCount,
            items.Select(value => Descriptor(connection, value)).ToArray());
    }

    public async Task<ArtimationConnectionVersionDescriptor> GetVersionAsync(
        Guid targetOrganizationId,
        Guid connectionId,
        Guid versionId,
        ArtimationActorContext actor,
        CancellationToken cancellationToken = default)
    {
        var connection = await GetScopedConnectionAsync(
            targetOrganizationId, connectionId, actor, cancellationToken);
        var version = await _db.ArtimationConnectionVersions.AsNoTracking()
            .SingleOrDefaultAsync(value => value.Id == versionId &&
                value.ArtimationConnectionId == connection.Id, cancellationToken)
            ?? throw new ArtimationNotFoundException(
                "Artimation Connection version was not found.");
        return Descriptor(connection, version);
    }

    public async Task<ArtimationConnectionConfigurationValidationResult>
        ValidateConfigurationAsync(
            Guid targetOrganizationId,
            Guid connectionId,
            ArtimationConnectionVersionDraft draft,
            ArtimationActorContext actor,
            CancellationToken cancellationToken = default)
    {
        var connection = await GetScopedConnectionAsync(
            targetOrganizationId, connectionId, actor, cancellationToken);
        var normalized = NormalizePublicConfiguration(connection.ServiceType, draft);
        return new(connection.Id,
            ArtimationFingerprint.ComputeConnection(connection.ServiceType, normalized),
            true, "ConnectivityNotTested");
    }

    /// <summary>
    /// Public authoring admits only configurations without credential authority.
    /// Trusted Step 240 callers retain the existing internal publication contract.
    /// </summary>
    public async Task<ArtimationConnectionVersionDescriptor> PublishPublicVersionAsync(
        Guid targetOrganizationId,
        PublishArtimationConnectionVersionCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var connection = await GetScopedConnectionAsync(
            targetOrganizationId, command.ConnectionId, command.Actor, cancellationToken);
        var normalized = NormalizePublicConfiguration(connection.ServiceType, command.Draft);
        return await PublishVersionAsync(command with { Draft = normalized }, cancellationToken);
    }

    private async Task<ArtimationConnection> GetScopedConnectionAsync(
        Guid targetOrganizationId,
        Guid connectionId,
        ArtimationActorContext actor,
        CancellationToken cancellationToken)
    {
        ArtimationGovernanceRules.ValidateExecutionActor(actor, targetOrganizationId);
        return await _db.ArtimationConnections.AsNoTracking()
            .SingleOrDefaultAsync(value => value.Id == connectionId &&
                value.TargetOrganizationId == targetOrganizationId, cancellationToken)
            ?? throw new ArtimationNotFoundException("Artimation Connection was not found.");
    }

    private static void ValidateManagementPage(int skip, int take)
    {
        if (skip < 0 || take is < 1 or > MaximumManagementPageSize)
        {
            throw new ArtimationPolicyException(
                "artimation.connection.page.invalid",
                "Use a nonnegative skip and a page size between 1 and 100.");
        }
    }

    private static string? NormalizeManagementQuery(string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return null;
        var value = query.Trim();
        if (value.Length > MaximumManagementQueryLength)
        {
            throw new ArtimationPolicyException(
                "artimation.connection.query.invalid",
                "Connection search must contain at most 256 characters.");
        }
        return value.ToLowerInvariant();
    }

    private static string? NormalizeManagementStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return null;
        return ManagementStatuses.FirstOrDefault(value =>
            string.Equals(value, status.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new ArtimationPolicyException(
                "artimation.connection.status.invalid",
                "Connection status must be Draft, Active, Disabled, or Retired.");
    }

    private static ArtimationConnectionVersionDraft NormalizePublicConfiguration(
        string serviceType,
        ArtimationConnectionVersionDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (draft.CredentialReference is not null)
        {
            throw new ArtimationPolicyException(
                "artimation.connection.credential.admission_required",
                "Public Connection configuration cannot supply a credential reference.");
        }
        if (!string.Equals(draft.AuthenticationMode?.Trim(),
            ArtimationAuthenticationModes.None, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArtimationPolicyException(
                "artimation.connection.authentication.admission_required",
                "Credential-bearing authentication requires governed source admission.");
        }
        var normalized = ArtimationGovernanceRules.NormalizeConnectionDraft(serviceType, draft);
        using var metadata = JsonDocument.Parse(normalized.MetadataJson);
        InspectPublicMetadata(metadata.RootElement);
        return normalized;
    }

    private static void InspectPublicMetadata(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                var name = new string(property.Name.Where(char.IsLetterOrDigit)
                    .Select(char.ToLowerInvariant).ToArray());
                if (IsPublicAuthorityMetadataName(name))
                {
                    throw new ArtimationPolicyException(
                        "artimation.connection.metadata.admission_required",
                        "Public Connection metadata cannot supply credential or source identity authority.");
                }
                InspectPublicMetadata(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray()) InspectPublicMetadata(item);
        }
        else if (element.ValueKind == JsonValueKind.String &&
            (element.GetString() ?? string.Empty).Contains("secretref:", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArtimationPolicyException(
                "artimation.connection.metadata.admission_required",
                "Public Connection metadata cannot supply an opaque credential reference.");
        }
    }

    private static bool IsPublicAuthorityMetadataName(string name) =>
        name.Contains("credential", StringComparison.Ordinal) ||
        name.Contains("secret", StringComparison.Ordinal) ||
        name.Contains("authentication", StringComparison.Ordinal) ||
        name.Contains("identity", StringComparison.Ordinal) ||
        name.Contains("authority", StringComparison.Ordinal) ||
        name.Contains("issuer", StringComparison.Ordinal) ||
        name.Contains("tenantid", StringComparison.Ordinal) ||
        name.Contains("organizationid", StringComparison.Ordinal) ||
        name.Contains("clientid", StringComparison.Ordinal) ||
        name.Contains("applicationid", StringComparison.Ordinal) ||
        name.Contains("serviceprincipal", StringComparison.Ordinal) ||
        name.Contains("connectionid", StringComparison.Ordinal) ||
        name.Contains("connectionversion", StringComparison.Ordinal) ||
        name.Contains("sourceid", StringComparison.Ordinal) ||
        name.Contains("sourceversion", StringComparison.Ordinal) ||
        name.Contains("enrollment", StringComparison.Ordinal) ||
        name is "authmode" or "token" or "certificate" or "source" or "connection";

    internal static ArtimationConnectionVersionDraft ReadVerifiedDraft(
        ArtimationConnection connection,
        ArtimationConnectionVersion version)
    {
        try
        {
            if (!ArtimationGovernanceRules.IsSha256(version.Fingerprint) ||
                version.ArtimationConnectionId != connection.Id)
            {
                throw InvalidPersistedFingerprint();
            }
            var draft = ArtimationGovernanceRules.NormalizeConnectionDraft(
                connection.ServiceType,
                new ArtimationConnectionVersionDraft(
                    version.CloudEnvironment,
                    version.AuthenticationMode,
                    version.CredentialReference,
                    ReadPersistedPolicyArray(version.ApprovedHostsJson),
                    ReadPersistedPolicyArray(version.ApprovedScopesJson),
                    ReadPersistedPolicyArray(version.ApprovedFileRootsJson),
                    ReadPersistedPolicyArray(version.ApprovedRegistryRootsJson),
                    version.MetadataJson));
            if (!string.Equals(version.Fingerprint,
                ArtimationFingerprint.ComputeConnection(connection.ServiceType, draft),
                StringComparison.Ordinal))
            {
                throw InvalidPersistedFingerprint();
            }
            return draft;
        }
        catch (ArtimationValidationException)
        {
            throw InvalidPersistedFingerprint();
        }
        catch (JsonException)
        {
            throw InvalidPersistedFingerprint();
        }
        catch (ArgumentException)
        {
            throw InvalidPersistedFingerprint();
        }
    }

    private static IReadOnlyList<string> ReadPersistedPolicyArray(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw InvalidPersistedFingerprint();
        }
        var values = new List<string>();
        foreach (var item in document.RootElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String) throw InvalidPersistedFingerprint();
            values.Add(item.GetString()!);
        }
        return values;
    }

    private static ArtimationPolicyException InvalidPersistedFingerprint() =>
        new("artimation.connection.fingerprint.invalid",
            "Persisted Artimation Connection version policy does not match its immutable fingerprint.");
}
