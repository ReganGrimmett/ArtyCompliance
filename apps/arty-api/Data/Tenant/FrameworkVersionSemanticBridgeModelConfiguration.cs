using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class
    FrameworkVersionSemanticBridgeModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            FrameworkVersionSemanticBridge>(
            entity =>
            {
                entity.ToTable(
                    "framework_version_semantic_bridges");

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x => x.RelationshipType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        x => x.SemanticFingerprint)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(
                        x => x.CreatedAtUtc)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.SourceFrameworkVersionId,
                            x.TargetFrameworkVersionId,
                            x.RelationshipType
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => x.FrameworkId);

                entity.HasIndex(
                    x => x.SemanticFingerprint);

                entity.HasOne<
                        FrameworkDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.FrameworkId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<
                        FrameworkVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.SourceFrameworkVersionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<
                        FrameworkVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.TargetFrameworkVersionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}