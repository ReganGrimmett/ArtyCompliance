using Arty.Application.Artimation.Workflow;

namespace Arty.Application.Artimation.Web;

/// <summary>Secret-free authority to retain one interactive Microsoft browser context across an ordered Assessment collection.</summary>
public sealed record WebBrowserCollectionSessionBinding(
    Guid SessionId,
    Guid RunnerInstanceId,
    Guid RequestedByUserId,
    Guid ActorOrganizationId,
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string ConnectionFingerprint,
    Guid IdentityProviderId,
    Guid DirectoryTenantId,
    string CloudEnvironment,
    int Ordinal,
    bool IsFinal,
    DateTime ExpiresAtUtc,
    string PolicyFingerprint,
    string AuthorityFingerprint,
    string BindingFingerprint);

public static class WebBrowserCollectionSessionRules
{
    public static string ComputePolicyFingerprint(WebBrowserCollectionSessionBinding value) =>
        ArtimationFingerprint.ComputeObject(new
        {
            SchemaVersion = 1,
            value.SessionId,
            value.RequestedByUserId,
            value.ActorOrganizationId,
            value.TargetOrganizationId,
            value.AssessmentId,
            value.ConnectionId,
            value.ConnectionVersionId,
            value.ConnectionFingerprint,
            value.IdentityProviderId,
            value.DirectoryTenantId,
            value.CloudEnvironment,
            value.ExpiresAtUtc
        });

    public static string ComputeAuthorityFingerprint(WebBrowserCollectionSessionBinding value) =>
        ArtimationFingerprint.ComputeObject(new
        {
            SchemaVersion = 1,
            value.PolicyFingerprint,
            value.RunnerInstanceId
        });

    public static string ComputeBindingFingerprint(WebBrowserCollectionSessionBinding value) =>
        ArtimationFingerprint.ComputeObject(value with { BindingFingerprint = string.Empty });

    public static void Require(WebBrowserCollectionSessionBinding value, ArtimationNativeActionRequest request)
    {
        var authentication = request.MicrosoftAuthentication;
        if (value.SessionId == Guid.Empty || value.RunnerInstanceId == Guid.Empty || value.RequestedByUserId == Guid.Empty ||
            value.ActorOrganizationId == Guid.Empty || value.TargetOrganizationId == Guid.Empty || value.AssessmentId == Guid.Empty ||
            value.ConnectionId == Guid.Empty || value.ConnectionVersionId == Guid.Empty || value.IdentityProviderId == Guid.Empty ||
            value.DirectoryTenantId == Guid.Empty || value.Ordinal is < 0 or > 99 || value.ExpiresAtUtc.Kind != DateTimeKind.Utc ||
            value.ExpiresAtUtc <= DateTime.UtcNow || request.NotAfterUtc > value.ExpiresAtUtc ||
            !ArtimationGovernanceRules.IsSha256(value.ConnectionFingerprint) ||
            value.PolicyFingerprint != ComputePolicyFingerprint(value) ||
            value.AuthorityFingerprint != ComputeAuthorityFingerprint(value) ||
            value.BindingFingerprint != ComputeBindingFingerprint(value) ||
            request.RunnerInstanceId != value.RunnerInstanceId || request.ActorOrganizationId != value.ActorOrganizationId ||
            request.TargetOrganizationId != value.TargetOrganizationId || request.AssessmentId != value.AssessmentId ||
            authentication is null || authentication.ConnectionId != value.ConnectionId ||
            authentication.ConnectionVersionId != value.ConnectionVersionId || authentication.ConnectionFingerprint != value.ConnectionFingerprint ||
            authentication.IdentityProviderId != value.IdentityProviderId || authentication.DirectoryTenantId != value.DirectoryTenantId ||
            authentication.CloudEnvironment != value.CloudEnvironment)
            throw new WebRunnerValidationException("The bounded Assessment collection browser session does not match this admitted runner action.");
    }
}