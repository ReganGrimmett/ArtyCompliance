using System.Globalization;
using System.Text;

namespace Arty.Api.Data.Tenant.Artifacts;

internal static class GovernedStableKeyGenerator
{
    public static string CreateBase(
        string displayName,
        int maximumLength = 128)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException(
                "A display name is required.",
                nameof(displayName));
        }

        if (maximumLength < 8)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumLength));
        }

        var decomposed =
            displayName
                .Trim()
                .Normalize(
                    NormalizationForm.FormD);

        var builder =
            new StringBuilder();

        var pendingSeparator =
            false;

        foreach (var character in decomposed)
        {
            if (
                CharUnicodeInfo.GetUnicodeCategory(
                    character) ==
                UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var value =
                char.ToLowerInvariant(
                    character);

            var supported =
                value is >= 'a' and <= 'z' ||
                value is >= '0' and <= '9';

            if (supported)
            {
                if (
                    pendingSeparator &&
                    builder.Length > 0 &&
                    builder.Length <
                        maximumLength)
                {
                    builder.Append('-');
                }

                pendingSeparator =
                    false;

                if (
                    builder.Length <
                    maximumLength)
                {
                    builder.Append(value);
                }

                continue;
            }

            if (builder.Length > 0)
            {
                pendingSeparator =
                    true;
            }
        }

        var result =
            builder
                .ToString()
                .Trim('-');

        if (result.Length == 0)
        {
            result =
                "item";
        }

        if (
            result.Length >
            maximumLength)
        {
            result =
                result[..maximumLength]
                    .TrimEnd('-');
        }

        return result;
    }

    public static string WithOrdinalSuffix(
        string baseKey,
        int ordinal,
        int maximumLength = 128)
    {
        if (ordinal < 2)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ordinal));
        }

        var suffix =
            $"-{ordinal}";

        var baseLength =
            maximumLength -
            suffix.Length;

        if (baseLength < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumLength));
        }

        var prefix =
            baseKey.Length <=
            baseLength
                ? baseKey
                : baseKey[..baseLength]
                    .TrimEnd('-');

        if (prefix.Length == 0)
        {
            prefix =
                "item";
        }

        return prefix + suffix;
    }
}