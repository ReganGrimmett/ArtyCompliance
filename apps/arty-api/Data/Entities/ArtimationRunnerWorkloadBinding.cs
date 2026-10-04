namespace Arty.Api.Data.Entities;

/// <summary>Public workload identity provenance; no token, certificate or credential material.</summary>
public sealed class ArtimationRunnerWorkloadBinding
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RunnerRegistrationId { get; set; }
    public Guid? OrganizationIdentityProviderId { get; set; }
    public string AuthorityProfileKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public Guid TenantId { get; set; }
    public Guid ServicePrincipalObjectId { get; set; }
    public Guid ApplicationId { get; set; }
    public bool IsEnabled { get; set; } = true;
    public DateTime EnrolledAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DisabledAtUtc { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
    public ArtimationRunnerRegistration RunnerRegistration { get; set; } = null!;
    public OrganizationIdentityProvider? OrganizationIdentityProvider { get; set; }
}