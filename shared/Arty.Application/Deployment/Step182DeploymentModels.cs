using System.Text.RegularExpressions;

namespace Arty.Application.Deployment;

public static class ArtyDeploymentModes
{
    public const string Hosted =
        "Hosted";

    public const string SelfHosted =
        "SelfHosted";
}

public static class OrganizationStorageBindingKinds
{
    public const string Hosted =
        "Hosted";

    public const string BringYourOwn =
        "BringYourOwn";

    public const string SelfHosted =
        "SelfHosted";
}

public static class ArtifactStorageProviderKinds
{
    public const string ArtyManaged = "ArtyManaged";

    public const string Disabled =
        "Disabled";

    /*
     * Provider-neutral storage adapter.
     *
     * The adapter owns the object-store-specific integration
     * and returns narrowly-scoped upload/download
     * authorizations. Arty retains authorization, metadata,
     * hashes, lifecycle and audit authority.
     */
    public const string RemoteAdapter =
        "RemoteAdapter";
}

public static class OrganizationStorageBindingStates
{
    public const string Draft =
        "Draft";

    public const string Validated =
        "Validated";

    public const string Disabled =
        "Disabled";
}

public static class Step182StorageAdapterProtocol
{
    public const string Version =
        "arty-storage-v1";
}

public sealed record RegisterOrganizationStorageBindingRequest(
    Guid IdempotencyKey,
    string BindingKey,
    string BindingKind,
    string ProviderKind,
    string AdapterBaseUri,
    string CredentialReference,
    IReadOnlyList<string> AllowedObjectHosts,
    string RootPrefix);

public sealed record ValidateOrganizationStorageBindingRequest(
    Guid IdempotencyKey,
    Guid ExpectedConcurrencyToken);

public sealed record DisableOrganizationStorageBindingRequest(
    Guid IdempotencyKey,
    Guid ExpectedConcurrencyToken);

public sealed record OrganizationStorageBindingSummary(
    Guid Id,
    Guid OrganizationId,
    string BindingKey,
    string BindingKind,
    string ProviderKind,
    string AdapterBaseUri,
    IReadOnlyList<string> AllowedObjectHosts,
    string RootPrefix,
    string State,
    bool HasCredentialReference,
    DateTime CreatedAtUtc,
    DateTime? ValidatedAtUtc,
    DateTime? DisabledAtUtc,
    Guid ConcurrencyToken);

public sealed record ArtyDeploymentProfileSummary(
    string Mode,
    string InstanceId,
    bool StorageAdapterAllowlistConfigured);

