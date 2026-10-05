using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

/// <summary>Pure tenant integrity checks. Source liveness is enforced separately; historical descriptor reads remain independent.</summary>
internal static class ArtimationConnectionRuntimeStateReader
{
    public static async Task<ArtimationConnectionRuntimeState> LoadAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        string? expectedFingerprint, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        if (targetOrganizationId == Guid.Empty || connectionId == Guid.Empty || connectionVersionId == Guid.Empty)
            throw Invalid();
        var version = await db.ArtimationConnectionVersions.AsNoTracking().Include(value => value.Connection)
            .SingleOrDefaultAsync(value => value.Id == connectionVersionId &&
                value.ArtimationConnectionId == connectionId &&
                value.Connection.TargetOrganizationId == targetOrganizationId, cancellationToken)
            ?? throw new ArtimationNotFoundException("Connection version was not found in this Target Organization.");
        if (version.Connection.Status != ArtimationConnectionStatuses.Active ||
            version.Connection.CurrentPublishedVersionNumber != version.VersionNumber ||
            version.VersionNumber < 1 || !ArtimationGovernanceRules.IsSha256(version.Fingerprint) ||
            (expectedFingerprint is not null && !string.Equals(expectedFingerprint, version.Fingerprint, StringComparison.Ordinal)))
            throw Invalid();
        try
        {
            var draft = ArtimationConnectionTenantService.ReadVerifiedDraft(version.Connection, version);
            var descriptor = new ArtimationConnectionVersionDescriptor(version.ArtimationConnectionId, version.Id,
                targetOrganizationId, version.VersionNumber, version.Connection.ServiceType,
                draft.CloudEnvironment, draft.AuthenticationMode, version.Fingerprint,
                draft.ApprovedHosts, draft.ApprovedScopes, draft.ApprovedFileRoots, draft.ApprovedRegistryRoots);
            var directory=ArtimationMicrosoftDirectoryMetadata.Read(draft.MetadataJson);
            if(directory is not null){ArtimationMicrosoftDirectoryMetadata.RequireDraft(version.Connection.ServiceType,draft,directory);if(directory.TargetOrganizationId!=targetOrganizationId)throw Invalid();}
            return new(descriptor, draft, ArtimationConnectionSourceMetadata.Read(draft.MetadataJson),directory);
        }
        catch (ArtimationValidationException) { throw Invalid(); }
        catch (JsonException) { throw Invalid(); }
        catch (ArgumentException) { throw Invalid(); }
    }

    private static ArtimationPolicyException Invalid() => new(
        "artimation.connection.execution.invalid", "Connection execution authority is not current or internally consistent.");
}

/// <summary>Compatibility is fail closed: an admitted version can never execute without the live authority implementation.</summary>
public sealed class ArtimationConnectionExecutionAuthorityUnavailable : IArtimationConnectionExecutionAuthority
{
    public static ArtimationConnectionExecutionAuthorityUnavailable Instance { get; } = new();
    private ArtimationConnectionExecutionAuthorityUnavailable() { }

    public async Task<ArtimationConnectionRuntimeState> RequireAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        string? expectedFingerprint = null, CancellationToken cancellationToken = default)
    {
        var state = await ArtimationConnectionRuntimeStateReader.LoadAsync(db, targetOrganizationId,
            connectionId, connectionVersionId, expectedFingerprint, cancellationToken);
        if (state.SourceAdmission is not null || state.MicrosoftDirectory is not null) throw new ArtimationConnectionAuthorityUnavailableException();
        return state;
    }

    public async Task<ArtimationConnectionAuthorityLease> AcquireAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        string? expectedFingerprint = null, CancellationToken cancellationToken = default) =>
        new(await RequireAsync(db, targetOrganizationId, connectionId, connectionVersionId,
            expectedFingerprint, cancellationToken), null);

    public Task<ArtimationConnectionRuntimeState> ReloadAsync(
        Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        string? expectedFingerprint = null, CancellationToken cancellationToken = default) =>
        throw new ArtimationConnectionAuthorityUnavailableException();
}
