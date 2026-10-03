using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class
    ArtimationScriptModelConfiguration
{
    public static void
        ConfigureArtimationScriptPersistence(
            this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            ArtimationScriptDefinition>(
            entity =>
            {
                entity.ToTable(
                    "artimation_script_definitions",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_artimation_script_definition_status",
                            "\"Status\" IN ('Draft','Published','Retired')");

                        table.HasCheckConstraint(
                            "CK_artimation_script_definition_draft_envelope",
                            "(\"DraftContentCiphertext\" IS NULL AND \"DraftContentProtectionKeyId\" IS NULL AND \"DraftContentProtectionAlgorithm\" IS NULL AND \"DraftContentSha256\" IS NULL AND \"DraftContractFingerprint\" IS NULL AND \"DraftFingerprint\" IS NULL AND \"DraftMetadataJson\" IS NULL) OR " +
                            "(\"DraftContentCiphertext\" IS NOT NULL AND \"DraftContentProtectionKeyId\" IS NOT NULL AND \"DraftContentProtectionAlgorithm\" IS NOT NULL AND \"DraftContentSha256\" IS NOT NULL AND \"DraftContractFingerprint\" IS NOT NULL AND \"DraftFingerprint\" IS NOT NULL AND \"DraftMetadataJson\" IS NOT NULL)");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Key)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.SourceType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.DraftMetadataJson)
                    .HasColumnType("jsonb");

                entity.Property(
                        x =>
                            x.DraftContentCiphertext)
                    .HasColumnType("text");

                entity.Property(
                        x =>
                            x.DraftContentProtectionKeyId)
                    .HasMaxLength(128);

                entity.Property(
                        x =>
                            x.DraftContentProtectionAlgorithm)
                    .HasMaxLength(50);

                entity.Property(x => x.DraftContentSha256)
                    .HasMaxLength(64)
                    .IsFixedLength();

                entity.Property(
                        x =>
                            x.DraftContractFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength();

                entity.Property(x => x.DraftFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.Key)
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.SourceType,
                        x.OwnerOrganizationId
                    });

                entity.HasIndex(x => x.Status);

                entity.HasMany(x => x.Versions)
                    .WithOne(x => x.Definition)
                    .HasForeignKey(
                        x => x.ScriptDefinitionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            ArtimationScriptVersion>(
            entity =>
            {
                entity.ToTable(
                    "artimation_script_versions",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_artimation_script_version_number",
                            "\"VersionNumber\" > 0");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Name)
                    .HasMaxLength(250)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(4000);

                entity.Property(x => x.RuntimeEngine)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ContentCiphertext)
                    .HasColumnType("text")
                    .IsRequired();

                entity.Property(
                        x =>
                            x.ContentProtectionKeyId)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(
                        x =>
                            x.ContentProtectionAlgorithm)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ContentSha256)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.ParametersJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.OutputsJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.RequiredModulesJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(
                        x =>
                            x.RequiredRunnerCapabilitiesJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.ContractFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(
                        x =>
                            x.PublicationFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.PublishedAtUtc)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.ScriptDefinitionId,
                            x.VersionNumber
                        })
                    .IsUnique();

                entity.HasIndex(
                        x => new
                        {
                            x.ScriptDefinitionId,
                            x.PublicationFingerprint
                        })
                    .IsUnique();

                entity.HasIndex(x => x.ContentSha256);

                entity.HasOne<
                        ArtimationScriptValidationSnapshot>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ValidationSnapshotId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<
                        ArtimationScriptTestSnapshot>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.TestSnapshotId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            ArtimationScriptValidationSnapshot>(
            entity =>
            {
                entity.ToTable(
                    "artimation_script_validation_snapshots");

                entity.HasKey(x => x.Id);

                ConfigureHash(
                    entity.Property(
                        x => x.DraftFingerprint));

                ConfigureHash(
                    entity.Property(
                        x => x.ContentSha256));

                ConfigureHash(
                    entity.Property(
                        x => x.ContractFingerprint));

                ConfigureHash(
                    entity.Property(
                        x => x.SnapshotFingerprint));

                entity.Property(x => x.DiagnosticsJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.HasIndex(
                    x => new
                    {
                        x.ScriptDefinitionId,
                        x.DraftFingerprint
                    });

                entity.HasIndex(x => x.ValidatedAtUtc);

                entity.HasOne<
                        ArtimationScriptDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ScriptDefinitionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            ArtimationScriptTestSnapshot>(
            entity =>
            {
                entity.ToTable(
                    "artimation_script_test_snapshots");

                entity.HasKey(x => x.Id);

                ConfigureHash(
                    entity.Property(
                        x => x.DraftFingerprint));

                ConfigureHash(
                    entity.Property(
                        x => x.ContentSha256));

                ConfigureHash(
                    entity.Property(
                        x => x.ContractFingerprint));

                ConfigureHash(
                    entity.Property(
                        x => x.ConnectionFingerprint));

                ConfigureHash(
                    entity.Property(
                        x => x.RunnerBuildSha256));

                ConfigureHash(
                    entity.Property(
                        x => x.OutputManifestFingerprint));

                ConfigureHash(
                    entity.Property(
                        x => x.SnapshotFingerprint));

                entity.Property(x => x.RunnerType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(
                        x =>
                            x.RunnerApplicationVersion)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.RuntimeEngine)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.OutputManifestJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.FailureCode)
                    .HasMaxLength(128);

                entity.HasIndex(
                    x => new
                    {
                        x.ScriptDefinitionId,
                        x.DraftFingerprint
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.ExecutionId
                    })
                    .IsUnique();

                entity.HasIndex(x => x.TestedAtUtc);

                entity.HasOne<
                        ArtimationScriptDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ScriptDefinitionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<
                        ArtimationScriptValidationSnapshot>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ValidationSnapshotId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            ArtimationScriptTestRun>(
            entity =>
            {
                entity.ToTable(
                    "artimation_script_test_runs");

                entity.HasKey(x => x.Id);

                ConfigureHash(
                    entity.Property(
                        x => x.ConnectionFingerprint));

                ConfigureHash(
                    entity.Property(
                        x => x.DraftFingerprint));

                ConfigureHash(
                    entity.Property(
                        x => x.ContentSha256));

                ConfigureHash(
                    entity.Property(
                        x => x.ContractFingerprint));

                entity.Property(x => x.CloudEnvironment)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.RuntimeEngine)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ParametersJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.State)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.RequestedAccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.RequestedDesignation)
                    .HasMaxLength(50);

                entity.Property(
                        x => x.RunnerApplicationVersion)
                    .HasMaxLength(100);

                entity.Property(x => x.RunnerBuildSha256)
                    .HasMaxLength(64)
                    .IsFixedLength();

                entity.Property(x => x.FailureCode)
                    .HasMaxLength(128);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.ExecutionId)
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.State,
                        x.CreatedAtUtc
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.ScriptDefinitionId,
                        x.CreatedAtUtc
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.RunnerInstanceId,
                        x.State
                    });

                entity.HasOne<
                        ArtimationScriptDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ScriptDefinitionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<
                        ArtimationScriptValidationSnapshot>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ValidationSnapshotId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<
                        ArtimationScriptTestSnapshot>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.TestSnapshotId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }

    private static void ConfigureHash(
        Microsoft.EntityFrameworkCore.Metadata.Builders
            .PropertyBuilder<string> property)
    {
        property
            .HasMaxLength(64)
            .IsFixedLength()
            .IsRequired();
    }
}
