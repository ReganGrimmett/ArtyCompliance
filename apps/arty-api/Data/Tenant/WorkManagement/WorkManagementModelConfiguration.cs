using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.WorkManagement;

public static class WorkManagementModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ResourceRoleDefinition>(
            entity =>
            {
                entity.ToTable(
                    "resource_role_definitions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.RoleKey)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .HasMaxLength(300)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(4000);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.RoleKey)
                    .IsUnique();
            });

        modelBuilder.Entity<AssessmentResourceAssignment>(
            entity =>
            {
                entity.ToTable(
                    "assessment_resource_assignments");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.AssignmentReason)
                    .HasMaxLength(4000);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.AssessmentId);

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.ResourceRoleDefinitionId,
                        x.AssignedUserId,
                        x.IsActive
                    });

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ResourceRoleDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.ResourceRoleDefinitionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentWorkItem>(
            entity =>
            {
                entity.ToTable(
                    "assessment_work_items");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.WorkItemKey)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(8000);

                entity.Property(x => x.Status)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Priority)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.WorkItemKey
                        })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_assessment_work_item_key");

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.Status,
                        x.IsArchived,
                        x.DueAtUtc
                    });

                entity.HasIndex(x => x.OwnerUserId);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ResourceRoleDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.OwnerResourceRoleDefinitionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentWorkItemAssignment>(
            entity =>
            {
                entity.ToTable(
                    "assessment_work_item_assignments");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.AssignmentKind)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ChangeReason)
                    .HasMaxLength(4000);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.WorkItemId);

                entity.HasIndex(
                    x => new
                    {
                        x.WorkItemId,
                        x.AssignedUserId,
                        x.AssignmentKind,
                        x.IsActive
                    });

                entity.HasOne<AssessmentWorkItem>()
                    .WithMany()
                    .HasForeignKey(x => x.WorkItemId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentWorkItemLink>(
            entity =>
            {
                entity.ToTable(
                    "assessment_work_item_links");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.LinkType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.TargetStableKey)
                    .HasMaxLength(300);

                entity.HasIndex(x => x.WorkItemId);

                entity.HasIndex(
                    x => new
                    {
                        x.LinkType,
                        x.TargetId,
                        x.TargetVersionId
                    });

                entity.HasOne<AssessmentWorkItem>()
                    .WithMany()
                    .HasForeignKey(x => x.WorkItemId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentWorkItemHistory>(
            entity =>
            {
                entity.ToTable(
                    "assessment_work_item_history");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Action)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.SnapshotJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.DetailJson)
                    .HasColumnType("jsonb");

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(x => x.WorkItemId);

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.CreatedAtUtc
                    });

                entity.HasIndex(x => x.AccessGrantId);

                entity.HasOne<AssessmentWorkItem>()
                    .WithMany()
                    .HasForeignKey(x => x.WorkItemId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}