using System.Collections.Concurrent;
using System.Data;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Services.Artimation;

public sealed record ArtimationRunnerCapacityLeaseState(
    Guid Id,
    Guid RunnerRegistrationId,
    Guid RunnerInstanceId,
    Guid TargetOrganizationId,
    Guid JobId,
    Guid AttemptId,
    Guid LeaseToken,
    DateTime AcquiredAtUtc,
    DateTime LastRenewedAtUtc,
    DateTime ExpiresAtUtc,
    DateTime? ReleasedAtUtc,
    string? ReleaseReason,
    Guid ConcurrencyToken);

public sealed class
    ArtimationRunnerCapacityLeaseService
{
    private static readonly ConcurrentDictionary<
        Guid,
        SemaphoreSlim> LocalRunnerGates =
            new();

    private readonly ArtyDbContext _db;

    public ArtimationRunnerCapacityLeaseService(
        ArtyDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<
        ArtimationRunnerCapacityLeaseState?>
        TryAcquireAsync(
            Guid runnerInstanceId,
            Guid expectedRunnerConcurrencyToken,
            Guid targetOrganizationId,
            Guid jobId,
            Guid attemptId,
            Guid leaseToken,
            DateTime expiresAtUtc,
            CancellationToken cancellationToken = default)
    {
        ValidateIdentity(
            runnerInstanceId,
            targetOrganizationId,
            jobId,
            attemptId,
            leaseToken);

        if (
            expectedRunnerConcurrencyToken ==
                Guid.Empty)
        {
            throw new ArtimationDispatchException(
                "artimation.capacity.runner_token.invalid",
                "Runner concurrency token is required for capacity acquisition.");
        }

        var gate =
            LocalRunnerGates.GetOrAdd(
                runnerInstanceId,
                static _ =>
                    new SemaphoreSlim(
                        1,
                        1));

        await gate.WaitAsync(
            cancellationToken);

        try
        {
            var now =
                DateTime.UtcNow;

            if (expiresAtUtc <= now)
            {
                throw new ArtimationDispatchException(
                    "artimation.capacity.expiry.invalid",
                    "Capacity lease expiry must be in the future.");
            }

            IDbContextTransaction? transaction =
                null;

            try
            {
                if (_db.Database.IsRelational())
                {
                    transaction =
                        await _db.Database
                            .BeginTransactionAsync(
                                IsolationLevel.ReadCommitted,
                                cancellationToken);
                }

                var runner =
                    await LoadRunnerForUpdateAsync(
                        runnerInstanceId,
                        cancellationToken);

                if (
                    runner is null ||
                    !runner.IsEnabled ||
                    runner.ProtocolVersion !=
                        ArtimationProtocol.CurrentVersion ||
                    runner.LastHeartbeatAtUtc <
                        now.AddMinutes(-2) ||
                    runner.ConcurrencyToken !=
                        expectedRunnerConcurrencyToken)
                {
                    if (transaction is not null)
                    {
                        await transaction
                            .CommitAsync(
                                cancellationToken);
                    }

                    return null;
                }

                await ExpireStaleLeasesAsync(
                    runner.Id,
                    now,
                    cancellationToken);

                var existing =
                    await _db
                        .ArtimationRunnerCapacityLeases
                        .SingleOrDefaultAsync(
                            value =>
                                value.RunnerRegistrationId ==
                                    runner.Id &&
                                value.AttemptId ==
                                    attemptId,
                            cancellationToken);

                if (existing is not null)
                {
                    if (
                        existing.RunnerInstanceId !=
                            runnerInstanceId ||
                        existing.TargetOrganizationId !=
                            targetOrganizationId ||
                        existing.JobId !=
                            jobId ||
                        existing.LeaseToken !=
                            leaseToken)
                    {
                        throw new ArtimationDispatchException(
                            "artimation.capacity.identity_conflict",
                            "The Artimation attempt already identifies a different runner capacity reservation.");
                    }

                    if (
                        existing.ReleasedAtUtc
                            .HasValue ||
                        existing.ExpiresAtUtc <=
                            now)
                    {
                        if (transaction is not null)
                        {
                            await transaction
                                .CommitAsync(
                                    cancellationToken);
                        }

                        return null;
                    }

                    if (transaction is not null)
                    {
                        await transaction
                            .CommitAsync(
                                cancellationToken);
                    }

                    return State(existing);
                }

                var activeCount =
                    await _db
                        .ArtimationRunnerCapacityLeases
                        .AsNoTracking()
                        .CountAsync(
                            value =>
                                value.RunnerRegistrationId ==
                                    runner.Id &&
                                !value.ReleasedAtUtc
                                    .HasValue &&
                                value.ExpiresAtUtc >
                                    now,
                            cancellationToken);

                if (
                    activeCount >=
                        runner.MaxConcurrentJobs)
                {
                    if (transaction is not null)
                    {
                        await transaction
                            .CommitAsync(
                                cancellationToken);
                    }

                    return null;
                }

                var created =
                    new ArtimationRunnerCapacityLease
                    {
                        RunnerRegistrationId =
                            runner.Id,

                        RunnerInstanceId =
                            runner.RunnerInstanceId,

                        TargetOrganizationId =
                            targetOrganizationId,

                        JobId =
                            jobId,

                        AttemptId =
                            attemptId,

                        LeaseToken =
                            leaseToken,

                        AcquiredAtUtc =
                            now,

                        LastRenewedAtUtc =
                            now,

                        ExpiresAtUtc =
                            expiresAtUtc,

                        ConcurrencyToken =
                            Guid.NewGuid()
                    };

                _db.ArtimationRunnerCapacityLeases.Add(
                    created);

                await SaveAsync(
                    cancellationToken);

                if (transaction is not null)
                {
                    await transaction
                        .CommitAsync(
                            cancellationToken);
                }

                return State(created);
            }
            finally
            {
                if (transaction is not null)
                {
                    await transaction.DisposeAsync();
                }
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<bool> HasActiveLeaseAsync(
        Guid runnerInstanceId,
        Guid targetOrganizationId,
        Guid jobId,
        Guid attemptId,
        Guid leaseToken,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentity(
            runnerInstanceId, targetOrganizationId, jobId, attemptId, leaseToken);

        var now = DateTime.UtcNow;
        return await _db.ArtimationRunnerCapacityLeases
            .AsNoTracking()
            .AnyAsync(
                value => value.RunnerInstanceId == runnerInstanceId &&
                    value.TargetOrganizationId == targetOrganizationId &&
                    value.JobId == jobId &&
                    value.AttemptId == attemptId &&
                    value.LeaseToken == leaseToken &&
                    value.ReleasedAtUtc == null &&
                    value.ExpiresAtUtc > now,
                cancellationToken);
    }

    public async Task<bool> RenewAsync(
        Guid runnerInstanceId,
        Guid targetOrganizationId,
        Guid jobId,
        Guid attemptId,
        Guid leaseToken,
        DateTime newExpiresAtUtc,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentity(
            runnerInstanceId,
            targetOrganizationId,
            jobId,
            attemptId,
            leaseToken);

        var gate =
            LocalRunnerGates.GetOrAdd(
                runnerInstanceId,
                static _ =>
                    new SemaphoreSlim(
                        1,
                        1));

        await gate.WaitAsync(
            cancellationToken);

        try
        {
            var now =
                DateTime.UtcNow;

            if (newExpiresAtUtc <= now)
            {
                throw new ArtimationDispatchException(
                    "artimation.capacity.expiry.invalid",
                    "Renewed capacity lease expiry must be in the future.");
            }

            IDbContextTransaction? transaction =
                null;

            try
            {
                if (_db.Database.IsRelational())
                {
                    transaction =
                        await _db.Database
                            .BeginTransactionAsync(
                                IsolationLevel.ReadCommitted,
                                cancellationToken);
                }

                var runner =
                    await LoadRunnerForUpdateAsync(
                        runnerInstanceId,
                        cancellationToken);

                if (
                    runner is null ||
                    !runner.IsEnabled ||
                    runner.ProtocolVersion !=
                        ArtimationProtocol.CurrentVersion ||
                    runner.LastHeartbeatAtUtc <
                        now.AddMinutes(-2))
                {
                    if (transaction is not null)
                    {
                        await transaction
                            .CommitAsync(
                                cancellationToken);
                    }

                    return false;
                }

                var lease =
                    await _db
                        .ArtimationRunnerCapacityLeases
                        .SingleOrDefaultAsync(
                            value =>
                                value.RunnerRegistrationId ==
                                    runner.Id &&
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.JobId ==
                                    jobId &&
                                value.AttemptId ==
                                    attemptId,
                            cancellationToken);

                if (
                    lease is null ||
                    lease.ReleasedAtUtc.HasValue)
                {
                    if (transaction is not null)
                    {
                        await transaction
                            .CommitAsync(
                                cancellationToken);
                    }

                    return false;
                }

                if (lease.LeaseToken != leaseToken)
                {
                    throw new ArtimationDispatchException(
                        "artimation.capacity.lease.mismatch",
                        "Runner capacity lease token does not match the active attempt.");
                }

                if (lease.ExpiresAtUtc <= now)
                {
                    Release(
                        lease,
                        now,
                        "capacity.expired");

                    await SaveAsync(
                        cancellationToken);

                    if (transaction is not null)
                    {
                        await transaction
                            .CommitAsync(
                                cancellationToken);
                    }

                    return false;
                }

                lease.LastRenewedAtUtc =
                    now;

                lease.ExpiresAtUtc =
                    newExpiresAtUtc;

                lease.ConcurrencyToken =
                    Guid.NewGuid();

                await SaveAsync(
                    cancellationToken);

                if (transaction is not null)
                {
                    await transaction
                        .CommitAsync(
                            cancellationToken);
                }

                return true;
            }
            finally
            {
                if (transaction is not null)
                {
                    await transaction.DisposeAsync();
                }
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<bool> ReleaseAsync(
        Guid runnerInstanceId,
        Guid targetOrganizationId,
        Guid jobId,
        Guid attemptId,
        Guid leaseToken,
        string reason,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentity(
            runnerInstanceId,
            targetOrganizationId,
            jobId,
            attemptId,
            leaseToken);

        var gate =
            LocalRunnerGates.GetOrAdd(
                runnerInstanceId,
                static _ =>
                    new SemaphoreSlim(
                        1,
                        1));

        await gate.WaitAsync(
            cancellationToken);

        try
        {
            IDbContextTransaction? transaction =
                null;

            try
            {
                if (_db.Database.IsRelational())
                {
                    transaction =
                        await _db.Database
                            .BeginTransactionAsync(
                                IsolationLevel.ReadCommitted,
                                cancellationToken);
                }

                var runner =
                    await LoadRunnerForUpdateAsync(
                        runnerInstanceId,
                        cancellationToken);

                if (runner is null)
                {
                    if (transaction is not null)
                    {
                        await transaction
                            .CommitAsync(
                                cancellationToken);
                    }

                    return false;
                }

                var lease =
                    await _db
                        .ArtimationRunnerCapacityLeases
                        .SingleOrDefaultAsync(
                            value =>
                                value.RunnerRegistrationId ==
                                    runner.Id &&
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.JobId ==
                                    jobId &&
                                value.AttemptId ==
                                    attemptId,
                            cancellationToken);

                if (lease is null)
                {
                    if (transaction is not null)
                    {
                        await transaction
                            .CommitAsync(
                                cancellationToken);
                    }

                    return false;
                }

                if (lease.LeaseToken != leaseToken)
                {
                    throw new ArtimationDispatchException(
                        "artimation.capacity.lease.mismatch",
                        "Runner capacity lease token does not match the active attempt.");
                }

                if (!lease.ReleasedAtUtc.HasValue)
                {
                    Release(
                        lease,
                        DateTime.UtcNow,
                        NormalizeReleaseReason(
                            reason));

                    await SaveAsync(
                        cancellationToken);
                }

                if (transaction is not null)
                {
                    await transaction
                        .CommitAsync(
                            cancellationToken);
                }

                return true;
            }
            finally
            {
                if (transaction is not null)
                {
                    await transaction.DisposeAsync();
                }
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<
        ArtimationRunnerRegistration?>
        LoadRunnerForUpdateAsync(
            Guid runnerInstanceId,
            CancellationToken cancellationToken)
    {
        /*
         * The PostgreSQL row lock is the cross-process /
         * cross-instance concurrency boundary.
         *
         * The local SemaphoreSlim is only a same-process
         * optimization and deterministic InMemory test lock.
         */
        if (
            _db.Database.ProviderName?
                .Contains(
                    "Npgsql",
                    StringComparison.OrdinalIgnoreCase) ==
            true)
        {
            return
                await _db.ArtimationRunnerRegistrations
                    .FromSqlInterpolated(
                        $"""
                         SELECT *
                         FROM artimation_runner_registrations
                         WHERE "RunnerInstanceId" = {runnerInstanceId}
                         FOR UPDATE
                         """)
                    .SingleOrDefaultAsync(
                        cancellationToken);
        }

        return
            await _db.ArtimationRunnerRegistrations
                .SingleOrDefaultAsync(
                    value =>
                        value.RunnerInstanceId ==
                            runnerInstanceId,
                    cancellationToken);
    }

    private async Task ExpireStaleLeasesAsync(
        Guid runnerRegistrationId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var stale =
            await _db.ArtimationRunnerCapacityLeases
                .Where(
                    value =>
                        value.RunnerRegistrationId ==
                            runnerRegistrationId &&
                        !value.ReleasedAtUtc.HasValue &&
                        value.ExpiresAtUtc <=
                            nowUtc)
                .ToArrayAsync(
                    cancellationToken);

        foreach (var lease in stale)
        {
            Release(
                lease,
                nowUtc,
                "capacity.expired");
        }

        if (stale.Length > 0)
        {
            await SaveAsync(
                cancellationToken);
        }
    }

    private static void Release(
        ArtimationRunnerCapacityLease lease,
        DateTime nowUtc,
        string reason)
    {
        lease.ReleasedAtUtc =
            nowUtc;

        lease.ReleaseReason =
            reason;

        lease.ConcurrencyToken =
            Guid.NewGuid();
    }

    private static void ValidateIdentity(
        Guid runnerInstanceId,
        Guid targetOrganizationId,
        Guid jobId,
        Guid attemptId,
        Guid leaseToken)
    {
        if (
            runnerInstanceId == Guid.Empty ||
            targetOrganizationId == Guid.Empty ||
            jobId == Guid.Empty ||
            attemptId == Guid.Empty ||
            leaseToken == Guid.Empty)
        {
            throw new ArtimationDispatchException(
                "artimation.capacity.identity.invalid",
                "Runner, Target Organization, job, attempt, and capacity lease identities are required.");
        }
    }

    private static string NormalizeReleaseReason(
        string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return "capacity.released";
        }

        var normalized =
            reason.Trim();

        return
            normalized.Length <= 100
                ? normalized
                : normalized[..100];
    }

    private async Task SaveAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ArtimationDispatchException(
                "artimation.capacity.concurrency",
                "Runner capacity state changed concurrently.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            throw new ArtimationDispatchException(
                "artimation.capacity.persistence_conflict",
                "Runner capacity reservation conflicts with existing orchestration state.",
                exception);
        }
    }

    private static ArtimationRunnerCapacityLeaseState
        State(
            ArtimationRunnerCapacityLease lease)
    {
        return
            new ArtimationRunnerCapacityLeaseState(
                lease.Id,
                lease.RunnerRegistrationId,
                lease.RunnerInstanceId,
                lease.TargetOrganizationId,
                lease.JobId,
                lease.AttemptId,
                lease.LeaseToken,
                lease.AcquiredAtUtc,
                lease.LastRenewedAtUtc,
                lease.ExpiresAtUtc,
                lease.ReleasedAtUtc,
                lease.ReleaseReason,
                lease.ConcurrencyToken);
    }
}