using System.Text.Json;
using System.Text.Json.Serialization;
using Arty.Api.Data;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Artimation;

/// <summary>Immutable server-created provenance. The existing Connection hash covers this envelope.</summary>
public sealed record ArtimationConnectionSourceAdmission(
    int SchemaVersion,
    string Kind,
    Guid TargetOrganizationId,
    Guid SourceId,
    Guid SourceVersionId,
    int SourceVersionNumber,
    Guid SourceConcurrencyToken,
    string SourceRequestFingerprint,
    Guid IdentityProviderId,
    Guid EnterpriseApplicationId,
    Guid ServicePrincipalId,
    Guid DirectoryTenantId,
    Guid ClientId,
    string CloudEnvironment,
    string AuthorityIssuer,
    Guid SourceConnectionId,
    Guid SourceConnectionVersionId,
    string SourceConnectionFingerprint);

/// <summary>SERVER-ONLY execution state. Draft contains private metadata and an opaque credential reference; never return it from an API.</summary>
public sealed record ArtimationConnectionRuntimeState(
    ArtimationConnectionVersionDescriptor Descriptor,
    ArtimationConnectionVersionDraft Draft,
    ArtimationConnectionSourceAdmission? SourceAdmission, ArtimationMicrosoftDirectoryAdmission? MicrosoftDirectory = null);

public interface IArtimationConnectionExecutionAuthority
{
    Task<ArtimationConnectionRuntimeState> RequireAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        string? expectedFingerprint = null, CancellationToken cancellationToken = default);

    Task<ArtimationConnectionAuthorityLease> AcquireAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        string? expectedFingerprint = null, CancellationToken cancellationToken = default);

    Task<ArtimationConnectionRuntimeState> ReloadAsync(
        Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        string? expectedFingerprint = null, CancellationToken cancellationToken = default);
}

public interface IArtimationConnectionSourceAdmissionAuthority
{
    Task<ArtimationConnectionApprovedSourceState> RequireSourceAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid sourceId, Guid sourceVersionId,
        Guid destinationConnectionId, CancellationToken cancellationToken = default);

    /// <summary>Always acquires live source/IdP/Organization and anchor fences, including legacy anchors.</summary>
    Task<ArtimationConnectionSourceAuthorityLease> AcquireSourceAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid sourceId, Guid sourceVersionId,
        Guid destinationConnectionId, CancellationToken cancellationToken = default);
}

/// <summary>SERVER-ONLY immutable snapshot; no credential bytes are resolved by admission.</summary>
public sealed record ArtimationConnectionApprovedSourceState(
    string ApplicationName,
    ArtimationConnectionSourceAdmission Admission,
    ArtimationConnectionRuntimeState Anchor)
{
    public ArtimationConnectionVersionDraft ToDraft() => Anchor.Draft with
    {
        MetadataJson = ArtimationConnectionSourceMetadata.Attach(Anchor.Draft.MetadataJson, Admission)
    };
}

public sealed record ArtimationConnectionSourceOption(
    Guid SourceId,
    Guid SourceVersionId,
    int SourceVersionNumber,
    string ApplicationName,
    Guid DirectoryTenantId,
    string CloudEnvironment);

public sealed record ArtimationConnectionSourceListResult(
    int Skip, int Take, int TotalCount, IReadOnlyList<ArtimationConnectionSourceOption> Items);

public sealed record ArtimationConnectionSourceValidationResult(
    Guid ConnectionId, Guid SourceId, Guid SourceVersionId,
    string Fingerprint, bool ConfigurationValid, string ConnectivityStatus);

public sealed record PublishArtimationConnectionFromSourceCommand(
    Guid TargetOrganizationId,
    Guid ConnectionId,
    Guid ExpectedConcurrencyToken,
    Guid SourceId,
    Guid SourceVersionId,
    ArtimationActorContext Actor);

