using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Evidence;

public sealed class
    ArtifactEvidenceGovernanceModelTests
{
    [Fact]
    public void GovernanceSettings_HaveConcurrencyToken()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ArtifactEvidenceGovernanceSettings))!;

        var property =
            entity.FindProperty(
                nameof(
                    ArtifactEvidenceGovernanceSettings
                        .ConcurrencyToken));

        Assert.NotNull(
            property);

        Assert.True(
            property!.IsConcurrencyToken);
    }

    [Fact]
    public void RetentionPolicy_IsBoundToArtifactVersion()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ArtifactEvidenceRetentionPolicy))!;

        var key =
            Assert.Single(
                entity.GetForeignKeys(),
                x =>
                    x.PrincipalEntityType
                        .ClrType ==
                    typeof(
                        ArtifactVersion));

        Assert.Equal(
            DeleteBehavior.Restrict,
            key.DeleteBehavior);

        Assert.Single(
            key.Properties);

        Assert.Equal(
            nameof(
                ArtifactEvidenceRetentionPolicy
                    .ArtifactVersionId),
            key.Properties[0].Name);
    }

    [Fact]
    public void GovernanceAudit_PreservesTargetAttribution()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ArtifactEvidenceGovernanceAuditEvent))!;

        Assert.NotNull(
            entity.FindProperty(
                nameof(
                    ArtifactEvidenceGovernanceAuditEvent
                        .TargetOrganizationId)));

        Assert.NotNull(
            entity.FindProperty(
                nameof(
                    ArtifactEvidenceGovernanceAuditEvent
                        .ActorOrganizationId)));

        Assert.NotNull(
            entity.FindProperty(
                nameof(
                    ArtifactEvidenceGovernanceAuditEvent
                        .AccessGrantId)));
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

        return new TenantDbContext(
            options);
    }
}