using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Data.Tenant;
internal static class ArtimationLiveRecordingModelConfiguration
{
    internal static void ConfigureLiveRecording(this ModelBuilder builder)
    {
        builder.Entity<ArtimationLiveRecordingClaim>(e => {
            e.ToTable("artimation_live_recording_claims", t => t.HasCheckConstraint("CK_live_recording_claim_deadline",
                "\"ExpiresAtUtc\" > \"CreatedAtUtc\" AND \"ExpiresAtUtc\" <= \"CreatedAtUtc\" + interval '15 minutes'"));
            e.HasKey(x => x.SessionId);
            e.HasIndex(x => new {x.TargetOrganizationId,x.RequestId}).IsUnique();
            e.HasOne<ArtimationRecordingSession>().WithOne().HasForeignKey<ArtimationLiveRecordingClaim>(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
            foreach(var name in new[]{nameof(ArtimationLiveRecordingClaim.WorkloadIdentityFingerprint),nameof(ArtimationLiveRecordingClaim.BuildSha256),
                nameof(ArtimationLiveRecordingClaim.RequestFingerprint),nameof(ArtimationLiveRecordingClaim.ContextFingerprint),nameof(ArtimationLiveRecordingClaim.Fingerprint)})
                e.Property<string>(name).HasMaxLength(64).IsRequired();
            e.Property(x=>x.ApplicationVersion).HasMaxLength(120).IsRequired();
        });
        builder.Entity<ArtimationLiveRecordingCommand>(e => {
            e.ToTable("artimation_live_recording_commands", t => {
                t.HasCheckConstraint("CK_live_recording_command_state", "\"State\" IN ('Queued','Executing','Succeeded','Failed')");
                t.HasCheckConstraint("CK_live_recording_command_sequence", "\"Sequence\" BETWEEN 1 AND 200");
                t.HasCheckConstraint("CK_live_recording_command_completion", "(\"State\" IN ('Succeeded','Failed')) = (\"CompletedAtUtc\" IS NOT NULL)");
            });
            e.HasKey(x=>x.Id);e.Property(x=>x.State).HasMaxLength(20).IsRequired();
            e.Property(x=>x.ActionJson).HasColumnType("jsonb");e.Property(x=>x.ProtectedVariablesJson).HasColumnType("jsonb");
            e.Property(x=>x.ProtectedFrameJson).HasColumnType("jsonb");e.Property(x=>x.Fingerprint).HasMaxLength(64).IsRequired();
            e.Property(x=>x.ObservationFingerprint).HasMaxLength(64);
            e.Property(x=>x.ConcurrencyToken).IsConcurrencyToken();
            e.HasIndex(x=>new{x.SessionId,x.Sequence}).IsUnique();
            e.HasIndex(x=>x.SessionId).IsUnique().HasFilter("\"State\" IN ('Queued','Executing')");
            e.HasOne<ArtimationRecordingSession>().WithMany().HasForeignKey(x=>x.SessionId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}