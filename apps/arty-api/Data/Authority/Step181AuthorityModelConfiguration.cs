using Arty.Api.Data.Entities;
using Arty.Application.ProviderOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Authority;

public static class Step181AuthorityModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OrganizationDataInstance>(
            entity =>
            {
                entity.ToTable(
                    "organization_data_instances");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.HostingModel)
                    .HasMaxLength(40)
                    .IsRequired();

                entity.Property(x => x.Purpose)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.LifecycleState)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ServerHost)
                    .HasMaxLength(254)
                    .IsRequired();

                entity.Property(x => x.DatabaseName)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.DatabaseCredentialReference)
                    .HasMaxLength(256);

                entity.Property(x => x.StorageBindingKey)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.RegisteredAccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken();

                entity.HasIndex(
                        x => new
                        {
                            x.OrganizationId,
                            x.RegistrationIdempotencyKey
                        })
                    .IsUnique();

                entity.HasIndex(
                        x => new
                        {
                            x.OrganizationId,
                            x.ServerHost,
                            x.DatabaseName
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.OrganizationId,
                        x.Purpose,
                        x.LifecycleState
                    });

                entity.HasOne<Organization>()
                    .WithMany()
                    .HasForeignKey(x => x.OrganizationId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Organization>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ProviderOrganizationId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<TenantDatabase>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.LegacyTenantDatabaseId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<OrganizationDataInstance>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.SourceInstanceId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<OrganizationAuthorityState>(
            entity =>
            {
                entity.ToTable(
                    "organization_authority_states");

                entity.HasKey(x => x.OrganizationId);

                entity.Property(x => x.Status)
                    .HasMaxLength(40)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken();

                entity.HasIndex(x => x.CurrentInstanceId);

                entity.HasOne<Organization>()
                    .WithOne()
                    .HasForeignKey<
                        OrganizationAuthorityState>(
                            x => x.OrganizationId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<OrganizationDataInstance>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.CurrentInstanceId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            OrganizationAuthorityTransition>(
            entity =>
            {
                entity.ToTable(
                    "organization_authority_transitions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.State)
                    .HasMaxLength(40)
                    .IsRequired();

                entity.Property(x => x.Reason)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.Property(x => x.ReconciliationAction)
                    .HasMaxLength(40);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken();

                entity.HasIndex(
                        x => new
                        {
                            x.OrganizationId,
                            x.BeginIdempotencyKey
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.OrganizationId,
                        x.State,
                        x.RequestedAtUtc
                    });

                entity.HasOne<Organization>()
                    .WithMany()
                    .HasForeignKey(x => x.OrganizationId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<OrganizationDataInstance>()
                    .WithMany()
                    .HasForeignKey(x => x.FromInstanceId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<OrganizationDataInstance>()
                    .WithMany()
                    .HasForeignKey(x => x.ToInstanceId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            OrganizationAuthorityTransitionEvent>(
            entity =>
            {
                entity.ToTable(
                    "organization_authority_transition_events");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.EventType)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.Reason)
                    .HasMaxLength(1000);

                entity.HasIndex(
                    x => new
                    {
                        x.OrganizationId,
                        x.OccurredAtUtc
                    });

                entity.HasIndex(x => x.TransitionId);

                entity.HasOne<
                        OrganizationAuthorityTransition>()
                    .WithMany()
                    .HasForeignKey(x => x.TransitionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Organization>()
                    .WithMany()
                    .HasForeignKey(x => x.OrganizationId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<OrganizationReplicaCheckpoint>(
            entity =>
            {
                entity.ToTable(
                    "organization_replica_checkpoints");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.SourceFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.ReplicaFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.OrganizationId,
                            x.ReplicaInstanceId,
                            x.IdempotencyKey
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.OrganizationId,
                        x.ReplicaInstanceId,
                        x.ObservedAtUtc
                    });

                entity.HasOne<Organization>()
                    .WithMany()
                    .HasForeignKey(x => x.OrganizationId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<OrganizationDataInstance>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.SourceAuthorityInstanceId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<OrganizationDataInstance>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ReplicaInstanceId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}