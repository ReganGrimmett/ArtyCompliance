using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation.Orchestration;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

/// <summary>Shared server-only current workload predicate. Actor authority is composed independently by execution paths.</summary>
internal static class ArtimationRunnerWorkloadAuthorityQuery
{
    internal static IQueryable<ArtimationRunnerWorkloadBinding> Select(ArtyDbContext db,
        ArtimationRunnerWorkloadClaimPin pin, ArtimationRunnerWorkloadPrincipal principal, ArtimationExecutionBinding binding,
        Guid jobId, Guid attemptId, ArtimationRunnerLeaseRequest envelope, bool requireCapacity,
        Guid? privateSourceOwner, DateTime now)
    {
        var runner = pin.Registration; var target = binding.TargetOrganizationId;
        var clouds = JsonSerializer.Serialize(runner.AllowedCloudEnvironments);
        var directoryTenant = principal.TenantId.ToString("D");
        return db.ArtimationRunnerWorkloadBindings.AsNoTracking().Where(value =>
            value.Id == pin.BindingId && value.IsEnabled && value.DisabledAtUtc == null &&
            value.AuthorityProfileKey == principal.AuthorityProfileKey && value.Issuer == principal.Issuer &&
            value.TenantId == principal.TenantId && value.ServicePrincipalObjectId == principal.ServicePrincipalObjectId &&
            value.ApplicationId == principal.ApplicationId && value.RunnerRegistrationId == runner.Id &&
            value.RunnerRegistration.IsEnabled && value.RunnerRegistration.RunnerInstanceId == runner.RunnerInstanceId &&
            value.RunnerRegistration.RunnerType == runner.RunnerType && value.RunnerRegistration.ScopeType == runner.ScopeType &&
            value.RunnerRegistration.ScopeOrganizationId == runner.ScopeOrganizationId &&
            value.RunnerRegistration.ApplicationVersion == runner.ApplicationVersion && value.RunnerRegistration.BuildSha256 == runner.BuildSha256 &&
            value.RunnerRegistration.ProtocolVersion == envelope.ProtocolVersion && value.RunnerRegistration.MaxConcurrentJobs == runner.MaxConcurrentJobs &&
            value.RunnerRegistration.AllowedCloudEnvironmentsJson == clouds && value.RunnerRegistration.LastHeartbeatAtUtc >= now.AddMinutes(-2) &&
            (runner.ScopeType == ArtimationRunnerScopes.Hosted
                ? value.OrganizationIdentityProviderId == null && value.RunnerRegistration.ScopeOrganizationId == null
                : value.OrganizationIdentityProvider != null && value.OrganizationIdentityProvider.IsEnabled &&
                    value.OrganizationIdentityProvider.Organization.IsActive &&
                    value.OrganizationIdentityProvider.OrganizationId == runner.ScopeOrganizationId &&
                    value.OrganizationIdentityProvider.ProviderType == IdentityProviderType.MicrosoftEntra &&
                    value.OrganizationIdentityProvider.ExternalTenantId == directoryTenant && value.OrganizationIdentityProvider.Issuer == principal.Issuer) &&
            db.Organizations.Any(organization => organization.Id == target && organization.IsActive) &&
            (privateSourceOwner == null || db.Organizations.Any(organization => organization.Id == privateSourceOwner && organization.IsActive)) &&
            (runner.ScopeType == ArtimationRunnerScopes.Hosted ||
                runner.ScopeType == ArtimationRunnerScopes.Organization && runner.ScopeOrganizationId == target ||
                runner.ScopeType == ArtimationRunnerScopes.Provider && runner.ScopeOrganizationId == binding.ActorOrganizationId &&
                    db.OrganizationRelationships.Any(relationship => relationship.SourceOrganizationId == runner.ScopeOrganizationId &&
                        relationship.TargetOrganizationId == target && relationship.RelationshipType == OrganizationRelationshipType.ProviderClient &&
                        relationship.IsActive && relationship.RevokedAtUtc == null && relationship.EffectiveFromUtc <= now &&
                        (relationship.ExpiresAtUtc == null || relationship.ExpiresAtUtc > now))) &&
            (!requireCapacity || db.ArtimationRunnerCapacityLeases.Any(capacity =>
                capacity.RunnerRegistrationId == runner.Id && capacity.RunnerInstanceId == runner.RunnerInstanceId &&
                capacity.TargetOrganizationId == target && capacity.JobId == jobId && capacity.AttemptId == attemptId &&
                capacity.LeaseToken == envelope.LeaseToken && capacity.ReleasedAtUtc == null && capacity.ExpiresAtUtc > now)));
    }

    internal static IQueryable<DateTime> Deadlines(ArtyDbContext db,
        IQueryable<ArtimationRunnerWorkloadBinding> authorityBindings, ArtimationRunnerWorkloadClaimPin pin,
        Guid target, Guid jobId, Guid attemptId, ArtimationRunnerLeaseRequest envelope, bool requireCapacity, DateTime now)
    {
        var runner = pin.Registration;
        IQueryable<DateTime> deadlines = authorityBindings.Select(value => value.RunnerRegistration.LastHeartbeatAtUtc.AddMinutes(2));
        if (requireCapacity) deadlines = deadlines.Concat(db.ArtimationRunnerCapacityLeases.AsNoTracking().Where(capacity =>
            capacity.RunnerRegistrationId == runner.Id && capacity.RunnerInstanceId == runner.RunnerInstanceId &&
            capacity.TargetOrganizationId == target && capacity.JobId == jobId && capacity.AttemptId == attemptId &&
            capacity.LeaseToken == envelope.LeaseToken && capacity.ReleasedAtUtc == null && capacity.ExpiresAtUtc > now)
            .Select(capacity => capacity.ExpiresAtUtc));
        return deadlines;
    }
}