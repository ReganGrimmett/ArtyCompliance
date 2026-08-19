using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data;

internal static class ArtimationRunnerModelConfiguration
{
    public static void ConfigureArtimationRunnerPersistence(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtimationRunnerRegistration>(
            entity =>
            {
                entity.ToTable(
                    "artimation_runner_registrations");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.RunnerType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ScopeType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(
                        x =>
                            x.AllowedCloudEnvironmentsJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.ApplicationVersion)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.BuildSha256)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.RunnerInstanceId)
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.IsEnabled,
                        x.RunnerType,
                        x.LastHeartbeatAtUtc
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.ScopeType,
                        x.ScopeOrganizationId
                    });
            });
    }
}