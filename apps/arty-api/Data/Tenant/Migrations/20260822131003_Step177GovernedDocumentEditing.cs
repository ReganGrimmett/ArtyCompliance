using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step177GovernedDocumentEditing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CurrentContentRevisionId",
                table: "managed_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FinalizedContentRevisionId",
                table: "managed_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FinalizedDocumentVersionId",
                table: "managed_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NextContentRevisionNumber",
                table: "managed_documents",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewContentRevisionId",
                table: "managed_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewDocumentVersionId",
                table: "managed_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "assessment_document_captures",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Purpose = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CaptureNumber = table.Column<int>(type: "integer", nullable: false),
                    AssessmentVersionNumber = table.Column<int>(type: "integer", nullable: false),
                    SourceAssessmentConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    ResultingAssessmentConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemCount = table.Column<int>(type: "integer", nullable: false),
                    SnapshotSha256Hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_document_captures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_document_captures_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "managed_document_edit_leases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    LeaseToken = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    HolderUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AcquiredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastHeartbeatAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReleasedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReleaseReason = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_managed_document_edit_leases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_managed_document_edit_leases_managed_documents_ManagedDocum~",
                        column: x => x.ManagedDocumentId,
                        principalTable: "managed_documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "managed_document_content_revisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    RevisionNumber = table.Column<int>(type: "integer", nullable: false),
                    ParentRevisionId = table.Column<Guid>(type: "uuid", nullable: true),
                    EditLeaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientSaveId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentFormat = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ContentSchemaVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ContentJson = table.Column<string>(type: "text", nullable: false),
                    ContentLengthBytes = table.Column<long>(type: "bigint", nullable: false),
                    ContentSha256Hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ChangeSummary = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ResultingDocumentConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_managed_document_content_revisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_managed_document_content_revisions_managed_document_content~",
                        column: x => x.ParentRevisionId,
                        principalTable: "managed_document_content_revisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_managed_document_content_revisions_managed_document_edit_le~",
                        column: x => x.EditLeaseId,
                        principalTable: "managed_document_edit_leases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_managed_document_content_revisions_managed_documents_Manage~",
                        column: x => x.ManagedDocumentId,
                        principalTable: "managed_documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_document_capture_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentDocumentCaptureId = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    BindingMode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceManagedDocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    PinnedSourceDocumentVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CarryForwardFromDocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    WorkflowState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsFinalized = table.Column<bool>(type: "boolean", nullable: false),
                    DocumentConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ManagedDocumentVersionNumber = table.Column<int>(type: "integer", nullable: true),
                    FileName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ContentType = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    FileSha256Hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    ManagedDocumentContentRevisionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ContentRevisionNumber = table.Column<int>(type: "integer", nullable: true),
                    ContentSchemaVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ContentLengthBytes = table.Column<long>(type: "bigint", nullable: true),
                    ContentSha256Hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_document_capture_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_document_capture_items_assessment_document_captu~",
                        column: x => x.AssessmentDocumentCaptureId,
                        principalTable: "assessment_document_captures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_document_capture_items_managed_document_content_~",
                        column: x => x.ManagedDocumentContentRevisionId,
                        principalTable: "managed_document_content_revisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_document_capture_items_managed_document_versions~",
                        column: x => x.ManagedDocumentVersionId,
                        principalTable: "managed_document_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_document_capture_items_managed_documents_Managed~",
                        column: x => x.ManagedDocumentId,
                        principalTable: "managed_documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_managed_documents_CurrentContentRevisionId",
                table: "managed_documents",
                column: "CurrentContentRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_documents_FinalizedContentRevisionId",
                table: "managed_documents",
                column: "FinalizedContentRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_documents_FinalizedDocumentVersionId",
                table: "managed_documents",
                column: "FinalizedDocumentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_documents_ReviewContentRevisionId",
                table: "managed_documents",
                column: "ReviewContentRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_documents_ReviewDocumentVersionId",
                table: "managed_documents",
                column: "ReviewDocumentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_document_capture_items_AssessmentDocumentCapture~",
                table: "assessment_document_capture_items",
                columns: new[] { "AssessmentDocumentCaptureId", "ManagedDocumentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_document_capture_items_ManagedDocumentContentRev~",
                table: "assessment_document_capture_items",
                column: "ManagedDocumentContentRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_document_capture_items_ManagedDocumentId",
                table: "assessment_document_capture_items",
                column: "ManagedDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_document_capture_items_ManagedDocumentVersionId",
                table: "assessment_document_capture_items",
                column: "ManagedDocumentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_document_captures_AssessmentId_Purpose_CaptureNu~",
                table: "assessment_document_captures",
                columns: new[] { "AssessmentId", "Purpose", "CaptureNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_document_captures_CreatedAtUtc",
                table: "assessment_document_captures",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_document_captures_SnapshotSha256Hash",
                table: "assessment_document_captures",
                column: "SnapshotSha256Hash");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_content_revisions_CreatedAtUtc",
                table: "managed_document_content_revisions",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_content_revisions_EditLeaseId",
                table: "managed_document_content_revisions",
                column: "EditLeaseId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_content_revisions_ManagedDocumentId_Client~",
                table: "managed_document_content_revisions",
                columns: new[] { "ManagedDocumentId", "ClientSaveId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_content_revisions_ManagedDocumentId_Revisi~",
                table: "managed_document_content_revisions",
                columns: new[] { "ManagedDocumentId", "RevisionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_content_revisions_ParentRevisionId",
                table: "managed_document_content_revisions",
                column: "ParentRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_edit_leases_LeaseToken",
                table: "managed_document_edit_leases",
                column: "LeaseToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_managed_document_edit_leases_ManagedDocumentId_ReleasedAtUt~",
                table: "managed_document_edit_leases",
                columns: new[] { "ManagedDocumentId", "ReleasedAtUtc", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_managed_document_active_edit_lease",
                table: "managed_document_edit_leases",
                column: "ManagedDocumentId",
                unique: true,
                filter: "\"ReleasedAtUtc\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_document_capture_items");

            migrationBuilder.DropTable(
                name: "assessment_document_captures");

            migrationBuilder.DropTable(
                name: "managed_document_content_revisions");

            migrationBuilder.DropTable(
                name: "managed_document_edit_leases");

            migrationBuilder.DropIndex(
                name: "IX_managed_documents_CurrentContentRevisionId",
                table: "managed_documents");

            migrationBuilder.DropIndex(
                name: "IX_managed_documents_FinalizedContentRevisionId",
                table: "managed_documents");

            migrationBuilder.DropIndex(
                name: "IX_managed_documents_FinalizedDocumentVersionId",
                table: "managed_documents");

            migrationBuilder.DropIndex(
                name: "IX_managed_documents_ReviewContentRevisionId",
                table: "managed_documents");

            migrationBuilder.DropIndex(
                name: "IX_managed_documents_ReviewDocumentVersionId",
                table: "managed_documents");

            migrationBuilder.DropColumn(
                name: "CurrentContentRevisionId",
                table: "managed_documents");

            migrationBuilder.DropColumn(
                name: "FinalizedContentRevisionId",
                table: "managed_documents");

            migrationBuilder.DropColumn(
                name: "FinalizedDocumentVersionId",
                table: "managed_documents");

            migrationBuilder.DropColumn(
                name: "NextContentRevisionNumber",
                table: "managed_documents");

            migrationBuilder.DropColumn(
                name: "ReviewContentRevisionId",
                table: "managed_documents");

            migrationBuilder.DropColumn(
                name: "ReviewDocumentVersionId",
                table: "managed_documents");
        }
    }
}
