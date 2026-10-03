using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Application.Artifacts;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Windows;

namespace Arty.Application.Artimation.Evidence;

public static class ArtimationEvidenceMaterializationStates
{
    public const string Preparing =
        "Preparing";

    public const string Uploading =
        "Uploading";

    public const string Quarantined =
        "Quarantined";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Preparing,
                Uploading,
                Quarantined
            },
            StringComparer.Ordinal);
}

public static class ArtimationEvidenceOutputKinds
{
    public const string CapturedFile =
        "CapturedFile";

    public const string Structured =
        "Structured";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                CapturedFile,
                Structured
            },
            StringComparer.Ordinal);
}

public sealed record ArtimationEvidenceOutputDescriptor(
    string OutputKey,
    string Kind,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string Sha256Hex,
    bool IsPrimary,
    DateTime ObservedAtUtc,
    string SourceMetadataJson);

public sealed record ArtimationEvidencePayload(
    ArtimationEvidenceOutputDescriptor Descriptor,
    byte[] Content);

public sealed class ArtimationEvidenceValidationException
    : Exception
{
    public ArtimationEvidenceValidationException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public static partial class ArtimationEvidenceRules
{
    public const int MaximumOutputs = 50;

    private static readonly Regex OutputKeyPattern =
        new(
            "^[A-Za-z0-9._:-]{1,128}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    public static IReadOnlyList<
        ArtimationEvidenceOutputDescriptor>
        NormalizeOutputs(
            IReadOnlyList<
                ArtimationEvidenceOutputDescriptor> outputs)
    {
        ArgumentNullException.ThrowIfNull(outputs);

        if (
            outputs.Count == 0 ||
            outputs.Count > MaximumOutputs)
        {
            throw Validation(
                "artimation.evidence.output_count_invalid",
                $"Artimation evidence requires between 1 and {MaximumOutputs} outputs.");
        }

        if (outputs.Count(x => x.IsPrimary) != 1)
        {
            throw Validation(
                "artimation.evidence.primary_output_invalid",
                "Exactly one Artimation evidence output must be primary.");
        }

        var normalized =
            outputs
                .Select(NormalizeOutput)
                .OrderBy(
                    x => x.OutputKey,
                    StringComparer.Ordinal)
                .ToArray();

        if (
            normalized
                .Select(x => x.OutputKey)
                .Distinct(StringComparer.Ordinal)
                .Count() !=
            normalized.Length)
        {
            throw Validation(
                "artimation.evidence.output_key_duplicate",
                "Artimation evidence output keys must be unique.");
        }

        if (
            normalized
                .Select(x => x.FileName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() !=
            normalized.Length)
        {
            throw Validation(
                "artimation.evidence.file_name_duplicate",
                "Artimation evidence file names must be unique within a materialization.");
        }

        return normalized;
    }

    public static string ComputeManifestFingerprint(
        IReadOnlyList<
            ArtimationEvidenceOutputDescriptor> outputs)
    {
        var normalized =
            NormalizeOutputs(outputs);

        return ArtimationFingerprint.ComputeObject(
            normalized.Select(
                x =>
                    new
                    {
                        x.OutputKey,
                        x.Kind,
                        x.FileName,
                        x.ContentType,
                        x.FileSizeBytes,
                        Sha256Hex =
                            x.Sha256Hex,
                        x.IsPrimary,
                        x.ObservedAtUtc,
                        x.SourceMetadataJson
                    })
                .ToArray());
    }

    public static IReadOnlyList<ArtimationEvidencePayload>
        FromWebRunner(
            WebRunnerExecutionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (!result.Succeeded)
        {
            throw Validation(
                "artimation.evidence.web_result_failed",
                "A failed Web Runner result cannot be materialized as evidence.");
        }

        var payloads =
            new List<ArtimationEvidencePayload>();

        if (
            result.Outputs.Count > 0 ||
            !string.IsNullOrWhiteSpace(
                result.PageTitle))
        {
            var json =
                JsonSerializer.Serialize(
                    new
                    {
                        result.PageTitle,
                        Outputs =
                            result.Outputs
                                .OrderBy(
                                    x => x.Key,
                                    StringComparer.Ordinal)
                                .ToDictionary(
                                    x => x.Key,
                                    x => x.Value,
                                    StringComparer.Ordinal)
                    });

            var bytes =
                Encoding.UTF8.GetBytes(json);

            payloads.Add(
                Payload(
                    "web.structured",
                    ArtimationEvidenceOutputKinds.Structured,
                    "web-output.json",
                    "application/json",
                    bytes,
                    isPrimary:
                        true,
                    result.CompletedAtUtc,
                    new
                    {
                        Source =
                            "WebRunner",
                        OutputType =
                            "Structured"
                    }));
        }

        var captured =
            result.CapturedFiles
                .OrderBy(
                    x => x.FileName,
                    StringComparer.Ordinal)
                .ToArray();

        for (
            var index = 0;
            index < captured.Length;
            index++)
        {
            var file =
                captured[index];

            var actualHash =
                Hash(file.Content);

            if (!string.Equals(
                    actualHash,
                    file.Sha256Hex,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw Validation(
                    "artimation.evidence.runner_hash_mismatch",
                    $"Web Runner output '{file.FileName}' failed SHA-256 verification.");
            }

            var outputKey =
                $"web.capture.{index + 1:D3}";

            payloads.Add(
                Payload(
                    outputKey,
                    ArtimationEvidenceOutputKinds.CapturedFile,
                    file.FileName,
                    file.ContentType,
                    file.Content,
                    isPrimary:
                        payloads.Count == 0 &&
                        index == 0,
                    result.CompletedAtUtc,
                    new
                    {
                        Source =
                            "WebRunner",
                        OutputType =
                            "Screenshot"
                    }));
        }

        if (payloads.Count == 0)
        {
            throw Validation(
                "artimation.evidence.web_result_empty",
                "Successful Web Runner execution produced no materializable evidence.");
        }

        _ =
            NormalizeOutputs(
                payloads
                    .Select(x => x.Descriptor)
                    .ToArray());

        return payloads;
    }

    public static IReadOnlyList<ArtimationEvidencePayload>
        FromWindowsRunner(
            WindowsRunnerExecutionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (!result.Succeeded)
        {
            throw Validation(
                "artimation.evidence.windows_result_failed",
                "A failed Windows Runner result cannot be materialized as evidence.");
        }

        if (result.Results.Count == 0)
        {
            throw Validation(
                "artimation.evidence.windows_result_empty",
                "Successful Windows Runner execution produced no materializable evidence.");
        }

        var payloads =
            new List<ArtimationEvidencePayload>();

        for (
            var index = 0;
            index < result.Results.Count;
            index++)
        {
            var output =
                result.Results[index];

            var bytes =
                Encoding.UTF8.GetBytes(
                    output.Content);

            var actualHash =
                Hash(bytes);

            if (!string.Equals(
                    actualHash,
                    output.Sha256Hex,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw Validation(
                    "artimation.evidence.runner_hash_mismatch",
                    $"Windows Runner output '{output.StepKey}' failed SHA-256 verification.");
            }

            var extension =
                string.Equals(
                    output.ContentType,
                    "application/json",
                    StringComparison.OrdinalIgnoreCase)
                    ? ".json"
                    : ".txt";

            var safeKey =
                Regex.Replace(
                    output.StepKey,
                    "[^A-Za-z0-9._-]",
                    "-");

            payloads.Add(
                Payload(
                    $"windows.{output.StepKey}",
                    ArtimationEvidenceOutputKinds.Structured,
                    $"windows-{index + 1:D3}-{safeKey}{extension}",
                    output.ContentType,
                    bytes,
                    isPrimary:
                        index == 0,
                    result.CompletedAtUtc,
                    new
                    {
                        Source =
                            "WindowsRunner",
                        StepKey =
                            output.StepKey,
                        StepKind =
                            output.Kind.ToString(),
                        result.TargetMachineId
                    }));
        }

        _ =
            NormalizeOutputs(
                payloads
                    .Select(x => x.Descriptor)
                    .ToArray());

        return payloads;
    }

    private static ArtimationEvidenceOutputDescriptor
        NormalizeOutput(
            ArtimationEvidenceOutputDescriptor output)
    {
        ArgumentNullException.ThrowIfNull(output);

        if (
            string.IsNullOrWhiteSpace(
                output.OutputKey) ||
            !OutputKeyPattern.IsMatch(
                output.OutputKey.Trim()))
        {
            throw Validation(
                "artimation.evidence.output_key_invalid",
                "Artimation evidence output key is invalid.");
        }

        if (!ArtimationEvidenceOutputKinds.All.Contains(
                output.Kind))
        {
            throw Validation(
                "artimation.evidence.output_kind_invalid",
                "Artimation evidence output kind is invalid.");
        }

        if (
            output.ObservedAtUtc.Kind ==
                DateTimeKind.Local)
        {
            throw Validation(
                "artimation.evidence.observed_time_invalid",
                "Evidence observation timestamps must not use local time.");
        }

        try
        {
            _ =
                ArtifactUploadValidator.CreatePlan(
                    output.FileName,
                    output.ContentType,
                    output.FileSizeBytes,
                    output.Sha256Hex,
                    ArtifactUploadLimits.Default);
        }
        catch (ArgumentException exception)
        {
            throw Validation(
                "artimation.evidence.upload_contract_invalid",
                exception.Message);
        }

        var metadata =
            NormalizeMetadata(
                output.SourceMetadataJson);

        return output with
        {
            OutputKey =
                output.OutputKey.Trim(),
            FileName =
                output.FileName.Trim(),
            ContentType =
                output.ContentType
                    .Trim()
                    .ToLowerInvariant(),
            Sha256Hex =
                output.Sha256Hex
                    .Trim()
                    .ToLowerInvariant(),
            SourceMetadataJson =
                metadata
        };
    }

    private static string NormalizeMetadata(
        string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return "{}";
        }

        JsonDocument document;

        try
        {
            document =
                JsonDocument.Parse(json);
        }
        catch (JsonException exception)
        {
            throw Validation(
                "artimation.evidence.metadata_invalid",
                $"Evidence source metadata is invalid JSON: {exception.Message}");
        }

        using (document)
        {
            if (
                document.RootElement.ValueKind !=
                JsonValueKind.Object)
            {
                throw Validation(
                    "artimation.evidence.metadata_invalid",
                    "Evidence source metadata must be a JSON object.");
            }

            InspectMetadata(
                document.RootElement);

            return ArtimationFingerprint
                .CanonicalizeJson(json);
        }
    }

    private static void InspectMetadata(
        JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (
                    var property
                    in element.EnumerateObject())
                {
                    var normalizedName =
                        new string(
                            property.Name
                                .Where(
                                    char.IsLetterOrDigit)
                                .Select(
                                    char.ToLowerInvariant)
                                .ToArray());

                    if (
                        normalizedName.Contains(
                            "password",
                            StringComparison.Ordinal) ||
                        normalizedName.Contains(
                            "clientsecret",
                            StringComparison.Ordinal) ||
                        normalizedName.Contains(
                            "accesstoken",
                            StringComparison.Ordinal) ||
                        normalizedName.Contains(
                            "refreshtoken",
                            StringComparison.Ordinal) ||
                        normalizedName.Contains(
                            "privatekey",
                            StringComparison.Ordinal) ||
                        normalizedName.Contains(
                            "credential",
                            StringComparison.Ordinal) ||
                        normalizedName.Equals(
                            "authorization",
                            StringComparison.Ordinal) ||
                        normalizedName.Equals(
                            "cookie",
                            StringComparison.Ordinal) ||
                        normalizedName.Equals(
                            "secret",
                            StringComparison.Ordinal))
                    {
                        throw Validation(
                            "artimation.evidence.metadata_secret_forbidden",
                            $"Secret-bearing evidence metadata property '{property.Name}' is not permitted.");
                    }

                    InspectMetadata(
                        property.Value);
                }

                break;

            case JsonValueKind.Array:
                foreach (
                    var item
                    in element.EnumerateArray())
                {
                    InspectMetadata(item);
                }

                break;

            case JsonValueKind.String:
            {
                var value =
                    element.GetString() ??
                    string.Empty;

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
                    throw Validation(
                        "artimation.evidence.metadata_secret_forbidden",
                        "Secret-bearing evidence metadata is not permitted.");
                }

                if (
                    Uri.TryCreate(
                        value,
                        UriKind.Absolute,
                        out var uri) &&
                    !string.IsNullOrWhiteSpace(
                        uri.UserInfo))
                {
                    throw Validation(
                        "artimation.evidence.metadata_secret_forbidden",
                        "Evidence metadata URLs cannot contain embedded credentials.");
                }

                break;
            }
        }
    }

    private static ArtimationEvidencePayload Payload(
        string outputKey,
        string kind,
        string fileName,
        string contentType,
        byte[] content,
        bool isPrimary,
        DateTime observedAtUtc,
        object metadata)
    {
        var descriptor =
            new ArtimationEvidenceOutputDescriptor(
                outputKey,
                kind,
                fileName,
                contentType,
                content.LongLength,
                Hash(content),
                isPrimary,
                observedAtUtc,
                JsonSerializer.Serialize(
                    metadata));

        return new ArtimationEvidencePayload(
            descriptor,
            content);
    }

    private static string Hash(
        byte[] content)
    {
        return Convert
            .ToHexString(
                SHA256.HashData(content))
            .ToLowerInvariant();
    }

    private static ArtimationEvidenceValidationException
        Validation(
            string code,
            string message)
    {
        return new ArtimationEvidenceValidationException(
            code,
            message);
    }
}