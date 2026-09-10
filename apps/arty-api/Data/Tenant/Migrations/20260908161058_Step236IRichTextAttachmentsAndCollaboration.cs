using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step236IRichTextAttachmentsAndCollaboration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "governed_rich_text_comment_threads",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResourceType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ResourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    FieldKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    AnchorTextSnapshot = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResolvedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResolvedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_governed_rich_text_comment_threads", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "organization_artifact_rich_text_attachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    SecurityState = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    NormalizedExtension = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ExpectedBytes = table.Column<long>(type: "bigint", nullable: false),
                    ExpectedSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PartSizeBytes = table.Column<int>(type: "integer", nullable: false),
                    PartCount = table.Column<int>(type: "integer", nullable: false),
                    StorageObjectKey = table.Column<string>(type: "character varying(900)", maxLength: 900, nullable: false),
                    ObjectVersion = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ProviderSessionId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    SignatureVerified = table.Column<bool>(type: "boolean", nullable: false),
                    SignatureVerifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MalwareScanId = table.Column<Guid>(type: "uuid", nullable: true),
                    ScanAttemptNumber = table.Column<int>(type: "integer", nullable: false),
                    ScanStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    ProviderScanId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    EngineName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    EngineVersion = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    SignatureVersion = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    DetectionName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ScanErrorCode = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    ScanErrorMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    VerifiedStorageObjectKey = table.Column<string>(type: "character varying(900)", maxLength: 900, nullable: true),
                    VerifiedBytes = table.Column<long>(type: "bigint", nullable: true),
                    VerifiedSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReleasedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RejectedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AbortedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_artifact_rich_text_attachments", x => x.Id);
                    table.CheckConstraint("CK_org_artifact_rich_text_attachment_bytes", "\"ExpectedBytes\" > 0");
                    table.CheckConstraint("CK_org_artifact_rich_text_attachment_parts", "\"PartSizeBytes\" > 0 AND \"PartCount\" > 0");
                    table.ForeignKey(
                        name: "FK_organization_artifact_rich_text_attachments_artifacts_Artif~",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "governed_rich_text_comment_audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ThreadId = table.Column<Guid>(type: "uuid", nullable: false),
                    CommentId = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResourceType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ResourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    FieldKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EventType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    MetadataJson = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_governed_rich_text_comment_audit_events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_governed_rich_text_comment_audit_events_governed_rich_text_~",
                        column: x => x.ThreadId,
                        principalTable: "governed_rich_text_comment_threads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "governed_rich_text_comments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ThreadId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Body = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_governed_rich_text_comments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_governed_rich_text_comments_governed_rich_text_comment_thre~",
                        column: x => x.ThreadId,
                        principalTable: "governed_rich_text_comment_threads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_artifact_rich_text_attachment_parts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationArtifactRichTextAttachmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    PartNumber = table.Column<int>(type: "integer", nullable: false),
                    ExpectedBytes = table.Column<long>(type: "bigint", nullable: false),
                    ReportedBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ProviderETag = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_artifact_rich_text_attachment_parts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_artifact_rich_text_attachment_parts_organizati~",
                        column: x => x.OrganizationArtifactRichTextAttachmentId,
                        principalTable: "organization_artifact_rich_text_attachments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_comment_audit_events_AccessGrantId",
                table: "governed_rich_text_comment_audit_events",
                column: "AccessGrantId");

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_comment_audit_events_OrganizationId_Reso~",
                table: "governed_rich_text_comment_audit_events",
                columns: new[] { "OrganizationId", "ResourceType", "ResourceId", "AssessmentId", "FieldKey", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_comment_audit_events_ThreadId_OccurredAt~",
                table: "governed_rich_text_comment_audit_events",
                columns: new[] { "ThreadId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_comment_threads_AccessGrantId",
                table: "governed_rich_text_comment_threads",
                column: "AccessGrantId");

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_comment_threads_OrganizationId_ResourceT~",
                table: "governed_rich_text_comment_threads",
                columns: new[] { "OrganizationId", "ResourceType", "ResourceId", "AssessmentId", "FieldKey", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_comment_threads_OrganizationId_Status_Cr~",
                table: "governed_rich_text_comment_threads",
                columns: new[] { "OrganizationId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_comments_AccessGrantId",
                table: "governed_rich_text_comments",
                column: "AccessGrantId");

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_comments_OrganizationId_ThreadId_Created~",
                table: "governed_rich_text_comments",
                columns: new[] { "OrganizationId", "ThreadId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_comments_ThreadId",
                table: "governed_rich_text_comments",
                column: "ThreadId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_rich_text_attachment_parts_Organizati~",
                table: "organization_artifact_rich_text_attachment_parts",
                columns: new[] { "OrganizationArtifactRichTextAttachmentId", "PartNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_rich_text_attachments_ArtifactId",
                table: "organization_artifact_rich_text_attachments",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_rich_text_attachments_OrganizationId_~",
                table: "organization_artifact_rich_text_attachments",
                columns: new[] { "OrganizationId", "ArtifactId", "OperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_rich_text_attachments_OrganizationId~1",
                table: "organization_artifact_rich_text_attachments",
                columns: new[] { "OrganizationId", "ArtifactId", "SecurityState" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_rich_text_attachments_OrganizationId~2",
                table: "organization_artifact_rich_text_attachments",
                columns: new[] { "OrganizationId", "Status", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_rich_text_attachments_StorageObjectKey",
                table: "organization_artifact_rich_text_attachments",
                column: "StorageObjectKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "governed_rich_text_comment_audit_events");

            migrationBuilder.DropTable(
                name: "governed_rich_text_comments");

            migrationBuilder.DropTable(
                name: "organization_artifact_rich_text_attachment_parts");

            migrationBuilder.DropTable(
                name: "governed_rich_text_comment_threads");

            migrationBuilder.DropTable(
                name: "organization_artifact_rich_text_attachments");
        }
    }
}
