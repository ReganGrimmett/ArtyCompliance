using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Application.Technologies;
using Arty.Domain.Security;

namespace Arty.Application.Artimation;

public sealed class ArtimationValidationException
    : Exception
{
    public ArtimationValidationException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public static class ArtimationGovernanceRules
{
    private static readonly Regex
        ServiceTypePattern =
            new(
                "^[a-z][a-z0-9._-]{0,127}$",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    private static readonly Regex
        CredentialReferencePattern =
            new(
                "^secretref:[a-z0-9][a-z0-9._-]{0,63}:[A-Za-z0-9][A-Za-z0-9._:/-]{0,191}$",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    private static readonly Regex
        Sha256Pattern =
            new(
                "^[a-f0-9]{64}$",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    public static ArtimationRecipeDraft
        NormalizeRecipeDraft(
            ArtimationRecipeDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var name =
            RequireText(
                draft.Name,
                "artimation.recipe.name.required",
                "Recipe name",
                250);

        var description =
            NormalizeOptional(
                draft.Description,
                4000,
                "artimation.recipe.description.invalid");

        if (
            draft.SchemaVersion < 1 ||
            draft.SchemaVersion > 100)
        {
            throw new ArtimationValidationException(
                "artimation.recipe.schema_version.invalid",
                "Recipe schema version must be between 1 and 100.");
        }

        var runnerType =
            CanonicalValue(
                draft.RunnerType,
                ArtimationRunnerTypes.All,
                "artimation.recipe.runner.invalid",
                "Runner type");

        var serviceType =
            NormalizeServiceType(
                draft.ServiceType);

        var recipeJson =
            NormalizeNonSecretJsonObject(
                draft.RecipeJson,
                "artimation.recipe.json.invalid",
                "Recipe JSON");

        var cloudEnvironments =
            NormalizeCloudEnvironments(
                draft.SupportedCloudEnvironments);

        if (cloudEnvironments.Count == 0)
        {
            throw new ArtimationValidationException(
                "artimation.recipe.cloud.required",
                "At least one supported cloud environment is required.");
        }

        var destinationHosts =
            NormalizeHosts(
                draft.DestinationHosts);

        if (
            string.Equals(
                runnerType,
                ArtimationRunnerTypes.Web,
                StringComparison.Ordinal) &&
            destinationHosts.Count == 0)
        {
            throw new ArtimationValidationException(
                "artimation.recipe.destination.required",
                "Web recipes require at least one exact destination host.");
        }

        return draft with
        {
            Name = name,
            Description = description,
            RunnerType = runnerType,
            ServiceType = serviceType,
            RecipeJson = recipeJson,
            SupportedCloudEnvironments =
                cloudEnvironments,
            DestinationHosts =
                destinationHosts
        };
    }

    public static ArtimationConnectionVersionDraft
        NormalizeConnectionDraft(
            string serviceType,
            ArtimationConnectionVersionDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        _ =
            NormalizeServiceType(
                serviceType);

        var cloudEnvironment =
            CanonicalValue(
                draft.CloudEnvironment,
                TechnologyCloudEnvironments.All,
                "artimation.connection.cloud.invalid",
                "Cloud environment");

        var authenticationMode =
            CanonicalValue(
                draft.AuthenticationMode,
                ArtimationAuthenticationModes.All,
                "artimation.connection.auth_mode.invalid",
                "Authentication mode");

        string? credentialReference =
            null;

        if (
            string.Equals(
                authenticationMode,
                ArtimationAuthenticationModes.None,
                StringComparison.Ordinal) || authenticationMode == ArtimationAuthenticationModes.Interactive && serviceType == "browser.microsoft-entra")
        {
            if (!string.IsNullOrWhiteSpace(
                    draft.CredentialReference))
            {
                throw new ArtimationValidationException(
                    "artimation.connection.credential.unexpected",
                    "CredentialReference must be empty when AuthenticationMode is None.");
            }
        }
        else
        {
            if (
                string.IsNullOrWhiteSpace(
                    draft.CredentialReference) ||
                !CredentialReferencePattern.IsMatch(
                    draft.CredentialReference.Trim()))
            {
                throw new ArtimationValidationException(
                    "artimation.connection.credential_reference.invalid",
                    "CredentialReference must be an opaque secretref:<provider>:<identifier> reference. Raw credentials are not permitted.");
            }

            credentialReference =
                draft.CredentialReference.Trim();
        }

        var metadataJson =
            NormalizeNonSecretJsonObject(
                draft.MetadataJson,
                "artimation.connection.metadata.invalid",
                "Connection metadata");

        return draft with
        {
            CloudEnvironment =
                cloudEnvironment,
            AuthenticationMode =
                authenticationMode,
            CredentialReference =
                credentialReference,
            ApprovedHosts =
                NormalizeHosts(
                    draft.ApprovedHosts),
            ApprovedScopes =
                NormalizeSimpleList(
                    draft.ApprovedScopes,
                    256,
                    "artimation.connection.scope.invalid"),
            ApprovedFileRoots =
                NormalizeSimpleList(
                    draft.ApprovedFileRoots,
                    4096,
                    "artimation.connection.file_root.invalid"),
            ApprovedRegistryRoots =
                NormalizeSimpleList(
                    draft.ApprovedRegistryRoots,
                    4096,
                    "artimation.connection.registry_root.invalid"),
            MetadataJson =
                metadataJson
        };
    }

    public static string NormalizeServiceType(
        string serviceType)
    {
        var value =
            RequireText(
                serviceType,
                "artimation.service_type.required",
                "Service type",
                128)
            .ToLowerInvariant();

        if (!ServiceTypePattern.IsMatch(value))
        {
            throw new ArtimationValidationException(
                "artimation.service_type.invalid",
                "Service type must use the stable lowercase key format.");
        }

        return value;
    }

    public static void ValidateExecutionActor(
        ArtimationActorContext actor,
        Guid targetOrganizationId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (
            targetOrganizationId ==
                Guid.Empty ||
            actor.ActorOrganizationId ==
                Guid.Empty ||
            actor.TargetOrganizationId !=
                targetOrganizationId)
        {
            throw new ArtimationValidationException(
                "artimation.actor.target.invalid",
                "Artimation actor and target context is invalid.");
        }

        if (
            !Enum.TryParse<AccessPath>(
                actor.AccessPath,
                ignoreCase: false,
                out var accessPath))
        {
            throw new ArtimationValidationException(
                "artimation.actor.access_path.invalid",
                "Artimation requires a valid canonical access path.");
        }

        if (
            accessPath ==
                AccessPath.DirectMember)
        {
            if (
                actor.ActorOrganizationId !=
                    targetOrganizationId ||
                actor.AccessGrantId.HasValue)
            {
                throw new ArtimationValidationException(
                    "artimation.actor.direct.invalid",
                    "Direct-member Artimation execution requires the actor and target organizations to match and must not use an access grant.");
            }

            return;
        }

        if (
            accessPath ==
                AccessPath.ProviderDelegated)
        {
            if (
                actor.ActorOrganizationId ==
                    targetOrganizationId ||
                !actor.AccessGrantId.HasValue)
            {
                throw new ArtimationValidationException(
                    "artimation.actor.provider.invalid",
                    "Provider-delegated Artimation execution requires a distinct actor organization and an explicit access grant.");
            }

            return;
        }

        throw new ArtimationValidationException(
            "artimation.actor.access_path.denied",
            "This access path is not permitted to authorize Artimation execution.");
    }

    public static void ValidateDirectOwnerActor(
        ArtimationActorContext actor,
        Guid ownerOrganizationId)
    {
        ValidateExecutionActor(
            actor,
            ownerOrganizationId);

        if (
            !string.Equals(
                actor.AccessPath,
                AccessPath.DirectMember.ToString(),
                StringComparison.Ordinal))
        {
            throw new ArtimationValidationException(
                "artimation.recipe.owner_context.invalid",
                "Recipe governance must occur in the owning organization's direct workspace.");
        }
    }

    public static bool IsSha256(
        string? value)
    {
        return
            !string.IsNullOrWhiteSpace(
                value) &&
            Sha256Pattern.IsMatch(value);
    }

    public static IReadOnlyList<string>
        DeserializeStringArray(
            string json)
    {
        try
        {
            var values =
                JsonSerializer.Deserialize<
                    string[]>(json) ??
                Array.Empty<string>();

            return values;
        }
        catch (JsonException exception)
        {
            throw new ArtimationValidationException(
                "artimation.persisted_array.invalid",
                $"Persisted Artimation array JSON is invalid: {exception.Message}");
        }
    }

    private static IReadOnlyList<string>
        NormalizeCloudEnvironments(
            IReadOnlyList<string>? values)
    {
        if (values is null)
        {
            return Array.Empty<string>();
        }

        var normalized =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (var value in values)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArtimationValidationException(
                    "artimation.recipe.cloud.invalid",
                    "Cloud environment entries cannot be empty.");
            }

            normalized.Add(
                CanonicalValue(
                    value,
                    TechnologyCloudEnvironments.All,
                    "artimation.recipe.cloud.invalid",
                    "Cloud environment"));
        }

        return normalized
            .OrderBy(
                value => value,
                StringComparer.Ordinal)
            .ToArray();
    }

    private static IReadOnlyList<string>
        NormalizeHosts(
            IReadOnlyList<string>? values)
    {
        if (values is null)
        {
            return Array.Empty<string>();
        }

        if (values.Count > 100)
        {
            throw new ArtimationValidationException(
                "artimation.destination.count.invalid",
                "Artimation destination host lists cannot exceed 100 entries.");
        }

        var idn =
            new IdnMapping();

        var normalized =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        foreach (var rawValue in values)
        {
            if (
                string.IsNullOrWhiteSpace(
                    rawValue))
            {
                throw new ArtimationValidationException(
                    "artimation.destination.invalid",
                    "Destination hosts cannot be empty.");
            }

            var value =
                rawValue.Trim();

            if (
                value.Contains('*') ||
                value.Contains('/') ||
                value.Contains('\\') ||
                value.Contains(':') ||
                value.Contains('@') ||
                value.Any(char.IsWhiteSpace))
            {
                throw new ArtimationValidationException(
                    "artimation.destination.invalid",
                    $"Destination host '{value}' must be an exact DNS host without wildcard, scheme, port, path, or credentials.");
            }

            string ascii;

            try
            {
                ascii =
                    idn.GetAscii(value)
                        .ToLowerInvariant();
            }
            catch (ArgumentException exception)
            {
                throw new ArtimationValidationException(
                    "artimation.destination.invalid",
                    $"Destination host '{value}' is invalid: {exception.Message}");
            }

            if (
                Uri.CheckHostName(ascii) !=
                    UriHostNameType.Dns)
            {
                throw new ArtimationValidationException(
                    "artimation.destination.invalid",
                    $"Destination host '{value}' must be a DNS host.");
            }

            normalized.Add(ascii);
        }

        return normalized
            .OrderBy(
                value => value,
                StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static IReadOnlyList<string>
        NormalizeSimpleList(
            IReadOnlyList<string>? values,
            int maximumLength,
            string errorCode)
    {
        if (values is null)
        {
            return Array.Empty<string>();
        }

        if (values.Count > 250)
        {
            throw new ArtimationValidationException(
                errorCode,
                "Artimation connection lists cannot exceed 250 entries.");
        }

        var normalized =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (var value in values)
        {
            if (
                string.IsNullOrWhiteSpace(
                    value) ||
                value.Length >
                    maximumLength ||
                value.Contains('\0'))
            {
                throw new ArtimationValidationException(
                    errorCode,
                    "Artimation connection list contains an invalid entry.");
            }

            normalized.Add(
                value.Trim());
        }

        return normalized
            .OrderBy(
                value => value,
                StringComparer.Ordinal)
            .ToArray();
    }

    public static string NormalizeGovernedJsonObject(string json, string errorCode) =>
        NormalizeNonSecretJsonObject(json, errorCode, "Governed JSON");
    private static string
        NormalizeNonSecretJsonObject(
            string json,
            string errorCode,
            string field)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new ArtimationValidationException(
                errorCode,
                $"{field} is required.");
        }

        try
        {
            using var document =
                JsonDocument.Parse(json);

            if (
                document.RootElement.ValueKind !=
                    JsonValueKind.Object)
            {
                throw new ArtimationValidationException(
                    errorCode,
                    $"{field} must contain a JSON object.");
            }

            InspectForSecrets(
                document.RootElement,
                errorCode);

            return ArtimationFingerprint
                .CanonicalizeJson(json);
        }
        catch (JsonException exception)
        {
            throw new ArtimationValidationException(
                errorCode,
                $"{field} is invalid JSON: {exception.Message}");
        }
    }

    private static void InspectForSecrets(
        JsonElement element,
        string errorCode)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (
                    var property
                    in element.EnumerateObject())
                {
                    if (
                        IsSensitivePropertyName(
                            property.Name))
                    {
                        throw new ArtimationValidationException(
                            errorCode,
                            $"Secret-bearing property '{property.Name}' is not permitted in Artimation governed JSON.");
                    }

                    InspectForSecrets(
                        property.Value,
                        errorCode);
                }

                break;

            case JsonValueKind.Array:
                foreach (
                    var item
                    in element.EnumerateArray())
                {
                    InspectForSecrets(
                        item,
                        errorCode);
                }

                break;

            case JsonValueKind.String:
                InspectStringForSecrets(
                    element.GetString() ??
                        string.Empty,
                    errorCode);

                break;
        }
    }

    private static bool IsSensitivePropertyName(
        string value)
    {
        var normalized =
            new string(
                value
                    .Where(char.IsLetterOrDigit)
                    .Select(char.ToLowerInvariant)
                    .ToArray());

        return
            normalized.Contains(
                "password",
                StringComparison.Ordinal) ||
            normalized.Contains(
                "clientsecret",
                StringComparison.Ordinal) ||
            normalized.Contains(
                "refreshtoken",
                StringComparison.Ordinal) ||
            normalized.Contains(
                "accesstoken",
                StringComparison.Ordinal) ||
            normalized.Contains(
                "privatekey",
                StringComparison.Ordinal) ||
            normalized.Contains(
                "secretreference",
                StringComparison.Ordinal) ||
            normalized.Equals(
                "secret",
                StringComparison.Ordinal) ||
            normalized.Equals(
                "authorization",
                StringComparison.Ordinal) ||
            normalized.Equals(
                "cookie",
                StringComparison.Ordinal) ||
            normalized.Equals(
                "credential",
                StringComparison.Ordinal) ||
            normalized.Equals(
                "credentials",
                StringComparison.Ordinal);
    }

    private static void InspectStringForSecrets(
        string value,
        string errorCode)
    {
        if (
            value.Contains(
                "Bearer ",
                StringComparison.OrdinalIgnoreCase) ||
            value.Contains(
                "client_secret=",
                StringComparison.OrdinalIgnoreCase) ||
            value.Contains(
                "password=",
                StringComparison.OrdinalIgnoreCase) ||
            value.Contains(
                "-----BEGIN PRIVATE KEY-----",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArtimationValidationException(
                errorCode,
                "Secret-bearing values are not permitted in Artimation governed JSON.");
        }

        if (
            Uri.TryCreate(
                value,
                UriKind.Absolute,
                out var uri) &&
            !string.IsNullOrWhiteSpace(
                uri.UserInfo))
        {
            throw new ArtimationValidationException(
                errorCode,
                "URLs containing embedded credentials are not permitted in Artimation governed JSON.");
        }
    }

    private static string CanonicalValue(
        string value,
        IReadOnlySet<string> allowed,
        string errorCode,
        string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArtimationValidationException(
                errorCode,
                $"{field} is required.");
        }

        var match =
            allowed.FirstOrDefault(
                item =>
                    string.Equals(
                        item,
                        value.Trim(),
                        StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            throw new ArtimationValidationException(
                errorCode,
                $"{field} '{value}' is not supported.");
        }

        return match;
    }

    private static string RequireText(
        string value,
        string errorCode,
        string field,
        int maximumLength)
    {
        if (
            string.IsNullOrWhiteSpace(
                value) ||
            value.Length >
                maximumLength)
        {
            throw new ArtimationValidationException(
                errorCode,
                $"{field} is required and cannot exceed {maximumLength} characters.");
        }

        return value.Trim();
    }

    private static string? NormalizeOptional(
        string? value,
        int maximumLength,
        string errorCode)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (value.Length > maximumLength)
        {
            throw new ArtimationValidationException(
                errorCode,
                $"Value cannot exceed {maximumLength} characters.");
        }

        return value.Trim();
    }
}