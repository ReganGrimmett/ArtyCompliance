using Arty.Api.Data.Tenant.Entities;

namespace Arty.Api.Tests;

public sealed class
    AssessmentPointOfContactBackendContractTests
{
    [Fact]
    public void
        ContactEntities_PreserveTargetScopeLifecycleAndSourceIdentity()
    {
        var contactProperties =
            typeof(OrganizationContact)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            "OrganizationId",
            contactProperties);

        Assert.Contains(
            "IsActive",
            contactProperties);

        Assert.Contains(
            "ConcurrencyToken",
            contactProperties);

        var assignmentProperties =
            typeof(
                    AssessmentPointOfContactAssignment)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            "ArtyUserId",
            assignmentProperties);

        Assert.Contains(
            "OrganizationContactId",
            assignmentProperties);

        Assert.Contains(
            "DisplayNameSnapshot",
            assignmentProperties);

        Assert.Contains(
            "IsPrimary",
            assignmentProperties);

        Assert.Contains(
            "IsActive",
            assignmentProperties);
    }

    [Fact]
    public void
        ModelConfiguration_EnforcesSourceAndActiveUniqueness()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentPointOfContactModelConfiguration.cs");

        Assert.Contains(
            "CK_assessment_point_of_contact_assignments_source",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyUserId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationContactId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "HasFilter",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "HasOne<User>",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Endpoints_EnforceTargetBoundaryAndAssessmentPermissions()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentPointOfContactEndpoints.cs");

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/points-of-contact",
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
            "current.AssessmentId.HasValue",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        PointOfContactDirectory_UsesTargetOrganizationMembership()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "Assessments",
                "AssessmentPointOfContactDirectoryService.cs");

        Assert.Contains(
            "OrganizationMemberships",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "membership.OrganizationId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "user.IsActive",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        PointOfContactDirectory_DoesNotUseProviderOrAssessorGrantSources()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "Assessments",
                "AssessmentPointOfContactDirectoryService.cs");

        Assert.DoesNotContain(
            "OrganizationRelationships",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ThirdPartyAccessGrants",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "AccessDesignation.Assessor",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        TenantService_EnforcesFinalizationConcurrencyAndPrimaryRules()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentPointOfContactTenantService.cs");

        Assert.Contains(
            "assessment.IsFinalized",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "request.ExpectedConcurrencyToken",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Only one Organization Point of Contact can be Primary.",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "sourceCount != 1",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        TenantService_ScopesStoredContactsToTargetOrganization()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentPointOfContactTenantService.cs");

        Assert.Contains(
            "contact.OrganizationId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "organizationId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "contact.IsActive",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        TenantService_WritesAuditablePointOfContactRevision()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentPointOfContactTenantService.cs");

        Assert.Contains(
            "AssessmentRevisionEventTypes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "PointsOfContactUpdated",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ActorOrganizationId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "TargetOrganizationId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AccessGrantId",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Program_MapsAssessmentPointOfContactEndpoints()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "app.MapAssessmentPointOfContactEndpoints();",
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

    private static string FindRepositoryRoot()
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