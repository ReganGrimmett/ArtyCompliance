using System.Globalization;
using System.Text.RegularExpressions;

namespace Arty.Application.Artimation.Web;

public sealed class WebRunnerValidationException
    : Exception
{
    public WebRunnerValidationException(
        string message)
        : base(message)
    {
    }
}

public static class WebRunnerRules
{
    public const int MaximumAllowedHosts = 100;
    public const int MaximumSteps = 200;
    public const int MinimumTimeoutSeconds = 5;
    public const int MaximumTimeoutSeconds = 600;

    private static readonly Regex OutputKeyPattern =
        new(
            "^[A-Za-z0-9._:]+$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    public static void Validate(
        WebRunnerExecutionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        RequireGuid(
            request.ExecutionId,
            nameof(request.ExecutionId));

        RequireGuid(
            request.ActorOrganizationId,
            nameof(request.ActorOrganizationId));

        RequireGuid(
            request.TargetOrganizationId,
            nameof(request.TargetOrganizationId));

        RequireGuid(
            request.ArtimationDefinitionId,
            nameof(request.ArtimationDefinitionId));

        RequireGuid(
            request.ArtimationVersionId,
            nameof(request.ArtimationVersionId));

        if (
            request.TimeoutSeconds <
                MinimumTimeoutSeconds ||
            request.TimeoutSeconds >
                MaximumTimeoutSeconds)
        {
            throw new WebRunnerValidationException(
                $"TimeoutSeconds must be between " +
                $"{MinimumTimeoutSeconds} and " +
                $"{MaximumTimeoutSeconds}.");
        }

        if (
            request.ViewportWidth < 800 ||
            request.ViewportWidth > 3840)
        {
            throw new WebRunnerValidationException(
                "ViewportWidth must be between 800 and 3840.");
        }

        if (
            request.ViewportHeight < 600 ||
            request.ViewportHeight > 2160)
        {
            throw new WebRunnerValidationException(
                "ViewportHeight must be between 600 and 2160.");
        }

        var allowedHosts =
            NormalizeAllowedHosts(
                request.AllowedHosts);

        ValidateHttpsUrl(
            request.StartUrl,
            allowedHosts,
            nameof(request.StartUrl));

        if (
            request.Steps is null ||
            request.Steps.Count == 0)
        {
            throw new WebRunnerValidationException(
                "At least one Web Runner step is required.");
        }

        if (request.Steps.Count > MaximumSteps)
        {
            throw new WebRunnerValidationException(
                $"A Web Runner execution cannot exceed " +
                $"{MaximumSteps} steps.");
        }

        var stepKeys =
            new HashSet<string>(
                StringComparer.Ordinal);

        var outputKeys =
            new HashSet<string>(
                StringComparer.Ordinal);

        var fileNames =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        for (
            var index = 0;
            index < request.Steps.Count;
            index++)
        {
            ValidateStep(
                request.Steps[index],
                index,
                allowedHosts,
                stepKeys,
                outputKeys,
                fileNames);
        }
    }

    public static IReadOnlySet<string>
        NormalizeAllowedHosts(
            IEnumerable<string>? hosts)
    {
        if (hosts is null)
        {
            throw new WebRunnerValidationException(
                "AllowedHosts is required.");
        }

        var normalized =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        var idn =
            new IdnMapping();

        foreach (var candidate in hosts)
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                throw new WebRunnerValidationException(
                    "AllowedHosts cannot contain an empty host.");
            }

            var host =
                candidate
                    .Trim()
                    .TrimEnd('.');

            if (
                host.Contains('*') ||
                host.Contains('/') ||
                host.Contains('\\') ||
                host.Contains(':'))
            {
                throw new WebRunnerValidationException(
                    $"Allowed host '{candidate}' must be an " +
                    "exact DNS host. Wildcards, schemes, ports, " +
                    "and paths are not permitted.");
            }

            string asciiHost;

            try
            {
                asciiHost =
                    idn.GetAscii(host)
                        .ToLowerInvariant();
            }
            catch (ArgumentException)
            {
                throw new WebRunnerValidationException(
                    $"Allowed host '{candidate}' is invalid.");
            }

            if (
                Uri.CheckHostName(asciiHost) !=
                UriHostNameType.Dns)
            {
                throw new WebRunnerValidationException(
                    $"Allowed host '{candidate}' must be a DNS host.");
            }

