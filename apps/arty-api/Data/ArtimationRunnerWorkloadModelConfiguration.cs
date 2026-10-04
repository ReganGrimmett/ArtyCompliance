using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data;

internal static class ArtimationRunnerWorkloadModelConfiguration
{
    public static void ConfigureArtimationRunnerWorkloadPersistence(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtimationRunnerWorkloadBinding>(entity =>
        {
            entity.ToTable("artimation_runner_workload_bindings");
            entity.HasKey(value => value.Id);
            entity.Property(value => value.AuthorityProfileKey).HasMaxLength(100).IsRequired();
            entity.Property(value => value.Issuer).HasMaxLength(500).IsRequired();
            entity.Property(value => value.ConcurrencyToken).IsConcurrencyToken().IsRequired();
            entity.HasOne(value => value.RunnerRegistration).WithMany()
                .HasForeignKey(value => value.RunnerRegistrationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(value => value.OrganizationIdentityProvider).WithMany()
                .HasForeignKey(value => value.OrganizationIdentityProviderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(value => value.RunnerRegistrationId).IsUnique().HasFilter("\"IsEnabled\" = TRUE")
                .HasDatabaseName("UX_artimation_runner_workload_active_registration");
            entity.HasIndex(value => new { value.Issuer, value.TenantId, value.ServicePrincipalObjectId, value.ApplicationId })
                .IsUnique().HasFilter("\"IsEnabled\" = TRUE")
                .HasDatabaseName("UX_artimation_runner_workload_active_principal");
            entity.HasIndex(value => new { value.RunnerRegistrationId, value.EnrolledAtUtc });
        });
    }
}