using Microsoft.AspNetCore.Http;

namespace Arty.Api.Services.Authentication;

public static class AuthenticationSchemeRouting
{
    public const string SelectorScheme =
        "ArtyBearerSelector";

    public const string ArtyContextBearer =
        "ArtyContextBearer";

    public const string EntraBearer =
        "EntraBearer";

    private const string EntraPrefix =
        "/api/auth/entra";

    public static string Select(
        HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(
            context);

        var path =
            context.Request.Path.Value ??
            string.Empty;

        if (
            path.Equals(
                EntraPrefix,
                StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(
                EntraPrefix + "/",
                StringComparison.OrdinalIgnoreCase)
        )
        {
            return EntraBearer;
        }

        return ArtyContextBearer;
    }
}
