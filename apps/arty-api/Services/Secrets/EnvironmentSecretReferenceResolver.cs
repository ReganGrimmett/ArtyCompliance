using System.Text.RegularExpressions;

namespace Arty.Api.Services.Secrets;

public sealed class EnvironmentSecretReferenceResolver
    : ISecretReferenceResolver
{
    private static readonly Regex
        EnvironmentReferencePattern =
            new(
                "^secretref:env:(?<name>[A-Za-z_][A-Za-z0-9_]{0,127})$",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    public Task<string> ResolveAsync(
        string secretReference,
        CancellationToken cancellationToken = default)
    {
        cancellationToken
            .ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(
                secretReference))
        {
            throw Failure(
                "secret.reference.required",
                "Secret reference is required.");
        }

        var match =
            EnvironmentReferencePattern.Match(
                secretReference.Trim());

        if (!match.Success)
        {
            throw Failure(
                "secret.provider.unsupported",
                "The configured secret-reference provider is not available in this deployment.");
        }

        var name =
            match.Groups["name"].Value;

        var secret =
            Environment.GetEnvironmentVariable(
                name);

        if (string.IsNullOrEmpty(
                secret))
        {
            throw Failure(
                "secret.value.unavailable",
                "The configured secret reference could not be resolved.");
        }

        return Task.FromResult(
            secret);
    }

    private static SecretReferenceResolutionException
        Failure(
            string code,
            string message)
    {
        return new SecretReferenceResolutionException(
            code,
            message);
    }
}