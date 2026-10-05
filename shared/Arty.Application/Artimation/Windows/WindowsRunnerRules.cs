using System.Text.RegularExpressions;

namespace Arty.Application.Artimation.Windows;

public sealed class WindowsRunnerValidationException
    : Exception
{
    public WindowsRunnerValidationException(
        string message)
        : base(message)
    {
    }
}

public static class WindowsRunnerRules
{
    public const int MaximumSteps = 200;
    public const int MaximumAllowedFileRoots = 50;
    public const int MaximumAllowedRegistryRoots = 50;
    public const int MinimumTimeoutSeconds = 5;
    public const int MaximumTimeoutSeconds = 600;
    public const int DefaultTextMaximumBytes = 1_048_576;
    public const int MaximumTextBytes = 10_485_760;
    public const int DefaultMaximumItems = 250;
    public const int MaximumItems = 1000;

    private static readonly Regex StepKeyPattern =
        new(
            "^[A-Za-z0-9._:]+$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    private static readonly Regex ProcessNamePattern =
        new(
            "^[A-Za-z0-9._ -]+$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    public static void Validate(
        WindowsRunnerExecutionRequest request)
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

        if(!Arty.Application.Artimation.Workflow.ArtimationNativePurposeRules.IsValid(request.ArtimationVersionId,
            request.ActorOrganizationId,request.TargetOrganizationId,request.AssessmentId,request.ArtimationDefinitionId,
            request.ExecutionId,request.RunnerInstanceId,request.AuthoringTest))
            throw new WindowsRunnerValidationException("Published or immutable authoring-test purpose is required.");

        RequireGuid(
            request.RunnerInstanceId,
            nameof(request.RunnerInstanceId));

        RequireGuid(
            request.TargetMachineId,
            nameof(request.TargetMachineId));

        if (
            request.TimeoutSeconds <
                MinimumTimeoutSeconds ||
            request.TimeoutSeconds >
                MaximumTimeoutSeconds)
        {
            throw new WindowsRunnerValidationException(
                $"TimeoutSeconds must be between " +
                $"{MinimumTimeoutSeconds} and " +
                $"{MaximumTimeoutSeconds}.");
        }

        ValidateRoots(
            request.AllowedFileRoots,
            MaximumAllowedFileRoots,
            nameof(request.AllowedFileRoots));

        ValidateRoots(
            request.AllowedRegistryRoots,
            MaximumAllowedRegistryRoots,
            nameof(request.AllowedRegistryRoots));

        if (
            request.Steps is null ||
            request.Steps.Count == 0)
        {
            throw new WindowsRunnerValidationException(
                "At least one Windows Runner step is required.");
        }

        if (request.Steps.Count > MaximumSteps)
        {
            throw new WindowsRunnerValidationException(
                $"A Windows Runner execution cannot exceed " +
                $"{MaximumSteps} steps.");
        }

        var stepKeys =
            new HashSet<string>(
                StringComparer.Ordinal);

        var requiresFileRoots = false;
        var requiresRegistryRoots = false;

        for (
            var index = 0;
            index < request.Steps.Count;
            index++)
        {
            var step =
                request.Steps[index];

            ArgumentNullException.ThrowIfNull(step);

            RequireText(
                step.Key,
                $"Steps[{index}].Key",
                128);

            if (!StepKeyPattern.IsMatch(step.Key))
            {
                throw new WindowsRunnerValidationException(
                    $"Steps[{index}].Key contains " +
                    "unsupported characters.");
            }

            if (!stepKeys.Add(step.Key))
            {
                throw new WindowsRunnerValidationException(
                    $"Duplicate Windows Runner step key " +
                    $"'{step.Key}'.");
            }

            switch (step.Kind)
            {
                case WindowsRunnerStepKind.SystemInfo:
                    break;

                case WindowsRunnerStepKind.FileMetadata:
                case WindowsRunnerStepKind.FileSha256:
                    requiresFileRoots = true;

                    RequireText(
                        step.Path,
                        $"Steps[{index}].Path",
                        4096);

                    break;

                case WindowsRunnerStepKind.ReadTextFile:
                    requiresFileRoots = true;

                    RequireText(
                        step.Path,
                        $"Steps[{index}].Path",
                        4096);

                    ValidateMaximumBytes(
                        step.MaxBytes,
                        index);

                    break;

                case WindowsRunnerStepKind.DirectoryListing:
                    requiresFileRoots = true;

                    RequireText(
                        step.Path,
                        $"Steps[{index}].Path",
                        4096);

                    ValidateSearchPattern(
                        step.SearchPattern,
                        index);

                    ValidateMaximumItems(
                        step.MaxItems,
                        index);

                    break;

                case WindowsRunnerStepKind.RegistryValue:
                    requiresRegistryRoots = true;

                    RequireText(
                        step.RegistryPath,
                        $"Steps[{index}].RegistryPath",
                        4096);

                    RequireText(
                        step.RegistryValueName,
                        $"Steps[{index}].RegistryValueName",
                        512);

                    break;

                case WindowsRunnerStepKind.ProcessSnapshot:
                    ValidateProcessName(
                        step.ProcessName,
                        index);

                    ValidateMaximumItems(
                        step.MaxItems,
                        index);

                    break;

                default:
                    throw new WindowsRunnerValidationException(
                        $"Steps[{index}].Kind is not supported.");
            }
        }

        if (
            requiresFileRoots &&
            (
                request.AllowedFileRoots is null ||
                request.AllowedFileRoots.Count == 0
            ))
        {
            throw new WindowsRunnerValidationException(
                "AllowedFileRoots is required when a " +
                "file-system collection step is present.");
        }

        if (
            requiresRegistryRoots &&
            (
                request.AllowedRegistryRoots is null ||
                request.AllowedRegistryRoots.Count == 0
            ))
        {
            throw new WindowsRunnerValidationException(
                "AllowedRegistryRoots is required when a " +
                "registry collection step is present.");
        }
    }

