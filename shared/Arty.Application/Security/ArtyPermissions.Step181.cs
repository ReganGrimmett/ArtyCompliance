namespace Arty.Application.Security;

public static partial class ArtyPermissions
{
    public static class ProviderOperations
    {
        public const string View =
            "provider.operations.view";

        public const string Manage =
            "provider.operations.manage";
    }

    public static class Authority
    {
        public const string Transfer =
            "authority.transfer";
    }

    public static class Replica
    {
        public const string Manage =
            "replica.manage";

        public const string Reconcile =
            "replica.reconcile";
    }
}