/// <summary>
/// Fences own their transactions. Caller transactions are never committed or rolled back.
/// A source-admitted write fence rejects an existing caller tenant transaction before mutation.
/// Commit commits the owned tenant transaction; central read locks remain until disposal.
/// </summary>
public sealed class ArtimationConnectionAuthorityLease : IAsyncDisposable
{
    private readonly IArtimationConnectionAuthorityFence? _fence;
    public ArtimationConnectionRuntimeState State { get; }
    public bool IsCommitted { get; private set; }
    internal bool IsDisposed { get; private set; }
    public bool OwnsTenantTransaction => _fence?.OwnsTenantTransaction ?? false;
    // Trusted server-only proof: only a real source authority fence can establish this lock.
    internal bool HoldsTargetOrganizationFence => !IsDisposed && _fence is not null && State.SourceAdmission is not null;

    internal ArtimationConnectionAuthorityLease(
        ArtimationConnectionRuntimeState state, IArtimationConnectionAuthorityFence? fence)
    {
        State = state;
        _fence = fence;
    }

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (IsDisposed) throw new ArtimationPolicyException("artimation.connection.source.authority_released",
            "The Connection execution authority has been released.");
        if (IsCommitted) return;
        cancellationToken.ThrowIfCancellationRequested();
        if (_fence is not null) await _fence.CommitAsync(cancellationToken);
        IsCommitted = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (IsDisposed) return;
        IsDisposed = true;
        if (_fence is not null) await _fence.DisposeAsync();
    }
}

public sealed class ArtimationConnectionSourceAuthorityLease : IArtimationConnectionOperationLease
{
    private readonly IArtimationConnectionAuthorityFence _fence;
    public ArtimationConnectionApprovedSourceState Source { get; }
    public bool IsCommitted { get; private set; }
    public bool OwnsTenantTransaction => _fence.OwnsTenantTransaction;

    internal ArtimationConnectionSourceAuthorityLease(
        ArtimationConnectionApprovedSourceState source, IArtimationConnectionAuthorityFence fence)
    {
        Source = source;
        _fence = fence;
    }

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (IsCommitted) return;
        cancellationToken.ThrowIfCancellationRequested();
        await _fence.CommitAsync(cancellationToken);
        IsCommitted = true;
    }

    public ValueTask DisposeAsync() => _fence.DisposeAsync();
}

internal interface IArtimationConnectionAuthorityFence : IAsyncDisposable
{
    bool OwnsTenantTransaction { get; }
    Task CommitAsync(CancellationToken cancellationToken);
}

public interface IArtimationConnectionControlPlaneScopeFactory
{
    Task<ArtimationConnectionControlPlaneScope> OpenAsync(CancellationToken cancellationToken = default);
}

public sealed class ArtimationConnectionControlPlaneScope : IAsyncDisposable
{
    private readonly IAsyncDisposable _owner;
    public ArtyDbContext Db { get; }

    public ArtimationConnectionControlPlaneScope(ArtyDbContext db, IAsyncDisposable owner)
    {
        Db = db ?? throw new ArgumentNullException(nameof(db));
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
    }

    public ValueTask DisposeAsync() => _owner.DisposeAsync();
}

/// <summary>Identifier-only trusted runtime boundary; production resolves only existing canonical target data authority.</summary>
public interface IArtimationConnectionRuntimeTenantScopeFactory
{
    Task<ArtimationConnectionRuntimeTenantScope> OpenAsync(
        Guid targetOrganizationId, CancellationToken cancellationToken = default);
}

