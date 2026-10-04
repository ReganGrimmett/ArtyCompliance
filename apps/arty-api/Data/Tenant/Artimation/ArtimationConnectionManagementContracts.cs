using Arty.Application.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record ArtimationConnectionListResult(
    int Skip,
    int Take,
    int TotalCount,
    IReadOnlyList<ArtimationConnectionState> Items);

public sealed record ArtimationConnectionVersionListResult(
    Guid ConnectionId,
    int Skip,
    int Take,
    int TotalCount,
    IReadOnlyList<ArtimationConnectionVersionDescriptor> Items);

/// <summary>Configuration validation performs no provider request or persistence.</summary>
public sealed record ArtimationConnectionConfigurationValidationResult(
    Guid ConnectionId,
    string Fingerprint,
    bool ConfigurationValid,
    string ConnectivityStatus);
