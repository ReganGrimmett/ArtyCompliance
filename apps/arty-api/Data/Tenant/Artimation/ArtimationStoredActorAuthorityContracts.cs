using Arty.Application.Security;

namespace Arty.Api.Data.Tenant.Artimation;

/// <summary>Identifier-only server authority. Persisted scheduling intent never stores or supplies a permission grant.</summary>
public interface IArtimationStoredActorAuthority
{
    Task<ArtimationStoredActorAuthorityLease> AcquireAsync(TenantDbContext targetDb, Guid targetOrganizationId,
        Guid scheduleId, Guid scheduleVersionId, string expectedScheduleFingerprint,
        ArtimationConnectionAuthorityLease connection, ArtimationPublishedRecipeAdmissionLease publication,
        CancellationToken cancellationToken = default);
}

public sealed class ArtimationStoredActorAuthorityException(int statusCode, string code) : Exception(
    "The stored schedule authorizer is unavailable for this exact Target and publication.")
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}

/// <summary>Fresh immutable context and owned read fences. Does not commit, acquire a tenant or issue a credential.</summary>
public sealed class ArtimationStoredActorAuthorityLease : IAsyncDisposable
{
    private readonly IReadOnlyList<IAsyncDisposable> _resources;
    private readonly Func<CancellationToken, Task> _requireForCommit;
    private bool _disposed;
    public ActiveSecurityContext Context { get; }
    internal bool IsDisposed => _disposed;
    internal ArtimationStoredActorAuthorityLease(ActiveSecurityContext context, IReadOnlyList<IAsyncDisposable> resources,
        Func<CancellationToken, Task> requireForCommit)
    {
        Context = context;
        _resources = resources;
        _requireForCommit = requireForCommit;
    }
    public Task RequireForCommitAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed) throw new ArtimationStoredActorAuthorityException(503, "artimation.schedule.actor.authority_released");
        cancellationToken.ThrowIfCancellationRequested();
        return _requireForCommit(cancellationToken);
    }
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        Exception? failure = null;
        foreach (var resource in _resources.Reverse())
        {
            try { await resource.DisposeAsync(); }
            catch (Exception exception) { failure ??= exception; }
        }
        if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }
}

public sealed class ArtimationStoredActorAuthorityUnavailable : IArtimationStoredActorAuthority
{
    public static ArtimationStoredActorAuthorityUnavailable Instance { get; } = new();
    private ArtimationStoredActorAuthorityUnavailable() { }
    public Task<ArtimationStoredActorAuthorityLease> AcquireAsync(TenantDbContext targetDb, Guid targetOrganizationId,
        Guid scheduleId, Guid scheduleVersionId, string expectedScheduleFingerprint,
        ArtimationConnectionAuthorityLease connection, ArtimationPublishedRecipeAdmissionLease publication,
        CancellationToken cancellationToken = default) => throw new ArtimationStoredActorAuthorityException(
            503, "artimation.schedule.actor.authority_unavailable");
}
