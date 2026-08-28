using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Assessments;

namespace Arty.Api.Tests;

public sealed class
    AssessmentConfigurationBackendContractTests
{
    [Fact]
    public void
        Assessment_PersistsRequiredConfigurationReferences()
    {
        var properties =
            typeof(Assessment)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            "TenantReviewDueDate",
            properties);

        Assert.Contains(
            "ReadinessReviewDueDate",
            properties);

        Assert.Contains(
            "ArtifactDueDate",
            properties);

        Assert.Contains(
            "C3PaoOrganizationId",
            properties);

        Assert.Contains(
            "AssessorAssignments",
            properties);
    }

    [Fact]
    public void
        AssessorAssignment_PreservesLifecycleAndLeadState()
    {
        var properties =
            typeof(AssessmentAssessorAssignment)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            "AssessorUserId",
            properties);

        Assert.Contains(
            "IsLead",
            properties);

        Assert.Contains(
            "IsActive",
            properties);

        Assert.Contains(
            "AssignedByUserId",
            properties);

        Assert.Contains(
            "RemovedByUserId",
            properties);

        Assert.Contains(
            "ConcurrencyToken",
            properties);
    }

    [Fact]
    public void
        DueDateRules_EnforceRequiredChronology()
    {
        var tenant =
            new DateTime(
                2026,
                9,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc);

        var readiness =
            tenant.AddDays(7);

        var artifact =
            readiness.AddDays(7);

        var assessment =
            artifact.AddDays(7);

        Assert.True(
            AssessmentConfigurationRules
                .AreDueDatesOrdered(
                    tenant,
                    readiness,
                    artifact,
                    assessment));

        Assert.False(
            AssessmentConfigurationRules
                .AreDueDatesOrdered(
                    readiness,
                    tenant,
                    artifact,
                    assessment));
    }

    [Fact]
    public void
        ConfigurationPersistence_HasNoControlPlaneUserForeignKey()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentConfigurationModelConfiguration.cs");

        Assert.Contains(
            "assessment_assessor_assignments",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "HasOne(x => x.Assessment)",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "HasOne<User>",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "DisplayName",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "Email",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ConfigurationEndpoints_EnforceBoundaryAndPermissions()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentConfigurationEndpoints.cs");

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/configuration",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Assessment.View",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Assessment.Manage",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.Assign",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ParticipantDirectory_UsesCanonicalControlPlaneBoundaries()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "Assessments",
                "AssessmentParticipantDirectoryService.cs");

        Assert.Contains(
            "OrganizationRelationships",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            @"OrganizationRelationshipType\s*\.\s*ProviderClient",
            source);

        Assert.Contains(
            "OrganizationMemberships",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            @"AccessPath\s*\.\s*ProviderDelegated",
            source);

        Assert.Matches(
            @"AccessDesignation\s*\.\s*Assessor",
            source);

        Assert.Contains(
            "DisplayName",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ThirdPartyAccessGrants",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ResourceAssignment_ValidatesCanonicalCandidateBeforeTenantMutation()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "WorkManagementEndpoints.cs");

        var validationIndex =
            source.IndexOf(
                "IsResourceCandidateAsync",
                StringComparison.Ordinal);

        var mutationIndex =
            source.IndexOf(
                "AssignAssessmentResourceAsync",
                validationIndex,
                StringComparison.Ordinal);

        Assert.True(
            validationIndex >= 0);

        Assert.True(
            mutationIndex >
            validationIndex);
    }

    [Fact]
    public void
        AssessmentRevisionSnapshot_IncludesConfigurationAndAssessors()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentsEndpoints.cs");

        Assert.Contains(
            "assessment.TenantReviewDueDate",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "assessment.ReadinessReviewDueDate",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "assessment.ArtifactDueDate",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "assessment.C3PaoOrganizationId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "assessment.AssessorAssignments",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Program_MapsAssessmentConfigurationEndpoints()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "app.MapAssessmentConfigurationEndpoints();",
            source,
            StringComparison.Ordinal);
    }

    private static string
        ReadRepositoryFile(
            params string[] parts)
    {
        var root =
            FindRepositoryRoot();

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    root
                }
                .Concat(
                    parts)
                .ToArray()));
    }

    private static string
        FindRepositoryRoot()
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps",
                        "arty-api",
                        "Arty.Api.csproj")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Arty repository root could not be located.");
    }
}