public sealed class ArtimationConnectionRuntimeTenantScope : IAsyncDisposable
{
    private readonly IAsyncDisposable _owner;
    public TenantDbContext Db { get; }
    public ArtimationConnectionRuntimeTenantScope(TenantDbContext db, IAsyncDisposable owner)
    {
        Db = db ?? throw new ArgumentNullException(nameof(db));
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
    }
    public ValueTask DisposeAsync() => _owner.DisposeAsync();
}
public sealed class ArtimationConnectionAuthorityUnavailableException : Exception
{
    public int StatusCode => 503;
    public string Code => "artimation.connection.source.authority_unavailable";
    public ArtimationConnectionAuthorityUnavailableException()
        : base("Approved Connection source authority is unavailable.") { }
}
public static class ArtimationConnectionSourceMetadata
{
    public const string Root = "source";
    public const string Kind = "ApprovedMicrosoftEnterpriseApplication";
    public const int SchemaVersion = 1;
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 32
    };

    public static string Attach(string anchorMetadataJson, ArtimationConnectionSourceAdmission admission)
    {
        Validate(admission);
        try
        {
            using var document = JsonDocument.Parse(anchorMetadataJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object) throw Invalid();
            ValidatePropertyNames(document.RootElement);
            var tenantFound = false;
            var clientFound = false;
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream))
            {
                writer.WriteStartObject();
                foreach (var property in document.RootElement.EnumerateObject())
                {
                    if (string.Equals(property.Name, Root, StringComparison.OrdinalIgnoreCase)) throw Invalid();
                    if (string.Equals(property.Name, "directoryTenantId", StringComparison.OrdinalIgnoreCase))
                    {
                        if (property.Name != "directoryTenantId" || tenantFound ||
                            !MatchesGuid(property.Value, admission.DirectoryTenantId)) throw Invalid();
                        tenantFound = true;
                    }
                    if (string.Equals(property.Name, "clientId", StringComparison.OrdinalIgnoreCase))
                    {
                        if (property.Name != "clientId" || clientFound ||
                            !MatchesGuid(property.Value, admission.ClientId)) throw Invalid();
                        clientFound = true;
                    }
                    property.WriteTo(writer);
                }
                if (!tenantFound || !clientFound) throw Invalid();
                writer.WritePropertyName(Root);
                JsonSerializer.Serialize(writer, admission, Options);
                writer.WriteEndObject();
            }
            return ArtimationFingerprint.CanonicalizeJson(System.Text.Encoding.UTF8.GetString(stream.ToArray()));
        }
        catch (JsonException) { throw Invalid(); }
        catch (ArgumentException) { throw Invalid(); }
    }

    private static bool MatchesGuid(JsonElement value, Guid expected) =>
        value.ValueKind == JsonValueKind.String && Guid.TryParse(value.GetString(), out var parsed) && parsed == expected;

    private static void ValidatePropertyNames(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in value.EnumerateObject())
            {
                if (!names.Add(property.Name)) throw Invalid();
                ValidatePropertyNames(property.Value);
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in value.EnumerateArray()) ValidatePropertyNames(item);
        }
    }

    public static ArtimationConnectionSourceAdmission? Read(string metadataJson)
    {
        try
        {
            using var document = JsonDocument.Parse(metadataJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object) throw Invalid();
            JsonElement? envelope = null;
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (!string.Equals(property.Name, Root, StringComparison.OrdinalIgnoreCase)) continue;
                if (property.Name != Root || envelope.HasValue) throw Invalid();
                envelope = property.Value;
            }
            if (!envelope.HasValue) return null;
            if (envelope.Value.ValueKind != JsonValueKind.Object) throw Invalid();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in envelope.Value.EnumerateObject())
            {
                if (!names.Add(property.Name)) throw Invalid();
            }
            var admission = envelope.Value.Deserialize<ArtimationConnectionSourceAdmission>(Options)
                ?? throw Invalid();
            Validate(admission);
            return admission;
        }
        catch (JsonException) { throw Invalid(); }
        catch (ArgumentException) { throw Invalid(); }
    }

    private static void Validate(ArtimationConnectionSourceAdmission value)
    {
        if (value.SchemaVersion != SchemaVersion || value.Kind != Kind ||
            value.TargetOrganizationId == Guid.Empty || value.SourceId == Guid.Empty ||
            value.SourceVersionId == Guid.Empty || value.SourceVersionNumber < 1 ||
            value.SourceConcurrencyToken == Guid.Empty || value.IdentityProviderId == Guid.Empty ||
            value.EnterpriseApplicationId == Guid.Empty || value.ServicePrincipalId == Guid.Empty ||
            value.DirectoryTenantId == Guid.Empty || value.ClientId == Guid.Empty ||
            value.SourceConnectionId == Guid.Empty || value.SourceConnectionVersionId == Guid.Empty ||
            !ArtimationGovernanceRules.IsSha256(value.SourceRequestFingerprint) ||
            !ArtimationGovernanceRules.IsSha256(value.SourceConnectionFingerprint) ||
            string.IsNullOrWhiteSpace(value.CloudEnvironment) ||
            string.IsNullOrWhiteSpace(value.AuthorityIssuer) || value.AuthorityIssuer.Length > 500)
            throw Invalid();
    }

    private static ArtimationPolicyException Invalid() => new(
        "artimation.connection.source.invalid", "Connection source provenance is invalid or unsupported.");
}
