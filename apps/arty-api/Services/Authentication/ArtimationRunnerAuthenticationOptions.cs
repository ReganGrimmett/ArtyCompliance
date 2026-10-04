namespace Arty.Api.Services.Authentication;

public sealed class ArtimationRunnerAuthenticationOptions
{
    public const string SectionName = "ArtimationRunnerAuthentication";
    public const string Scheme = "ArtimationRunnerEntraBearer";
    public const string Policy = "ArtimationRunnerWorkload";
    public bool Enabled { get; set; }
    public string AuthorityProfileKey { get; set; } = string.Empty;
    public string Authority { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string RequiredApplicationRole { get; set; } = "Artimation.Runner";
    public string[] TrustedIssuers { get; set; } = [];

    public bool IsValid()
    {
        if (!Enabled) return true;
        if (string.IsNullOrWhiteSpace(AuthorityProfileKey) || AuthorityProfileKey.Length > 100 ||
            AuthorityProfileKey.Any(value => !char.IsAsciiLetterOrDigit(value) && value is not '.' and not '-' and not '_') ||
            string.IsNullOrWhiteSpace(Audience) || Audience.Length > 500 ||
            string.IsNullOrWhiteSpace(RequiredApplicationRole) || RequiredApplicationRole.Length > 200 ||
            !TrustedHttps(Authority, out var authority) || TrustedIssuers is null || TrustedIssuers.Length is < 1 or > 100)
            return false;
        return TrustedIssuers.Distinct(StringComparer.Ordinal).Count() == TrustedIssuers.Length &&
            TrustedIssuers.All(issuer => TrustedHttps(issuer, out var uri) &&
                uri!.Host.Equals(authority!.Host, StringComparison.OrdinalIgnoreCase) &&
                uri.Port == authority.Port && uri.AbsolutePath.EndsWith("/v2.0", StringComparison.Ordinal) &&
                Guid.TryParse(uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(), out var tenant) &&
                tenant != Guid.Empty && uri.AbsolutePath == $"/{tenant:D}/v2.0" && HasExactConfiguredTenantPath(issuer, tenant));
    }

    public bool AllowsIssuer(string issuer, Guid tenantId) => Enabled && IsValid() && tenantId != Guid.Empty &&
        TrustedIssuers.Contains(issuer, StringComparer.Ordinal) &&
        Uri.TryCreate(issuer, UriKind.Absolute, out var uri) && uri.AbsolutePath == $"/{tenantId:D}/v2.0";

    private static bool HasExactConfiguredTenantPath(string issuer, Guid tenant)
    {
        // Uri.AbsolutePath normalizes dot segments; inspect the original configured path as well.
        var scheme = issuer.IndexOf("://", StringComparison.Ordinal);
        var path = scheme < 0 ? -1 : issuer.IndexOf('/', scheme + 3);
        return path >= 0 && issuer[path..] == $"/{tenant:D}/v2.0";
    }
    private static bool TrustedHttps(string value, out Uri? uri) =>
        Uri.TryCreate(value, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps &&
        string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment);
}