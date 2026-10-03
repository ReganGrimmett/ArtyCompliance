using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Application.Artimation.Orchestration;

namespace Arty.Application.Artimation.Workflow;

public static class ArtimationInvocationRules
{
    private static readonly Regex FramePattern = new(
        @"\A[A-Za-z0-9][A-Za-z0-9._:/\[\]-]{0,511}\z",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    private static readonly Regex FailurePattern = new(
        @"\A[A-Za-z][A-Za-z0-9._-]{0,127}\z",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    private static readonly HashSet<string> SensitiveNames = new(
        new[]
        {
            "password", "passwd", "clientsecret", "accesstoken", "refreshtoken",
            "privatekey", "authorization", "credentialreference", "leasetoken"
        },
        StringComparer.Ordinal);

    public static string NormalizeFramePath(string path)
    {
        if (string.IsNullOrEmpty(path) || !FramePattern.IsMatch(path) ||
            path.Contains("..", StringComparison.Ordinal) ||
            path.Contains("//", StringComparison.Ordinal) ||
            path.EndsWith("/", StringComparison.Ordinal))
            throw Error("frame.invalid", "A bounded canonical scheduler frame path is required.");

        return path;
    }

    public static string InvocationKey(Guid jobId, string planFingerprint, string framePath)
    {
        if (jobId == Guid.Empty || !ArtimationGovernanceRules.IsSha256(planFingerprint))
            throw Error("identity.invalid", "Invocation job and pinned plan identity are required.");

        return Hash(jobId.ToString("D") + "\n" + planFingerprint + "\n" +
            NormalizeFramePath(framePath));
    }

    public static string CanonicalObject(string json, int maximumBytes)
    {
        if (maximumBytes is < 256 or > 1048576)
            throw new ArgumentOutOfRangeException(nameof(maximumBytes));

        if (string.IsNullOrWhiteSpace(json) ||
            Encoding.UTF8.GetByteCount(json) > maximumBytes)
            throw Error("payload.limit", "Invocation payload is missing or exceeds its byte limit.");

        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                MaxDepth = 32,
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow
            });

            if (document.RootElement.ValueKind != JsonValueKind.Object)
                throw Error("payload.object", "Invocation payload must be a JSON object.");

            Inspect(document.RootElement);
            var canonical = ArtimationFingerprint.CanonicalizeJson(json);
            if (Encoding.UTF8.GetByteCount(canonical) > maximumBytes)
                throw Error("payload.limit", "Canonical invocation payload exceeds its byte limit.");

            return canonical;
        }
        catch (JsonException)
        {
            throw Error("payload.invalid", "Invocation payload contains invalid or over-deep JSON.");
        }
    }

    public static string InputsFromNode(
        ArtimationExecutableNode node,
        ArtimationWorkflowActionDescriptor descriptor,
        int maximumBytes)
    {
        using var document = JsonDocument.Parse(node.ConfigurationJson);
        var values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var input in descriptor.Inputs)
        {
            if (document.RootElement.TryGetProperty(input.Name, out var value))
                values.Add(input.Name, value.Clone());
        }

        // The journal never accepts caller-supplied replacements for these values.
        return CanonicalObject(JsonSerializer.Serialize(values), maximumBytes);
    }

    public static string NormalizeFailureCode(string? value)
    {
        if (value is null)
            return "artimation.action.failed";

        if (!FailurePattern.IsMatch(value))
            throw Error("failure_code.invalid", "Failure code must be a bounded stable identifier.");

        return value;
    }

    public static string? NormalizeFailureMessage(string? value) =>
        ArtimationOrchestrationRules.SanitizeFailureMessage(value);

    public static string OutcomeFingerprint(
        bool succeeded,
        string canonicalOutputs,
        string? failureCode,
        string? failureMessage) =>
        Hash(ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(new
        {
            Succeeded = succeeded,
            OutputsJson = canonicalOutputs,
            FailureCode = failureCode,
            FailureMessage = failureMessage
        })));

    public static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    private static void Inspect(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name))
                    throw Error("payload.duplicate_property",
                        "Invocation payload contains duplicate JSON properties.");

                var normalized = property.Name.Replace("_", string.Empty, StringComparison.Ordinal)
                    .Replace("-", string.Empty, StringComparison.Ordinal).ToLowerInvariant();

                if (SensitiveNames.Contains(normalized))
                    throw Error("payload.sensitive",
                        "Credentials and runner lease material cannot enter the invocation journal.");

                Inspect(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var value in element.EnumerateArray())
                Inspect(value);
        }
    }

    private static ArtimationValidationException Error(string suffix, string message) =>
        new("artimation.invocation." + suffix, message);
}
