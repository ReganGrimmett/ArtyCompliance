namespace Arty.Application.Security;

public static partial class ArtyPermissions
{
    public static class Deployment
    {
        public const string View =
            "deployment.view";

        public const string Manage =
            "deployment.manage";
    }

    public static class Storage
    {
        public const string Manage =
            "storage.manage";
    }
}