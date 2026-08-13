using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Arty.Application.Definitions;

public static class SchemaFingerprint
{
    private static readonly JsonSerializerOptions
        SerializerOptions =
            new()
            {
                WriteIndented = false
            };

    public static string Compute(
        SharedDefinitionSchema schema)
    {
        ArgumentNullException.ThrowIfNull(
            schema);

        var validation =
            SharedDefinitionSchemaValidator
                .Validate(schema);

        if (!validation.IsValid)
        {
            throw new ArgumentException(
                "Cannot fingerprint an invalid schema.",
                nameof(schema));
        }

        var json =
            JsonSerializer.Serialize(
                schema,
                SerializerOptions);

        var bytes =
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    json));

        return
            Convert
                .ToHexString(bytes)
                .ToLowerInvariant();
    }
}