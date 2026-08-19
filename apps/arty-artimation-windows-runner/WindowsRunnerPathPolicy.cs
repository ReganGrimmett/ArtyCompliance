namespace Arty.Artimation.WindowsRunner;

public sealed class WindowsRunnerPathPolicy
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
                NormalizeLocalPath(
                    root,
                    "Allowed file root"));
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
                "No file-system roots are authorized.");
        }

        var fullPath =
            NormalizeLocalPath(
                candidate,
                "Requested path");

        var authorizedRoot =
            allowedRoots.FirstOrDefault(
                root =>
                    IsUnderRoot(
                        fullPath,
                        root));

        if (authorizedRoot is null)
        {
            throw new WindowsRunnerPolicyException(
                $"Requested path '{fullPath}' is outside " +
                "the authorized file-system roots.");
        }

        EnsureNoReparsePointEscape(
            fullPath,
            authorizedRoot);

        return fullPath;
    }

    public bool IsUnderRoot(
        string candidate,
        string root)
    {
        if (
            string.Equals(
                candidate,
                root,
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var rootWithSeparator =
            root.EndsWith(
                Path.DirectorySeparatorChar)
                ? root
                : root +
                    Path.DirectorySeparatorChar;

        return candidate.StartsWith(
            rootWithSeparator,
            StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeLocalPath(
        string value,
        string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new WindowsRunnerPolicyException(
                $"{field} is required.");
        }

        var candidate =
            value.Trim();

        if (
            candidate.StartsWith(
                @"\\",
                StringComparison.Ordinal) ||
            candidate.StartsWith(
                @"\\?\",
                StringComparison.Ordinal) ||
            candidate.StartsWith(
                @"\\.\",
                StringComparison.Ordinal))
        {
            throw new WindowsRunnerPolicyException(
                $"{field} must use a local drive path. " +
                "UNC and Windows device paths are denied.");
        }

        if (
            candidate.Length < 3 ||
            !char.IsAsciiLetter(candidate[0]) ||
            candidate[1] != ':' ||
            (
                candidate[2] != '\\' &&
                candidate[2] != '/'
            ))
        {
            throw new WindowsRunnerPolicyException(
                $"{field} must use an absolute " +
                "drive-qualified Windows path.");
        }

        if (
            candidate.IndexOf(
                ':',
                2) >= 0)
        {
            throw new WindowsRunnerPolicyException(
                $"{field} must not reference an " +
                "alternate data stream.");
        }

        string fullPath;

        try
        {
            fullPath =
                Path.GetFullPath(candidate);
        }
        catch (
            Exception exception)
            when (
                exception is ArgumentException ||
                exception is NotSupportedException ||
                exception is PathTooLongException)
        {
            throw new WindowsRunnerPolicyException(
                $"{field} is invalid.",
                exception);
        }

        var pathRoot =
            Path.GetPathRoot(fullPath);

        if (string.IsNullOrWhiteSpace(pathRoot))
        {
            throw new WindowsRunnerPolicyException(
                $"{field} does not have a valid drive root.");
        }

        if (
            string.Equals(
                fullPath,
                pathRoot,
                StringComparison.OrdinalIgnoreCase))
        {
            return pathRoot;
        }

        return fullPath.TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
    }

    private static void EnsureNoReparsePointEscape(
        string candidate,
        string authorizedRoot)
    {
        string? current =
            candidate;

        while (
            current is not null &&
            IsAtOrUnderRoot(
                current,
                authorizedRoot))
        {
            if (
                File.Exists(current) ||
                Directory.Exists(current))
            {
                FileAttributes attributes;

                try
                {
                    attributes =
                        File.GetAttributes(current);
                }
                catch (
                    Exception exception)
                    when (
                        exception is UnauthorizedAccessException ||
                        exception is IOException)
                {
                    throw new WindowsRunnerPolicyException(
                        $"Unable to validate path '{current}'.",
                        exception);
                }

                if (
                    attributes.HasFlag(
                        FileAttributes.ReparsePoint))
                {
                    throw new WindowsRunnerPolicyException(
                        $"Path '{current}' contains a " +
                        "reparse point and was denied.");
                }
            }

            if (
                string.Equals(
                    current,
                    authorizedRoot,
                    StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            current =
                Directory.GetParent(current)
                    ?.FullName;
        }
    }

    private static bool IsAtOrUnderRoot(
        string candidate,
        string root)
    {
        if (
            string.Equals(
                candidate,
                root,
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var rootWithSeparator =
            root.EndsWith(
                Path.DirectorySeparatorChar)
                ? root
                : root +
                    Path.DirectorySeparatorChar;

        return candidate.StartsWith(
            rootWithSeparator,
            StringComparison.OrdinalIgnoreCase);
    }
}