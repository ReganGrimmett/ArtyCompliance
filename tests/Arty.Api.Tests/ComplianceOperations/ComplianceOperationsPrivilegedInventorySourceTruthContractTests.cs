namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsPrivilegedInventorySourceTruthContractTests
{
    [Fact]
    public void Privileged_projection_preserves_authoritative_source_truth_without_catalog_membership()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsInventoryIngestionTenantService.RemainingProjections.cs");

        Assert.Contains(
            "STEP240OBR33CR3E_PRIVILEGED_SOURCE_TRUTH",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "var governedRole =",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "payload.RoleDisplayName",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"AuthoritativeSource\"",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "\"PrivilegeCatalogNotEnabled\"",
            ExtractPrivilegedMethod(
                source),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Privileged_projection_still_resolves_direct_and_group_based_canonical_subjects()
    {
        var source =
            ExtractPrivilegedMethod(
                ReadRepositoryFile(
                    "apps",
                    "arty-api",
                    "Data",
                    "Tenant",
                    "ComplianceOperations",
                    "ComplianceOperationsInventoryIngestionTenantService.RemainingProjections.cs"));

        Assert.Contains(
            "payload.UserSourceObjectId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "payload.GroupSourceObjectId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsPrivilegedAssignmentPaths.Direct",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsPrivilegedAssignmentPaths.GroupBased",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "new CompliancePrivilegedAssignment",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "BindProjection(",
            source,
            StringComparison.Ordinal);
    }

    private static string ExtractPrivilegedMethod(
        string source)
    {
        var start =
            source.IndexOf(
                "ProjectPrivilegedAssignmentAsync(",
                StringComparison.Ordinal);

        var end =
            source.IndexOf(
                "ProjectSoftwareProductAsync(",
                start,
                StringComparison.Ordinal);

        if (
            start < 0 ||
            end <= start
        ) {
            throw new InvalidOperationException(
                "Privileged projection method boundary was not found.");
        }

        return source[
            start..
            end];
    }

    private static string ReadRepositoryFile(
        params string[] parts)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate =
                Path.Combine(
                    new[]
                    {
                        directory.FullName
                    }
                    .Concat(parts)
                    .ToArray());

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            $"Repository file '{string.Join("/", parts)}' was not found.");
    }
}