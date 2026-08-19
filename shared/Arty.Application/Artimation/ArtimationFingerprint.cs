using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Arty.Application.Artimation;

public static class ArtimationFingerprint
{
    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web);

    public static string ComputeRecipe(
        ArtimationRecipeDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        return ComputeObject(
            new
            {
                draft.Name,
                draft.Description,
                draft.SchemaVersion,
                draft.RunnerType,
                draft.ServiceType,
                RecipeJson =
                    CanonicalizeJson(
                        draft.RecipeJson),
                draft.SupportedCloudEnvironments,
                draft.DestinationHosts
            });
    }

    public static string ComputeConnection(
        string serviceType,
        ArtimationConnectionVersionDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        return ComputeObject(
            new
            {
                ServiceType =
                    serviceType,
                draft.CloudEnvironment,
                draft.AuthenticationMode,
                draft.CredentialReference,
                draft.ApprovedHosts,
                draft.ApprovedScopes,
                draft.ApprovedFileRoots,
                draft.ApprovedRegistryRoots,
                MetadataJson =
                    CanonicalizeJson(
                        draft.MetadataJson)
            });
    }

    public static string ComputeObject(
        object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var json =
            JsonSerializer.Serialize(
                value,
                JsonOptions);

        var canonical =
            CanonicalizeJson(json);

        return Convert
            .ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        canonical)))
            .ToLowerInvariant();
    }

    public static string CanonicalizeJson(
        string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new ArgumentException(
                "JSON content is required.",
                nameof(json));
        }

        using var document =
            JsonDocument.Parse(json);

        using var stream =
            new MemoryStream();

        using (
            var writer =
                new Utf8JsonWriter(
                    stream,
                    new JsonWriterOptions
                    {
                        Indented = false
                    }))
        {
            WriteCanonical(
                writer,
                document.RootElement);
        }

        return Encoding.UTF8.GetString(
            stream.ToArray());
    }

    private static void WriteCanonical(
        Utf8JsonWriter writer,
        JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();

                foreach (
                    var property
                    in element
                        .EnumerateObject()
                        .OrderBy(
                            value => value.Name,
                            StringComparer.Ordinal))
                {
                    writer.WritePropertyName(
                        property.Name);

                    WriteCanonical(
                        writer,
                        property.Value);
                }

                writer.WriteEndObject();
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();

                foreach (
                    var item
                    in element.EnumerateArray())
                {
                    WriteCanonical(
                        writer,
                        item);
                }

                writer.WriteEndArray();
                break;

            default:
                element.WriteTo(writer);
                break;
        }
    }
}