using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Documents;

public static class ManagedDocumentModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ManagedDocumentDefinition>(
            entity =>
            {
                entity.ToTable(
                    "managed_document_definitions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.StableKey)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Scope)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.NextVersionNumber)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.Scope,
                        x.OwnerOrganizationId,
                        x.StableKey
                    })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_managed_doc_def_scope_owner_key");

                entity.HasIndex(
                    x => x.CurrentPublishedVersionId);

                entity.HasIndex(
                    x => x.IsArchived);
            });

        modelBuilder.Entity<ManagedDocumentDefinitionVersion>(
            entity =>
            {
                entity.ToTable(
                    "managed_document_definition_versions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.State)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .HasMaxLength(250)
                    .IsRequired();

                entity.Property(x => x.DocumentTypeKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.CategoryKey)
                    .HasMaxLength(200);

                entity.Property(x => x.Description)
                    .HasMaxLength(4000);

                entity.Property(x => x.MetadataSchemaJson)
                    .HasColumnType("jsonb");

                entity.Property(x => x.TemplateStorageObjectKey)
                    .HasMaxLength(1000);

                entity.Property(x => x.TemplateContentType)
                    .HasMaxLength(200);

                entity.Property(x => x.TemplateSha256Hash)
                    .HasMaxLength(64);

                entity.HasIndex(
                    x => new
                    {
                        x.ManagedDocumentDefinitionId,
                        x.VersionNumber
                    })
                    .IsUnique();

                entity.HasIndex(x => x.State);

                entity.HasOne<ManagedDocumentDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ManagedDocumentDefinitionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ManagedDocumentCategory>(
            entity =>
            {
                entity.ToTable(
                    "managed_document_categories");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.StableKey)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Scope)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .HasMaxLength(250)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.Scope,
                        x.OwnerOrganizationId,
                        x.StableKey
                    })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_managed_doc_category_scope_owner_key");

                entity.HasIndex(x => x.ParentCategoryId);

                entity.HasOne<ManagedDocumentCategory>()
                    .WithMany()
                    .HasForeignKey(x => x.ParentCategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<DocumentationStackTemplate>(
            entity =>
            {
                entity.ToTable(
                    "documentation_stack_templates");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.StableKey)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Scope)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.Scope,
                        x.OwnerOrganizationId,
                        x.StableKey
                    })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_document_stack_scope_owner_key");

                entity.HasIndex(
                    x => x.CurrentPublishedVersionId);
            });

        modelBuilder.Entity<DocumentationStackTemplateVersion>(
            entity =>
            {
                entity.ToTable(
                    "documentation_stack_template_versions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.State)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .HasMaxLength(250)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(4000);

                entity.HasIndex(
                    x => new
                    {
                        x.DocumentationStackTemplateId,
                        x.VersionNumber
                    })
                    .IsUnique();

                entity.HasOne<DocumentationStackTemplate>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.DocumentationStackTemplateId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<DocumentationStackTemplateItem>(
            entity =>
            {
                entity.ToTable(
                    "documentation_stack_template_items");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.DisplayNameOverride)
                    .HasMaxLength(250);

                entity.HasIndex(
                    x => new
                    {
                        x.DocumentationStackTemplateVersionId,
                        x.SortOrder
                    })
                    .IsUnique();

                entity.HasOne<DocumentationStackTemplateVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.DocumentationStackTemplateVersionId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne<ManagedDocumentDefinitionVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ManagedDocumentDefinitionVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ManagedDocument>(
            entity =>
            {
                entity.ToTable("managed_documents");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.BindingMode)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.WorkflowState)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.NextVersionNumber)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.AssessmentId);

                entity.HasIndex(
                    x => x.ManagedDocumentDefinitionVersionId);

                entity.HasIndex(x => x.CategoryId);

                entity.HasIndex(x => x.CurrentVersionId);

                entity.HasIndex(x => x.SourceManagedDocumentId);

                entity.HasIndex(
                    x => x.PinnedSourceDocumentVersionId);

                entity.HasIndex(
                    x => x.CarryForwardFromDocumentId);

                entity.HasIndex(x => x.WorkflowState);

                entity.HasIndex(x => x.IsArchived);

                entity.HasOne<ManagedDocumentDefinitionVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ManagedDocumentDefinitionVersionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ManagedDocumentCategory>()
                    .WithMany()
                    .HasForeignKey(x => x.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ManagedDocumentVersion>(
            entity =>
            {
                entity.ToTable(
                    "managed_document_versions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.FileName)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.StorageObjectKey)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.Property(x => x.ContentType)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Sha256Hash)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(x => x.SecurityState)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.MetadataJson)
                    .HasColumnType("jsonb");

                entity.Property(x => x.Notes)
                    .HasMaxLength(4000);

                entity.HasIndex(
                    x => new
                    {
                        x.ManagedDocumentId,
                        x.VersionNumber
                    })
                    .IsUnique();

                entity.HasIndex(
                    x => x.StorageObjectKey)
                    .IsUnique();

                entity.HasIndex(x => x.SecurityState);

                entity.HasOne<ManagedDocument>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ManagedDocumentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ManagedDocumentMapping>(
            entity =>
            {
                entity.ToTable(
                    "managed_document_mappings");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.TargetType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.TargetStableKey)
                    .HasMaxLength(250);

                entity.Property(x => x.RelationshipType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.SectionAnchor)
                    .HasMaxLength(500);

                entity.Property(x => x.Notes)
                    .HasMaxLength(2000);

                entity.HasIndex(x => x.ManagedDocumentId);

                entity.HasIndex(
                    x => x.ManagedDocumentVersionId);

                entity.HasIndex(
                    x => new
                    {
                        x.TargetType,
                        x.TargetId
                    });

                entity.HasOne<ManagedDocument>()
                    .WithMany()
                    .HasForeignKey(x => x.ManagedDocumentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ManagedDocumentVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ManagedDocumentVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<FrameworkSourceDocumentLink>(
            entity =>
            {
                entity.ToTable(
                    "framework_source_document_links");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.SourceRole)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.SectionAnchor)
                    .HasMaxLength(500);

                entity.HasIndex(x => x.FrameworkVersionId);

                entity.HasIndex(x => x.FrameworkNodeId);

                entity.HasIndex(
                    x => x.ManagedDocumentVersionId);

                entity.HasIndex(
                    x => new
                    {
                        x.FrameworkVersionId,
                        x.SourceRole,
                        x.FrameworkNodeId
                    });

                entity.HasOne<ManagedDocumentVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ManagedDocumentVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ManagedDocumentRegistryAuditEvent>(
            entity =>
            {
                entity.ToTable(
                    "managed_document_registry_audit_events");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.EntityType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Action)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.FromState)
                    .HasMaxLength(100);

                entity.Property(x => x.ToState)
                    .HasMaxLength(100);

                entity.Property(x => x.DetailJson)
                    .HasColumnType("jsonb");

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.HasIndex(
                    x => new
                    {
                        x.EntityType,
                        x.EntityId
                    });

                entity.HasIndex(x => x.ManagedDocumentId);

                entity.HasIndex(
                    x => x.ManagedDocumentVersionId);

                entity.HasIndex(x => x.ActorUserId);

                entity.HasIndex(x => x.CreatedAtUtc);
            });
    }
}