using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;


namespace Arty.Api.Data.Tenant.ComplianceOperations;


public readonly record struct ComplianceOperationsSourceAuthority(
    string SourceKey,
    string SourceAuthorityKey);


public sealed record ComplianceOperationsSourceDetailPresentation(
    string SourceObjectName,
    string ObjectType,
    DateTime LastObservedAtUtc,
    bool HealthVisible,
    DateTime? LastSuccessfulSyncAtUtc,
    string? SourceStatus,
    string Relationship);


public static class ComplianceOperationsSourceDetailProjection
{
    public static async Task<
        IReadOnlyDictionary<
            ComplianceOperationsSourceAuthority,
            ComplianceSourceHealth>>
        LoadHealthAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IEnumerable<ComplianceOperationsSourceAuthority> sources,
            bool authorized,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(sources);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        if (!authorized)
        {
            return new Dictionary<
                ComplianceOperationsSourceAuthority,
                ComplianceSourceHealth>();
        }

        var required =
            sources
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(
                            value.SourceKey) &&
                        !string.IsNullOrWhiteSpace(
                            value.SourceAuthorityKey))
                .Distinct()
                .ToArray();

        if (required.Length == 0)
        {
            return new Dictionary<
                ComplianceOperationsSourceAuthority,
                ComplianceSourceHealth>();
        }

        var sourceKeys =
            required
                .Select(
                    value =>
                        value.SourceKey)
                .Distinct(
                    StringComparer.Ordinal)
                .ToArray();

        var rows =
            await db
                .Set<ComplianceSourceHealth>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        sourceKeys.Contains(
                            value.SourceKey))
                .ToArrayAsync(
                    cancellationToken);

        var requiredSet =
            required.ToHashSet();

        return rows
            .Where(
                value =>
                    requiredSet.Contains(
                        new(
                            value.SourceKey,
                            value.SourceAuthorityKey)))
            .GroupBy(
                value =>
                    new ComplianceOperationsSourceAuthority(
                        value.SourceKey,
                        value.SourceAuthorityKey))
            .ToDictionary(
                group =>
                    group.Key,
                group =>
                    group
                        .OrderByDescending(
                            value =>
                                value.UpdatedAtUtc)
                        .ThenByDescending(
                            value =>
                                value.Id)
                        .First());
    }


    public static ComplianceOperationsSourceDetailPresentation
        Create(
            string sourceKey,
            string sourceAuthorityKey,
            string canonicalDisplayName,
            string objectKind,
            string bindingState,
            DateTime lastObservedAtUtc,
            bool healthVisible,
            IReadOnlyDictionary<
                ComplianceOperationsSourceAuthority,
                ComplianceSourceHealth>
                sourceHealth)
    {
        ArgumentNullException.ThrowIfNull(sourceHealth);

        ComplianceSourceHealth? health =
            null;

        if (healthVisible)
        {
            sourceHealth.TryGetValue(
                new(
                    sourceKey,
                    sourceAuthorityKey),
                out health);
        }

        return new(
            SourceObjectName(
                canonicalDisplayName,
                objectKind),
            ObjectTypeLabel(
                objectKind),
            lastObservedAtUtc,
            healthVisible,
            health?.LastSuccessfulSyncAtUtc,
            health?.Status,
            RelationshipLabel(
                objectKind,
                bindingState));
    }


    public static string SourceObjectName(
        string canonicalDisplayName,
        string objectKind)
    {
        var displayName =
            string.IsNullOrWhiteSpace(
                canonicalDisplayName)
                ? "Not available"
                : canonicalDisplayName.Trim();

        return objectKind switch
        {
            ComplianceOperationsSourceObjectKinds.GroupMembership =>
                $"{displayName} membership",

            ComplianceOperationsSourceObjectKinds.GroupOwner =>
                $"{displayName} owner relationship",

            ComplianceOperationsSourceObjectKinds.SharePointAccess =>
                $"{displayName} SharePoint access",

            ComplianceOperationsSourceObjectKinds.PrivilegedAssignment =>
                $"{displayName} assignment",

            ComplianceOperationsSourceObjectKinds.SoftwareVersion =>
                $"{displayName} version",

            ComplianceOperationsSourceObjectKinds.SoftwareInstallation =>
                $"{displayName} installation",

            _ =>
                displayName
        };
    }


    public static string ObjectTypeLabel(
        string objectKind) =>
        objectKind switch
        {
            ComplianceOperationsSourceObjectKinds.User =>
                "User",

            ComplianceOperationsSourceObjectKinds.Device =>
                "Device",

            ComplianceOperationsSourceObjectKinds.Group =>
                "Group",

            ComplianceOperationsSourceObjectKinds.GroupMembership =>
                "Group Membership",

            ComplianceOperationsSourceObjectKinds.GroupOwner =>
                "Group Owner",

            ComplianceOperationsSourceObjectKinds.PrivilegedAssignment =>
                "Privileged Assignment",

            ComplianceOperationsSourceObjectKinds.SoftwareProduct =>
                "Software Product",

            ComplianceOperationsSourceObjectKinds.SoftwareVersion =>
                "Software Version",

            ComplianceOperationsSourceObjectKinds.SoftwareInstallation =>
                "Software Installation",

            ComplianceOperationsSourceObjectKinds.SharePointAccess =>
                "SharePoint Access",

            _ =>
                string.IsNullOrWhiteSpace(
                    objectKind)
                    ? "Not available"
                    : objectKind.Trim()
        };


    public static string RelationshipLabel(
        string objectKind,
        string bindingState) =>
        objectKind switch
        {
            ComplianceOperationsSourceObjectKinds.GroupMembership =>
                "Membership",

            ComplianceOperationsSourceObjectKinds.GroupOwner =>
                "Ownership",

            ComplianceOperationsSourceObjectKinds.SharePointAccess =>
                "SharePoint Access",

            ComplianceOperationsSourceObjectKinds.PrivilegedAssignment =>
                "Privileged Assignment",

            ComplianceOperationsSourceObjectKinds.SoftwareVersion =>
                "Product Version",

            ComplianceOperationsSourceObjectKinds.SoftwareInstallation =>
                "Installed Software",

            _ =>
                string.IsNullOrWhiteSpace(
                    bindingState)
                    ? "Not available"
                    : bindingState.Trim()
        };


    public static string? RestrictedTechnical(
        bool authorized,
        string? value) =>
        authorized
            ? value
            : null;
}