public static class Step182DeploymentRules
{
    private static readonly Regex
        BindingKeyPattern =
            new(
                "^[A-Za-z0-9][A-Za-z0-9._-]{0,127}$",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    private static readonly Regex
        HostPattern =
            new(
                "^[A-Za-z0-9](?:[A-Za-z0-9.-]{0,252}[A-Za-z0-9])?$",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    private static readonly Regex
        SecretReferencePattern =
            new(
                "^secretref:[a-z0-9][a-z0-9._-]{0,63}:[A-Za-z0-9][A-Za-z0-9._:/-]{0,191}$",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    private static readonly Regex
        RootPrefixPattern =
            new(
                "^[A-Za-z0-9][A-Za-z0-9._/-]{0,255}$",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    public static string NormalizeDeploymentMode(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return ArtyDeploymentModes.Hosted;
        }

        if (
            string.Equals(
                value,
                ArtyDeploymentModes.Hosted,
                StringComparison.OrdinalIgnoreCase))
        {
            return ArtyDeploymentModes.Hosted;
        }

        if (
            string.Equals(
                value,
                ArtyDeploymentModes.SelfHosted,
                StringComparison.OrdinalIgnoreCase))
        {
            return ArtyDeploymentModes.SelfHosted;
        }

        throw new ArgumentException(
            "Unsupported Arty deployment mode.",
            nameof(value));
    }

    public static string RequireBindingKey(
        string value)
    {
        var normalized =
            RequireText(
                value,
                128,
                "Storage binding key");

        if (
            !BindingKeyPattern.IsMatch(
                normalized) ||
            string.Equals(
                normalized,
                "default",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Storage binding key is invalid or reserved.",
                nameof(value));
        }

        return normalized;
    }

    public static string NormalizeBindingKind(
        string value)
    {
        if (
            string.Equals(
                value,
                OrganizationStorageBindingKinds.BringYourOwn,
                StringComparison.OrdinalIgnoreCase))
        {
            return OrganizationStorageBindingKinds.BringYourOwn;
        }

        if (
            string.Equals(
                value,
                OrganizationStorageBindingKinds.SelfHosted,
                StringComparison.OrdinalIgnoreCase))
        {
            return OrganizationStorageBindingKinds.SelfHosted;
        }

        throw new ArgumentException(
            "Only BYOS or self-hosted storage bindings may be registered through this API.",
            nameof(value));
    }

    public static string NormalizeProviderKind(
        string value)
    {
        if (
            string.Equals(
                value,
                ArtifactStorageProviderKinds.RemoteAdapter,
                StringComparison.OrdinalIgnoreCase))
        {
            return ArtifactStorageProviderKinds.RemoteAdapter;
        }

        throw new ArgumentException(
            "Unsupported configurable artifact storage provider.",
            nameof(value));
    }

    public static string RequireSecretReference(
        string value)
    {
        var normalized =
            RequireText(
                value,
                256,
                "Secret reference");

        if (
            !SecretReferencePattern.IsMatch(
                normalized))
        {
            throw new ArgumentException(
                "Secret reference format is invalid.",
                nameof(value));
        }

        return normalized;
    }

    public static string?
        NormalizeOptionalSecretReference(
            string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return RequireSecretReference(
            value);
    }

    public static string RequireAdapterBaseUri(
        string value)
    {
        var normalized =
            RequireText(
                value,
                2048,
                "Storage adapter URI");

        if (
            !Uri.TryCreate(
                normalized,
                UriKind.Absolute,
                out var uri) ||
            !string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(
                uri.UserInfo) ||
            !string.IsNullOrEmpty(
                uri.Query) ||
            !string.IsNullOrEmpty(
                uri.Fragment))
        {
            throw new ArgumentException(
                "Storage adapter URI must be an absolute HTTPS URI without embedded credentials, query or fragment.",
                nameof(value));
        }

        return uri.AbsoluteUri.TrimEnd('/') + "/";
    }

    public static IReadOnlyList<string>
        NormalizeAllowedObjectHosts(
            IReadOnlyList<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var normalized =
            values
                .Select(RequireHost)
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .OrderBy(
                    value => value,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        if (
            normalized.Length < 1 ||
            normalized.Length > 100)
        {
            throw new ArgumentException(
                "Between 1 and 100 exact object-storage hosts are required.",
                nameof(values));
        }

        return normalized;
    }

    public static string RequireRootPrefix(
        string value)
    {
        var normalized =
            RequireText(
                value,
                256,
                "Storage root prefix")
                .Trim('/');

        if (
            string.IsNullOrWhiteSpace(
                normalized) ||
            normalized.Contains(
                "..",
                StringComparison.Ordinal) ||
            normalized.Contains(
                "//",
                StringComparison.Ordinal) ||
            !RootPrefixPattern.IsMatch(
                normalized))
        {
            throw new ArgumentException(
                "Storage root prefix is invalid.",
                nameof(value));
        }

        return normalized;
    }

    public static Uri ValidateObjectAuthorizationUri(
        string value,
        IReadOnlyCollection<string> allowedHosts)
    {
        if (
            !Uri.TryCreate(
                value,
                UriKind.Absolute,
                out var uri) ||
            !string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(
                uri.UserInfo) ||
            !string.IsNullOrEmpty(
                uri.Fragment))
        {
            throw new ArgumentException(
                "Object-storage authorization URI is invalid.");
        }

        if (
            !allowedHosts.Contains(
                uri.Host,
                StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Object-storage authorization host is not approved by the storage binding.");
        }

        return uri;
    }

    public static void ValidateReturnedHeaders(
        IReadOnlyDictionary<string, string> headers)
    {
        ArgumentNullException.ThrowIfNull(headers);

        foreach (var pair in headers)
        {
            if (
                string.IsNullOrWhiteSpace(
                    pair.Key) ||
                string.Equals(
                    pair.Key,
                    "Authorization",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    pair.Key,
                    "Proxy-Authorization",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    pair.Key,
                    "Cookie",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    pair.Key,
                    "Set-Cookie",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    pair.Key,
                    "Host",
                    StringComparison.OrdinalIgnoreCase) ||
                pair.Key.Any(
                    char.IsControl) ||
                pair.Value.Any(
                    char.IsControl))
            {
                throw new ArgumentException(
                    "Storage adapter returned an unsafe required header.");
            }
        }
    }

    private static string RequireHost(
        string value)
    {
        var normalized =
            RequireText(
                value,
                254,
                "Object-storage host")
                .ToLowerInvariant();

        if (
            normalized.Contains('*') ||
            normalized.Contains('/') ||
            normalized.Contains(':') ||
            !HostPattern.IsMatch(
                normalized))
        {
            throw new ArgumentException(
                "Object-storage hosts must be exact DNS host names.",
                nameof(value));
        }

        return normalized;
    }

    private static string RequireText(
        string value,
        int maximumLength,
        string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"{name} is required.");
        }

        var normalized =
            value.Trim();

        if (
            normalized.Length > maximumLength ||
            normalized.Any(
                char.IsControl))
        {
            throw new ArgumentException(
                $"{name} is invalid.");
        }

        return normalized;
    }
}