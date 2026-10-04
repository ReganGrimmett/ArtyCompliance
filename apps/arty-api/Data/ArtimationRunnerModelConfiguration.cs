using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data;

internal static class ArtimationRunnerModelConfiguration
{
    public static void ConfigureArtimationRunnerPersistence(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.ConfigureArtimationRunnerWorkloadPersistence();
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

        modelBuilder.Entity<ArtimationRunnerCapacityLease>(
            entity =>
            {
                entity.ToTable(
                    "artimation_runner_capacity_leases");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ReleaseReason)
                    .HasMaxLength(100);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasOne(
                        x => x.RunnerRegistration)
                    .WithMany()
                    .HasForeignKey(
                        x => x.RunnerRegistrationId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                /*
                 * An attempt may consume only one runner
                 * capacity slot globally.
                 */
                entity.HasIndex(
                        x => new
                        {
                            x.RunnerRegistrationId,
                            x.AttemptId
                        })
                    .IsUnique();

                entity.HasIndex(x => x.LeaseToken)
                    .IsUnique();

                /*
                 * Hot capacity query:
                 * active leases for one runner.
                 */
                entity.HasIndex(
                    x => new
                    {
                        x.RunnerRegistrationId,
                        x.ReleasedAtUtc,
                        x.ExpiresAtUtc
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.JobId
                    });
            });
    }
}