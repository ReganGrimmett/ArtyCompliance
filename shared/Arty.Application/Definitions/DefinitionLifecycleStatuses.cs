namespace Arty.Application.Definitions;

public static class DefinitionLifecycleStatuses
{
    public const string Draft = "Draft";

    public const string Published = "Published";

    public const string Retired = "Retired";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Draft,
                Published,
                Retired
            },
            StringComparer.Ordinal);

    public static bool IsDefined(
        string? status)
    {
        return
            !string.IsNullOrWhiteSpace(status) &&
            All.Contains(status);
    }
}