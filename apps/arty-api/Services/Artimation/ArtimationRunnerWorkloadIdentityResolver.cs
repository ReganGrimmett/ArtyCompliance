using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed class ArtimationRunnerWorkloadException(int statusCode, string code, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}

public sealed record ArtimationAuthenticatedRunner(Guid WorkloadBindingId, ArtimationRunnerDescriptor Registration);

public sealed class ArtimationRunnerWorkloadIdentityResolver(ArtyDbContext db, ArtimationRunnerRegistryService registry)
{
    public Task<ArtimationAuthenticatedRunner> RequireAsync(HttpContext context, CancellationToken cancellationToken = default)
    {
        var principal = ArtimationRunnerPrincipalValidator.FromRequest(context)
            ?? throw Denied();
        return RequireAsync(principal, cancellationToken);
    }

    internal async Task<ArtimationAuthenticatedRunner> RequireAsync(ArtimationRunnerWorkloadPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        var binding = await ReadBindingAsync(principal, cancellationToken);
        RequireLiveBinding(binding, principal);
        ArtimationRunnerDescriptor descriptor;
        try { descriptor = await registry.GetAsync(binding!.RunnerRegistration.RunnerInstanceId, cancellationToken) ?? throw Denied(); }
        catch (JsonException) { throw Denied(); }
        if (!descriptor.IsEnabled || descriptor.ProtocolVersion != ArtimationProtocol.CurrentVersion)
            throw Denied();
        try
        {
            _ = ArtimationOrchestrationRules.NormalizeRunnerRegistration(new ArtimationRunnerRegistrationDraft(
                descriptor.RunnerInstanceId, descriptor.RunnerType, descriptor.ScopeType, descriptor.ScopeOrganizationId,
                descriptor.AllowedCloudEnvironments, descriptor.ApplicationVersion, descriptor.BuildSha256,
                descriptor.ProtocolVersion, descriptor.MaxConcurrentJobs));
        }
        catch (ArgumentException) { throw Denied(); }

        // Registry materialization is an awaited operation. Recheck all live identity authority in one
        // fresh joined snapshot after it, with no subsequent database await before handing it back.
        var fresh = await ReadBindingAsync(principal, cancellationToken);
        RequireLiveBinding(fresh, principal);
        if (fresh!.Id != binding!.Id || fresh.ConcurrencyToken != binding.ConcurrencyToken ||
            fresh.RunnerRegistrationId != descriptor.Id || fresh.RunnerRegistration.RunnerInstanceId != descriptor.RunnerInstanceId ||
            fresh.RunnerRegistration.ConcurrencyToken != descriptor.ConcurrencyToken ||
            fresh.RunnerRegistration.RunnerType != descriptor.RunnerType || fresh.RunnerRegistration.ScopeType != descriptor.ScopeType ||
            fresh.RunnerRegistration.ScopeOrganizationId != descriptor.ScopeOrganizationId ||
            fresh.RunnerRegistration.ApplicationVersion != descriptor.ApplicationVersion || fresh.RunnerRegistration.BuildSha256 != descriptor.BuildSha256 ||
            fresh.RunnerRegistration.ProtocolVersion != descriptor.ProtocolVersion || fresh.RunnerRegistration.MaxConcurrentJobs != descriptor.MaxConcurrentJobs ||
            !SameCloudPolicy(fresh.RunnerRegistration.AllowedCloudEnvironmentsJson, descriptor.AllowedCloudEnvironments))
            throw Denied();
        cancellationToken.ThrowIfCancellationRequested();
        return new(fresh.Id, descriptor);
    }

    private Task<ArtimationRunnerWorkloadBinding?> ReadBindingAsync(ArtimationRunnerWorkloadPrincipal principal,
        CancellationToken cancellationToken) => db.ArtimationRunnerWorkloadBindings.AsNoTracking()
        .Include(value => value.RunnerRegistration)
        .Include(value => value.OrganizationIdentityProvider).ThenInclude(value => value!.Organization).AsSingleQuery()
        .SingleOrDefaultAsync(value => value.IsEnabled && value.AuthorityProfileKey == principal.AuthorityProfileKey &&
            value.Issuer == principal.Issuer && value.TenantId == principal.TenantId &&
            value.ServicePrincipalObjectId == principal.ServicePrincipalObjectId && value.ApplicationId == principal.ApplicationId,
            cancellationToken);

    private static void RequireLiveBinding(ArtimationRunnerWorkloadBinding? binding, ArtimationRunnerWorkloadPrincipal principal)
    {
        if (binding is null || binding.DisabledAtUtc.HasValue || !binding.RunnerRegistration.IsEnabled)
            throw Denied();
        var runner = binding.RunnerRegistration;
        if (!ArtimationRunnerScopes.All.Contains(runner.ScopeType) || !ArtimationRunnerTypes.All.Contains(runner.RunnerType))
            throw Denied();
        if (runner.ScopeType != ArtimationRunnerScopes.Hosted)
        {
            var provider = binding.OrganizationIdentityProvider;
            if (!runner.ScopeOrganizationId.HasValue || provider is null || !provider.IsEnabled || !provider.Organization.IsActive ||
                provider.OrganizationId != runner.ScopeOrganizationId || provider.ProviderType != IdentityProviderType.MicrosoftEntra ||
                provider.ExternalTenantId != principal.TenantId.ToString("D") || provider.Issuer != principal.Issuer)
                throw Denied();
        }
        else if (runner.ScopeOrganizationId.HasValue || binding.OrganizationIdentityProviderId.HasValue)
            throw Denied();
    }

    private static bool SameCloudPolicy(string json, IReadOnlyList<string> expected)
    {
        try
        {
            var actual = JsonSerializer.Deserialize<string[]>(json);
            return actual is not null && actual.SequenceEqual(expected, StringComparer.Ordinal);
        }
        catch (JsonException) { return false; }
    }

    internal static ArtimationRunnerWorkloadException Denied() => new(StatusCodes.Status403Forbidden,
        "artimation.runner.workload.denied", "An enabled registered runner workload identity is required.");
}