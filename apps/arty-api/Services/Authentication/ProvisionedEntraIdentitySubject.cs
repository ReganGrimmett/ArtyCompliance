namespace Arty.Api.Services.Authentication;

/// <summary>
/// Graph exposes the stable directory object id but not the application-specific
/// token subject. Provisioning therefore stores a reserved placeholder until the
/// first successfully validated Entra sign-in supplies the real signed `sub`.
/// </summary>
public static class ProvisionedEntraIdentitySubject
{
    public const string Prefix = "urn:arty:entra:pending:";

    public static string Create(Guid tenantId, Guid objectId)
    {
        if (tenantId == Guid.Empty || objectId == Guid.Empty)
            throw new ArgumentException("Non-empty tenant and object identities are required.");
        return $"{Prefix}{tenantId:D}:{objectId:D}";
    }

    public static bool IsPending(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.StartsWith(Prefix, StringComparison.Ordinal);

    public static bool IsExpected(string? value, Guid tenantId, Guid objectId) =>
        string.Equals(value, Create(tenantId, objectId), StringComparison.Ordinal);
}
