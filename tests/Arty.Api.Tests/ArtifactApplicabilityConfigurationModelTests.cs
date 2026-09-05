using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    ArtifactApplicabilityConfigurationModelTests
{
    [Fact]
    public void
        DefinitionAndValuePersistence_IsGovernedAndNonDestructive()
    {
        using var db =
            CreateDb();

        var definition =
            db.Model.FindEntityType(
                typeof(
                    ArtifactApplicabilityDefinition));

        var value =
            db.Model.FindEntityType(
                typeof(
                    ArtifactApplicabilityValue));

        var audit =
            db.Model.FindEntityType(
                typeof(
                    ArtifactApplicabilityConfigurationAuditEvent));

        Assert.NotNull(
            definition);

        Assert.NotNull(
            value);

        Assert.NotNull(
            audit);

        Assert.Equal(
            "artifact_applicability_definitions",
            definition!.GetTableName());

        Assert.Equal(
            "artifact_applicability_values",
            value!.GetTableName());

        Assert.Equal(
            "artifact_applicability_configuration_audit_events",
            audit!.GetTableName());

        Assert.Contains(
            definition.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(
                        property =>
                            property.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                ArtifactApplicabilityDefinition
                                    .TargetOrganizationId),

                            nameof(
                                ArtifactApplicabilityDefinition
                                    .StableKey)
                        }));

        Assert.Contains(
            value.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(
                        property =>
                            property.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                ArtifactApplicabilityValue
                                    .ArtifactApplicabilityDefinitionId),

                            nameof(
                                ArtifactApplicabilityValue
                                    .StableKey)
                        }));

        var valueForeignKey =
            value.GetForeignKeys()
                .Single(
                    foreignKey =>
                        foreignKey.PrincipalEntityType
                            .ClrType ==
                        typeof(
                            ArtifactApplicabilityDefinition));

        Assert.Equal(
            DeleteBehavior.Restrict,
            valueForeignKey.DeleteBehavior);
    }

    private static TenantDbContext
        CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        return new(
            options);
    }
}