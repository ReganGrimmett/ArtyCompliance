using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtifactDefinitionAuditModelConfiguration
{
    public static void ConfigureArtifactDefinitionAuditPersistence(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtifactDefinitionAuditEvent>(
            entity =>
            {
                entity.ToTable(
                    "artifact_definition_audit_events");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.EventType)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.MetadataJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.OccurredAtUtc)
                    .IsRequired();

                entity.HasIndex(
                    x => x.ArtifactDefinitionId);

                entity.HasIndex(
                    x => x.ArtifactDefinitionVersionId);

                entity.HasIndex(x => x.AssessmentId);

                entity.HasIndex(x => x.UserId);

                entity.HasIndex(x => x.OccurredAtUtc);

                entity.HasIndex(
                    x => new
                    {
                        x.ArtifactDefinitionId,
                        x.OccurredAtUtc
                    });
            });
    }
}