using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Data.Tenant.WorkManagement;

namespace Arty.Api.Tests;

public sealed class AssessmentPrimaryResourceContractTests
{
    [Fact]
    public void ResourceAssignment_ContainsIndependentPrimaryFlag()
    {
        var property =
            typeof(AssessmentResourceAssignment)
                .GetProperty(
                    nameof(
                        AssessmentResourceAssignment.IsPrimary));

        Assert.NotNull(
            property);

        Assert.Equal(
            typeof(bool),
            property!.PropertyType);
    }

    [Fact]
    public void WorkspacePrimaryResourceSummary_DoesNotExposeProviderConfiguration()
    {
        var properties =
            typeof(AssessmentWorkspacePrimaryResourceSummary)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.OrdinalIgnoreCase);

        Assert.Contains(
            "AssignmentId",
            properties);

        Assert.Contains(
            "ResourceRoleDefinitionId",
            properties);

        Assert.Contains(
            "AssignedUserId",
            properties);

        Assert.DoesNotContain(
            "ProviderConfiguration",
            properties);

        Assert.DoesNotContain(
            "ProviderTemplate",
            properties);

        Assert.DoesNotContain(
            "ProviderMethodology",
            properties);
    }
}
