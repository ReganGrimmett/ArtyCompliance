using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Application.Artimation.Workflow;

namespace Arty.Application.Artimation.Web;

public static class WebRunnerDownloadRules
{
    public const string Capability = "web.download";
    public const int MaximumFileBytes = 32 * 1024 * 1024;
    private static readonly Regex MimePattern = new("^[a-z0-9][a-z0-9.+-]{0,63}/[a-z0-9][a-z0-9.+-]{0,95}$",
        RegexOptions.CultureInvariant);
    private static readonly Regex ExtensionPattern = new("^\\.[a-z0-9]{1,10}$", RegexOptions.CultureInvariant);

    public static WebRunnerDownloadDeclaration ParseInputs(string json)
    {
        using var document = Document(json, 65536);
        var root = document.RootElement;
        Exact(root, ["selector", "fileName", "contentType", "maxBytes"]);
        var selector = Text(root, "selector", 2000);
        var fileName = Text(root, "fileName", 200);
        var contentType = Text(root, "contentType", 161);
        var bytes = Integer(root, "maxBytes", 1, MaximumFileBytes);
        ValidateFileName(fileName);
        if (!MimePattern.IsMatch(contentType)) throw Invalid("declaration_invalid");
        return new(selector, fileName, contentType, bytes);
    }

