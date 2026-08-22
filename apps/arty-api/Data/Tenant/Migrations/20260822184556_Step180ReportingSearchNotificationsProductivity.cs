using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step180ReportingSearchNotificationsProductivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "managed_document_external_imports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceSiteId = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    SourceDriveId = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    SourceItemId = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    SourceETag = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    SourceLastModifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SourceFileName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    ImportedFileName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    SourceFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ImportedSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    StorageObjectKey = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    SecurityState = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ImportedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ImportedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_managed_document_external_imports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_managed_document_external_imports_artimation_connection_ver~",
                        columns: x => new { x.ConnectionVersionId, x.ConnectionId },
                        principalTable: "artimation_connection_versions",
                        principalColumns: new[] { "Id", "ArtimationConnectionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_managed_document_external_imports_managed_document_versions~",
                        column: x => x.ManagedDocumentVersionId,
                        principalTable: "managed_document_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_managed_document_external_imports_managed_documents_Managed~",
                        column: x => x.ManagedDocumentId,
                        principalTable: "managed_documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tenant_notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipientUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ScopeKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    KindKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SeverityKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Body = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    SourceType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceStableKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    DedupeKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    AvailableAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReadAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DismissedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    WithdrawnAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tenant_notifications_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tenant_pinned_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ScopeKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ReferenceKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    ItemType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    DisplayLabelSnapshot = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_pinned_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tenant_pinned_items_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tenant_recent_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ScopeKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ReferenceKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    ItemType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    DisplayLabelSnapshot = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    LastAccessedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AccessCount = table.Column<long>(type: "bigint", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_recent_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tenant_recent_items_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tenant_report_exports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReportKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Format = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ParametersJson = table.Column<string>(type: "jsonb", nullable: false),
                    RowCount = table.Column<int>(type: "integer", nullable: false),
                    ContentSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    FileName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    MediaType = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    GeneratedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    GeneratedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_report_exports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tenant_report_exports_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tenant_saved_views",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ScopeKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ModuleKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FilterJson = table.Column<string>(type: "jsonb", nullable: false),
                    SortJson = table.Column<string>(type: "jsonb", nullable: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_saved_views", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tenant_saved_views_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_external_imports_ConnectionVersionId_Conne~",
                table: "managed_document_external_imports",
                columns: new[] { "ConnectionVersionId", "ConnectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_external_imports_ImportedAtUtc",
                table: "managed_document_external_imports",
                column: "ImportedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_external_imports_ManagedDocumentId",
                table: "managed_document_external_imports",
                column: "ManagedDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_external_imports_ManagedDocumentVersionId",
                table: "managed_document_external_imports",
                column: "ManagedDocumentVersionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_external_imports_TargetOrganizationId_Conn~",
                table: "managed_document_external_imports",
                columns: new[] { "TargetOrganizationId", "ConnectionVersionId", "SourceDriveId", "SourceItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_external_imports_TargetOrganizationId_Mana~",
                table: "managed_document_external_imports",
                columns: new[] { "TargetOrganizationId", "ManagedDocumentId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tenant_notifications_AssessmentId",
                table: "tenant_notifications",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_notifications_RecipientUserId_ScopeKey_ReadAtUtc_Dis~",
                table: "tenant_notifications",
                columns: new[] { "RecipientUserId", "ScopeKey", "ReadAtUtc", "DismissedAtUtc", "WithdrawnAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_tenant_notifications_TargetOrganizationId_RecipientUserId_D~",
                table: "tenant_notifications",
                columns: new[] { "TargetOrganizationId", "RecipientUserId", "DedupeKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tenant_pinned_items_AssessmentId",
                table: "tenant_pinned_items",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_pinned_items_ItemType_ItemId_ItemVersionId",
                table: "tenant_pinned_items",
                columns: new[] { "ItemType", "ItemId", "ItemVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_tenant_pinned_items_TargetOrganizationId_UserId_ScopeKey_Re~",
                table: "tenant_pinned_items",
                columns: new[] { "TargetOrganizationId", "UserId", "ScopeKey", "ReferenceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tenant_recent_items_AssessmentId",
                table: "tenant_recent_items",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_recent_items_TargetOrganizationId_UserId_ScopeKey_Re~",
                table: "tenant_recent_items",
                columns: new[] { "TargetOrganizationId", "UserId", "ScopeKey", "ReferenceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tenant_recent_items_UserId_ScopeKey_LastAccessedAtUtc",
                table: "tenant_recent_items",
                columns: new[] { "UserId", "ScopeKey", "LastAccessedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_tenant_report_exports_AssessmentId",
                table: "tenant_report_exports",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_report_exports_ContentSha256",
                table: "tenant_report_exports",
                column: "ContentSha256");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_report_exports_TargetOrganizationId_GeneratedAtUtc",
                table: "tenant_report_exports",
                columns: new[] { "TargetOrganizationId", "GeneratedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_tenant_saved_views_AssessmentId",
                table: "tenant_saved_views",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_saved_views_TargetOrganizationId_UserId_ScopeKey_Mod~",
                table: "tenant_saved_views",
                columns: new[] { "TargetOrganizationId", "UserId", "ScopeKey", "ModuleKey", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tenant_saved_views_UserId_ScopeKey_IsDefault",
                table: "tenant_saved_views",
                columns: new[] { "UserId", "ScopeKey", "IsDefault" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "managed_document_external_imports");

            migrationBuilder.DropTable(
                name: "tenant_notifications");

            migrationBuilder.DropTable(
                name: "tenant_pinned_items");

            migrationBuilder.DropTable(
                name: "tenant_recent_items");

            migrationBuilder.DropTable(
                name: "tenant_report_exports");

            migrationBuilder.DropTable(
                name: "tenant_saved_views");
        }
    }
}
