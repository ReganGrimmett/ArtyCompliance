using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Integrations.SharePoint;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Step180;

public sealed class
    Step180SharePointImportPersistenceTests
{
    [Fact]
    public void Import_lineage_entity_is_registered()
    {
        using var db =
            CreateDb();

        Assert.NotNull(
            db.Model.FindEntityType(
                typeof(
                    ManagedDocumentExternalImport)));
    }

    [Fact]
    public void Import_idempotency_identity_is_unique()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ManagedDocumentExternalImport))!;

        Assert.Contains(
            entity.GetIndexes(),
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
                                ManagedDocumentExternalImport
                                    .TargetOrganizationId),
                            nameof(
                                ManagedDocumentExternalImport
                                    .ManagedDocumentId),
                            nameof(
                                ManagedDocumentExternalImport
                                    .IdempotencyKey)
                        }));
    }

    [Fact]
    public void Imported_document_version_identity_is_unique()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ManagedDocumentExternalImport))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties.Count == 1 &&
                index.Properties[0].Name ==
                    nameof(
                        ManagedDocumentExternalImport
                            .ManagedDocumentVersionId));
    }

    [Fact]
    public async Task Completed_import_lineage_cannot_be_modified()
    {
        await using var db =
            CreateDb();

        var import =
            Import();

        db.ManagedDocumentExternalImports.Add(
            import);

        await db.SaveChangesAsync();

        import.SourceETag =
            "\"changed\"";

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    db.SaveChangesAsync());
    }

    [Fact]
    public async Task Completed_import_lineage_cannot_be_deleted()
    {
        await using var db =
            CreateDb();

        var import =
            Import();

        db.ManagedDocumentExternalImports.Add(
            import);

        await db.SaveChangesAsync();

        db.ManagedDocumentExternalImports.Remove(
            import);

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    db.SaveChangesAsync());
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step180-sharepoint-import-" +
                    Guid.NewGuid())
                .Options;

        return new TenantDbContext(
            options);
    }

    private static ManagedDocumentExternalImport
        Import()
    {
        return new ManagedDocumentExternalImport
        {
            TargetOrganizationId =
                Guid.NewGuid(),

            ManagedDocumentId =
                Guid.NewGuid(),

            ManagedDocumentVersionId =
                Guid.NewGuid(),

            IdempotencyKey =
                Guid.NewGuid(),

            ConnectionId =
                Guid.NewGuid(),

            ConnectionVersionId =
                Guid.NewGuid(),

            SourceSiteId =
                "site",

            SourceDriveId =
                "drive",

            SourceItemId =
                "item",

            SourceETag =
                "\"v1\"",

            SourceFileName =
                "policy.pdf",

            ImportedFileName =
                "policy.pdf",

            ContentType =
                "application/pdf",

            FileSizeBytes =
                100,

            SourceFingerprint =
                new string('a', 64),

            ImportedSha256 =
                new string('b', 64),

            StorageObjectKey =
                "organizations/" +
                Guid.NewGuid().ToString("D") +
                "/documents/import",

            VersionNumber =
                1,

            SecurityState =
                "Quarantined",

            AccessPath =
                "DirectMember",

            ImportedAtUtc =
                DateTime.UtcNow
        };
    }
}