using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Assessments;

public static class
    AssessmentPointOfContactModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OrganizationContact>(
            entity =>
            {
                entity.ToTable(
                    "organization_contacts");

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x => x.DisplayName)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(
                        x => x.Email)
                    .HasMaxLength(320);

                entity.Property(
                        x => x.Phone)
                    .HasMaxLength(100);

                entity.Property(
                        x => x.Title)
                    .HasMaxLength(200);

                entity.Property(
                        x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.OrganizationId,
                            x.IsActive
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.OrganizationId,
                            x.Email
                        });
            });

        modelBuilder.Entity<
            AssessmentPointOfContactAssignment>(
            entity =>
            {
                entity.ToTable(
                    "assessment_point_of_contact_assignments",
                    table =>
                        table.HasCheckConstraint(
                            "CK_assessment_point_of_contact_assignments_source",
                            "(\"ArtyUserId\" IS NOT NULL AND \"OrganizationContactId\" IS NULL) OR (\"ArtyUserId\" IS NULL AND \"OrganizationContactId\" IS NOT NULL)"));

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x =>
                            x.DisplayNameSnapshot)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(
                        x => x.EmailSnapshot)
                    .HasMaxLength(320);

                entity.Property(
                        x => x.PhoneSnapshot)
                    .HasMaxLength(100);

                entity.Property(
                        x => x.TitleSnapshot)
                    .HasMaxLength(200);

                entity.Property(
                        x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                    x => x.AssessmentId);

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.AssessmentId,
                                x.ArtyUserId
                            })
                    .HasFilter(
                        "\"IsActive\" = TRUE AND \"ArtyUserId\" IS NOT NULL")
                    .IsUnique();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.AssessmentId,
                                x.OrganizationContactId
                            })
                    .HasFilter(
                        "\"IsActive\" = TRUE AND \"OrganizationContactId\" IS NOT NULL")
                    .IsUnique();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.AssessmentId,
                                x.IsPrimary
                            })
                    .HasFilter(
                        "\"IsActive\" = TRUE AND \"IsPrimary\" = TRUE")
                    .IsUnique();

                entity.HasOne(
                        x => x.Assessment)
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne(
                        x =>
                            x.OrganizationContact)
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.OrganizationContactId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}