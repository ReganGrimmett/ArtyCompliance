using System;
using System.IO;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveHistoryArtifactBindingReconciliationContractTests
{
    [Fact]
    public void
        ObjectiveHistory_RootsArtifactDiscoveryInImmutableRequirementRelationships()
    {
        var source =
            ReadRepositorySource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveConnectedExpansionTenantService.cs");

        Assert.Contains(
            "var artifactRequirementIds =",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentArtifactRelationship",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "relationship.LogicalNodeId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".AssessmentArtifactRequirementId",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ObjectiveHistory_IncludesDurableArtifactVersionBindingsForHistoricalDiscovery()
    {
        var source =
            ReadRepositorySource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveConnectedExpansionTenantService.cs");

        Assert.Contains(
            "var boundArtifactIds =",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentArtifactVersionBinding",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentArtifactRequirementId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "binding",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Concat(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "boundArtifactIds",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        LiveObjectiveArtifactProjection_RemainsCurrentCanonicalProjection()
    {
        var source =
            ReadRepositorySource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveArtifactProjectionTenantService.cs");

        Assert.Contains(
            "AssessmentArtifactRequirementControlBinding",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentArtifactRequirement",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "requirement.ArtifactId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentObjectiveArtifactAssociation",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "association.IsActive",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ObjectiveArtifactHistory_RemainsArtifactViewPermissionGated()
    {
        var source =
            ReadRepositorySource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveConnectedExpansionTenantService.cs");

        var permissionIndex =
            source.IndexOf(
                "ArtyPermissions.Artifact.View",
                StringComparison.Ordinal);

        var bindingIndex =
            source.IndexOf(
                "var boundArtifactIds =",
                StringComparison.Ordinal);

        var lifecycleIndex =
            source.IndexOf(
                "ArtifactLifecycleEvent",
                bindingIndex,
                StringComparison.Ordinal);

        Assert.True(
            permissionIndex >= 0);

        Assert.True(
            bindingIndex >
                permissionIndex);

        Assert.True(
            lifecycleIndex >
                bindingIndex);
    }

    [Fact]
    public void
        CanonicalBindingModel_PreservesRequirementArtifactAndActorProvenance()
    {
        var source =
            ReadRepositorySource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Entities",
                "AssessmentArtifactVersionBinding.cs");

        foreach (
            var required in new[]
            {
                "AssessmentId",
                "AssessmentArtifactRequirementId",
                "ArtifactId",
                "ArtifactVersionId",
                "BoundByUserId",
                "ActorOrganizationId",
                "AccessPath",
                "Designation",
                "AccessGrantId",
                "BoundAtUtc"
            })
        {
            Assert.Contains(
                required,
                source,
                StringComparison.Ordinal);
        }
    }

    private static string
        ReadRepositorySource(
            params string[] relativePath)
    {
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            var candidateParts =
                new string[
                    relativePath.Length +
                    1];

            candidateParts[0] =
                current.FullName;

            Array.Copy(
                relativePath,
                0,
                candidateParts,
                1,
                relativePath.Length);

            var candidate =
                Path.Combine(
                    candidateParts);

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            current =
                current.Parent;
        }

        throw new FileNotFoundException(
            $"Repository source was not found: {string.Join(Path.DirectorySeparatorChar, relativePath)}");
    }
}
