using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step161ArtifactLifecycleAndVersioning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ArchiveReason",
                table: "artifacts",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ArchivedFromStatus",
                table: "artifacts",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ConcurrencyToken",
                table: "artifacts",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.AddColumn<Guid>(
                name: "CurrentFinalizedVersionId",
                table: "artifacts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RestoredAtUtc",
                table: "artifacts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EvidenceObservedAtUtc",
                table: "artifact_versions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiresAtUtc",
                table: "artifact_versions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FinalizedAtUtc",
                table: "artifact_versions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FinalizedByUserId",
                table: "artifact_versions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FreshUntilUtc",
                table: "artifact_versions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LifecycleState",
                table: "artifact_versions",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ReplacementReason",
                table: "artifact_versions",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReplacesVersionId",
                table: "artifact_versions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "artifact_lifecycle_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    EventType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    PreviousState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    NewState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    MetadataJson = table.Column<string>(type: "jsonb", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_lifecycle_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "assessment_artifact_version_bindings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentArtifactRequirementId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    BindingType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    BoundByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    BoundAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_artifact_version_bindings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_version_bindings_artifact_versions_Arti~",
                        column: x => x.ArtifactVersionId,
                        principalTable: "artifact_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_version_bindings_artifacts_ArtifactId",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_version_bindings_assessment_artifact_re~",
                        column: x => x.AssessmentArtifactRequirementId,
                        principalTable: "assessment_artifact_requirements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_version_bindings_assessments_Assessment~",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artifacts_CurrentFinalizedVersionId",
                table: "artifacts",
                column: "CurrentFinalizedVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifacts_Status",
                table: "artifacts",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_versions_ExpiresAtUtc",
                table: "artifact_versions",
                column: "ExpiresAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_versions_FinalizedAtUtc",
                table: "artifact_versions",
                column: "FinalizedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_versions_LifecycleState",
                table: "artifact_versions",
                column: "LifecycleState");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_versions_ReplacesVersionId",
                table: "artifact_versions",
                column: "ReplacesVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_lifecycle_events_ArtifactId",
                table: "artifact_lifecycle_events",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_lifecycle_events_ArtifactId_OccurredAtUtc",
                table: "artifact_lifecycle_events",
                columns: new[] { "ArtifactId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_lifecycle_events_ArtifactVersionId",
                table: "artifact_lifecycle_events",
                column: "ArtifactVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_lifecycle_events_AssessmentId",
                table: "artifact_lifecycle_events",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_lifecycle_events_OccurredAtUtc",
                table: "artifact_lifecycle_events",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_version_bindings_ArtifactId",
                table: "assessment_artifact_version_bindings",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_version_bindings_ArtifactVersionId",
                table: "assessment_artifact_version_bindings",
                column: "ArtifactVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_version_bindings_AssessmentArtifactRequ~",
                table: "assessment_artifact_version_bindings",
                column: "AssessmentArtifactRequirementId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_version_bindings_AssessmentId",
                table: "assessment_artifact_version_bindings",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_version_bindings_AssessmentId_ArtifactI~",
                table: "assessment_artifact_version_bindings",
                columns: new[] { "AssessmentId", "ArtifactId", "ArtifactVersionId", "BindingType", "AssessmentArtifactRequirementId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artifact_lifecycle_events");

            migrationBuilder.DropTable(
                name: "assessment_artifact_version_bindings");

            migrationBuilder.DropIndex(
                name: "IX_artifacts_CurrentFinalizedVersionId",
                table: "artifacts");

            migrationBuilder.DropIndex(
                name: "IX_artifacts_Status",
                table: "artifacts");

            migrationBuilder.DropIndex(
                name: "IX_artifact_versions_ExpiresAtUtc",
                table: "artifact_versions");

            migrationBuilder.DropIndex(
                name: "IX_artifact_versions_FinalizedAtUtc",
                table: "artifact_versions");

            migrationBuilder.DropIndex(
                name: "IX_artifact_versions_LifecycleState",
                table: "artifact_versions");

            migrationBuilder.DropIndex(
                name: "IX_artifact_versions_ReplacesVersionId",
                table: "artifact_versions");

            migrationBuilder.DropColumn(
                name: "ArchiveReason",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "ArchivedFromStatus",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "ConcurrencyToken",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "CurrentFinalizedVersionId",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "RestoredAtUtc",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "EvidenceObservedAtUtc",
                table: "artifact_versions");

            migrationBuilder.DropColumn(
                name: "ExpiresAtUtc",
                table: "artifact_versions");

            migrationBuilder.DropColumn(
                name: "FinalizedAtUtc",
                table: "artifact_versions");

            migrationBuilder.DropColumn(
                name: "FinalizedByUserId",
                table: "artifact_versions");

            migrationBuilder.DropColumn(
                name: "FreshUntilUtc",
                table: "artifact_versions");

            migrationBuilder.DropColumn(
                name: "LifecycleState",
                table: "artifact_versions");

            migrationBuilder.DropColumn(
                name: "ReplacementReason",
                table: "artifact_versions");

            migrationBuilder.DropColumn(
                name: "ReplacesVersionId",
                table: "artifact_versions");
        }
    }
}
