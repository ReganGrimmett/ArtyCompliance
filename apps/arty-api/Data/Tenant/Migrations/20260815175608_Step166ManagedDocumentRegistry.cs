using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step166ManagedDocumentRegistry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "documentation_stack_templates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StableKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Scope = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    CurrentPublishedVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    NextVersionNumber = table.Column<int>(type: "integer", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_documentation_stack_templates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "managed_document_categories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StableKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Scope = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    ParentCategoryId = table.Column<Guid>(type: "uuid", nullable: true),
                    Name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsSystemBaseline = table.Column<bool>(type: "boolean", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_managed_document_categories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_managed_document_categories_managed_document_categories_Par~",
                        column: x => x.ParentCategoryId,
                        principalTable: "managed_document_categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "managed_document_definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StableKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Scope = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    CurrentPublishedVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    NextVersionNumber = table.Column<int>(type: "integer", nullable: false),
                    IsSystemBaseline = table.Column<bool>(type: "boolean", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    ArchivedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ArchivedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_managed_document_definitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "managed_document_registry_audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntityType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ManagedDocumentVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FromState = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ToState = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DetailJson = table.Column<string>(type: "jsonb", nullable: true),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_managed_document_registry_audit_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "documentation_stack_template_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentationStackTemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    State = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PublishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PublishedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_documentation_stack_template_versions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_documentation_stack_template_versions_documentation_stack_t~",
                        column: x => x.DocumentationStackTemplateId,
                        principalTable: "documentation_stack_templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "managed_document_definition_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    State = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    DocumentTypeKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CategoryKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    MetadataSchemaJson = table.Column<string>(type: "jsonb", nullable: true),
                    TemplateStorageObjectKey = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    TemplateContentType = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    TemplateFileSizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    TemplateSha256Hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PublishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PublishedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_managed_document_definition_versions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_managed_document_definition_versions_managed_document_defin~",
                        column: x => x.ManagedDocumentDefinitionId,
                        principalTable: "managed_document_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "documentation_stack_template_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentationStackTemplateVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsRequired = table.Column<bool>(type: "boolean", nullable: false),
                    DisplayNameOverride = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_documentation_stack_template_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_documentation_stack_template_items_documentation_stack_temp~",
                        column: x => x.DocumentationStackTemplateVersionId,
                        principalTable: "documentation_stack_template_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_documentation_stack_template_items_managed_document_definit~",
                        column: x => x.ManagedDocumentDefinitionVersionId,
                        principalTable: "managed_document_definition_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "managed_documents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    BindingMode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceManagedDocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    PinnedSourceDocumentVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CarryForwardFromDocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    CurrentVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    NextVersionNumber = table.Column<int>(type: "integer", nullable: false),
                    WorkflowState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsFinalized = table.Column<bool>(type: "boolean", nullable: false),
                    FinalizedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FinalizedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    ArchivedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ArchivedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_managed_documents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_managed_documents_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_managed_documents_managed_document_categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "managed_document_categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_managed_documents_managed_document_definition_versions_Mana~",
                        column: x => x.ManagedDocumentDefinitionVersionId,
                        principalTable: "managed_document_definition_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "managed_document_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    FileName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    StorageObjectKey = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256Hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SecurityState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MetadataJson = table.Column<string>(type: "jsonb", nullable: true),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ScanCompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ScanResultByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_managed_document_versions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_managed_document_versions_managed_documents_ManagedDocument~",
                        column: x => x.ManagedDocumentId,
                        principalTable: "managed_documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "framework_source_document_links",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceRole = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    PageStart = table.Column<int>(type: "integer", nullable: true),
                    PageEnd = table.Column<int>(type: "integer", nullable: true),
                    SectionAnchor = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_framework_source_document_links", x => x.Id);
                    table.ForeignKey(
                        name: "FK_framework_source_document_links_managed_document_versions_M~",
                        column: x => x.ManagedDocumentVersionId,
                        principalTable: "managed_document_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "managed_document_mappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetStableKey = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    RelationshipType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PageStart = table.Column<int>(type: "integer", nullable: true),
                    PageEnd = table.Column<int>(type: "integer", nullable: true),
                    SectionAnchor = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_managed_document_mappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_managed_document_mappings_managed_document_versions_Managed~",
                        column: x => x.ManagedDocumentVersionId,
                        principalTable: "managed_document_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_managed_document_mappings_managed_documents_ManagedDocument~",
                        column: x => x.ManagedDocumentId,
                        principalTable: "managed_documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_documentation_stack_template_items_DocumentationStackTempla~",
                table: "documentation_stack_template_items",
                columns: new[] { "DocumentationStackTemplateVersionId", "SortOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_documentation_stack_template_items_ManagedDocumentDefinitio~",
                table: "documentation_stack_template_items",
                column: "ManagedDocumentDefinitionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_documentation_stack_template_versions_DocumentationStackTem~",
                table: "documentation_stack_template_versions",
                columns: new[] { "DocumentationStackTemplateId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_documentation_stack_templates_CurrentPublishedVersionId",
                table: "documentation_stack_templates",
                column: "CurrentPublishedVersionId");

            migrationBuilder.CreateIndex(
                name: "UX_document_stack_scope_owner_key",
                table: "documentation_stack_templates",
                columns: new[] { "TargetOrganizationId", "Scope", "OwnerOrganizationId", "StableKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_framework_source_document_links_FrameworkNodeId",
                table: "framework_source_document_links",
                column: "FrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_framework_source_document_links_FrameworkVersionId",
                table: "framework_source_document_links",
                column: "FrameworkVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_framework_source_document_links_FrameworkVersionId_SourceRo~",
                table: "framework_source_document_links",
                columns: new[] { "FrameworkVersionId", "SourceRole", "FrameworkNodeId" });

            migrationBuilder.CreateIndex(
                name: "IX_framework_source_document_links_ManagedDocumentVersionId",
                table: "framework_source_document_links",
                column: "ManagedDocumentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_categories_ParentCategoryId",
                table: "managed_document_categories",
                column: "ParentCategoryId");

            migrationBuilder.CreateIndex(
                name: "UX_managed_doc_category_scope_owner_key",
                table: "managed_document_categories",
                columns: new[] { "TargetOrganizationId", "Scope", "OwnerOrganizationId", "StableKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_definition_versions_ManagedDocumentDefinit~",
                table: "managed_document_definition_versions",
                columns: new[] { "ManagedDocumentDefinitionId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_definition_versions_State",
                table: "managed_document_definition_versions",
                column: "State");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_definitions_CurrentPublishedVersionId",
                table: "managed_document_definitions",
                column: "CurrentPublishedVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_definitions_IsArchived",
                table: "managed_document_definitions",
                column: "IsArchived");

            migrationBuilder.CreateIndex(
                name: "UX_managed_doc_def_scope_owner_key",
                table: "managed_document_definitions",
                columns: new[] { "TargetOrganizationId", "Scope", "OwnerOrganizationId", "StableKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_mappings_ManagedDocumentId",
                table: "managed_document_mappings",
                column: "ManagedDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_mappings_ManagedDocumentVersionId",
                table: "managed_document_mappings",
                column: "ManagedDocumentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_mappings_TargetType_TargetId",
                table: "managed_document_mappings",
                columns: new[] { "TargetType", "TargetId" });

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_registry_audit_events_ActorUserId",
                table: "managed_document_registry_audit_events",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_registry_audit_events_CreatedAtUtc",
                table: "managed_document_registry_audit_events",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_registry_audit_events_EntityType_EntityId",
                table: "managed_document_registry_audit_events",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_registry_audit_events_ManagedDocumentId",
                table: "managed_document_registry_audit_events",
                column: "ManagedDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_registry_audit_events_ManagedDocumentVersi~",
                table: "managed_document_registry_audit_events",
                column: "ManagedDocumentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_versions_ManagedDocumentId_VersionNumber",
                table: "managed_document_versions",
                columns: new[] { "ManagedDocumentId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_versions_SecurityState",
                table: "managed_document_versions",
                column: "SecurityState");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_versions_StorageObjectKey",
                table: "managed_document_versions",
                column: "StorageObjectKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_managed_documents_AssessmentId",
                table: "managed_documents",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_documents_CarryForwardFromDocumentId",
                table: "managed_documents",
                column: "CarryForwardFromDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_documents_CategoryId",
                table: "managed_documents",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_documents_CurrentVersionId",
                table: "managed_documents",
                column: "CurrentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_documents_IsArchived",
                table: "managed_documents",
                column: "IsArchived");

            migrationBuilder.CreateIndex(
                name: "IX_managed_documents_ManagedDocumentDefinitionVersionId",
                table: "managed_documents",
                column: "ManagedDocumentDefinitionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_documents_PinnedSourceDocumentVersionId",
                table: "managed_documents",
                column: "PinnedSourceDocumentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_documents_SourceManagedDocumentId",
                table: "managed_documents",
                column: "SourceManagedDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_documents_WorkflowState",
                table: "managed_documents",
                column: "WorkflowState");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "documentation_stack_template_items");

            migrationBuilder.DropTable(
                name: "framework_source_document_links");

            migrationBuilder.DropTable(
                name: "managed_document_mappings");

            migrationBuilder.DropTable(
                name: "managed_document_registry_audit_events");

            migrationBuilder.DropTable(
                name: "documentation_stack_template_versions");

            migrationBuilder.DropTable(
                name: "managed_document_versions");

            migrationBuilder.DropTable(
                name: "documentation_stack_templates");

            migrationBuilder.DropTable(
                name: "managed_documents");

            migrationBuilder.DropTable(
                name: "managed_document_categories");

            migrationBuilder.DropTable(
                name: "managed_document_definition_versions");

            migrationBuilder.DropTable(
                name: "managed_document_definitions");
        }
    }
}