            normalized.Add(asciiHost);
        }

        if (normalized.Count == 0)
        {
            throw new WebRunnerValidationException(
                "At least one allowed DNS host is required.");
        }

        if (normalized.Count > MaximumAllowedHosts)
        {
            throw new WebRunnerValidationException(
                $"AllowedHosts cannot exceed " +
                $"{MaximumAllowedHosts} entries.");
        }

        return normalized;
    }

    public static bool HostIsAllowed(
        string host,
        IReadOnlySet<string> allowedHosts)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        var normalized =
            host.Trim()
                .TrimEnd('.')
                .ToLowerInvariant();

        return allowedHosts.Contains(normalized);
    }

    private static void ValidateStep(
        WebRunnerStep step,
        int index,
        IReadOnlySet<string> allowedHosts,
        HashSet<string> stepKeys,
        HashSet<string> outputKeys,
        HashSet<string> fileNames)
    {
        ArgumentNullException.ThrowIfNull(step);

        RequireText(
            step.Key,
            $"Steps[{index}].Key",
            128);

        if (!stepKeys.Add(step.Key))
        {
            throw new WebRunnerValidationException(
                $"Duplicate Web Runner step key '{step.Key}'.");
        }

        if (
            step.TimeoutMilliseconds.HasValue &&
            (
                step.TimeoutMilliseconds.Value < 100 ||
                step.TimeoutMilliseconds.Value > 120000
            ))
        {
            throw new WebRunnerValidationException(
                $"Steps[{index}].TimeoutMilliseconds must be " +
                "between 100 and 120000.");
        }

        if (WebRunnerInteractionRules.IsSupported(step.Kind))
        {
            WebRunnerInteractionRules.Validate(step);
            return;
        }

        switch (step.Kind)
        {
            case WebRunnerStepKind.Navigate:
                ValidateHttpsUrl(
                    step.Url,
                    allowedHosts,
                    $"Steps[{index}].Url");
                break;

            case WebRunnerStepKind.Click:
            case WebRunnerStepKind.WaitForSelector:
                RequireSelector(
                    step.Selector,
                    index);
                break;

            case WebRunnerStepKind.Fill:
                RequireSelector(
                    step.Selector,
                    index);

                if (step.Value is null)
                {
                    throw new WebRunnerValidationException(
                        $"Steps[{index}].Value is required.");
                }

                if (step.Value.Length > 65536)
                {
                    throw new WebRunnerValidationException(
                        $"Steps[{index}].Value exceeds the " +
                        "maximum supported length.");
                }

                break;

            case WebRunnerStepKind.SelectOption:
                RequireSelector(
                    step.Selector,
                    index);

                RequireText(
                    step.Value,
                    $"Steps[{index}].Value",
                    4096);
                break;

            case WebRunnerStepKind.Screenshot:
                ValidateFileName(
                    step.FileName ??
                    $"{step.Key}.png",
                    index,
                    fileNames);
                break;

            case WebRunnerStepKind.ExtractTable:
                WebRunnerTableRules.ValidateDefinition(step);
                ValidateOutputKey(step.OutputKey, index, outputKeys);
                break;

            case WebRunnerStepKind.ExtractText:
                RequireSelector(
                    step.Selector,
                    index);

                ValidateOutputKey(
                    step.OutputKey,
                    index,
                    outputKeys);
                break;

            case WebRunnerStepKind.ExtractAttribute:
                RequireSelector(
                    step.Selector,
                    index);

                ValidateOutputKey(
                    step.OutputKey,
                    index,
                    outputKeys);

                RequireText(
                    step.AttributeName,
                    $"Steps[{index}].AttributeName",
                    256);
                break;

            default:
                throw new WebRunnerValidationException(
                    $"Steps[{index}].Kind is not supported.");
        }
    }

    private static void ValidateOutputKey(
        string? outputKey,
        int index,
        HashSet<string> outputKeys)
    {
        RequireText(
            outputKey,
            $"Steps[{index}].OutputKey",
            128);

        if (!OutputKeyPattern.IsMatch(outputKey!))
        {
            throw new WebRunnerValidationException(
                $"Steps[{index}].OutputKey contains " +
                "unsupported characters.");
        }

        if (!outputKeys.Add(outputKey!))
        {
            throw new WebRunnerValidationException(
                $"Duplicate Web Runner output key " +
                $"'{outputKey}'.");
        }
    }

    private static void ValidateFileName(
        string fileName,
        int index,
        HashSet<string> fileNames)
    {
        RequireText(
            fileName,
            $"Steps[{index}].FileName",
            255);

        if (
            !string.Equals(
                Path.GetFileName(fileName),
                fileName,
                StringComparison.Ordinal) ||
            fileName.Contains('/') ||
            fileName.Contains('\\'))
        {
            throw new WebRunnerValidationException(
                $"Steps[{index}].FileName must not " +
                "contain a path.");
        }

        if (
            !string.Equals(
                Path.GetExtension(fileName),
                ".png",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new WebRunnerValidationException(
                $"Steps[{index}].FileName must use " +
                "the .png extension.");
        }

        if (!fileNames.Add(fileName))
        {
            throw new WebRunnerValidationException(
                $"Duplicate screenshot file name " +
                $"'{fileName}'.");
        }
    }

    private static void ValidateHttpsUrl(
        string? value,
        IReadOnlySet<string> allowedHosts,
        string field)
    {
        RequireText(
            value,
            field,
            4096);

        if (
            !Uri.TryCreate(
                value,
                UriKind.Absolute,
                out var uri))
        {
            throw new WebRunnerValidationException(
                $"{field} must be an absolute URL.");
        }

        if (
            !string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new WebRunnerValidationException(
                $"{field} must use HTTPS.");
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new WebRunnerValidationException(
                $"{field} must not contain embedded credentials.");
        }

        if (
            !HostIsAllowed(
                uri.DnsSafeHost,
                allowedHosts))
        {
            throw new WebRunnerValidationException(
                $"{field} targets a host that is not " +
                "present in AllowedHosts.");
        }
    }

    private static void RequireSelector(
        string? selector,
        int index)
    {
        RequireText(
            selector,
            $"Steps[{index}].Selector",
            2048);
    }

    private static void RequireGuid(
        Guid value,
        string field)
    {
        if (value == Guid.Empty)
        {
            throw new WebRunnerValidationException(
                $"{field} is required.");
        }
    }

    private static void RequireText(
        string? value,
        string field,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new WebRunnerValidationException(
                $"{field} is required.");
        }

        if (value.Length > maximumLength)
        {
            throw new WebRunnerValidationException(
                $"{field} cannot exceed " +
                $"{maximumLength} characters.");
        }
    }
}