using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Frameworks;

namespace Arty.Api.Data.Tenant.Frameworks;

public static class FrameworkDeletionPolicy
{
    public static string? Validate(
        FrameworkDefinition framework,
        IReadOnlyCollection<FrameworkVersion> versions,
        Guid ownerOrganizationId,
        Guid expectedConcurrencyToken)
    {
        ArgumentNullException.ThrowIfNull(framework);
        ArgumentNullException.ThrowIfNull(versions);

        if (ownerOrganizationId == Guid.Empty)
        {
            return
                "A valid framework owner organization is required.";
        }

        if (framework.ConcurrencyToken !=
            expectedConcurrencyToken)
        {
            return
                "The framework changed since it was loaded. " +
                "Reload it before retrying.";
        }

        if (!string.Equals(
                framework.Layer,
                FrameworkLayers.OrganizationConfiguration,
                StringComparison.Ordinal))
        {
            return
                "Only organization-configured frameworks " +
                "can be permanently deleted.";
        }

        if (framework.OriginOrganizationId !=
            ownerOrganizationId)
        {
            return
                "Only the organization that authored this " +
                "framework can permanently delete it.";
        }

        if (framework.CurrentPublishedVersionId.HasValue)
        {
            return
                "Published frameworks cannot be permanently " +
                "deleted. Archive the framework instead.";
        }

        if (versions.Any(
                version =>
                    !string.Equals(
                        version.Status,
                        FrameworkVersionStatuses.Draft,
                        StringComparison.Ordinal)))
        {
            return
                "A framework with published or archived " +
                "version history cannot be permanently " +
                "deleted. Archive the framework instead.";
        }

        return null;
    }
}