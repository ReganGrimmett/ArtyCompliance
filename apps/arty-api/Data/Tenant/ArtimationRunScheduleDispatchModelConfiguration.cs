using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Arty.Api.Data.Tenant;

internal static class ArtimationRunScheduleDispatchModelConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<ArtimationRunScheduleWorkerCursor>(entity=>
        {
            entity.ToTable("artimation_run_schedule_worker_cursor"); entity.HasKey(value=>value.TargetOrganizationId);
            entity.Property(value=>value.TargetOrganizationId).ValueGeneratedNever().Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
            entity.Property(value=>value.ConcurrencyToken).IsConcurrencyToken().ValueGeneratedNever();
        });
        builder.Entity<ArtimationRunScheduleDispatchState>(entity=>
        {
            entity.ToTable("artimation_run_schedule_dispatch_state",table=>
            {
                table.HasCheckConstraint("CK_artimation_schedule_dispatch_claim","(\"ClaimId\" IS NULL) = (\"ClaimExpiresAtUtc\" IS NULL)");
                table.HasCheckConstraint("CK_artimation_schedule_dispatch_failures","\"ConsecutiveFailures\" BETWEEN 0 AND 16");
                table.HasCheckConstraint("CK_artimation_schedule_dispatch_hash","\"ScheduleFingerprint\" ~ '^[0-9a-f]{64}$'");
                table.HasCheckConstraint("CK_artimation_schedule_dispatch_identity","\"Id\" <> '00000000-0000-0000-0000-000000000000' AND \"TargetOrganizationId\" <> '00000000-0000-0000-0000-000000000000' AND \"ExpectedScheduleConcurrencyToken\" <> '00000000-0000-0000-0000-000000000000' AND \"LastObservationId\" <> '00000000-0000-0000-0000-000000000000'");
                table.HasCheckConstraint("CK_artimation_schedule_dispatch_claim_outcome","(\"Outcome\" = 'Claimed') = (\"ClaimId\" IS NOT NULL)");
                table.HasCheckConstraint("CK_artimation_schedule_dispatch_backoff","(\"Outcome\" IN ('BlockedAuthorizer','BlockedPublication','AuthorityUnavailable','TransientFailure','UncertainCommit')) = (\"NextAttemptAtUtc\" IS NOT NULL)");
                table.HasCheckConstraint("CK_artimation_schedule_dispatch_outcome","\"Outcome\" IN ('Claimed','Committed','Acknowledged','BlockedAuthorizer','BlockedPublication','AuthorityUnavailable','TransientFailure','Superseded','UncertainCommit')");
                table.HasCheckConstraint("CK_artimation_schedule_dispatch_code","\"Code\" IN ('None','AuthorizerDenied','PublicationDenied','AuthorityUnavailable','PersistenceUnavailable','InternalFailure','SelectionChanged','UncertainCommit')");
            });
            entity.HasKey(value=>value.Id); entity.Property(value=>value.Id).ValueGeneratedNever();
            entity.HasAlternateKey(value=>new {value.TargetOrganizationId,value.Id,value.ScheduleId,value.ScheduleVersionId});
            entity.HasIndex(value=>new {value.TargetOrganizationId,value.ScheduleVersionId}).IsUnique();
            entity.HasIndex(value=>new {value.TargetOrganizationId,value.NextAttemptAtUtc,value.ClaimExpiresAtUtc});
            entity.HasOne<ArtimationRunScheduleVersion>().WithMany().HasForeignKey(value=>new {value.TargetOrganizationId,value.ScheduleId,value.ScheduleVersionId})
                .HasPrincipalKey(value=>new {value.TargetOrganizationId,value.ScheduleId,value.Id}).OnDelete(DeleteBehavior.Restrict);
            entity.Property(value=>value.ConcurrencyToken).IsConcurrencyToken().ValueGeneratedNever();
            entity.Property(value=>value.ScheduleFingerprint).HasMaxLength(64).IsFixedLength();
            entity.Property(value=>value.Outcome).HasMaxLength(32); entity.Property(value=>value.Code).HasMaxLength(32);
            foreach(var name in new[]{nameof(ArtimationRunScheduleDispatchState.TargetOrganizationId),nameof(ArtimationRunScheduleDispatchState.ScheduleId),
                nameof(ArtimationRunScheduleDispatchState.ScheduleVersionId),nameof(ArtimationRunScheduleDispatchState.ScheduleFingerprint)})
                entity.Property(name).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
        builder.Entity<ArtimationRunScheduleOccurrence>().HasAlternateKey(value=>new {value.TargetOrganizationId,value.Id});
        builder.Entity<ArtimationRunScheduleEvaluationEvent>(entity=>
        {
            entity.ToTable("artimation_run_schedule_evaluation_event",table=>
            {
                table.HasCheckConstraint("CK_artimation_schedule_evaluation_origin","\"Origin\" = 'SystemScheduler'");
                table.HasCheckConstraint("CK_artimation_schedule_evaluation_outcome","\"Outcome\" IN ('Claimed','Committed','Acknowledged','BlockedAuthorizer','BlockedPublication','AuthorityUnavailable','TransientFailure','Superseded','UncertainCommit')");
                table.HasCheckConstraint("CK_artimation_schedule_evaluation_code","\"Code\" IN ('None','AuthorizerDenied','PublicationDenied','AuthorityUnavailable','PersistenceUnavailable','InternalFailure','SelectionChanged','UncertainCommit')");
                table.HasCheckConstraint("CK_artimation_schedule_evaluation_attempt","\"AttemptId\" <> '00000000-0000-0000-0000-000000000000'");
                table.HasCheckConstraint("CK_artimation_schedule_evaluation_hash","\"Fingerprint\" ~ '^[0-9a-f]{64}$' AND \"ScheduleFingerprint\" ~ '^[0-9a-f]{64}$'");
                table.HasCheckConstraint("CK_artimation_schedule_evaluation_failures","\"ConsecutiveFailures\" BETWEEN 0 AND 16");
                table.HasCheckConstraint("CK_artimation_schedule_evaluation_token","\"ResultStateConcurrencyToken\" <> '00000000-0000-0000-0000-000000000000' AND \"ResultStateConcurrencyToken\" <> \"PreviousStateConcurrencyToken\"");
                table.HasCheckConstraint("CK_artimation_schedule_evaluation_occurrence","(\"Outcome\" IN ('Committed','Acknowledged')) = (\"OccurrenceId\" IS NOT NULL)");
            });
            entity.HasKey(value=>value.Id); entity.Property(value=>value.Id).ValueGeneratedNever();
            entity.HasIndex(value=>new {value.DispatchStateId,value.ResultStateConcurrencyToken}).IsUnique();
            entity.HasIndex(value=>new {value.TargetOrganizationId,value.ScheduleVersionId,value.ObservedAtUtc,value.Id});
            entity.HasOne<ArtimationRunScheduleDispatchState>().WithMany().HasForeignKey(value=>new {value.TargetOrganizationId,value.DispatchStateId,value.ScheduleId,value.ScheduleVersionId})
                .HasPrincipalKey(value=>new {value.TargetOrganizationId,value.Id,value.ScheduleId,value.ScheduleVersionId}).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationRunScheduleOccurrence>().WithMany().HasForeignKey(value=>new {value.TargetOrganizationId,value.OccurrenceId})
                .HasPrincipalKey(value=>new {value.TargetOrganizationId,value.Id}).OnDelete(DeleteBehavior.Restrict);
            entity.Property(value=>value.Fingerprint).HasMaxLength(64).IsFixedLength(); entity.Property(value=>value.ScheduleFingerprint).HasMaxLength(64).IsFixedLength();
            entity.Property(value=>value.Origin).HasMaxLength(32); entity.Property(value=>value.Outcome).HasMaxLength(32); entity.Property(value=>value.Code).HasMaxLength(32);
            foreach(var property in entity.Metadata.GetProperties()) property.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
    }
}