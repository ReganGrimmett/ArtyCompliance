namespace Arty.Api.Tests;

public sealed class
    WorkManagementTaskWorkspaceMutationContractTests
{
    private static readonly string RepositoryRoot =
        FindRepositoryRoot();

    private static readonly string EndpointSource =
        File.ReadAllText(
            Path.Combine(
                RepositoryRoot,
                "apps",
                "arty-api",
                "Endpoints",
                "WorkManagementEndpoints.cs"));

    private static readonly string AuthoritySource =
        File.ReadAllText(
            Path.Combine(
                RepositoryRoot,
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "WorkManagement",
                "WorkManagementTaskWorkspaceMutationService.cs"));

    [Fact]
    public void WorkspaceMutations_UseCanonicalWorkPermissions()
    {
        Assert.Contains(
            "ArtyPermissions.Work.Create",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.Manage",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.Assign",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void WorkspaceMutationService_ReusesCanonicalWorkManagement()
    {
        Assert.Contains(
            "WorkManagementTenantService",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".CreateWorkItemAsync(",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".UpdateWorkItemAsync(",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".TransitionWorkItemAsync(",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".AssignWorkItemAsync(",
            AuthoritySource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AssignmentUsers_ComeFromControlPlaneMemberships()
    {
        Assert.Contains(
            ".OrganizationMemberships",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Users",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ComplianceUser",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ComplianceOperationsInventory",
            AuthoritySource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ProviderDelegatedUsers_IncludeTargetAndActorOrganizations()
    {
        Assert.Contains(
            "AccessPath.ProviderDelegated",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.ActorOrganizationId",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "targetOrganizationId",
            AuthoritySource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AssessmentScopedMutations_AreFailClosed()
    {
        Assert.Contains(
            "RequireAssessmentScope(",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.AssessmentId.HasValue",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "outside the active Assessment security context",
            AuthoritySource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AssignmentUser_IsValidatedBeforeCanonicalMutation()
    {
        var validation =
            AuthoritySource.IndexOf(
                "await RequireAssignableUserAsync(",
                StringComparison.Ordinal);

        var mutation =
            AuthoritySource.IndexOf(
                ".AssignWorkItemAsync(",
                StringComparison.Ordinal);

        Assert.True(
            validation >= 0);

        Assert.True(
            mutation > validation);
    }

    [Fact]
    public void SelectorIntent_MapsToSeparatePermissionFamilies()
    {
        Assert.Contains(
            "\"Create\" =>",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.Create",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"Manage\" =>",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.Manage",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"Assign\" =>",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.Assign",
            AuthoritySource,
            StringComparison.Ordinal);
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