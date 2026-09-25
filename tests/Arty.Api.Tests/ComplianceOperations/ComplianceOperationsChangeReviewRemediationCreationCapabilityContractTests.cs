using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewRemediationCreationCapabilityContractTests
{
    private static readonly string Source =
        File.ReadAllText(
            Path.Combine(
                FindRepoRoot(),
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewRemediationCandidateReadService.cs"));

    [Fact]
    public void
        Candidate_response_separates_existing_visibility_from_create_new_authority()
    {
        Assert.Contains(
            "AvailableKinds",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreatableKinds",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "availableKinds.ToArray()",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "creatableKinds.ToArray()",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Task_creation_requires_create_and_view_authority()
    {
        Assert.Contains(
            "ArtyPermissions.Work.View",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.Create",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Finding_creation_requires_create_and_view_authority()
    {
        Assert.Contains(
            "ArtyPermissions.Finding.View",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Finding.Create",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Poam_creation_requires_create_manage_and_view_authority()
    {
        Assert.Contains(
            "ArtyPermissions.Poam.View",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.Create",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.Manage",
            Source,
            StringComparison.Ordinal);
    }

    private static string
        FindRepoRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (
            directory is not null &&
            !Directory.Exists(
                Path.Combine(
                    directory.FullName,
                    "apps")))
        {
            directory =
                directory.Parent;
        }

        Assert.NotNull(
            directory);

        return directory!.FullName;
    }
}