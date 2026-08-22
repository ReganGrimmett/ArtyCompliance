using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Ssp;

/// <summary>
/// Assessment-level specialization that binds exactly one governed
/// System Security Plan document to one assessment.
///
/// The SSP does not own a parallel document lifecycle. Its mutable
/// content, immutable revisions, edit leases, review state, approval,
/// finalization, and historical captures remain governed by the
/// Managed Document subsystem.
/// </summary>
public sealed class AssessmentSystemSecurityPlan
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid ManagedDocumentId { get; set; }

    public Guid ManagedDocumentDefinitionVersionId
    {
        get;
        set;
    }

    /// <summary>
    /// Exact immutable content revision produced by the most recent
    /// successful SSP generation operation.
    /// </summary>
    public Guid? LastGeneratedContentRevisionId
    {
        get;
        set;
    }

    /// <summary>
    /// Strictly increasing SSP generation sequence.
    /// </summary>
    public int GenerationNumber { get; set; }

    public DateTime? LastGeneratedAtUtc { get; set; }

    public Guid? LastGeneratedByUserId { get; set; }

    public Guid CreatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public static class
    AssessmentSystemSecurityPlanModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            AssessmentSystemSecurityPlan>(
            entity =>
            {
                entity.ToTable(
                    "assessment_system_security_plans");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.GenerationNumber)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.AssessmentId)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_assessment_ssp_assessment");

                entity.HasIndex(x => x.ManagedDocumentId)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_assessment_ssp_document");

                entity.HasIndex(
                    x =>
                        x.ManagedDocumentDefinitionVersionId);

                entity.HasIndex(
                    x =>
                        x.LastGeneratedContentRevisionId);

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.UpdatedAtUtc
                        });

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ManagedDocument>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ManagedDocumentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        ManagedDocumentDefinitionVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.ManagedDocumentDefinitionVersionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        ManagedDocumentContentRevision>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.LastGeneratedContentRevisionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}