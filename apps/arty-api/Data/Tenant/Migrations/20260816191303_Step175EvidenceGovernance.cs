using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step175EvidenceGovernance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artifact_evidence_governance_audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    DetailsJson = table.Column<string>(type: "text", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_evidence_governance_audit_events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_governance_audit_events_artifact_versions~",
                        column: x => x.ArtifactVersionId,
                        principalTable: "artifact_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_governance_audit_events_artifacts_Artifac~",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_governance_audit_events_assessments_Asses~",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_evidence_governance_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequireArtifactQaApproval = table.Column<bool>(type: "boolean", nullable: false),
                    DefaultRetentionDays = table.Column<int>(type: "integer", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_evidence_governance_settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "artifact_evidence_retention_policies",
                columns: table => new
                {
                    ArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    RetainUntilUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LegalHold = table.Column<bool>(type: "boolean", nullable: false),
                    LegalHoldReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    LegalHoldByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    LegalHoldAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_evidence_retention_policies", x => x.ArtifactVersionId);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_retention_policies_artifact_versions_Arti~",
                        column: x => x.ArtifactVersionId,
                        principalTable: "artifact_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_retention_policies_artifacts_ArtifactId",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_retention_policies_assessments_Assessment~",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_evidence_reuse_lineage",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceAssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetAssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetAssessmentArtifactRequirementId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceStorageObjectKeySnapshot = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    SourceSha256Snapshot = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SourceFileSizeBytesSnapshot = table.Column<long>(type: "bigint", nullable: false),
                    SourceFileNameSnapshot = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    SourceContentTypeSnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_evidence_reuse_lineage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_reuse_lineage_artifact_versions_SourceArt~",
                        column: x => x.SourceArtifactVersionId,
                        principalTable: "artifact_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_reuse_lineage_artifact_versions_TargetArt~",
                        column: x => x.TargetArtifactVersionId,
                        principalTable: "artifact_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_reuse_lineage_artifacts_SourceArtifactId",
                        column: x => x.SourceArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_reuse_lineage_artifacts_TargetArtifactId",
                        column: x => x.TargetArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_reuse_lineage_assessment_artifact_require~",
                        column: x => x.TargetAssessmentArtifactRequirementId,
                        principalTable: "assessment_artifact_requirements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_reuse_lineage_assessments_SourceAssessmen~",
                        column: x => x.SourceAssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_reuse_lineage_assessments_TargetAssessmen~",
                        column: x => x.TargetAssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_governance_audit_events_ArtifactId",
                table: "artifact_evidence_governance_audit_events",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_governance_audit_events_ArtifactVersionId",
                table: "artifact_evidence_governance_audit_events",
                column: "ArtifactVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_governance_audit_events_AssessmentId",
                table: "artifact_evidence_governance_audit_events",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_governance_audit_events_TargetOrganizatio~",
                table: "artifact_evidence_governance_audit_events",
                columns: new[] { "TargetOrganizationId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_governance_settings_UpdatedAtUtc",
                table: "artifact_evidence_governance_settings",
                column: "UpdatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_retention_policies_ArtifactId",
                table: "artifact_evidence_retention_policies",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_retention_policies_AssessmentId_ArtifactId",
                table: "artifact_evidence_retention_policies",
                columns: new[] { "AssessmentId", "ArtifactId" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_retention_policies_LegalHold",
                table: "artifact_evidence_retention_policies",
                column: "LegalHold");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_retention_policies_RetainUntilUtc",
                table: "artifact_evidence_retention_policies",
                column: "RetainUntilUtc");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_reuse_lineage_SourceArtifactId",
                table: "artifact_evidence_reuse_lineage",
                column: "SourceArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_reuse_lineage_SourceArtifactVersionId",
                table: "artifact_evidence_reuse_lineage",
                column: "SourceArtifactVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_reuse_lineage_SourceArtifactVersionId_Tar~",
                table: "artifact_evidence_reuse_lineage",
                columns: new[] { "SourceArtifactVersionId", "TargetAssessmentArtifactRequirementId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_reuse_lineage_SourceAssessmentId",
                table: "artifact_evidence_reuse_lineage",
                column: "SourceAssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_reuse_lineage_TargetArtifactId",
                table: "artifact_evidence_reuse_lineage",
                column: "TargetArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_reuse_lineage_TargetArtifactVersionId",
                table: "artifact_evidence_reuse_lineage",
                column: "TargetArtifactVersionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_reuse_lineage_TargetAssessmentArtifactReq~",
                table: "artifact_evidence_reuse_lineage",
                column: "TargetAssessmentArtifactRequirementId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_reuse_lineage_TargetAssessmentId",
                table: "artifact_evidence_reuse_lineage",
                column: "TargetAssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_reuse_lineage_TargetOrganizationId_Target~",
                table: "artifact_evidence_reuse_lineage",
                columns: new[] { "TargetOrganizationId", "TargetAssessmentId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artifact_evidence_governance_audit_events");

            migrationBuilder.DropTable(
                name: "artifact_evidence_governance_settings");

            migrationBuilder.DropTable(
                name: "artifact_evidence_retention_policies");

            migrationBuilder.DropTable(
                name: "artifact_evidence_reuse_lineage");
        }
    }
}
