namespace Arty.Application.Artifacts;

public static class ArtifactApplicabilityModes
{
    public const string Unrestricted =
        "Unrestricted";

    public const string Restricted =
        "Restricted";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Unrestricted,
                Restricted
            },
            StringComparer.Ordinal);
}

public static class ApplicabilityDefinitionSourceTypes
{
    public const string Arty =
        "Arty";

    public const string Provider =
        "Provider";

    public const string Organization =
        "Organization";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Arty,
                Provider,
                Organization
            },
            StringComparer.Ordinal);
}

public sealed record BuiltInInScopeTechnologyPreset(
    Guid Id,
    string StableKey,
    string DisplayName);

public static class BuiltInInScopeTechnologies
{
    public static IReadOnlyList<
        BuiltInInScopeTechnologyPreset> All { get; } =
        new[]
        {
            new BuiltInInScopeTechnologyPreset(
                new Guid(
                    "74174000-0000-0000-0000-000000000001"),
                "windows-intune",
                "Windows - Intune"),

            new BuiltInInScopeTechnologyPreset(
                new Guid(
                    "74174000-0000-0000-0000-000000000002"),
                "windows-avd",
                "Windows - AVD"),

            new BuiltInInScopeTechnologyPreset(
                new Guid(
                    "74174000-0000-0000-0000-000000000003"),
                "macos",
                "macOS"),

            new BuiltInInScopeTechnologyPreset(
                new Guid(
                    "74174000-0000-0000-0000-000000000004"),
                "linux",
                "Linux"),

            new BuiltInInScopeTechnologyPreset(
                new Guid(
                    "74174000-0000-0000-0000-000000000005"),
                "mobile-ios",
                "Mobile - iOS"),

            new BuiltInInScopeTechnologyPreset(
                new Guid(
                    "74174000-0000-0000-0000-000000000006"),
                "mobile-android",
                "Mobile - Android"),

            new BuiltInInScopeTechnologyPreset(
                new Guid(
                    "74174000-0000-0000-0000-000000000007"),
                "mobile-ipad",
                "Mobile - iPad")
        };
}