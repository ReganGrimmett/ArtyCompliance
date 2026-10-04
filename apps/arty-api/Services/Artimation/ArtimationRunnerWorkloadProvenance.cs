using System.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Services.Artimation;

internal static class ArtimationRunnerWorkloadProvenance
{
    internal static string Compute(ArtimationRunnerWorkloadBinding binding, ArtimationRunnerDescriptor registration) =>
        ArtimationFingerprint.ComputeObject(new
        {
            SchemaVersion = 1, WorkloadBindingId = binding.Id, binding.RunnerRegistrationId,
            registration.RunnerInstanceId, binding.OrganizationIdentityProviderId,
            binding.AuthorityProfileKey, binding.Issuer, binding.TenantId,
            binding.ServicePrincipalObjectId, binding.ApplicationId,
            registration.RunnerType, registration.ScopeType, registration.ScopeOrganizationId
        });
}

/// <summary>Only the validated request marker and live central identity resolver can mint this claim pin.</summary>
internal sealed class ArtimationRunnerWorkloadClaimPin
{
    private readonly HttpContext _request;
    private readonly ArtimationRunnerWorkloadIdentityResolver _identities;
    private readonly IArtimationConnectionControlPlaneScopeFactory _controlPlanes;
    internal Guid BindingId { get; }
    internal string IdentityFingerprint { get; }
    internal ArtimationRunnerDescriptor Registration { get; }

    private ArtimationRunnerWorkloadClaimPin(HttpContext request, ArtimationRunnerWorkloadIdentityResolver identities,
        IArtimationConnectionControlPlaneScopeFactory controlPlanes, ArtimationAuthenticatedRunner runner, string fingerprint)
    {
        _request = request; _identities = identities; _controlPlanes = controlPlanes;
        BindingId = runner.WorkloadBindingId; Registration = runner.Registration; IdentityFingerprint = fingerprint;
    }

    internal static async Task<ArtimationRunnerWorkloadClaimPin> CreateAsync(HttpContext request,
        ArtimationRunnerWorkloadIdentityResolver identities, IArtimationConnectionControlPlaneScopeFactory controlPlanes,
        CancellationToken cancellationToken = default)
    {
        var runner = await identities.RequireAsync(request, cancellationToken);
        await using var central = await controlPlanes.OpenAsync(cancellationToken);
        var binding = await central.Db.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == runner.WorkloadBindingId && value.IsEnabled && value.DisabledAtUtc == null, cancellationToken)
            ?? throw ArtimationRunnerWorkloadIdentityResolver.Denied();
        if (binding.RunnerRegistrationId != runner.Registration.Id) throw ArtimationRunnerWorkloadIdentityResolver.Denied();
        var pin = new ArtimationRunnerWorkloadClaimPin(request, identities, controlPlanes, runner,
            ArtimationRunnerWorkloadProvenance.Compute(binding, runner.Registration));
        await pin.RequireCurrentAsync(runner.Registration, cancellationToken);
        return pin;
    }

    internal Task<ArtimationRunnerWorkloadBindingFence> AcquireAsync(CancellationToken cancellationToken) =>
        ArtimationRunnerWorkloadBindingFence.AcquireAsync(_controlPlanes, BindingId, cancellationToken);

    internal async Task RequireCurrentAsync(ArtimationRunnerDescriptor expected, CancellationToken cancellationToken)
    {
        await using var central = await _controlPlanes.OpenAsync(cancellationToken);
        var binding = await central.Db.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == BindingId && value.IsEnabled && value.DisabledAtUtc == null, cancellationToken)
            ?? throw ArtimationRunnerWorkloadIdentityResolver.Denied();
        // The joined identity resolver must be the last database await: a stale descriptor never becomes final authority.
        var current = await _identities.RequireAsync(_request, cancellationToken);
        if (current.WorkloadBindingId != BindingId || binding.RunnerRegistrationId != current.Registration.Id ||
            current.Registration.LastHeartbeatAtUtc < DateTime.UtcNow.AddMinutes(-2) ||
            ArtimationRunnerWorkloadProvenance.Compute(binding, current.Registration) != IdentityFingerprint ||
            current.Registration.RunnerInstanceId != expected.RunnerInstanceId || current.Registration.RunnerType != expected.RunnerType ||
            current.Registration.ScopeType != expected.ScopeType || current.Registration.ScopeOrganizationId != expected.ScopeOrganizationId ||
            current.Registration.ApplicationVersion != expected.ApplicationVersion || current.Registration.BuildSha256 != expected.BuildSha256 ||
            current.Registration.ProtocolVersion != expected.ProtocolVersion || current.Registration.MaxConcurrentJobs != expected.MaxConcurrentJobs ||
            !current.Registration.AllowedCloudEnvironments.SequenceEqual(expected.AllowedCloudEnvironments, StringComparer.Ordinal))
            throw ArtimationRunnerWorkloadIdentityResolver.Denied();
        cancellationToken.ThrowIfCancellationRequested();
    }
}

/// <summary>Locks only the immutable binding row. Registration locks would deadlock capacity Renew/Release.</summary>
internal sealed class ArtimationRunnerWorkloadBindingFence : IAsyncDisposable
{
    private readonly ArtimationConnectionControlPlaneScope _scope;
    private readonly IDbContextTransaction? _transaction;
    private ArtimationRunnerWorkloadBindingFence(ArtimationConnectionControlPlaneScope scope, IDbContextTransaction? transaction)
    { _scope = scope; _transaction = transaction; }

    internal static async Task<ArtimationRunnerWorkloadBindingFence> AcquireAsync(
        IArtimationConnectionControlPlaneScopeFactory factory, Guid bindingId, CancellationToken cancellationToken)
    {
        var scope = await factory.OpenAsync(cancellationToken);
        IDbContextTransaction? transaction = null;
        try
        {
            ArtimationRunnerWorkloadBinding? binding;
            if (scope.Db.Database.IsRelational())
            {
                transaction = await scope.Db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
                binding = await scope.Db.ArtimationRunnerWorkloadBindings.FromSqlInterpolated(
                    $"SELECT * FROM artimation_runner_workload_bindings WHERE \"Id\" = {bindingId} FOR SHARE")
                    .AsNoTracking().SingleOrDefaultAsync(cancellationToken);
            }
            else binding = await scope.Db.ArtimationRunnerWorkloadBindings.AsNoTracking()
                .SingleOrDefaultAsync(value => value.Id == bindingId, cancellationToken);
            if (binding is null || !binding.IsEnabled || binding.DisabledAtUtc.HasValue)
                throw ArtimationRunnerWorkloadIdentityResolver.Denied();
            return new(scope, transaction);
        }
        catch
        {
            if (transaction is not null) await transaction.DisposeAsync();
            await scope.DisposeAsync(); throw;
        }
    }
    public async ValueTask DisposeAsync()
    {
        try { if (_transaction is not null) await _transaction.DisposeAsync(); }
        finally { await _scope.DisposeAsync(); }
    }
}