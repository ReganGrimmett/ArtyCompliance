using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class
    ComplianceAzureConnectionEnrollmentModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(
            modelBuilder);

        var entity =
            modelBuilder.Entity<
                ComplianceAzureConnectionEnrollment>();

        entity.ToTable(
            "compliance_azure_connection_enrollments");

        entity.HasKey(
            value =>
                value.Id);

        entity.Property(
                value =>
                    value.ConnectorType)
            .HasMaxLength(80)
            .IsRequired();

        entity.Property(
                value =>
                    value.Status)
            .HasMaxLength(40)
            .IsRequired();

        entity.Property(
                value =>
                    value.CloudEnvironment)
            .HasMaxLength(40)
            .IsRequired();

        entity.Property(
                value =>
                    value.RequiredActionsJson)
            .HasMaxLength(4000)
            .IsRequired();

        entity.Property(
                value =>
                    value.SelectedSubscriptionIdsJson)
            .HasMaxLength(16000)
            .IsRequired();

        entity.Property(
                value =>
                    value.AccessPath)
            .HasMaxLength(80)
            .IsRequired();

        entity.Property(
                value =>
                    value.Designation)
            .HasMaxLength(120);

        entity.Property(
                value =>
                    value.ObservedActionsJson)
            .HasMaxLength(4000);

        entity.Property(
                value =>
                    value.CompletionFingerprint)
            .HasMaxLength(64);

        entity.Property(
                value =>
                    value.EnrollmentTokenSha256)
            .HasMaxLength(64)
            .IsRequired();

        entity.Property(
                value =>
                    value.PackageFingerprint)
            .HasMaxLength(64)
            .IsRequired();

        entity.Property(
                value =>
                    value.LastFailureCode)
            .HasMaxLength(300);

        entity.Property(
                value =>
                    value.LastFailureMessage)
            .HasMaxLength(4000);

        entity.Property(
                value =>
                    value.ConcurrencyToken)
            .IsConcurrencyToken();

        entity.HasIndex(
                value =>
                    value.EnrollmentTokenSha256)
            .IsUnique();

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

        entity.HasIndex(
            value =>
                value.ExpiresAtUtc);

        entity.HasIndex(
                value =>
                    new
                    {
                        value.TargetOrganizationId,
                        value.Status
                    });

        entity.HasIndex(
            value =>
                new
                {
                    value.SourceConnectionId,
                    value.SourceConnectionVersionId
                });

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
    }
}