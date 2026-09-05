using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;


namespace Arty.Api.Data.Tenant;


internal static class
    ArtifactTypeDefinitionModelConfiguration
{
    public static void ConfigureArtifactTypePersistence(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtifactTypeDefinition>(
            entity =>
            {
                entity.ToTable(
                    "artifact_type_definitions");

                entity.HasKey(
                    x => x.Id);


                entity.Property(
                        x => x.StableKey)
                    .HasMaxLength(128)
                    .IsRequired();


                entity.Property(
                        x => x.Scope)
                    .HasMaxLength(30)
                    .IsRequired();


                entity.Property(
                        x => x.Name)
                    .HasMaxLength(200)
                    .IsRequired();


                entity.Property(
                        x => x.Description)
                    .HasMaxLength(2000);


                entity.Property(
                        x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();


                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.StableKey
                            })
                    .IsUnique();


                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.Scope,
                            x.IsActive
                        });


                entity.HasIndex(
                    x =>
                        new
                        {
                            x.OwnerOrganizationId,
                            x.Scope,
                            x.IsActive
                        });
            });


        modelBuilder.Entity<ArtifactTypeAuditEvent>(
            entity =>
            {
                entity.ToTable(
                    "artifact_type_audit_events");


                entity.HasKey(
                    x => x.Id);


                entity.Property(
                        x => x.EventType)
                    .HasMaxLength(100)
                    .IsRequired();


                entity.Property(
                        x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();


                entity.Property(
                        x => x.Designation)
                    .HasMaxLength(50);


                entity.Property(
                        x => x.MetadataJson)
                    .HasColumnType("jsonb")
                    .IsRequired();


                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.OccurredAtUtc
                        });


                entity.HasIndex(
                    x =>
                        new
                        {
                            x.ArtifactTypeDefinitionId,
                            x.OccurredAtUtc
                        });


                entity.HasOne<ArtifactTypeDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.ArtifactTypeDefinitionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}
