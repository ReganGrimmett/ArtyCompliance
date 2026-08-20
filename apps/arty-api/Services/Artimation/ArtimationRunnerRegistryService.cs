using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed class ArtimationRunnerRegistryService
{
    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web);

    private readonly ArtyDbContext _db;

    public ArtimationRunnerRegistryService(
        ArtyDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }
    internal ArtyDbContext ControlPlaneDb =>
        _db;

    public async Task<ArtimationRunnerDescriptor>
        RegisterOrUpdateAsync(
            ArtimationRunnerRegistrationDraft draft,
            Guid? expectedConcurrencyToken = null,
            CancellationToken cancellationToken = default)
    {
        ArtimationRunnerRegistrationDraft normalized;

        try
        {
            normalized =
                ArtimationOrchestrationRules
                    .NormalizeRunnerRegistration(
                        draft);
        }
        catch (ArgumentException exception)
        {
            throw new ArtimationRunnerRegistryException(
                "artimation.runner.registration.invalid",
                exception.Message);
        }

        var existing =
            await _db
                .Set<ArtimationRunnerRegistration>()
                .SingleOrDefaultAsync(
                    value =>
                        value.RunnerInstanceId ==
                            normalized.RunnerInstanceId,
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        if (existing is null)
        {
            var created =
                new ArtimationRunnerRegistration
                {
                    RunnerInstanceId =
                        normalized.RunnerInstanceId,
                    RunnerType =
                        normalized.RunnerType,
                    ScopeType =
                        normalized.ScopeType,
                    ScopeOrganizationId =
                        normalized.ScopeOrganizationId,
                    AllowedCloudEnvironmentsJson =
                        JsonSerializer.Serialize(
                            normalized
                                .AllowedCloudEnvironments,
                            JsonOptions),
                    ApplicationVersion =
                        normalized.ApplicationVersion,
                    BuildSha256 =
                        normalized.BuildSha256,
                    ProtocolVersion =
                        normalized.ProtocolVersion,
                    MaxConcurrentJobs =
                        normalized.MaxConcurrentJobs,
                    IsEnabled =
                        true,
                    RegisteredAtUtc =
                        now,
                    LastHeartbeatAtUtc =
                        now,
                    UpdatedAtUtc =
                        now,
                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            _db.Add(created);

            await SaveAsync(
                cancellationToken);

            return Descriptor(created);
        }

        if (
            !expectedConcurrencyToken.HasValue ||
            expectedConcurrencyToken.Value ==
                Guid.Empty ||
            existing.ConcurrencyToken !=
                expectedConcurrencyToken.Value)
        {
            throw new ArtimationRunnerRegistryException(
                "artimation.runner.concurrency",
                "Runner registration changed before the update was applied.");
        }

        if (
            !string.Equals(
                existing.RunnerType,
                normalized.RunnerType,
                StringComparison.Ordinal) ||
            !string.Equals(
                existing.ScopeType,
                normalized.ScopeType,
                StringComparison.Ordinal) ||
            existing.ScopeOrganizationId !=
                normalized.ScopeOrganizationId)
        {
            throw new ArtimationRunnerRegistryException(
                "artimation.runner.identity_immutable",
                "Runner type and organization scope cannot be repurposed after registration.");
        }

        existing.AllowedCloudEnvironmentsJson =
            JsonSerializer.Serialize(
                normalized
                    .AllowedCloudEnvironments,
                JsonOptions);

        existing.ApplicationVersion =
            normalized.ApplicationVersion;

        existing.BuildSha256 =
            normalized.BuildSha256;

        existing.ProtocolVersion =
            normalized.ProtocolVersion;

        existing.MaxConcurrentJobs =
            normalized.MaxConcurrentJobs;

        existing.LastHeartbeatAtUtc =
            now;

        existing.UpdatedAtUtc =
            now;

        existing.ConcurrencyToken =
            Guid.NewGuid();

        await SaveAsync(
            cancellationToken);

        return Descriptor(existing);
    }

    public async Task<ArtimationRunnerDescriptor>
        HeartbeatAsync(
            Guid runnerInstanceId,
            Guid expectedConcurrencyToken,
            CancellationToken cancellationToken = default)
    {
        var runner =
            await _db
                .Set<ArtimationRunnerRegistration>()
                .SingleOrDefaultAsync(
                    value =>
                        value.RunnerInstanceId ==
                            runnerInstanceId,
                    cancellationToken);

        if (runner is null)
        {
            throw new ArtimationRunnerRegistryException(
                "artimation.runner.not_found",
                "Artimation runner is not registered.");
        }

        if (
            expectedConcurrencyToken ==
                Guid.Empty ||
            runner.ConcurrencyToken !=
                expectedConcurrencyToken)
        {
            throw new ArtimationRunnerRegistryException(
                "artimation.runner.concurrency",
                "Runner registration changed before the heartbeat was accepted.");
        }

        var now =
            DateTime.UtcNow;

        runner.LastHeartbeatAtUtc =
            now;

        runner.UpdatedAtUtc =
            now;

        runner.ConcurrencyToken =
            Guid.NewGuid();

        await SaveAsync(
            cancellationToken);

        return Descriptor(runner);
    }

    public async Task<ArtimationRunnerDescriptor?>
        GetAsync(
            Guid runnerInstanceId,
            CancellationToken cancellationToken = default)
    {
        var runner =
            await _db
                .Set<ArtimationRunnerRegistration>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.RunnerInstanceId ==
                            runnerInstanceId,
                    cancellationToken);

        return
            runner is null
                ? null
                : Descriptor(runner);
    }

    public async Task<ArtimationRunnerDescriptor?>
        GetEligibleAsync(
            Guid runnerInstanceId,
            Guid actorOrganizationId,
            Guid targetOrganizationId,
            string accessPath,
            string runnerType,
            string cloudEnvironment,
            DateTime nowUtc,
            CancellationToken cancellationToken = default)
    {
        var descriptor =
            await GetAsync(
                runnerInstanceId,
                cancellationToken);

        return
            descriptor is not null &&
            ArtimationOrchestrationRules
                .IsRunnerEligible(
                    descriptor,
                    actorOrganizationId,
                    targetOrganizationId,
                    accessPath,
                    runnerType,
                    cloudEnvironment,
                    nowUtc)
                ? descriptor
                : null;
    }

    private async Task SaveAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ArtimationRunnerRegistryException(
                "artimation.runner.concurrency",
                "Runner registry changed concurrently.");
        }
        catch (DbUpdateException)
        {
            throw new ArtimationRunnerRegistryException(
                "artimation.runner.persistence_conflict",
                "Runner registration conflicts with an existing runner identity.");
        }
    }

    private static ArtimationRunnerDescriptor Descriptor(
        ArtimationRunnerRegistration runner)
    {
        var environments =
            JsonSerializer.Deserialize<string[]>(
                runner.AllowedCloudEnvironmentsJson,
                JsonOptions) ??
            Array.Empty<string>();

        return new ArtimationRunnerDescriptor(
            runner.Id,
            runner.RunnerInstanceId,
            runner.RunnerType,
            runner.ScopeType,
            runner.ScopeOrganizationId,
            environments,
            runner.ApplicationVersion,
            runner.BuildSha256,
            runner.ProtocolVersion,
            runner.MaxConcurrentJobs,
            runner.IsEnabled,
            runner.LastHeartbeatAtUtc,
            runner.ConcurrencyToken);
    }
}