    public static void ValidatePublicationChoices(string actionType, JsonElement node)
    {
        if (actionType != "browser.download") return;
        var authorityFields = new[] { "targetOrganizationId", "connectionId", "connectionVersionId",
            "allowedHosts", "credentialReference", "headers", "url", "method", "body", "outputPath" };
        if (node.EnumerateObject().Any(property => authorityFields.Contains(property.Name, StringComparer.Ordinal)))
            throw Invalid("declaration_invalid");
        foreach (var name in new[] { "selector", "fileName", "contentType", "maxBytes" })
        {
            if (!node.TryGetProperty(name, out var value)) continue; // descriptor checks required values
            if (value.ValueKind == JsonValueKind.Object && value.TryGetProperty("$ref", out _)) continue;
            if (value.ValueKind == JsonValueKind.String && value.GetString()!.StartsWith("{{", StringComparison.Ordinal)) continue;
            if (name == "fileName")
            {
                if (value.ValueKind != JsonValueKind.String) throw Invalid("declaration_invalid");
                ValidateFileName(value.GetString()!);
            }
            if (name == "contentType" &&
                (value.ValueKind != JsonValueKind.String || !MimePattern.IsMatch(value.GetString()!)))
                throw Invalid("declaration_invalid");
        }
    }
    public static WebRunnerDownloadPolicy ParsePolicy(string metadataJson)
    {
        using var document = Document(metadataJson, 65536);
        if (document.RootElement.ValueKind != JsonValueKind.Object ||
            !document.RootElement.TryGetProperty("webDownloads", out var policy) ||
            document.RootElement.EnumerateObject().Count(x => x.Name == "webDownloads") != 1)
            throw Invalid("disabled");
        Exact(policy, ["enabled", "maximumFileBytes", "allowedTypes"]);
        if (!policy.TryGetProperty("enabled", out var enabled) || enabled.ValueKind != JsonValueKind.True)
            throw Invalid("disabled");
        var maximumBytes = Integer(policy, "maximumFileBytes", 1, MaximumFileBytes);
        if (!policy.TryGetProperty("allowedTypes", out var types) || types.ValueKind != JsonValueKind.Array ||
            types.GetArrayLength() is < 1 or > 16)
            throw Invalid("policy_invalid");
        var result = new List<WebRunnerDownloadType>();
        foreach (var type in types.EnumerateArray())
        {
            Exact(type, ["contentType", "extensions"]);
            var mime = Text(type, "contentType", 161);
            if (!MimePattern.IsMatch(mime) || result.Any(x => x.ContentType == mime))
                throw Invalid("policy_invalid");
            if (!type.TryGetProperty("extensions", out var extensions) || extensions.ValueKind != JsonValueKind.Array ||
                extensions.GetArrayLength() is < 1 or > 16)
                throw Invalid("policy_invalid");
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var extension in extensions.EnumerateArray())
            {
                if (extension.ValueKind != JsonValueKind.String ||
                    !ExtensionPattern.IsMatch(extension.GetString()!) || !names.Add(extension.GetString()!))
                    throw Invalid("policy_invalid");
            }
            result.Add(new(mime, names.OrderBy(x => x, StringComparer.Ordinal).ToArray()));
        }
        return new(maximumBytes, result.OrderBy(x => x.ContentType, StringComparer.Ordinal).ToArray(),
            ArtimationFingerprint.ComputeObject(JsonSerializer.Deserialize<JsonElement>(policy.GetRawText())));
    }

    public static void ValidateDeclaration(WebRunnerDownloadPolicy policy, WebRunnerDownloadDeclaration declaration)
    {
        ValidateFileName(declaration.FileName);
        var type = policy.AllowedTypes.SingleOrDefault(x => x.ContentType == declaration.ContentType);
        if (declaration.MaximumBytes < 1 || declaration.MaximumBytes > policy.MaximumFileBytes ||
            type is null || !type.Extensions.Contains(Path.GetExtension(declaration.FileName).ToLowerInvariant(), StringComparer.Ordinal))
            throw Invalid("declaration_denied");
    }

    public static string ComputeBindingFingerprint(WebRunnerDownloadExecutionBinding binding) =>
        ArtimationFingerprint.ComputeObject(binding with { BindingFingerprint = "" });

    public static void ValidateBinding(WebRunnerDownloadExecutionBinding binding, ArtimationNativeActionRequest request)
    {
        var declaration = ParseInputs(request.InputsJson);
        var test=request.AuthoringTest;
        if (binding.AdmittedAtUtc.Kind != DateTimeKind.Utc || binding.AdmittedAtUtc > binding.NotAfterUtc ||
            binding.AdmittedAtUtc > DateTime.UtcNow.AddSeconds(5) ||
            binding.NotAfterUtc != request.NotAfterUtc || binding.TimeoutSeconds != request.TimeoutSeconds ||
            request.NotAfterUtc.Kind != DateTimeKind.Utc || request.TimeoutSeconds is < 1 or > 600 ||
            request.AssessmentId == Guid.Empty || request.AllowedFileRoots.Count != 0 || request.AllowedRegistryRoots.Count != 0 ||
            request.PowerShell is not null ||
            binding.Capability != Capability || request.ActionType != "browser.download" || request.ActionVersion != 1 ||
            binding.InvocationId != request.InvocationId || binding.InvocationConcurrencyToken != request.InvocationConcurrencyToken ||
            binding.ExecutionId != request.ExecutionId || binding.AttemptId != request.AttemptId ||
            binding.RunnerInstanceId != request.RunnerInstanceId ||
            binding.ActorOrganizationId != request.ActorOrganizationId || binding.TargetOrganizationId != request.TargetOrganizationId ||
            binding.AssessmentId != request.AssessmentId || binding.ArtimationDefinitionId != request.ArtimationDefinitionId ||
            binding.ArtimationVersionId != request.ArtimationVersionId ||
            new[] { binding.InvocationId, binding.InvocationConcurrencyToken, binding.ExecutionId, binding.AttemptId,
                binding.RunnerInstanceId, binding.ActorOrganizationId, binding.TargetOrganizationId,
                binding.ArtimationDefinitionId, binding.ConnectionId, binding.ConnectionVersionId }.Any(x => x == Guid.Empty) ||
            !ArtimationNativePurposeRules.IsValid(request) ||
            ArtimationNativePurposeRules.Fingerprint(binding.AuthoringTest)!=ArtimationNativePurposeRules.Fingerprint(test) ||
            (test is null && new[]{binding.ArtimationVersionId,binding.ArtifactDefinitionId,binding.ArtifactDefinitionVersionId}.Any(x=>x==Guid.Empty)) ||
            (test is not null && (binding.ArtimationVersionId!=Guid.Empty||binding.ArtifactDefinitionId!=Guid.Empty||binding.ArtifactDefinitionVersionId!=Guid.Empty||
                binding.ConnectionId!=test.ConnectionId||binding.ConnectionVersionId!=test.ConnectionVersionId||binding.ConnectionFingerprint!=test.ConnectionFingerprint)) ||
            !ArtimationGovernanceRules.IsSha256(binding.ConnectionFingerprint) ||
            !ArtimationGovernanceRules.IsSha256(binding.PolicyFingerprint) ||
            binding.InputsFingerprint != ArtimationFingerprint.ComputeObject(
                JsonSerializer.Deserialize<JsonElement>(request.InputsJson)) ||
            binding.BindingFingerprint != ComputeBindingFingerprint(binding) ||
            binding.Declaration != declaration ||
            !WebRunnerRules.NormalizeAllowedHosts(binding.AllowedHosts).SetEquals(
                WebRunnerRules.NormalizeAllowedHosts(request.AllowedHosts)))
            throw Invalid("binding_invalid");
    }

    private static void ValidateFileName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 200 || name != Path.GetFileName(name) ||
            name.Contains('/') || name.Contains('\\') || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            name.EndsWith('.') || name.EndsWith(' ') || !name.Contains('.'))
            throw Invalid("declaration_invalid");
    }

    private static JsonDocument Document(string json, int limit)
    {
        if (string.IsNullOrWhiteSpace(json) || Encoding.UTF8.GetByteCount(json) > limit)
            throw Invalid("json_invalid");
        try { return JsonDocument.Parse(json); }
        catch (JsonException) { throw Invalid("json_invalid"); }
    }
    private static void Exact(JsonElement root, string[] names)
    {
        if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != names.Length ||
            root.EnumerateObject().Any(x => !names.Contains(x.Name, StringComparer.Ordinal)) ||
            names.Any(name => !root.TryGetProperty(name, out _)))
            throw Invalid("shape_invalid");
    }
    private static string Text(JsonElement root, string name, int maximum)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(value.GetString()) || value.GetString()!.Length > maximum)
            throw Invalid("shape_invalid");
        return value.GetString()!;
    }
    private static int Integer(JsonElement root, string name, int minimum, int maximum)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Number ||
            !value.TryGetInt32(out var number) || number < minimum || number > maximum)
            throw Invalid("bounds_invalid");
        return number;
    }
    private static ArtimationValidationException Invalid(string suffix) =>
        new("artimation.web_download." + suffix, "Governed download authority or file contract is invalid or unavailable.");
}
