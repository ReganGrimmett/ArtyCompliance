using System.Reflection;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    ArtifactCanonicalSecureIngestionTests
{
    [Fact]
    public async Task
        LibraryScope_AllowsCanonicalOrganizationOwner()
    {
        using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifactId =
            Guid.NewGuid();

        db.Artifacts.Add(
            CreateArtifact(
                artifactId,
                organizationId,
                ArtifactOwnershipKinds.Organization));

        await db.SaveChangesAsync();

        var result =
            await ArtifactIngestionScopeQuery
                .FindAsync(
                    db,
                    organizationId,
                    null,
                    artifactId);

        Assert.NotNull(
            result);

        Assert.Equal(
            artifactId,
            result!.Id);
    }

    [Fact]
    public async Task
        LibraryScope_DeniesWrongOrganization()
    {
        using var db =
            CreateDb();

        var artifactId =
            Guid.NewGuid();

        db.Artifacts.Add(
            CreateArtifact(
                artifactId,
                Guid.NewGuid(),
                ArtifactOwnershipKinds.Organization));

        await db.SaveChangesAsync();

        var result =
            await ArtifactIngestionScopeQuery
                .FindAsync(
                    db,
                    Guid.NewGuid(),
                    null,
                    artifactId);

        Assert.Null(
            result);
    }

    [Fact]
    public async Task
        LibraryScope_DeniesOwnerlessLegacyArtifact()
    {
        using var db =
            CreateDb();

        var artifactId =
            Guid.NewGuid();

        db.Artifacts.Add(
            CreateArtifact(
                artifactId,
                null,
                ArtifactOwnershipKinds.Organization));

        await db.SaveChangesAsync();

        var result =
            await ArtifactIngestionScopeQuery
                .FindAsync(
                    db,
                    Guid.NewGuid(),
                    null,
                    artifactId);

        Assert.Null(
            result);
    }

    [Fact]
    public async Task
        LibraryScope_DeniesProviderOwnedArtifact()
    {
        using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifactId =
            Guid.NewGuid();

        db.Artifacts.Add(
            CreateArtifact(
                artifactId,
                organizationId,
                ArtifactOwnershipKinds.Provider));

        await db.SaveChangesAsync();

        var result =
            await ArtifactIngestionScopeQuery
                .FindAsync(
                    db,
                    organizationId,
                    null,
                    artifactId);

        Assert.Null(
            result);
    }

    [Fact]
    public async Task
        AssessmentScope_AllowsActiveCanonicalAssociation()
    {
        using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var assessmentId =
            Guid.NewGuid();

        var artifactId =
            Guid.NewGuid();

        db.Artifacts.Add(
            CreateArtifact(
                artifactId,
                organizationId,
                ArtifactOwnershipKinds.Organization));

        db.AssessmentArtifactAssociations.Add(
            new AssessmentArtifactAssociation
            {
                AssessmentId =
                    assessmentId,

                ArtifactId =
                    artifactId,

                ArtifactOwnerOrganizationId =
                    organizationId,

                OwnershipKindSnapshot =
                    ArtifactOwnershipKinds.Organization,

                ArtifactNameSnapshot =
                    "Canonical Evidence",

                IsActive =
                    true,

                LinkedByUserId =
                    Guid.NewGuid(),

                LinkedAtUtc =
                    DateTime.UtcNow
            });

        await db.SaveChangesAsync();

        var result =
            await ArtifactIngestionScopeQuery
                .FindAsync(
                    db,
                    organizationId,
                    assessmentId,
                    artifactId);

        Assert.NotNull(
            result);
    }

    [Fact]
    public async Task
        AssessmentScope_DeniesUnrelatedAssessment()
    {
        using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifactId =
            Guid.NewGuid();

        db.Artifacts.Add(
            CreateArtifact(
                artifactId,
                organizationId,
                ArtifactOwnershipKinds.Organization));

        await db.SaveChangesAsync();

        var result =
            await ArtifactIngestionScopeQuery
                .FindAsync(
                    db,
                    organizationId,
                    Guid.NewGuid(),
                    artifactId);

        Assert.Null(
            result);
    }

    [Fact]
    public void
        LibraryStorageKey_UsesOpaqueLibraryScope()
    {
        var organizationId =
            Guid.NewGuid();

        var artifactId =
            Guid.NewGuid();

        var key =
            ArtifactUploadValidator
                .CreateOpaqueStorageKey(
                    organizationId,
                    null,
                    artifactId,
                    Guid.NewGuid(),
                    Guid.NewGuid());

        Assert.StartsWith(
            "quarantine/",
            key);

        Assert.Contains(
            "/library/",
            key);

        Assert.Contains(
            organizationId
                .ToString("N"),
            key);

        Assert.Contains(
            artifactId
                .ToString("N"),
            key);
    }

    [Fact]
    public void
        OperationalContracts_AcceptLibraryContext()
    {
        AssertNullableGuid(
            typeof(
                StartArtifactUploadCommand),
            nameof(
                StartArtifactUploadCommand
                    .AssessmentId));

        AssertNullableGuid(
            typeof(
                ArtifactUploadSessionResult),
            nameof(
                ArtifactUploadSessionResult
                    .AssessmentId));

        AssertNullableGuid(
            typeof(
                StartArtifactMalwareScanCommand),
            nameof(
                StartArtifactMalwareScanCommand
                    .AssessmentId));

        AssertNullableGuid(
            typeof(
                ArtifactMalwareScanRequest),
            nameof(
                ArtifactMalwareScanRequest
                    .AssessmentId));
    }

    [Fact]
    public void
        StoredObjectContract_PreservesObjectVersion()
    {
        var stored =
            new ArtifactStoredObjectInfo(
                "quarantine/object",
                128,
                new string(
                    'a',
                    64))
            {
                ObjectVersion =
                    "object-version-17"
            };

        Assert.Equal(
            "object-version-17",
            stored.ObjectVersion);
    }

    [Fact]
    public void
        OrganizationLibraryEndpoint_IsFailClosed()
    {
        var source =
            File.ReadAllText(
                Path.Combine(
                    RepoRoot(),
                    "apps",
                    "arty-api",
                    "Endpoints",
                    "OrganizationArtifactIngestionEndpoints.cs"));

        Assert.Contains(
            "artifacts/library/{artifactId:guid}/uploads",
            source);

        Assert.Contains(
            "artifacts/library/{artifactId:guid}/versions/{versionId:guid}/quarantine",
            source);

        Assert.Contains(
            "EnforceTargetOrganizationBoundary",
            source);

        Assert.Contains(
            "AccessPath.ExternalGrant",
            source);

        Assert.Contains(
            "current.AssessmentId.HasValue",
            source);

        Assert.Matches(
            @"new\s+StartArtifactUploadCommand\(\s*organizationId,\s*null,\s*artifactId,",
            source);

        Assert.Matches(
            @"new\s+StartArtifactMalwareScanCommand\(\s*organizationId,\s*null,\s*artifactId,",
            source);
    }

    [Fact]
    public void
        SecureIngestion_RegistersFileAndSynchronizesTrustState()
    {
        var root =
            RepoRoot();

        var upload =
            File.ReadAllText(
                Path.Combine(
                    root,
                    "apps",
                    "arty-api",
                    "Data",
                    "Tenant",
                    "Artifacts",
                    "ArtifactUploadTenantService.cs")) +
            File.ReadAllText(Path.Combine(root, "apps", "arty-api", "Data", "Tenant",
                "Artifacts", "ArtifactUploadTenantService.StorageAdmission.cs"));

        var quarantine =
            File.ReadAllText(
                Path.Combine(
                    root,
                    "apps",
                    "arty-api",
                    "Data",
                    "Tenant",
                    "Artifacts",
                    "ArtifactQuarantineTenantService.cs"));

        Assert.Contains(
            "_db.ArtifactFiles.Add(",
            upload);

        Assert.Contains(
            "ObjectVersion = proof.ObjectVersion",
            upload);

        Assert.Contains(
            "ArtifactStorageStates.Quarantined",
            upload);

        Assert.Contains(
            "ArtifactIngestionScopeQuery",
            upload);

        Assert.Contains(
            "ArtifactIngestionScopeQuery",
            quarantine);

        Assert.Contains(
            "version.Files",
            quarantine);

        Assert.Contains(
            "file.StorageState",
            quarantine);

        Assert.Contains(
            "ArtifactStorageStates.Released",
            quarantine);

        Assert.Contains(
            "ArtifactStorageStates.Rejected",
            quarantine);
    }

    private static void AssertNullableGuid(
        Type type,
        string propertyName)
    {
        var property =
            type.GetProperty(
                propertyName,
                BindingFlags.Instance |
                BindingFlags.Public);

        Assert.NotNull(
            property);

        Assert.Equal(
            typeof(Guid),
            Nullable.GetUnderlyingType(
                property!.PropertyType));
    }

    private static Artifact CreateArtifact(
        Guid artifactId,
        Guid? ownerOrganizationId,
        string ownershipKind) =>
        new()
        {
            Id =
                artifactId,

            AssessmentId =
                null,

            OwnerOrganizationId =
                ownerOrganizationId,

            OwnershipKind =
                ownershipKind,

            Name =
                "Canonical Evidence",

            Description =
                "Secure ingestion test Artifact.",

            Status =
                "Pending",

            IsDeleted =
                false,

            CreatedAtUtc =
                DateTime.UtcNow
        };

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "artifact-secure-ingestion-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static string RepoRoot()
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
                        "ArtyCompliance.sln"))
            )
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "ArtyCompliance repository root could not be located.");
    }
}