    private static void ValidateRoots(
        IReadOnlyList<string>? roots,
        int maximumCount,
        string field)
    {
        if (roots is null)
        {
            throw new WindowsRunnerValidationException(
                $"{field} is required.");
        }

        if (roots.Count > maximumCount)
        {
            throw new WindowsRunnerValidationException(
                $"{field} cannot exceed " +
                $"{maximumCount} entries.");
        }

        foreach (var root in roots)
        {
            RequireText(
                root,
                field,
                4096);
        }
    }

    private static void ValidateMaximumBytes(
        int? value,
        int index)
    {
        if (!value.HasValue)
        {
            return;
        }

        if (
            value.Value < 1 ||
            value.Value > MaximumTextBytes)
        {
            throw new WindowsRunnerValidationException(
                $"Steps[{index}].MaxBytes must be between " +
                $"1 and {MaximumTextBytes}.");
        }
    }

    private static void ValidateMaximumItems(
        int? value,
        int index)
    {
        if (!value.HasValue)
        {
            return;
        }

        if (
            value.Value < 1 ||
            value.Value > MaximumItems)
        {
            throw new WindowsRunnerValidationException(
                $"Steps[{index}].MaxItems must be between " +
                $"1 and {MaximumItems}.");
        }
    }

    private static void ValidateSearchPattern(
        string? value,
        int index)
    {
        if (value is null)
        {
            return;
        }

        RequireText(
            value,
            $"Steps[{index}].SearchPattern",
            256);

        if (
            value.Contains('/') ||
            value.Contains('\\') ||
            value.Contains("..",
                StringComparison.Ordinal))
        {
            throw new WindowsRunnerValidationException(
                $"Steps[{index}].SearchPattern must not " +
                "contain a path.");
        }
    }

    private static void ValidateProcessName(
        string? value,
        int index)
    {
        if (value is null)
        {
            return;
        }

        RequireText(
            value,
            $"Steps[{index}].ProcessName",
            256);

        if (!ProcessNamePattern.IsMatch(value))
        {
            throw new WindowsRunnerValidationException(
                $"Steps[{index}].ProcessName contains " +
                "unsupported characters.");
        }
    }

    private static void RequireGuid(
        Guid value,
        string field)
    {
        if (value == Guid.Empty)
        {
            throw new WindowsRunnerValidationException(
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
            throw new WindowsRunnerValidationException(
                $"{field} is required.");
        }

        if (value.Length > maximumLength)
        {
            throw new WindowsRunnerValidationException(
                $"{field} cannot exceed " +
                $"{maximumLength} characters.");
        }
    }
}