using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
namespace Arty.Api.Data.Tenant;
internal static class ArtimationRecipeTestModelConfiguration
{
    public static void ConfigureArtimationRecipeTests(this ModelBuilder model)
    {
        model.Entity<ArtimationRecipeTestSnapshot>(entity => {
            entity.ToTable("artimation_recipe_test_snapshots");entity.HasKey(x=>x.Id);
            entity.HasAlternateKey(x=>new{x.Id,x.TargetOrganizationId,x.RecipeDefinitionId});
            entity.Property(x=>x.PayloadJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x=>x.Fingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.HasOne<ArtimationDefinition>().WithMany().HasForeignKey(x=>x.RecipeDefinitionId).OnDelete(DeleteBehavior.Restrict);
            foreach(var property in entity.Metadata.GetProperties()) property.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
        model.Entity<ArtimationRecipeTestRun>(entity => {
            entity.ToTable("artimation_recipe_test_runs",table=>{
                table.HasCheckConstraint("CK_recipe_test_actor_target","\"RequestedActorOrganizationId\" = \"TargetOrganizationId\"");
                table.HasCheckConstraint("CK_recipe_test_deadline","\"AdmittedNotAfterUtc\" > \"CreatedAtUtc\" AND \"AdmittedNotAfterUtc\" <= \"CreatedAtUtc\" + interval '15 minutes'");
                table.HasCheckConstraint("CK_recipe_test_state","\"State\" IN ('Queued','Running','Succeeded','Failed','Cancelled','TimedOut','InDoubt')");
            });entity.HasKey(x=>x.Id);
            entity.HasAlternateKey(x=>new{x.Id,x.TargetOrganizationId});
            entity.HasIndex(x=>new{x.TargetOrganizationId,x.RequestId}).IsUnique();entity.HasIndex(x=>x.ExecutionId).IsUnique();
            entity.HasIndex(x=>new{x.TargetOrganizationId,x.State,x.CreatedAtUtc});
            entity.HasOne<ArtimationRecipeTestSnapshot>().WithMany().HasForeignKey(x=>new{x.SnapshotId,x.TargetOrganizationId,x.RecipeDefinitionId})
                .HasPrincipalKey(x=>new{x.Id,x.TargetOrganizationId,x.RecipeDefinitionId}).OnDelete(DeleteBehavior.Restrict);
            entity.Property(x=>x.State).HasMaxLength(20).IsRequired();entity.Property(x=>x.FailureCode).HasMaxLength(128);
            entity.Property(x=>x.RunnerApplicationVersion).HasMaxLength(100);entity.Property(x=>x.RunnerBuildSha256).HasMaxLength(64).IsFixedLength();
            entity.Property(x=>x.RequestFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(x=>x.CompletionFingerprint).HasMaxLength(64).IsFixedLength();entity.Property(x=>x.ConcurrencyToken).IsConcurrencyToken();
            foreach(var name in new[]{"RequestId","RequestFingerprint","SnapshotId","TargetOrganizationId","RecipeDefinitionId","RequestedByUserId","RequestedActorOrganizationId","ExecutionId","CreatedAtUtc","AdmittedNotAfterUtc"})
                entity.Property(name).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
        model.Entity<ArtimationRecipeTestInvocation>(entity=>{
            entity.ToTable("artimation_recipe_test_invocations",table=>table.HasCheckConstraint("CK_recipe_test_invocation_deadline","\"NotAfterUtc\" > \"StartedAtUtc\""));entity.HasKey(x=>x.Id);
            entity.HasOne<ArtimationRecipeTestRun>().WithMany().HasForeignKey(x=>x.TestRunId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x=>new{x.TestRunId,x.AttemptId,x.FramePath}).IsUnique();
            entity.Property(x=>x.FramePath).HasMaxLength(2048).IsRequired();entity.Property(x=>x.NodeId).HasMaxLength(128).IsRequired();
            entity.Property(x=>x.ActionType).HasMaxLength(128).IsRequired();entity.Property(x=>x.InputsJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x=>x.InputFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();entity.Property(x=>x.State).HasMaxLength(20).IsRequired();
            entity.Property(x=>x.OutputsJson).HasColumnType("jsonb");entity.Property(x=>x.OutcomeFingerprint).HasMaxLength(64).IsFixedLength();
            entity.Property(x=>x.FailureCode).HasMaxLength(128);entity.Property(x=>x.ConcurrencyToken).IsConcurrencyToken();
            foreach(var name in new[]{"TestRunId","AdmissionToken","AttemptId","FramePath","NodeId","ActionType","ActionVersion","InputsJson","InputFingerprint","StartedAtUtc","NotAfterUtc"})
                entity.Property(name).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
        model.Entity<ArtimationRecipeTestOutput>(entity=>{
            entity.ToTable("artimation_recipe_test_outputs",table=>{
                table.HasCheckConstraint("CK_recipe_test_output_state","\"State\" IN ('Created','Uploading','Completing','Quarantined')");
                table.HasCheckConstraint("CK_recipe_test_output_bounds","\"ExpectedBytes\" BETWEEN 1 AND 104857600 AND \"UploadNotAfterUtc\" > \"CreatedAtUtc\" AND \"RetainUntilUtc\" = \"CreatedAtUtc\" + interval '7 days'");
            });
            entity.HasKey(x=>x.Id);
            entity.HasIndex(x=>new{x.InvocationId,x.OutputKey}).IsUnique();
            entity.HasIndex(x=>new{x.TargetOrganizationId,x.TestRunId});
            entity.HasOne<ArtimationRecipeTestRun>().WithMany().HasForeignKey(x=>new{x.TestRunId,x.TargetOrganizationId})
                .HasPrincipalKey(x=>new{x.Id,x.TargetOrganizationId}).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationRecipeTestInvocation>().WithMany().HasForeignKey(x=>new{x.InvocationId,x.TestRunId,x.AttemptId})
                .HasPrincipalKey(x=>new{x.Id,x.TestRunId,x.AttemptId}).OnDelete(DeleteBehavior.Restrict);
            entity.Property(x=>x.OutputJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x=>x.PartsJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x=>x.ConcurrencyToken).IsConcurrencyToken();
            entity.Property(x=>x.OutputKey).HasMaxLength(128).IsRequired();
            entity.Property(x=>x.StorageObjectKey).HasMaxLength(512).IsRequired();
            entity.Property(x=>x.State).HasMaxLength(20).IsRequired();
            entity.Property(x=>x.ProviderSessionId).HasMaxLength(512);
            entity.Property(x=>x.ObjectVersion).HasMaxLength(512);
            foreach(var name in new[]{"ClaimFingerprint","InputFingerprint","StorageBindingFingerprint","AdmissionFingerprint","ReceiptFingerprint"})
                entity.Property(name).HasMaxLength(64).IsFixedLength();
            foreach(var property in entity.Metadata.GetProperties().Where(x=>x.Name is not ("State" or "PartsJson" or "ProviderSessionId" or "ObjectVersion" or "ReceiptFingerprint" or "CompletedAtUtc" or "ConcurrencyToken")))
                property.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
        model.Entity<ArtimationRecipeTestClaim>(entity=>{
            entity.ToTable("artimation_recipe_test_claims",table=>table.HasCheckConstraint("CK_recipe_test_claim_deadline","\"OriginalLeaseExpiresAtUtc\" > \"CreatedAtUtc\" AND \"OriginalLeaseExpiresAtUtc\" <= \"CreatedAtUtc\" + interval '90 seconds'"));
            entity.HasKey(x=>x.Id);entity.HasIndex(x=>new{x.TargetOrganizationId,x.RequestId}).IsUnique();
            entity.HasIndex(x=>x.TestRunId).IsUnique();
            entity.HasOne<ArtimationRecipeTestRun>().WithMany().HasForeignKey(x=>new{x.TestRunId,x.TargetOrganizationId})
                .HasPrincipalKey(x=>new{x.Id,x.TargetOrganizationId}).OnDelete(DeleteBehavior.Restrict);
            entity.Property(x=>x.ApplicationVersion).HasMaxLength(100).IsRequired();
            foreach(var name in new[]{"RequestFingerprint","WorkloadIdentityFingerprint","BuildSha256","Fingerprint"})entity.Property(name).HasMaxLength(64).IsFixedLength().IsRequired();
            foreach(var property in entity.Metadata.GetProperties())property.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
    }
}
