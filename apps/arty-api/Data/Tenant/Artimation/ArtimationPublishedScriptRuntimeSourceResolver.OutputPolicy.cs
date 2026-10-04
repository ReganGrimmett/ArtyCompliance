using System.Data;
using System.Data.Common;
using System.Text.Json;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Artimation;

internal interface IArtimationPublishedOutputPolicySource
{
    Task<ArtimationPublishedOutputPolicyLease> AcquireOutputPolicyAsync(TenantDbContext targetDb,
        Guid target, ArtimationInvocationLease lease, ArtimationNativeActionRequest request, CancellationToken cancellationToken);
}

public sealed partial class ArtimationPublishedScriptRuntimeSourceResolver : IArtimationPublishedOutputPolicySource
{
    async Task<ArtimationPublishedOutputPolicyLease> IArtimationPublishedOutputPolicySource.AcquireOutputPolicyAsync(
        TenantDbContext targetDb, Guid target, ArtimationInvocationLease lease, ArtimationNativeActionRequest request, CancellationToken ct)
    {
        ArtimationConnectionRuntimeTenantScope? owner = null;
        IDbContextTransaction? transaction = null;
        try
        {
            if (request.PowerShell is not null) throw Invalid(); // no private bytes accepted from staging transport
            var before = await ReadProvenanceAsync(targetDb, target, lease, request, ct);
            await RequireOrganizationsAsync(target, before.Owner, ct);
            owner = await OpenPreparedDeliveryOwnerAsync(before.Owner, ct);
            if (ReferenceEquals(owner.Db, targetDb) || !owner.Db.Database.IsNpgsql() ||
                owner.Db.Database.CurrentTransaction is not null || owner.Db.ChangeTracker.HasChanges()) throw Invalid();
            transaction = await owner.Db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
            var definition = await owner.Db.ArtimationScriptDefinitions.FromSqlInterpolated(
                $"SELECT * FROM artimation_script_definitions WHERE \"Id\"={before.Inputs.ScriptDefinitionId} FOR SHARE").AsNoTracking().SingleAsync(ct);
            var version = await owner.Db.ArtimationScriptVersions.FromSqlInterpolated(
                $"SELECT * FROM artimation_script_versions WHERE \"Id\"={before.Inputs.ScriptVersionId} FOR SHARE").AsNoTracking().SingleAsync(ct);
            _ = await owner.Db.ArtimationScriptValidationSnapshots.FromSqlInterpolated(
                $"SELECT * FROM artimation_script_validation_snapshots WHERE \"Id\"={version.ValidationSnapshotId} FOR SHARE").AsNoTracking().SingleAsync(ct);
            _ = await owner.Db.ArtimationScriptTestSnapshots.FromSqlInterpolated(
                $"SELECT * FROM artimation_script_test_snapshots WHERE \"Id\"={version.TestSnapshotId} FOR SHARE").AsNoTracking().SingleAsync(ct);
            var policy = await new ArtimationScriptTenantService(owner.Db, protector).RequireVerifiedOutputPolicyAsync(
                before.Owner, before.Inputs.ScriptDefinitionId, before.Inputs.ScriptVersionId, ct);
            if (policy.OwnerOrganizationId != before.Owner || policy.SourceType != before.Binding.RecipeSourceType ||
                policy.ScriptDefinitionId != before.Inputs.ScriptDefinitionId || policy.ScriptVersionId != before.Inputs.ScriptVersionId) throw Invalid();
            var after = await ReadProvenanceAsync(targetDb, target, lease, request, ct);
            if (after.Owner != before.Owner || after.Binding.BindingFingerprint != before.Binding.BindingFingerprint ||
                after.Inputs.ScriptDefinitionId != before.Inputs.ScriptDefinitionId || after.Inputs.ScriptVersionId != before.Inputs.ScriptVersionId) throw Invalid();
            await RequireOrganizationsAsync(target, after.Owner, ct);
            await RequireLivePublicationsAsync(owner.Db, after.Owner, [policy], ct);
            var result = new ArtimationPublishedOutputPolicyLease(owner, transaction, policy, request.NotAfterUtc);
            owner = null; transaction = null;
            return result;
        }
        catch (OperationCanceledException) { throw; }
        catch (ArtimationJobTenantException) { throw; }
        catch (Exception error) when (error is DbException or ArtimationConnectionAuthorityUnavailableException) { throw Unavailable(); }
        catch (Exception error) when (error is ArtimationNotFoundException or ArtimationPolicyException or ArtimationValidationException or
            JsonException or ArgumentException or FormatException or InvalidOperationException or KeyNotFoundException) { throw Invalid(); }
        finally
        {
            try { if (transaction is not null) await transaction.DisposeAsync(); }
            finally { if (owner is not null && !ReferenceEquals(owner.Db, targetDb)) await owner.DisposeAsync(); }
        }
    }
}

// Original definition/version/approval rows remain locked through the joined current
// runner/Actor statement and target commit; all locks end before provider I/O.
internal sealed class ArtimationPublishedOutputPolicyLease(ArtimationConnectionRuntimeTenantScope owner,
    IDbContextTransaction transaction, ArtimationScriptPublishedVersionState policy, DateTime deadline) : IAsyncDisposable
{
    internal ArtimationScriptPublishedVersionState Policy => policy;
    private bool _disposed;
    internal void RequireHeld()
    {
        if (_disposed || !ReferenceEquals(owner.Db.Database.CurrentTransaction, transaction) || deadline <= DateTime.UtcNow)
            throw ArtimationRunnerLeaseOperationAuthority.Denied();
    }
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return; _disposed = true;
        try { await transaction.DisposeAsync(); }
        finally { await owner.DisposeAsync(); }
    }
}
internal sealed class ArtimationPublishedOutputPolicyUnavailable : IArtimationPublishedOutputPolicySource
{
    internal static ArtimationPublishedOutputPolicyUnavailable Instance { get; } = new();
    public Task<ArtimationPublishedOutputPolicyLease> AcquireOutputPolicyAsync(TenantDbContext db, Guid target,
        ArtimationInvocationLease lease, ArtimationNativeActionRequest request, CancellationToken ct) =>
        throw new ArtimationJobTenantException(503, "artimation.output_stage.policy_unavailable", "Governed output authority is unavailable.");
}