using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

internal static class
    ComplianceDefenderConnectionEnrollmentModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            ComplianceDefenderConnectionEnrollment>(
            entity =>
            {
                entity.ToTable(
                    "compliance_defender_connection_enrollments");

                entity.HasKey(
                    value =>
                        value.Id);

                entity.Property(
                        value =>
                            value.ConnectorType)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.Status)
                    .HasMaxLength(32)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.CloudEnvironment)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.RequiredPermissionsJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(
                        value =>
                            value.EnrollmentTokenSha256)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(
                        value =>
                            value.PackageFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(
                        value =>
                            value.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.Designation)
                    .HasMaxLength(50);

                entity.Property(
                        value =>
                            value.ObservedPermissionsJson)
                    .HasColumnType("jsonb");

                entity.Property(
                        value =>
                            value.CompletionFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength();

                entity.Property(
                        value =>
                            value.LastFailureCode)
                    .HasMaxLength(160);

                entity.Property(
                        value =>
                            value.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        value =>
                            value.EnrollmentTokenSha256)
                    .IsUnique();

                entity.HasIndex(
                    value =>
                        value.ExpiresAtUtc);

                entity.HasIndex(
                    value =>
                        value.Status);

                entity.HasIndex(
                    value =>
                        value.ArtyInstanceId);

                /*
                 * Only one package may be active for one
                 * organization/connector at a time.
                 */
                entity.HasIndex(
                        value =>
                            new
                            {
                                value.TargetOrganizationId,
                                value.ConnectorType
                            })
                    .IsUnique()
                    .HasFilter(
                        "\"IsCurrent\" = TRUE");

                /*
                 * Bind enrollment to the immutable existing
                 * Microsoft Artimation credential authority.
                 */
                entity.HasOne<
                        ArtimationConnectionVersion>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            new
                            {
                                value.SourceConnectionVersionId,
                                value.SourceConnectionId
                            })
                    .HasPrincipalKey(
                        value =>
                            new
                            {
                                value.Id,
                                value.ArtimationConnectionId
                            })
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}