using System.Security.Claims;
using System.Text.Json;

namespace Arty.Api.Services.Authentication;

public static class EntraAuthenticationContextValidator
{
    public static bool IsSatisfied(
        ClaimsPrincipal? principal,
        string? requiredAuthenticationContext)
    {
        if (string.IsNullOrWhiteSpace(
                requiredAuthenticationContext))
        {
            return true;
        }

        if (principal?.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        var required =
            requiredAuthenticationContext.Trim();

        return principal
            .FindAll("acrs")
            .SelectMany(x =>
                ParseValues(x.Value))
            .Any(x =>
                string.Equals(
                    x,
                    required,
                    StringComparison.Ordinal));
    }

    private static IEnumerable<string> ParseValues(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            yield break;
        }

        var trimmed =
            value.Trim();

        if (trimmed.StartsWith(
                '['))
        {
            string[]? values = null;

            try
            {
                values =
                    JsonSerializer.Deserialize<string[]>(
                        trimmed);
            }
            catch (JsonException)
            {
                // Fall through to scalar parsing.
            }

            if (values is not null)
            {
                foreach (var item in values)
                {
                    if (!string.IsNullOrWhiteSpace(item))
                    {
                        yield return item.Trim();
                    }
                }

                yield break;
            }
        }

        foreach (
            var item in trimmed.Split(
                new[]
                {
                    ' ',
                    ',',
                    ';'
                },
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries))
        {
            yield return item;
        }
    }
}
