using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;
internal static class AssessmentArtifactScopeModelConfiguration
{
    public static void ConfigureAssessmentArtifactScope(this ModelBuilder builder)
    {
        builder.Entity<AssessmentArtifactScopeSelection>(e =>
        {
            e.ToTable("assessment_artifact_scope_selections");
            e.HasKey(x => x.Id);
            e.Property(x => x.DefinitionNameSnapshot).HasMaxLength(200).IsRequired();
            e.Property(x => x.ValueNameSnapshot).HasMaxLength(200).IsRequired();
            e.HasIndex(x => new { x.TargetOrganizationId, x.AssessmentId, x.ArtifactApplicabilityDefinitionId, x.ArtifactApplicabilityValueId }).IsUnique();
            e.HasOne<Assessment>().WithMany().HasForeignKey(x => x.AssessmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ArtifactApplicabilityDefinition>().WithMany().HasForeignKey(x => x.ArtifactApplicabilityDefinitionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ArtifactApplicabilityValue>().WithMany().HasForeignKey(x => x.ArtifactApplicabilityValueId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}