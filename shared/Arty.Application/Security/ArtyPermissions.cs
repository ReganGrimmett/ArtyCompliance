namespace Arty.Application.Security;

public static class ArtyPermissions
{
    public static class Organization
    {
        public const string View =
            "organization.view";

        public const string Manage =
            "organization.manage";
    }

    public static class Users
    {
        public const string View =
            "users.view";

        public const string Manage =
            "users.manage";
    }

    public static class Assessment
    {
        public const string View =
            "assessment.view";

        public const string Create =
            "assessment.create";

        public const string Manage =
            "assessment.manage";
    }

    public static class Framework
    {
        public const string View =
            "framework.view";

        public const string Manage =
            "framework.manage";

        public const string Publish =
            "framework.publish";
    }

    public static class Artifact
    {
        public const string View =
            "artifact.view";

        public const string Upload =
            "artifact.upload";

        public const string Review =
            "artifact.review";

        public const string Approve =
            "artifact.approve";
    }

    public static class Technology
    {
        public const string View =
            "technology.view";

        public const string Manage =
            "technology.manage";
    }
    public static class Report
    {
        public const string View =
            "report.view";

        public const string Export =
            "report.export";
    }

    public static IReadOnlyList<string> All { get; } =
        new[]
        {
            Organization.View,
            Organization.Manage,

            Users.View,
            Users.Manage,

            Assessment.View,
            Assessment.Create,
            Assessment.Manage,

            Framework.View,
            Framework.Manage,
            Framework.Publish,

            Artifact.View,
            Artifact.Upload,
            Artifact.Review,
            Artifact.Approve,

            Technology.View,
            Technology.Manage,

            Report.View,
            Report.Export
        };

    private static readonly HashSet<string>
        KnownPermissions =
            new(
                All,
                StringComparer.Ordinal);

    public static bool IsDefined(
        string? permission)
    {
        return
            !string.IsNullOrWhiteSpace(
                permission) &&
            KnownPermissions.Contains(
                permission);
    }
}