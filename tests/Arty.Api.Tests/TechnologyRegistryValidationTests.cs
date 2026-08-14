using Arty.Application.Technologies;

namespace Arty.Api.Tests;

public sealed class TechnologyRegistryValidationTests
{
    [Fact]
    public void BaselineCatalog_HasUniqueStableKeys()
    {
        var keys =
            BaselineTechnologyCatalog.Items
                .Select(x => x.StableKey)
                .ToArray();

        Assert.Equal(
            keys.Length,
            keys.Distinct(
                    StringComparer.Ordinal)
                .Count());
    }

    [Fact]
    public void BaselineCatalog_ContainsEntra()
    {
        Assert.Contains(
            BaselineTechnologyCatalog.Items,
            x =>
                x.StableKey ==
                    "microsoft.entra-id");
    }

    [Fact]
    public void ValidDefinition_IsAccepted()
    {
        var result =
            TechnologyRegistryValidator
                .ValidateDefinition(
                    Draft());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void InvalidCategoryKey_IsRejected()
    {
        var result =
            TechnologyRegistryValidator
                .ValidateDefinition(
                    Draft() with
                    {
                        CategoryKey =
                            "INVALID KEY"
                    });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CustomFieldValues_RequireSchemaBinding()
    {
        var result =
            TechnologyRegistryValidator
                .ValidateDefinition(
                    Draft() with
                    {
                        CustomFieldsJson =
                            """{"authority":"FedRAMP"}"""
                    });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void SchemaAndSchemaVersion_MustBePaired()
    {
        var result =
            TechnologyRegistryValidator
                .ValidateDefinition(
                    Draft() with
                    {
                        CustomFieldSchemaId =
                            Guid.NewGuid()
                    });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Fingerprint_IsDeterministic()
    {
        var first =
            TechnologyRegistryValidator
                .ComputeFingerprint(
                    Draft());

        var second =
            TechnologyRegistryValidator
                .ComputeFingerprint(
                    Draft());

        Assert.Equal(first, second);
    }

    [Fact]
    public void GCCAndGCCHigh_AreDistinctEnvironments()
    {
        Assert.NotEqual(
            TechnologyCloudEnvironments.GCC,
            TechnologyCloudEnvironments.GCCHigh);
    }

    private static TechnologyDefinitionDraft Draft()
    {
        return new TechnologyDefinitionDraft(
            "Example Technology",
            "Example Vendor",
            "Example Product",
            "security",
            "endpoint-security",
            "Test",
            null,
            null,
            "{}");
    }
}