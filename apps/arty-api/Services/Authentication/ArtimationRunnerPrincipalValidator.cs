using System.Security.Claims;

namespace Arty.Api.Services.Authentication;

public sealed record ArtimationRunnerWorkloadPrincipal(
    string AuthorityProfileKey, string Issuer, Guid TenantId, Guid ServicePrincipalObjectId, Guid ApplicationId);

/// <summary>Reads only an already cryptographically validated Entra access token.</summary>
public static class ArtimationRunnerPrincipalValidator
{
    private static readonly object RequestIdentityKey = new();

    public static bool TryRead(ClaimsPrincipal principal, string validatedIssuer,
        ArtimationRunnerAuthenticationOptions options, out ArtimationRunnerWorkloadPrincipal? workload)
    {
        workload = null;
        if (principal.Identity?.IsAuthenticated != true || !options.Enabled || !options.IsValid() ||
            principal.FindAll("scp").Any() || Single(principal, "ver") != "2.0" ||
            !Guid.TryParse(Single(principal, "tid"), out var tenant) || tenant == Guid.Empty ||
            !Guid.TryParse(Single(principal, "oid"), out var subject) || subject == Guid.Empty ||
            !Guid.TryParse(Single(principal, "azp"), out var application) || application == Guid.Empty ||
            !options.AllowsIssuer(validatedIssuer, tenant) ||
            !principal.FindAll("roles").Any(value => value.Value == options.RequiredApplicationRole))
            return false;
        var kinds = principal.FindAll("idtyp").ToArray();
        var applicationAliases = principal.FindAll("appid").ToArray();
        if (kinds.Length != 1 || kinds[0].Value != "app" ||
            (applicationAliases.Length != 0 && (applicationAliases.Length != 1 ||
                !Guid.TryParse(applicationAliases[0].Value, out var alias) || alias != application)))
            return false;
        workload = new(options.AuthorityProfileKey, validatedIssuer, tenant, subject, application);
        return true;
    }

    internal static void BindRequest(HttpContext context, ArtimationRunnerWorkloadPrincipal workload) =>
        context.Items[RequestIdentityKey] = workload;

    public static ArtimationRunnerWorkloadPrincipal? FromRequest(HttpContext context) =>
        context.Items.TryGetValue(RequestIdentityKey, out var value) ? value as ArtimationRunnerWorkloadPrincipal : null;

    private static string? Single(ClaimsPrincipal principal, string type)
    {
        var values = principal.FindAll(type).ToArray();
        return values.Length == 1 ? values[0].Value : null;
    }
}