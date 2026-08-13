namespace Arty.Application.Definitions;

public static class FieldDataTypes
{
    public const string Text = "text";

    public const string LongText = "long_text";

    public const string Integer = "integer";

    public const string Decimal = "decimal";

    public const string Boolean = "boolean";

    public const string Date = "date";

    public const string DateTime = "date_time";

    public const string SingleSelect = "single_select";

    public const string MultiSelect = "multi_select";

    public const string Guid = "guid";

    public const string Url = "url";

    public const string Email = "email";

    public const string Json = "json";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Text,
                LongText,
                Integer,
                Decimal,
                Boolean,
                Date,
                DateTime,
                SingleSelect,
                MultiSelect,
                Guid,
                Url,
                Email,
                Json
            },
            StringComparer.Ordinal);

    public static bool IsDefined(
        string? dataType)
    {
        return
            !string.IsNullOrWhiteSpace(dataType) &&
            All.Contains(dataType);
    }

    public static bool IsSelectType(
        string dataType)
    {
        return
            string.Equals(
                dataType,
                SingleSelect,
                StringComparison.Ordinal) ||
            string.Equals(
                dataType,
                MultiSelect,
                StringComparison.Ordinal);
    }

    public static bool IsNumeric(
        string dataType)
    {
        return
            string.Equals(
                dataType,
                Integer,
                StringComparison.Ordinal) ||
            string.Equals(
                dataType,
                Decimal,
                StringComparison.Ordinal);
    }

    public static bool SupportsLengthConstraints(
        string dataType)
    {
        return
            string.Equals(
                dataType,
                Text,
                StringComparison.Ordinal) ||
            string.Equals(
                dataType,
                LongText,
                StringComparison.Ordinal) ||
            string.Equals(
                dataType,
                Url,
                StringComparison.Ordinal) ||
            string.Equals(
                dataType,
                Email,
                StringComparison.Ordinal);
    }

    public static bool SupportsPattern(
        string dataType)
    {
        return
            SupportsLengthConstraints(
                dataType);
    }
}