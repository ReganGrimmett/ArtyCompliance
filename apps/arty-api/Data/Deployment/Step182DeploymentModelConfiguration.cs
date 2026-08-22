using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Deployment;

public static class Step182DeploymentModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OrganizationStorageBinding>(
            entity =>
            {
                entity.ToTable(
                    "organization_storage_bindings");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.BindingKey)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.BindingKind)
                    .HasMaxLength(40)
                    .IsRequired();

                entity.Property(x => x.ProviderKind)
                    .HasMaxLength(40)
                    .IsRequired();

                entity.Property(x => x.AdapterBaseUri)
                    .HasMaxLength(2048)
                    .IsRequired();

                entity.Property(x => x.CredentialReference)
                    .HasMaxLength(256);

                entity.Property(x => x.AllowedObjectHostsJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.RootPrefix)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.State)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken();

                entity.HasIndex(
                        x => new
                        {
                            x.OrganizationId,
                            x.BindingKey
                        })
                    .IsUnique();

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
                        x.State
                    });

                entity.HasOne<Organization>()
                    .WithMany()
                    .HasForeignKey(x => x.OrganizationId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<OrganizationStorageBindingEvent>(
            entity =>
            {
                entity.ToTable(
                    "organization_storage_binding_events");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.EventType)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.BindingKey)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.State)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Reason)
                    .HasMaxLength(1000);

                entity.HasIndex(
                    x => new
                    {
                        x.OrganizationId,
                        x.OccurredAtUtc
                    });

                entity.HasIndex(
                    x => x.OrganizationStorageBindingId);

                entity.HasOne<OrganizationStorageBinding>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.OrganizationStorageBindingId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Organization>()
                    .WithMany()
                    .HasForeignKey(x => x.OrganizationId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}