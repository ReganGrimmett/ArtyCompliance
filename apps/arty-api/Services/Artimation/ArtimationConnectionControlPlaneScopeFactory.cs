using System.Data.Common;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Services.Artimation;

/// <summary>Each call uses the existing central DbContext registration in a new scope; no separate configuration or credentials.</summary>
public sealed class ArtimationConnectionControlPlaneScopeFactory(IServiceScopeFactory scopes)
    : IArtimationConnectionControlPlaneScopeFactory
{
    public async Task<ArtimationConnectionControlPlaneScope> OpenAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var scope = scopes.CreateAsyncScope();
        try
        {
            var db = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
            cancellationToken.ThrowIfCancellationRequested();
            return new(db, scope);
        }
        catch (Exception exception) when (exception is DbException or InvalidOperationException or ArgumentException)
        {
            await scope.DisposeAsync();
            throw new ArtimationConnectionAuthorityUnavailableException();
        }
        catch
        {
            await scope.DisposeAsync();
            throw;
        }
    }
}

public interface IArtimationConnectionTenantServiceFactory
{
    ArtimationConnectionTenantService Create(Arty.Api.Data.Tenant.TenantDbContext db);
}

/// <summary>Creates a tenant service with live server authority for approved Connection sources.</summary>
public sealed class ArtimationConnectionTenantServiceFactory(IArtimationConnectionExecutionAuthority authority)
    : IArtimationConnectionTenantServiceFactory
{
    public ArtimationConnectionTenantService Create(Arty.Api.Data.Tenant.TenantDbContext db) => new(db, authority);
}

/// <summary>Each identifier reload owns an independent service scope and canonical tenant context.</summary>
public sealed class ArtimationConnectionRuntimeTenantScopeFactory(IServiceScopeFactory scopes)
    : IArtimationConnectionRuntimeTenantScopeFactory
{
    public async Task<ArtimationConnectionRuntimeTenantScope> OpenAsync(
        Guid targetOrganizationId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (targetOrganizationId == Guid.Empty) throw new ArtimationConnectionAuthorityUnavailableException();
        var scope = scopes.CreateAsyncScope();
        Arty.Api.Data.Tenant.TenantDbContext? db = null;
        try
        {
            var resolver = scope.ServiceProvider.GetRequiredService<TenantDbContextResolver>();
            db = await resolver.CreateForTrustedMaintenanceAsync(targetOrganizationId, cancellationToken);
            return new(db, new TenantScopeOwner(db, scope));
        }
        catch (Exception exception) when (exception is DbException or InvalidOperationException or ArgumentException)
        {
            try { if (db is not null) await db.DisposeAsync(); }
            finally { await scope.DisposeAsync(); }
            throw new ArtimationConnectionAuthorityUnavailableException();
        }
        catch
        {
            try { if (db is not null) await db.DisposeAsync(); }
            finally { await scope.DisposeAsync(); }
            throw;
        }
    }

    private sealed class TenantScopeOwner(Arty.Api.Data.Tenant.TenantDbContext db, AsyncServiceScope scope)
        : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try { await db.DisposeAsync(); }
            finally { await scope.DisposeAsync(); }
        }
    }
}