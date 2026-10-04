using System.Data;
using System.Data.Common;
using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Artimation;

internal interface IArtimationPublishedScriptDeliveryFenceSource
{
    Task<ArtimationPublishedScriptDeliveryFence> AcquireDeliveriesAsync(TenantDbContext targetDb, Guid target,
        ArtimationInvocationLease lease, IReadOnlyList<ArtimationNativeActionRequest> requests, CancellationToken cancellationToken);
}

public sealed partial class ArtimationPublishedScriptRuntimeSourceResolver : IArtimationPublishedScriptDeliveryFenceSource
{
    async Task<ArtimationPublishedScriptDeliveryFence> IArtimationPublishedScriptDeliveryFenceSource.AcquireDeliveriesAsync(
        TenantDbContext targetDb, Guid target, ArtimationInvocationLease lease, IReadOnlyList<ArtimationNativeActionRequest> requests,
        CancellationToken cancellationToken)
    {
        ArtimationConnectionRuntimeTenantScope? owner = null;
        IDbContextTransaction? transaction = null;
        try
        {
            if (requests.Count is < 1 or > 128) throw Invalid();
            var provenances = new List<Provenance>();
            foreach (var request in requests)
            {
                if (request is null || request.PowerShell is null) throw Invalid();
                provenances.Add(await ReadProvenanceAsync(targetDb, target, lease, request, cancellationToken));
            }
            var selectedOwner = provenances[0].Owner;
            if (provenances.Any(value => value.Owner != selectedOwner)) throw Invalid();
            await RequireOrganizationsAsync(target, selectedOwner, cancellationToken);
            owner = await OpenPreparedDeliveryOwnerAsync(selectedOwner, cancellationToken);
            if (ReferenceEquals(owner.Db, targetDb) || owner.Db.Database.CurrentTransaction is not null || owner.Db.ChangeTracker.HasChanges())
                throw Invalid();
            if (owner.Db.Database.IsRelational())
            {
                transaction = await owner.Db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
                var definitionIds = provenances.Select(value => value.Inputs.ScriptDefinitionId).Distinct().OrderBy(value => value).ToArray();
                var versionIds = provenances.Select(value => value.Inputs.ScriptVersionId).Distinct().OrderBy(value => value).ToArray();
                var definitions = await owner.Db.ArtimationScriptDefinitions.FromSqlInterpolated(
                    $"SELECT * FROM artimation_script_definitions WHERE \"Id\" = ANY({definitionIds}) ORDER BY \"Id\" FOR SHARE")
                    .AsNoTracking().ToArrayAsync(cancellationToken);
                var versions = await owner.Db.ArtimationScriptVersions.FromSqlInterpolated(
                    $"SELECT * FROM artimation_script_versions WHERE \"Id\" = ANY({versionIds}) ORDER BY \"Id\" FOR SHARE")
                    .AsNoTracking().ToArrayAsync(cancellationToken);
                if (definitions.Length != definitionIds.Length || versions.Length != versionIds.Length ||
                    definitions.Any(value => value.OwnerOrganizationId != selectedOwner) ||
                    versions.Any(value => !definitionIds.Contains(value.ScriptDefinitionId))) throw Invalid();
                var validationIds = versions.Select(value => value.ValidationSnapshotId).Distinct().OrderBy(value => value).ToArray();
                var testIds = versions.Select(value => value.TestSnapshotId).Distinct().OrderBy(value => value).ToArray();
                if ((await owner.Db.ArtimationScriptValidationSnapshots.FromSqlInterpolated(
                    $"SELECT * FROM artimation_script_validation_snapshots WHERE \"Id\" = ANY({validationIds}) ORDER BY \"Id\" FOR SHARE")
                    .AsNoTracking().ToArrayAsync(cancellationToken)).Length != validationIds.Length ||
                    (await owner.Db.ArtimationScriptTestSnapshots.FromSqlInterpolated(
                    $"SELECT * FROM artimation_script_test_snapshots WHERE \"Id\" = ANY({testIds}) ORDER BY \"Id\" FOR SHARE")
                    .AsNoTracking().ToArrayAsync(cancellationToken)).Length != testIds.Length) throw Invalid();
            }
            // Reuse the complete historical publication/content/contract/validation/test seal verifier on already prepared
            // plaintext. No unprotect, secret resolution, new owner selector or new historical approval requirement.
            await RequireDeliveryCoreAsync(targetDb, target, lease, requests, cancellationToken);
            var fence = new ArtimationPublishedScriptDeliveryFence(owner, transaction, selectedOwner,
                requests.Min(value => value.NotAfterUtc));
            owner = null; transaction = null;
            return fence;
        }
        catch (OperationCanceledException) { throw; }
        catch (ArtimationJobTenantException) { throw; }
        catch (Exception exception) when (exception is DbException or ArtimationConnectionAuthorityUnavailableException) { throw Unavailable(); }
        catch (ArtimationScriptProtectionException exception) { throw exception.StatusCode >= 500 ? Unavailable() : Invalid(); }
        catch (Exception exception) when (exception is ArtimationNotFoundException or ArtimationPolicyException or
            ArtimationValidationException or JsonException or ArgumentException or FormatException or InvalidOperationException or KeyNotFoundException)
        { throw Invalid(); }
        finally
        {
            try { if (transaction is not null) await transaction.DisposeAsync(); }
            finally { if (owner is not null && !ReferenceEquals(owner.Db, targetDb)) await owner.DisposeAsync(); }
        }
    }
}

/// <summary>Private owner metadata locks remain held across the final joined central operation authority read.</summary>
internal sealed class ArtimationPublishedScriptDeliveryFence(ArtimationConnectionRuntimeTenantScope owner,
    IDbContextTransaction? transaction, Guid ownerOrganizationId, DateTime notAfterUtc) : IAsyncDisposable
{
    internal Guid OwnerOrganizationId => ownerOrganizationId;
    internal void RequireReturnTime()
    {
        if (notAfterUtc.Kind != DateTimeKind.Utc || notAfterUtc <= DateTime.UtcNow)
            throw new ArtimationJobTenantException(409, "artimation.script.runtime.source_authority_invalid",
                "The exact published Script and live target invocation authority are unavailable for delivery.");
    }
    public async ValueTask DisposeAsync()
    {
        try { if (transaction is not null) await transaction.DisposeAsync(); }
        finally { await owner.DisposeAsync(); }
    }
}
