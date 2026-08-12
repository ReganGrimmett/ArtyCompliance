namespace Arty.Api.Data.Entities;

public static class TenantProvisioningStatuses
{
    public const string Pending =
        "Pending";

    public const string Provisioning =
        "Provisioning";

    public const string Provisioned =
        "Provisioned";

    public const string Failed =
        "Failed";

    public static bool IsKnown(
        string? status)
    {
        return status is
            Pending or
            Provisioning or
            Provisioned or
            Failed;
    }

    public static bool CanRetry(
        string? status)
    {
        return status is
            Pending or
            Provisioning or
            Failed;
    }
}

public static class TenantDatabaseConventions
{
    public static string GetDatabaseName(
        Guid organizationId)
    {
        if (organizationId == Guid.Empty)
        {
            throw new ArgumentException(
                "Organization ID cannot be empty.",
                nameof(organizationId));
        }

        return
            $"arty_tenant_{organizationId:N}";
    }

    public static bool IsExpectedDatabaseName(
        Guid organizationId,
        string? databaseName)
    {
        if (organizationId == Guid.Empty ||
            string.IsNullOrWhiteSpace(databaseName))
        {
            return false;
        }

        return string.Equals(
            GetDatabaseName(organizationId),
            databaseName,
            StringComparison.Ordinal);
    }
}
