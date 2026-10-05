using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Productivity;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.OperatingCalendar;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Readiness;
using Arty.Api.Data.Tenant.Execution;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext : DbContext
{
    public TenantDbContext(
        DbContextOptions<TenantDbContext> options)
        : base(options)
    {
    }

    public DbSet<Assessment> Assessments =>
        Set<Assessment>();

    public DbSet<AssessmentTeamMember>
        AssessmentTeamMembers =>
            Set<AssessmentTeamMember>();

    public DbSet<AssessmentCustomField>
        AssessmentCustomFields =>
            Set<AssessmentCustomField>();

    public DbSet<AssessmentRevision>
        AssessmentRevisions =>
            Set<AssessmentRevision>();

    public DbSet<AssessmentLineage>
        AssessmentLineageEntries =>
            Set<AssessmentLineage>();

    public DbSet<FrameworkDefinition>
        Frameworks =>
            Set<FrameworkDefinition>();

    public DbSet<FrameworkVersion>
        FrameworkVersions =>
            Set<FrameworkVersion>();

    public DbSet<FrameworkNode>
        FrameworkNodes =>
            Set<FrameworkNode>();

    public DbSet<FrameworkScoringProfile>
        FrameworkScoringProfiles =>
            Set<FrameworkScoringProfile>();

    public DbSet<FrameworkScoringRule>
        FrameworkScoringRules =>
            Set<FrameworkScoringRule>();

    public DbSet<AssessmentFrameworkNode>
        AssessmentFrameworkNodes =>
            Set<AssessmentFrameworkNode>();

    public DbSet<FrameworkAuditEvent>
        FrameworkAuditEvents =>
            Set<FrameworkAuditEvent>();

    public DbSet<Artifact> Artifacts =>
        Set<Artifact>();

    public DbSet<ArtifactVersion> ArtifactVersions =>
        Set<ArtifactVersion>();

    public DbSet<DefinitionSchemaRegistry>
        DefinitionSchemaRegistries =>
            Set<DefinitionSchemaRegistry>();

    public DbSet<DefinitionSchemaVersion>
        DefinitionSchemaVersions =>
            Set<DefinitionSchemaVersion>();

    public DbSet<CustomFieldValueSet>
        CustomFieldValueSets =>
            Set<CustomFieldValueSet>();

    public DbSet<CustomFieldValueRevision>
        CustomFieldValueRevisions =>
            Set<CustomFieldValueRevision>();
    public DbSet<ManagedDocumentDefinition>
        ManagedDocumentDefinitions =>
            Set<ManagedDocumentDefinition>();

    public DbSet<ManagedDocumentDefinitionVersion>
        ManagedDocumentDefinitionVersions =>
            Set<ManagedDocumentDefinitionVersion>();

    public DbSet<ManagedDocumentCategory>
        ManagedDocumentCategories =>
            Set<ManagedDocumentCategory>();

    public DbSet<DocumentationStackTemplate>
        DocumentationStackTemplates =>
            Set<DocumentationStackTemplate>();

    public DbSet<DocumentationStackTemplateVersion>
        DocumentationStackTemplateVersions =>
            Set<DocumentationStackTemplateVersion>();

    public DbSet<DocumentationStackTemplateItem>
        DocumentationStackTemplateItems =>
            Set<DocumentationStackTemplateItem>();

    public DbSet<ManagedDocument>
        ManagedDocuments =>
            Set<ManagedDocument>();

    public DbSet<ManagedDocumentVersion>
        ManagedDocumentVersions =>
            Set<ManagedDocumentVersion>();

    public DbSet<ManagedDocumentMapping>
        ManagedDocumentMappings =>
            Set<ManagedDocumentMapping>();

    public DbSet<FrameworkSourceDocumentLink>
        FrameworkSourceDocumentLinks =>
            Set<FrameworkSourceDocumentLink>();

    public DbSet<ManagedDocumentRegistryAuditEvent>
        ManagedDocumentRegistryAuditEvents =>
            Set<ManagedDocumentRegistryAuditEvent>();
    partial void ConfigureTags(ModelBuilder modelBuilder);

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        ManagedDocumentModelConfiguration.Configure(modelBuilder);

        Arty.Api.Data.Tenant.Ssp
            .AssessmentSystemSecurityPlanModelConfiguration
            .Configure(modelBuilder);
        ManagedDocumentEditingModelConfiguration.Configure(
            modelBuilder);

        Arty.Api.Data.Tenant.RichText
            .GovernedRichTextEditingModelConfiguration
            .Configure(
                modelBuilder);

        AssessmentDocumentCaptureModelConfiguration.Configure(
            modelBuilder);

        FindingModelConfiguration.Configure(
            modelBuilder);

        PoamModelConfiguration.Configure(
            modelBuilder);

        CalendarModelConfiguration.Configure(
            modelBuilder);

        WorkManagementModelConfiguration.Configure(
            modelBuilder);

        TargetFriendlyNumberModelConfiguration.Configure(
            modelBuilder);
        ComplianceOperationsSettingsModelConfiguration.Configure(
            modelBuilder);

        ComplianceDefenderConnectionEnrollmentModelConfiguration
            .Configure(
                modelBuilder);

        ComplianceIntuneConnectionEnrollmentModelConfiguration
            .Configure(
                modelBuilder);

        ComplianceAzureConnectionEnrollmentModelConfiguration
            .Configure(
                modelBuilder);

        ComplianceOperationsInventoryModelConfiguration.Configure(
            modelBuilder);

        ComplianceOperationsInventoryMetricSnapshotModelConfiguration
            .Configure(modelBuilder);

        ComplianceOperationsChangeReviewModelConfiguration.Configure(
            modelBuilder);

        ComplianceOperationsScheduledReviewModelConfiguration.Configure(
            modelBuilder);

        ComplianceOperationsAutomationModelConfiguration
            .Configure(modelBuilder);
AssessmentConfigurationModelConfiguration.Configure(
            modelBuilder);

        AssessmentPointOfContactModelConfiguration.Configure(
            modelBuilder);

        ReadinessModelConfiguration.Configure(
            modelBuilder);

        AssessmentExecutionModelConfiguration.Configure(
            modelBuilder);
        FrameworkVersionSemanticBridgeModelConfiguration.Configure(
            modelBuilder);

        AssessmentObjectiveOperationalModelConfiguration.Configure(
            modelBuilder);

        ClosureReportingModelConfiguration.Configure(
            modelBuilder);

        modelBuilder.ConfigureArtifactDefinitionPersistence();

        modelBuilder.ConfigureArtifactTypePersistence();
        modelBuilder.ConfigureArtifactApplicabilityConfigurationPersistence();
        modelBuilder.ConfigureOrganizationArtifactApplicabilitySelectionPersistence();
        modelBuilder.ConfigureAssessmentArtifactScope();
        modelBuilder.ConfigureOrganizationArtifactCreationPersistence();
        modelBuilder.ConfigureArtifactDefinitionAuditPersistence();
        modelBuilder.ConfigureArtifactRelationshipPersistence();
        modelBuilder.ConfigureArtifactLifecyclePersistence();
        modelBuilder.ConfigureArtifactWorkspacePersistence();
        modelBuilder.ConfigureArtifactUploadPersistence();
        modelBuilder.ConfigureArtifactStorageAdmissionPersistence();

        OrganizationArtifactRichTextAssetModelConfiguration
            .Configure(modelBuilder);
        OrganizationArtifactRichTextAttachmentModelConfiguration
            .Configure(modelBuilder);

        GovernedRichTextCollaborationModelConfiguration
            .Configure(modelBuilder);
        modelBuilder.ConfigureAssessmentWorkflowPersistence();
        modelBuilder.ConfigureArtifactQuarantinePersistence();
        ArtifactEvidenceGovernanceModelConfiguration.Configure(modelBuilder);
        modelBuilder.ConfigureTechnologyRegistryPersistence();
        modelBuilder.ConfigureArtifactArtimationOrigins();
        modelBuilder.ConfigureArtimationPersistence();
        modelBuilder.ConfigureArtimationRecordingPersistence();
        modelBuilder.ConfigureArtimationRecipeTests();
        modelBuilder.ConfigureArtimationReferenceImages();
        modelBuilder.ConfigureArtimationScriptPersistence();        modelBuilder.ConfigureArtimationOrchestrationPersistence();
        modelBuilder.ConfigureArtimationEvidencePersistence();
        modelBuilder.ConfigureArtimationInvocationOutputPersistence();
        ArtimationRunBatchIntentModelConfiguration.Configure(modelBuilder);
        ArtimationRunScheduleDispatchModelConfiguration.Configure(modelBuilder);
        ArtifactApplicabilityModelConfiguration.Configure(modelBuilder);
        Step180ProductivityModelConfiguration.Configure(modelBuilder);
        Arty.Api.Data.Tenant.Integrations.ManagedDocumentExternalImportModelConfiguration.Configure(modelBuilder);
        ArtifactApplicabilityMaterializationModelConfiguration.Configure(
            modelBuilder);

        Arty.Api.Data.Tenant.Assurance
            .AssessmentAssuranceModelConfiguration
            .Configure(modelBuilder);
        modelBuilder.ConfigureDefinitionSchemaPersistence();
        modelBuilder.Entity<Assessment>(entity =>
        {
            entity.ToTable("assessments");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(2000);

            entity.Property(x => x.Framework)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.Level)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Revision)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.AssessmentType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Status)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Outcome)
                .HasMaxLength(100);

            entity.Property(x => x.Determination)
                .HasMaxLength(250);

            entity.Property(x => x.ProgressPercent)
                .HasPrecision(5, 2);

            entity.Property(x => x.ReadinessPercent)
                .HasPrecision(5, 2);

            entity.Property(x => x.CurrentScore)
                .HasPrecision(12, 2);

            entity.Property(x => x.MaximumScore)
                .HasPrecision(12, 2);

            entity.Property(x => x.CreationMode)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.VersionNumber)
                .IsRequired();

            entity.Property(x => x.ConcurrencyToken)
                .IsConcurrencyToken()
                .IsRequired();

            entity.HasIndex(x => x.FrameworkId);
            entity.HasIndex(x => x.FrameworkVersionId);
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.AssessmentType);
            entity.HasIndex(x => x.SourceAssessmentId);
        });

        modelBuilder.Entity<AssessmentTeamMember>(
            entity =>
            {
                entity.ToTable(
                    "assessment_team_members");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Role)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.UserId
                        })
                    .IsUnique();

                entity.HasIndex(x => x.UserId);

                entity.HasOne(x => x.Assessment)
                    .WithMany(x => x.TeamMembers)
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

        modelBuilder.Entity<AssessmentCustomField>(
            entity =>
            {
                entity.ToTable(
                    "assessment_custom_fields");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Key)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Label)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.ValueType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Value)
                    .HasMaxLength(8000);

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.Key
                        })
                    .IsUnique();

                entity.HasOne(x => x.Assessment)
                    .WithMany(x => x.CustomFields)
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

        modelBuilder.Entity<AssessmentRevision>(
            entity =>
            {
                entity.ToTable(
                    "assessment_revisions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.EventType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SnapshotJson)
                    .HasColumnType("text")
                    .IsRequired();

                entity.Property(x => x.Reason)
                    .HasMaxLength(4000);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.VersionNumber
                        })
                    .IsUnique();

                entity.HasIndex(x => x.OccurredAtUtc);

                entity.HasOne(x => x.Assessment)
                    .WithMany(x => x.Revisions)
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentLineage>(
            entity =>
            {
                entity.ToTable(
                    "assessment_lineage");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.CreationMode)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ReconciliationMode)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Notes)
                    .HasMaxLength(4000);

                entity.HasIndex(x => x.AssessmentId);
                entity.HasIndex(x => x.SourceAssessmentId);

                entity.HasOne(x => x.Assessment)
                    .WithMany(x => x.LineageEntries)
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<FrameworkDefinition>(
            entity =>
            {
                entity.ToTable("frameworks");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Code)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .HasMaxLength(250)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(4000);

                entity.Property(x => x.Layer)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.Code)
                    .IsUnique();

                entity.HasIndex(
                    x => x.CurrentPublishedVersionId);

                entity.HasIndex(x => x.IsArchived);
            });

        modelBuilder.Entity<FrameworkVersion>(
            entity =>
            {
                entity.ToTable(
                    "framework_versions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.VersionLabel)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Revision)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Level)
                    .HasMaxLength(100);

                entity.Property(x => x.Profile)
                    .HasMaxLength(150);

                entity.Property(x => x.Status)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.TerminologyJson)
                    .HasColumnType("text");

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.FrameworkId,
                            x.VersionLabel
                        })
                    .IsUnique();

                entity.HasIndex(x => x.Status);

                entity.HasOne(x => x.Framework)
                    .WithMany(x => x.Versions)
                    .HasForeignKey(x => x.FrameworkId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<FrameworkNode>(
            entity =>
            {
                entity.ToTable(
                    "framework_nodes");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Key)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(x => x.CanonicalType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.DisplayType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Code)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(x => x.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(8000);

                entity.Property(x => x.Guidance)
                    .HasColumnType("text");
            entity.Property(x => x.Discussion)
                .HasColumnType("text");

            entity.Property(x => x.FurtherDiscussion)
                .HasColumnType("text");

            entity.Property(x => x.SourceDocument)
                .HasMaxLength(250);

            entity.Property(x => x.SourceVersion)
                .HasMaxLength(100);

            entity.Property(x => x.SourcePublication)
                .HasMaxLength(100);

            entity.Property(x => x.SourceUrl)
                .HasMaxLength(2000);

            entity.Property(x => x.SourceSha256)
                .HasMaxLength(64);

            entity.Property(x => x.SourceReference)
                .HasMaxLength(1000);

                entity.HasIndex(
                        x => new
                        {
                            x.FrameworkVersionId,
                            x.Key
                        })
                    .IsUnique();

                entity.HasIndex(
                        x => new
                        {
                            x.FrameworkVersionId,
                            x.LogicalNodeId
                        })
                    .IsUnique();

                entity.HasIndex(x => x.ParentNodeId);

                entity.HasOne(x => x.FrameworkVersion)
                    .WithMany(x => x.Nodes)
                    .HasForeignKey(
                        x => x.FrameworkVersionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.ParentNode)
                    .WithMany(x => x.Children)
                    .HasForeignKey(x => x.ParentNodeId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<FrameworkScoringProfile>(
            entity =>
            {
                entity.ToTable(
                    "framework_scoring_profiles");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Name)
                    .HasMaxLength(250)
                    .IsRequired();

                entity.Property(x => x.Method)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.PresetKey)
                    .HasMaxLength(100);

                entity.Property(x => x.InitialScore)
                    .HasPrecision(12, 2);

                entity.Property(x => x.MinimumScore)
                    .HasPrecision(12, 2);

                entity.Property(x => x.MaximumScore)
                    .HasPrecision(12, 2);

                entity.HasIndex(x => x.FrameworkVersionId)
                    .IsUnique();

                entity.HasOne(x => x.FrameworkVersion)
                    .WithOne(x => x.ScoringProfile)
                    .HasForeignKey<FrameworkScoringProfile>(
                        x => x.FrameworkVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<FrameworkScoringRule>(
            entity =>
            {
                entity.ToTable(
                    "framework_scoring_rules");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.MetDelta)
                    .HasPrecision(12, 2);

                entity.Property(x => x.NotMetDelta)
                    .HasPrecision(12, 2);

                entity.Property(x => x.NeedsEvidenceDelta)
                    .HasPrecision(12, 2);

                entity.Property(x => x.NotApplicableDelta)
                    .HasPrecision(12, 2);

                entity.HasIndex(
                        x => new
                        {
                            x.FrameworkScoringProfileId,
                            x.FrameworkNodeId
                        })
                    .IsUnique();

                entity.HasOne(
                        x => x.FrameworkScoringProfile)
                    .WithMany(x => x.Rules)
                    .HasForeignKey(
                        x =>
                            x.FrameworkScoringProfileId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.FrameworkNode)
                    .WithMany()
                    .HasForeignKey(x => x.FrameworkNodeId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentFrameworkNode>(
            entity =>
            {
                entity.ToTable(
                    "assessment_framework_nodes");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.NodeKey)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(x => x.CanonicalType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.DisplayType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Code)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(x => x.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.Determination)
                    .HasMaxLength(50);

                entity.Property(x => x.WorkflowState)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ResponsibilityType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        x => x.SharedResponsibilityNotes)
                    .HasMaxLength(4000);

                entity.Property(x => x.ScoreContribution)
                    .HasPrecision(12, 2);

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.FrameworkNodeId
                        })
                    .IsUnique();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.LogicalNodeId
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => x.ParentAssessmentNodeId);

                entity.HasIndex(x => x.FrameworkVersionId);

                entity.HasOne(x => x.Assessment)
                    .WithMany(x => x.FrameworkNodes)
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.FrameworkNode)
                    .WithMany()
                    .HasForeignKey(x => x.FrameworkNodeId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.ParentAssessmentNode)
                    .WithMany(x => x.Children)
                    .HasForeignKey(
                        x => x.ParentAssessmentNodeId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<FrameworkAuditEvent>(
            entity =>
            {
                entity.ToTable(
                    "framework_audit_events");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.EventType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.DetailsJson)
                    .HasColumnType("text");

                entity.HasIndex(x => x.FrameworkId);
                entity.HasIndex(x => x.FrameworkVersionId);
                entity.HasIndex(x => x.OccurredAtUtc);
            });

        modelBuilder.Entity<Artifact>(entity =>
        {
            entity.ToTable(
                "artifacts",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_artifacts_description_rich_text_schema",
                        "\"DescriptionSchemaVersion\" IS NULL OR \"DescriptionSchemaVersion\" > 0");
                });

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(2000);
            entity.Property(
                    x =>
                        x.DescriptionJson)
                .HasColumnType(
                    "text");

            entity.Property(x => x.Status)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(x => x.AssessmentId);

            entity.HasIndex(
                    x => new
                    {
                        x.OwnerOrganizationId,
                        x.OriginOperationId
                    })
                .IsUnique();

            entity.HasIndex(x => x.CurrentVersionId);
            entity.HasIndex(x => x.IsArchived);
            entity.HasIndex(x => x.IsDeleted);

            entity.HasOne(x => x.Assessment)
                .WithMany(x => x.Artifacts)
                .HasForeignKey(x => x.AssessmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ArtifactVersion>(entity =>
        {
            entity.ToTable("artifact_versions");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.VersionNumber)
                .IsRequired();

            entity.Property(x => x.FileName)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(x => x.StorageObjectKey)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(x => x.ContentType)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.FileSizeBytes)
                .IsRequired();

            entity.Property(x => x.Sha256Hash)
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(x => x.Notes)
                .HasMaxLength(4000);

            entity.Property(x => x.CreatedBy)
                .HasMaxLength(250);

            entity.HasIndex(x => x.ArtifactId);

            entity.HasIndex(
                    x => new
                    {
                        x.ArtifactId,
                        x.VersionNumber
                    })
                .IsUnique();

            entity.HasOne(x => x.Artifact)
                .WithMany(x => x.Versions)
                .HasForeignKey(x => x.ArtifactId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
