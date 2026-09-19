namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsProviderPortfolioReadEndpointContractTests
{
    [Fact]
    public void Provider_portfolio_route_is_target_aware_and_non_cacheable()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsAccessEndpoints.cs");

        Assert.Contains(
            "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/portfolio",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsProviderPortfolioReadService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"no-store\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Workspace.View",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Portfolio_service_requires_live_provider_self_portfolio_authority_and_never_resolves_tenant_db()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsProviderPortfolioReadService.cs");

        var authority =
            source.IndexOf(
                "_access.RequireAsync",
                StringComparison.Ordinal);

        var permission =
            source.IndexOf(
                "P.Workspace.ViewPortfolio",
                authority,
                StringComparison.Ordinal);

        var controlQuery =
            source.IndexOf(
                ".ThirdPartyAccessGrants",
                authority,
                StringComparison.Ordinal);

        Assert.True(
            authority >= 0);

        Assert.True(
            permission >
            authority);

        Assert.True(
            controlQuery >
            authority);

        Assert.DoesNotContain(
            "TenantDbContextResolver",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "_resolver.CreateAsync",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "TenantDbContext",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Portfolio_projection_preserves_provider_relationship_and_grant_lifecycle_ceilings()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsProviderPortfolioReadService.cs");

        foreach (
            var marker
            in new[]
            {
                "AccessPath.ProviderDelegated",
                "OrganizationRelationshipType.ProviderClient",
                "grant.RevokedAtUtc.HasValue",
                "grant.ExpiresAtUtc.HasValue",
                "relationship.RevokedAtUtc.HasValue",
                "relationship.ExpiresAtUtc.HasValue",
                "relationship.SourceOrganizationId",
                "relationship.TargetOrganizationId",
                "AccessPermissionPolicy.Apply",
                "P.Workspace.View",
                "OrganizationRelationshipId",
                "AccessGrantId"
            })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }

        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "ComplianceOperationsProviderPortfolioReadService",
            program,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var path =
                Path.Combine(
                    new[]
                    {
                        directory.FullName
                    }
                    .Concat(
                        segments)
                    .ToArray());

            if (File.Exists(path))
            {
                return File.ReadAllText(
                    path);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            "Repository file could not be located.");
    }
}