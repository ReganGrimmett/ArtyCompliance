using Microsoft.Win32;

namespace Arty.Artimation.WindowsRunner;

public sealed class WindowsRunnerRegistryPolicy
{
    public IReadOnlyList<string> NormalizeAllowedRoots(
        IEnumerable<string> roots)
    {
        ArgumentNullException.ThrowIfNull(roots);

        var normalized =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        foreach (var root in roots)
        {
            normalized.Add(
                NormalizeRegistryPath(root));
        }

        return normalized
            .OrderBy(
                value => value,
                StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public string ResolveAuthorizedPath(
        string candidate,
        IReadOnlyList<string> allowedRoots)
    {
        ArgumentNullException.ThrowIfNull(allowedRoots);

        if (allowedRoots.Count == 0)
        {
            throw new WindowsRunnerPolicyException(
                "No registry roots are authorized.");
        }

        var normalized =
            NormalizeRegistryPath(candidate);

        var allowed =
            allowedRoots.Any(
                root =>
                    string.Equals(
                        normalized,
                        root,
                        StringComparison.OrdinalIgnoreCase) ||
                    normalized.StartsWith(
                        root + "\\",
                        StringComparison.OrdinalIgnoreCase));

        if (!allowed)
        {
            throw new WindowsRunnerPolicyException(
                $"Registry path '{normalized}' is outside " +
                "the authorized registry roots.");
        }

        return normalized;
    }

    public object ReadValue(
        string authorizedPath,
        string valueName)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "Windows Registry collection requires Windows.");
        }

        var parsed =
            ParseRegistryPath(
                authorizedPath);

        using var baseKey =
            RegistryKey.OpenBaseKey(
                parsed.Hive,
                RegistryView.Default);

        using var key =
            string.IsNullOrWhiteSpace(parsed.SubKey)
                ? baseKey
                : baseKey.OpenSubKey(
                    parsed.SubKey,
                    writable: false);

        if (key is null)
        {
            throw new FileNotFoundException(
                $"Registry key '{authorizedPath}' " +
                "was not found.");
        }

        object? value;

        try
        {
            value =
                key.GetValue(
                    valueName,
                    null,
                    RegistryValueOptions
                        .DoNotExpandEnvironmentNames);
        }
        catch (
            Exception exception)
            when (
                exception is UnauthorizedAccessException ||
                exception is System.Security.SecurityException)
        {
            throw new WindowsRunnerPolicyException(
                $"Access to registry value " +
                $"'{authorizedPath}\\{valueName}' " +
                "was denied.",
                exception);
        }

        if (value is null)
        {
            throw new FileNotFoundException(
                $"Registry value '{valueName}' was not " +
                $"found at '{authorizedPath}'.");
        }

        var kind =
            key.GetValueKind(valueName);

        return new
        {
            Path = authorizedPath,
            ValueName = valueName,
            Kind = kind.ToString(),
            Value = value
        };
    }

    public string NormalizeRegistryPath(
        string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new WindowsRunnerPolicyException(
                "Registry path is required.");
        }

        var candidate =
            value.Trim()
                .Replace(
                    '/',
                    '\\')
                .TrimEnd('\\');

        if (
            candidate.StartsWith(
                @"\\",
                StringComparison.Ordinal))
        {
            throw new WindowsRunnerPolicyException(
                "Remote registry paths are denied.");
        }

        var separator =
            candidate.IndexOf('\\');

        var hive =
            separator < 0
                ? candidate
                : candidate[..separator];

        var remainder =
            separator < 0
                ? string.Empty
                : candidate[(separator + 1)..];

        var canonicalHive =
            hive.ToUpperInvariant() switch
            {
                "HKLM" =>
                    "HKEY_LOCAL_MACHINE",

                "HKEY_LOCAL_MACHINE" =>
                    "HKEY_LOCAL_MACHINE",

                "HKCU" =>
                    "HKEY_CURRENT_USER",

                "HKEY_CURRENT_USER" =>
                    "HKEY_CURRENT_USER",

                _ =>
                    throw new WindowsRunnerPolicyException(
                        $"Registry hive '{hive}' is not " +
                        "permitted by the Windows Runner.")
            };

        if (
            remainder.Contains(
                "..",
                StringComparison.Ordinal))
        {
            throw new WindowsRunnerPolicyException(
                "Registry path traversal syntax is denied.");
        }

        return string.IsNullOrWhiteSpace(remainder)
            ? canonicalHive
            : canonicalHive +
                "\\" +
                remainder;
    }

    private static ParsedRegistryPath ParseRegistryPath(
        string normalized)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "Windows Registry collection requires Windows.");
        }
        var separator =
            normalized.IndexOf('\\');

        var hiveName =
            separator < 0
                ? normalized
                : normalized[..separator];

        var subKey =
            separator < 0
                ? string.Empty
                : normalized[(separator + 1)..];

        var hive =
            hiveName switch
            {
                "HKEY_LOCAL_MACHINE" =>
                    RegistryHive.LocalMachine,

                "HKEY_CURRENT_USER" =>
                    RegistryHive.CurrentUser,

                _ =>
                    throw new WindowsRunnerPolicyException(
                        $"Registry hive '{hiveName}' " +
                        "is not supported.")
            };

        return new ParsedRegistryPath(
            hive,
            subKey);
    }

    private sealed record ParsedRegistryPath(
        RegistryHive Hive,
        string SubKey);
}