using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class ComplianceOperationsServiceAccountReviewScheduleModelConfiguration
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ComplianceServiceAccountProfile>();
        entity.Property(value => value.ReviewAnchorUtc)
            .HasColumnType("timestamp with time zone");
        entity.Property(value => value.GovernanceExpiresAtUtc)
            .HasColumnType("timestamp with time zone");
        entity.Property(value => value.ReviewPolicySnapshotJson)
            .HasColumnType("jsonb");
        entity.ToTable("compliance_service_account_profiles", table =>
        {
            table.HasCheckConstraint(
                "CK_service_account_review_schedule_complete",
                """
                ("ReviewAnchorUtc" IS NULL AND "ReviewPolicySnapshotJson" IS NULL AND "GovernanceExpiresAtUtc" IS NULL)
                OR ("ReviewAnchorUtc" IS NOT NULL AND "ReviewPolicySnapshotJson" IS NOT NULL
                    AND "ReviewCadence" IS NOT NULL AND "NextReviewAtUtc" IS NOT NULL
                    AND "NextReviewAtUtc" > "ReviewAnchorUtc"
                    AND ("GovernanceExpiresAtUtc" IS NULL OR "GovernanceExpiresAtUtc" > "ReviewAnchorUtc"))
                """);
        });
    }
}
