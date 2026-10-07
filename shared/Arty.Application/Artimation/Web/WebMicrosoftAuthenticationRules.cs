using Arty.Application.Artimation.Workflow;
namespace Arty.Application.Artimation.Web;

/// <summary>Secret-free server authority for one interactive Microsoft browser attempt.
/// Only authenticated runner transport may supply this envelope; workflow inputs never supply identity.</summary>
public sealed record WebMicrosoftAuthenticationBinding(Guid ExecutionId, Guid AttemptId, Guid RunnerInstanceId,
    Guid ActorOrganizationId, Guid TargetOrganizationId, Guid? AssessmentId, Guid RecipeDefinitionId, Guid RecipeVersionId,
    Guid ConnectionId, Guid ConnectionVersionId, string ConnectionFingerprint, Guid IdentityProviderId,
    Guid DirectoryTenantId, string CloudEnvironment, DateTime NotAfterUtc, string BindingFingerprint);

public static class WebMicrosoftAuthenticationRules
{
    public const string ActionType = "browser.authenticate-microsoft";
    public const string PortalHost = "entra.microsoft.com";
    public const string AuthorityHost = "login.microsoftonline.com";
    public const string SignInManagementHost = "mysignins.microsoft.com";
    // Finite observed Microsoft interactive sign-in destinations. No suffix wildcard.
    public static IReadOnlyList<string> SignInManagementHosts { get; } =
        Array.AsReadOnly(new[] { SignInManagementHost });
    // Finite observed Commercial Entra floated-frame endpoints. No suffix wildcard.
    public static IReadOnlyList<string> PortalFrameHosts { get; } = Array.AsReadOnly(new[]
    { "sandbox-1.reactblade.portal.azure.net", "sandbox-2.reactblade.portal.azure.net", "sandbox-3.reactblade.portal.azure.net", "sandbox-4.reactblade.portal.azure.net", "sandbox-5.reactblade.portal.azure.net" });
    public static string Fingerprint(WebMicrosoftAuthenticationBinding value) => ArtimationFingerprint.ComputeObject(value with { BindingFingerprint = "" });
    public static void Require(WebMicrosoftAuthenticationBinding value, ArtimationNativeActionRequest request)
    {
        if (value.CloudEnvironment != "Commercial" || value.DirectoryTenantId == Guid.Empty || value.IdentityProviderId == Guid.Empty ||
            value.ConnectionId == Guid.Empty || value.ConnectionVersionId == Guid.Empty ||
            !ArtimationGovernanceRules.IsSha256(value.ConnectionFingerprint) || value.BindingFingerprint != Fingerprint(value) ||
            value.NotAfterUtc.Kind != DateTimeKind.Utc || value.NotAfterUtc <= DateTime.UtcNow || request.NotAfterUtc > value.NotAfterUtc ||
            value.ExecutionId != request.ExecutionId || value.AttemptId != request.AttemptId || value.RunnerInstanceId != request.RunnerInstanceId ||
            value.ActorOrganizationId != request.ActorOrganizationId || value.TargetOrganizationId != request.TargetOrganizationId ||
            value.AssessmentId != request.AssessmentId || value.RecipeDefinitionId != request.ArtimationDefinitionId || value.RecipeVersionId != request.ArtimationVersionId ||
            !request.AllowedHosts.Contains(PortalHost, StringComparer.OrdinalIgnoreCase) || !request.AllowedHosts.Contains(AuthorityHost, StringComparer.OrdinalIgnoreCase) ||
            request.AuthoringTest is { } test && (test.ConnectionId != value.ConnectionId || test.ConnectionVersionId != value.ConnectionVersionId || test.ConnectionFingerprint != value.ConnectionFingerprint))
            throw new WebRunnerValidationException("Interactive authentication authority does not match the admitted browser attempt.");
    }
    public static Uri Overview(WebMicrosoftAuthenticationBinding value) =>
        new($"https://{PortalHost}/?tenantId={value.DirectoryTenantId:D}#view/Microsoft_AAD_IAM/TenantOverview.ReactView");
}
