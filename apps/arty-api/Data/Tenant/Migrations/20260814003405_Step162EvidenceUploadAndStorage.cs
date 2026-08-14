using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step162EvidenceUploadAndStorage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StorageState",
                table: "artifact_versions",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Released");

            migrationBuilder.CreateTable(
                name: "artifact_upload_sessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    NormalizedExtension = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ExpectedBytes = table.Column<long>(type: "bigint", nullable: false),
                    ExpectedSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PartSizeBytes = table.Column<int>(type: "integer", nullable: false),
                    PartCount = table.Column<int>(type: "integer", nullable: false),
                    StorageObjectKey = table.Column<string>(type: "character varying(900)", maxLength: 900, nullable: false),
                    ProviderSessionId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AbortedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_upload_sessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_upload_sessions_artifact_versions_ArtifactVersionId",
                        column: x => x.ArtifactVersionId,
                        principalTable: "artifact_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_upload_sessions_artifacts_ArtifactId",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_upload_sessions_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_upload_parts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactUploadSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    PartNumber = table.Column<int>(type: "integer", nullable: false),
                    ExpectedBytes = table.Column<long>(type: "bigint", nullable: false),
                    ReportedBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ProviderETag = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_upload_parts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_upload_parts_artifact_upload_sessions_ArtifactUplo~",
                        column: x => x.ArtifactUploadSessionId,
                        principalTable: "artifact_upload_sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_versions_StorageState",
                table: "artifact_versions",
                column: "StorageState");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_upload_parts_ArtifactUploadSessionId_PartNumber",
                table: "artifact_upload_parts",
                columns: new[] { "ArtifactUploadSessionId", "PartNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_upload_sessions_ArtifactId",
                table: "artifact_upload_sessions",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_upload_sessions_ArtifactVersionId",
                table: "artifact_upload_sessions",
                column: "ArtifactVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_upload_sessions_AssessmentId_ArtifactId_CreatedAtU~",
                table: "artifact_upload_sessions",
                columns: new[] { "AssessmentId", "ArtifactId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_upload_sessions_OrganizationId_BatchId_Status",
                table: "artifact_upload_sessions",
                columns: new[] { "OrganizationId", "BatchId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_upload_sessions_OrganizationId_Status_ExpiresAtUtc",
                table: "artifact_upload_sessions",
                columns: new[] { "OrganizationId", "Status", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_upload_sessions_StorageObjectKey",
                table: "artifact_upload_sessions",
                column: "StorageObjectKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artifact_upload_parts");

            migrationBuilder.DropTable(
                name: "artifact_upload_sessions");

            migrationBuilder.DropIndex(
                name: "IX_artifact_versions_StorageState",
                table: "artifact_versions");

            migrationBuilder.DropColumn(
                name: "StorageState",
                table: "artifact_versions");
        }
    }
}
