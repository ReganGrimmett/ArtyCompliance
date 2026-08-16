using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public static class ArtifactApplicabilityModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InScopeTechnologyDefinition>(
            entity =>
            {
                entity.ToTable(
                    "in_scope_technology_definitions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.StableKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(4000);

                entity.Property(x => x.SourceType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.TargetOrganizationId,
                            x.StableKey
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.IsEnabled,
                        x.IsArchived
                    });

                entity.HasIndex(x => x.OwnerOrganizationId);
            });

        modelBuilder.Entity<ServiceAgreementDefinition>(
            entity =>
            {
                entity.ToTable(
                    "service_agreement_definitions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.StableKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .HasMaxLength(250)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(4000);

                entity.Property(x => x.SourceType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.TargetOrganizationId,
                            x.StableKey
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.IsEnabled,
                        x.IsArchived
                    });

                entity.HasIndex(x => x.OwnerOrganizationId);
            });

        modelBuilder.Entity<
            ArtifactDefinitionApplicabilityRule>(
            entity =>
            {
                entity.ToTable(
                    "artifact_definition_applicability_rules");

                entity.HasKey(
                    x =>
                        x.ArtifactDefinitionVersionId);

                entity.Property(x => x.TechnologyMode)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(
                        x => x.ServiceAgreementMode)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.HasOne<
                        ArtifactDefinitionVersion>()
                    .WithOne()
                    .HasForeignKey<
                        ArtifactDefinitionApplicabilityRule>(
                        x =>
                            x.ArtifactDefinitionVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        

        modelBuilder.Entity<
            ArtifactDefinitionTechnologyApplicability>(
            entity =>
            {
                entity.ToTable(
                    "artifact_definition_technology_applicability");

                entity.HasKey(x => x.Id);

                entity.HasIndex(
                        x => new
                        {
                            x.ArtifactDefinitionVersionId,
                            x.InScopeTechnologyDefinitionId
                        })
                    .IsUnique();

                entity.HasOne<
                        ArtifactDefinitionVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.ArtifactDefinitionVersionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        InScopeTechnologyDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.InScopeTechnologyDefinitionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            ArtifactDefinitionServiceAgreementApplicability>(
            entity =>
            {
                entity.ToTable(
                    "artifact_definition_service_agreement_applicability");

                entity.HasKey(x => x.Id);

                entity.HasIndex(
                        x => new
                        {
                            x.ArtifactDefinitionVersionId,
                            x.ServiceAgreementDefinitionId
                        })
                    .IsUnique();

                entity.HasOne<
                        ArtifactDefinitionVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.ArtifactDefinitionVersionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        ServiceAgreementDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.ServiceAgreementDefinitionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            ArtifactApplicabilitySettings>(
            entity =>
            {
                entity.ToTable(
                    "artifact_applicability_settings");

                entity.HasKey(x => x.Id);

                entity.HasIndex(
                        x => x.TargetOrganizationId)
                    .IsUnique();
            });

        modelBuilder.Entity<
            AssessmentInScopeTechnology>(
            entity =>
            {
                entity.ToTable(
                    "assessment_in_scope_technologies");

                entity.HasKey(x => x.Id);

                entity.Property(
                        x => x.StableKeySnapshot)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.NameSnapshot)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(
                        x => x.SourceTypeSnapshot)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ScopeReason)
                    .HasMaxLength(4000);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(100);

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.InScopeTechnologyDefinitionId
                        })
                    .IsUnique();

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        InScopeTechnologyDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.InScopeTechnologyDefinitionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            AssessmentRequirementTechnologyScopeRule>(
            entity =>
            {
                entity.ToTable(
                    "assessment_requirement_technology_scope_rules");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(100);

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.AssessmentFrameworkNodeId
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.LogicalNodeIdSnapshot
                    });

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        AssessmentFrameworkNode>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.AssessmentFrameworkNodeId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        modelBuilder.Entity<
            AssessmentRequirementTechnologyScope>(
            entity =>
            {
                entity.ToTable(
                    "assessment_requirement_technology_scope");

                entity.HasKey(x => x.Id);

                entity.Property(
                        x => x.StableKeySnapshot)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.NameSnapshot)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.ScopeReason)
                    .HasMaxLength(4000);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(100);

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.AssessmentFrameworkNodeId,
                            x.InScopeTechnologyDefinitionId
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.LogicalNodeIdSnapshot
                    });

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        AssessmentFrameworkNode>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.AssessmentFrameworkNodeId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        InScopeTechnologyDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.InScopeTechnologyDefinitionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            AssessmentServiceAgreement>(
            entity =>
            {
                entity.ToTable(
                    "assessment_service_agreements");

                entity.HasKey(x => x.Id);

                entity.Property(
                        x => x.StableKeySnapshot)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.NameSnapshot)
                    .HasMaxLength(250)
                    .IsRequired();

                entity.Property(
                        x => x.SourceTypeSnapshot)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ScopeReason)
                    .HasMaxLength(4000);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(100);

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.ServiceAgreementDefinitionId
                        })
                    .IsUnique();

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        ServiceAgreementDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.ServiceAgreementDefinitionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}