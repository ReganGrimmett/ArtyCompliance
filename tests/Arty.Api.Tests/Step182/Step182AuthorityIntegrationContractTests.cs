namespace Arty.Api.Tests.Step182;

public sealed class Step182AuthorityIntegrationContractTests
{
    [Fact]
    public void Tenant_resolver_uses_authority_database_secret_reference()
    {
        var source =
            File.ReadAllText(
                Path.Combine(
                    FindRepositoryRoot(),
                    "apps",
                    "arty-api",
                    "Services",
                    "TenantDbContextResolver.cs"));

        Assert.Contains(
            "authority.DatabaseCredentialReference",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ISecretReferenceResolver",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "authority.ServerHost",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "authority.DatabaseName",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Authority_transition_accepts_only_validated_new_storage_binding()
    {
        var source =
            File.ReadAllText(
                Path.Combine(
                    FindRepositoryRoot(),
                    "apps",
                    "arty-api",
                    "Services",
                    "Authority",
                    "ProviderOperationsAuthorityService.cs"));

        Assert.Contains(
            "RequireValidatedStorageBindingAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationStorageBindingStates.Validated",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "authority.storage_transition_deferred",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Storage_router_resolves_binding_from_current_authority()
    {
        var source =
            File.ReadAllText(
                Path.Combine(
                    FindRepositoryRoot(),
                    "apps",
                    "arty-api",
                    "Services",
                    "Storage",
                    "OrganizationStorageBindingResolver.cs"));

        Assert.Contains(
            "OrganizationDataAuthorityResolver",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "authority.StorageBindingKey",
            source,
            StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "shared")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}