using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtifactFile>
        ArtifactFiles =>
            Set<ArtifactFile>();

    public DbSet<AssessmentArtifactAssociation>
        AssessmentArtifactAssociations =>
            Set<AssessmentArtifactAssociation>();

    public DbSet<AssessmentObjectiveArtifactAssociation>
        AssessmentObjectiveArtifactAssociations =>
            Set<AssessmentObjectiveArtifactAssociation>();

    public DbSet<ArtifactEvidenceRequest>
        ArtifactEvidenceRequests =>
            Set<ArtifactEvidenceRequest>();

    public DbSet<ArtifactEvidenceRequestObjective>
        ArtifactEvidenceRequestObjectives =>
            Set<ArtifactEvidenceRequestObjective>();

    public DbSet<ArtifactEvidenceRequestAssociation>
        ArtifactEvidenceRequestAssociations =>
            Set<ArtifactEvidenceRequestAssociation>();

    public DbSet<ArtifactEvidenceReview>
        ArtifactEvidenceReviews =>
            Set<ArtifactEvidenceReview>();

    public DbSet<ArtifactCollection>
        ArtifactCollections =>
            Set<ArtifactCollection>();

    public DbSet<ArtifactEvidencePackage>
        ArtifactEvidencePackages =>
            Set<ArtifactEvidencePackage>();

    public DbSet<ArtifactEvidencePackageBinding>
        ArtifactEvidencePackageBindings =>
            Set<ArtifactEvidencePackageBinding>();
}