using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;

namespace Arty.Api.Tests.Artifacts;

public sealed class
    ArtifactWorkspaceFoundationContractTests
{
    [Fact]
    public void
        Artifact_ContainsCanonicalOwnershipAndProvenanceIdentity()
    {
        var properties =
            typeof(Artifact)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        foreach (
            var property
            in new[]
            {
                "OwnerOrganizationId",
                "OwnershipKind",
                "AccessClassification",
                "ArtifactDefinitionId",
                "ArtifactDefinitionVersionId",
                "ArtifactType",
                "SourceType",
                "CollectionMethod",
                "SourceDataInstanceId",
                "AuthorityEpoch",
                "ReplicationSequence",
                "OriginOperationId",
                "MetadataJson",
                "ProvenanceJson"
            })
        {
            Assert.Contains(
                property,
                properties);
        }
    }

    [Fact]
    public void
        ArtifactVersion_SupportsImmutableMultiFileAndReplicationProvenance()
    {
        var properties =
            typeof(ArtifactVersion)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            "ObjectVersion",
            properties);

        Assert.Contains(
            "SourceDataInstanceId",
            properties);

        Assert.Contains(
            "AuthorityEpoch",
            properties);

        Assert.Contains(
            "ReplicationSequence",
            properties);

        Assert.Contains(
            "ProvenanceJson",
            properties);

        Assert.Contains(
            "Files",
            properties);

        Assert.Equal(
            typeof(ICollection<ArtifactFile>),
            typeof(ArtifactVersion)
                .GetProperty("Files")!
                .PropertyType);
    }

    [Fact]
    public void
        AssessmentAssociation_PreservesRemoteCanonicalOwnership()
    {
        var properties =
            typeof(AssessmentArtifactAssociation)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            "ArtifactId",
            properties);

        Assert.Contains(
            "ArtifactVersionId",
            properties);

        Assert.Contains(
            "ArtifactOwnerOrganizationId",
            properties);

        Assert.Contains(
            "ArtifactSourceDataInstanceId",
            properties);

        Assert.Contains(
            "OwnershipKindSnapshot",
            properties);

        /*
         * A hard navigation to Artifact would force Provider
         * evidence to be copied into the target tenant merely
         * to create an assessment association.
         */
        Assert.Null(
            typeof(AssessmentArtifactAssociation)
                .GetProperty("Artifact"));
    }

    [Fact]
    public void
        EvidenceRequestLifecycle_ImplementsCanonicalReviewLoop()
    {
        Assert.True(
            ArtifactEvidenceRequestTransitions
                .CanTransition(
                    ArtifactEvidenceRequestStatuses.Open,
                    ArtifactEvidenceRequestStatuses.Assigned));

        Assert.True(
            ArtifactEvidenceRequestTransitions
                .CanTransition(
                    ArtifactEvidenceRequestStatuses.Assigned,
                    ArtifactEvidenceRequestStatuses.InProgress));

        Assert.True(
            ArtifactEvidenceRequestTransitions
                .CanTransition(
                    ArtifactEvidenceRequestStatuses.InProgress,
                    ArtifactEvidenceRequestStatuses.EvidenceSubmitted));

        Assert.True(
            ArtifactEvidenceRequestTransitions
                .CanTransition(
                    ArtifactEvidenceRequestStatuses.EvidenceSubmitted,
                    ArtifactEvidenceRequestStatuses.UnderReview));

        Assert.True(
            ArtifactEvidenceRequestTransitions
                .CanTransition(
                    ArtifactEvidenceRequestStatuses.UnderReview,
                    ArtifactEvidenceRequestStatuses.UpdateRequested));

        Assert.True(
            ArtifactEvidenceRequestTransitions
                .CanTransition(
                    ArtifactEvidenceRequestStatuses.UpdateRequested,
                    ArtifactEvidenceRequestStatuses.InProgress));

        Assert.True(
            ArtifactEvidenceRequestTransitions
                .CanTransition(
                    ArtifactEvidenceRequestStatuses.UnderReview,
                    ArtifactEvidenceRequestStatuses.Accepted));

        Assert.False(
            ArtifactEvidenceRequestTransitions
                .CanTransition(
                    ArtifactEvidenceRequestStatuses.Accepted,
                    ArtifactEvidenceRequestStatuses.InProgress));
    }

    [Fact]
    public void
        PackageBinding_PreservesExactHistoricalEvidenceIdentity()
    {
        var properties =
            typeof(ArtifactEvidencePackageBinding)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        foreach (
            var property
            in new[]
            {
                "ArtifactId",
                "ArtifactVersionId",
                "ArtifactOwnerOrganizationId",
                "SourceDataInstanceId",
                "AuthorityEpoch",
                "ReplicationSequence",
                "Sha256HashSnapshot",
                "StorageObjectKeySnapshot",
                "ObjectVersionSnapshot",
                "FilesSnapshotJson",
                "RelationshipSnapshotJson",
                "ReviewSnapshotJson"
            })
        {
            Assert.Contains(
                property,
                properties);
        }
    }

    [Fact]
    public void
        PersistenceConfiguration_RegistersCanonicalWorkspaceTables()
    {
        var tenantSource =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "TenantDbContext.cs");

        var configuration =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ArtifactWorkspaceModelConfiguration.cs");

        var entitySource =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Entities",
                "ArtifactWorkspaceEntities.cs");

        Assert.Contains(
            "ConfigureArtifactWorkspacePersistence",
            tenantSource,
            StringComparison.Ordinal);

        foreach (
            var table
            in new[]
            {
                "artifact_files",
                "assessment_artifact_associations",
                "assessment_objective_artifact_associations",
                "artifact_evidence_requests",
                "artifact_evidence_request_objectives",
                "artifact_evidence_request_associations",
                "artifact_evidence_reviews",
                "artifact_collections",
                "artifact_evidence_packages",
                "artifact_evidence_package_bindings"
            })
        {
            Assert.Contains(
                table,
                configuration,
                StringComparison.Ordinal);
        }

        Assert.DoesNotContain(
            "class ArtifactEvidenceGovernanceAuditEvent",
            entitySource,
            StringComparison.Ordinal);

        /*
         * Cross-authority association/package records must not
         * introduce an Artifact FK. ArtifactFile is the only
         * new workspace entity with a local version navigation.
         */
        Assert.DoesNotContain(
            "HasOne<Artifact>()",
            configuration,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "HasOne<ArtifactVersion>()",
            configuration,
            StringComparison.Ordinal);
    }

    private static string
        ReadRepositoryFile(
            params string[] parts)
    {
        var root =
            FindRepositoryRoot();

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    root
                }
                .Concat(
                    parts)
                .ToArray()));
    }

    private static string
        FindRepositoryRoot()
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
                        "apps",
                        "arty-api",
                        "Arty.Api.csproj")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Arty repository root could not be located.");
    }
}