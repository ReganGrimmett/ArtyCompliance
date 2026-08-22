using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Documents;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Ssp;

public sealed class
    AssessmentSystemSecurityPlanGovernanceContractTests
{
    [Fact]
    public void Generic_document_editing_routes_reject_ssp_documents()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Endpoints",
                "ManagedDocumentEditingEndpoints.cs");

        Assert.Contains(
            "RejectSystemSecurityPlanRouteAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Dedicated SSP route required.",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ManagedDocumentTypes",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Generic_document_service_has_ssp_creation_and_mutation_guards()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Documents",
                "ManagedDocumentRegistryTenantService.cs");

        Assert.Contains(
            "System Security Plan documents must be initialized through the dedicated Assessment SSP API.",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireGenericSystemSecurityPlanOperationAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "SubmitAssessmentSystemSecurityPlanAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ApproveAssessmentSystemSecurityPlanAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "FinalizeAssessmentSystemSecurityPlanAsync",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Generated_content_revision_may_exist_without_human_edit_lease()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        using var db =
            new TenantDbContext(options);

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ManagedDocumentContentRevision));

        Assert.NotNull(entity);

        var property =
            entity!.FindProperty(
                nameof(
                    ManagedDocumentContentRevision
                        .EditLeaseId));

        Assert.NotNull(property);

        Assert.True(
            property!.IsNullable);

        var foreignKey =
            entity.GetForeignKeys()
                .Single(
                    x =>
                        x.Properties.Count == 1 &&
                        x.Properties[0].Name ==
                            nameof(
                                ManagedDocumentContentRevision
                                    .EditLeaseId));

        Assert.False(
            foreignKey.IsRequired);

        Assert.Equal(
            DeleteBehavior.Restrict,
            foreignKey.DeleteBehavior);
    }

    private static string ReadSource(
        params string[] parts)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidateParts =
                new[]
                {
                    directory.FullName
                }
                .Concat(parts)
                .ToArray();

            var candidate =
                Path.Combine(
                    candidateParts);

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            string.Join(
                Path.DirectorySeparatorChar,
                parts));
    }
}