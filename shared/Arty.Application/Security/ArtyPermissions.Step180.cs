namespace Arty.Application.Security;

public static partial class ArtyPermissions
{
    public static class Search
    {
        public const string View =
            "search.view";
    }

    public static class Notification
    {
        public const string View =
            "notification.view";

        public const string Manage =
            "notification.manage";
    }

    public static class Productivity
    {
        public const string View =
            "productivity.view";

        public const string Manage =
            "productivity.manage";
    }

    public static class Integration
    {
        public const string View =
            "integration.view";

        public const string Import =
            "integration.import";
    }
}