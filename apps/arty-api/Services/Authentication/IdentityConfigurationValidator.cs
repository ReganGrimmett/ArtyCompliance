using System.Text;

namespace Arty.Api.Services.Authentication;

public static class IdentityConfigurationValidator
{
    private const string DevelopmentJwtPlaceholder =
        "CHANGE_THIS_DEVELOPMENT_KEY_TO_A_LONG_RANDOM_SECRET_VALUE";

    public static void Validate(
        IConfiguration configuration,
        bool isDevelopment)
    {
        var errors =
            new List<string>();

        ValidateEntra(
            configuration,
            isDevelopment,
            errors);

        ValidateContextToken(
            configuration,
            isDevelopment,
            errors);

        if (errors.Count == 0)
        {
            return;
        }

        throw new InvalidOperationException(
            "Arty identity configuration is invalid: " +
            string.Join(
                " ",
                errors));
    }

    private static void ValidateEntra(
        IConfiguration configuration,
        bool isDevelopment,
        ICollection<string> errors)
    {
        var instance =
            configuration["Entra:Instance"];

        var tenantId =
            configuration["Entra:TenantId"];

        var clientId =
            configuration["Entra:ClientId"];

        var audience =
            configuration["Entra:Audience"];

        var requiredAuthenticationContext =
            configuration[
                "Entra:RequiredAuthenticationContext"];

        if (string.IsNullOrWhiteSpace(instance))
        {
            errors.Add(
                "Entra:Instance is required.");
        }
        else if (
            !Uri.TryCreate(
                instance,
                UriKind.Absolute,
                out var instanceUri) ||
            instanceUri.Scheme != Uri.UriSchemeHttps)
        {
            errors.Add(
                "Entra:Instance must be an absolute HTTPS URI.");
        }

        if (!string.Equals(
                tenantId,
                "organizations",
                StringComparison.OrdinalIgnoreCase))
        {
            errors.Add(
                "Entra:TenantId must be 'organizations' for the Arty multitenant workforce application.");
        }

        if (!Guid.TryParse(
                clientId,
                out _))
        {
            errors.Add(
                "Entra:ClientId must be a valid application client ID.");
        }

        if (string.IsNullOrWhiteSpace(
                audience))
        {
            errors.Add(
                "Entra:Audience is required.");
        }

        if (!isDevelopment &&
            string.IsNullOrWhiteSpace(
                requiredAuthenticationContext))
        {
            errors.Add(
                "Entra:RequiredAuthenticationContext is required outside Development.");
        }

        if (
            !string.IsNullOrWhiteSpace(
                requiredAuthenticationContext) &&
            requiredAuthenticationContext.Trim().Length > 100)
        {
            errors.Add(
                "Entra:RequiredAuthenticationContext cannot exceed 100 characters.");
        }
    }

    private static void ValidateContextToken(
        IConfiguration configuration,
        bool isDevelopment,
        ICollection<string> errors)
    {
        var key =
            configuration["Jwt:Key"];

        var issuer =
            configuration["Jwt:Issuer"];

        var audience =
            configuration["Jwt:Audience"];

        var expirationValue =
            configuration[
                "Jwt:ExpirationMinutes"];

        if (string.IsNullOrWhiteSpace(issuer))
        {
            errors.Add(
                "Jwt:Issuer is required.");
        }

        if (string.IsNullOrWhiteSpace(audience))
        {
            errors.Add(
                "Jwt:Audience is required.");
        }

        if (string.IsNullOrWhiteSpace(key))
        {
            errors.Add(
                "Jwt:Key is required.");
        }
        else
        {
            var keyLength =
                Encoding.UTF8.GetByteCount(
                    key);

            if (keyLength < 32)
            {
                errors.Add(
                    "Jwt:Key must contain at least 32 bytes of key material.");
            }

            if (!isDevelopment &&
                string.Equals(
                    key,
                    DevelopmentJwtPlaceholder,
                    StringComparison.Ordinal))
            {
                errors.Add(
                    "The development Jwt:Key placeholder cannot be used outside Development.");
            }
        }

        if (!double.TryParse(
                expirationValue,
                out var expirationMinutes) ||
            expirationMinutes <= 0 ||
            expirationMinutes > 1440)
        {
            errors.Add(
                "Jwt:ExpirationMinutes must be greater than 0 and no more than 1440.");
        }
    }
}
