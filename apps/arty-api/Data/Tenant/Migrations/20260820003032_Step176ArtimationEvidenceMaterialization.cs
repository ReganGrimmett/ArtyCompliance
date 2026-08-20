using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step176ArtimationEvidenceMaterialization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artimation_evidence_materializations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JobId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutionBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CorrelationId = table.Column<Guid>(type: "uuid", nullable: false),
                    JobIdempotencyKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    AttemptNumber = table.Column<int>(type: "integer", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentArtifactRequirementId = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkId = table.Column<Guid>(type: "uuid", nullable: true),
                    FrameworkVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ArtifactMappingFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ArtimationDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtimationVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipeFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RecipeSourceType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RecipeOwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    DestinationProfileFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    CloudEnvironment = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RunnerType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RunnerInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    RunnerApplicationVersion = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    RunnerBuildSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    CollectionVersionNumber = table.Column<int>(type: "integer", nullable: false),
                    OutputManifestFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    State = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OutputCount = table.Column<int>(type: "integer", nullable: false),
                    CompletedOutputCount = table.Column<int>(type: "integer", nullable: false),
                    AuthorizedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    QueuedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExecutionStartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExecutionCompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_evidence_materializations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_evidence_materializations_artimation_execution_b~",
                        column: x => x.ExecutionBindingId,
                        principalTable: "artimation_execution_bindings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_evidence_materializations_artimation_job_attempt~",
                        column: x => x.AttemptId,
                        principalTable: "artimation_job_attempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_evidence_materializations_artimation_jobs_JobId",
                        column: x => x.JobId,
                        principalTable: "artimation_jobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_evidence_materializations_assessment_artifact_re~",
                        column: x => x.AssessmentArtifactRequirementId,
                        principalTable: "assessment_artifact_requirements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_evidence_mapping_snapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MaterializationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceRequirementControlBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkVersionIdSnapshot = table.Column<Guid>(type: "uuid", nullable: false),
                    LogicalNodeIdSnapshot = table.Column<Guid>(type: "uuid", nullable: false),
                    NodeKeySnapshot = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CodeSnapshot = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    TitleSnapshot = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_evidence_mapping_snapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_evidence_mapping_snapshots_artimation_evidence_m~",
                        column: x => x.MaterializationId,
                        principalTable: "artimation_evidence_materializations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_evidence_mapping_snapshots_assessment_artifact_r~",
                        column: x => x.SourceRequirementControlBindingId,
                        principalTable: "assessment_artifact_requirement_control_bindings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_evidence_outputs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MaterializationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OutputKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    UploadSessionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ExpectedBytes = table.Column<long>(type: "bigint", nullable: false),
                    ExpectedSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SourceMetadataJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_evidence_outputs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_evidence_outputs_artifact_upload_sessions_Upload~",
                        column: x => x.UploadSessionId,
                        principalTable: "artifact_upload_sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_evidence_outputs_artifact_versions_ArtifactVersi~",
                        column: x => x.ArtifactVersionId,
                        principalTable: "artifact_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_evidence_outputs_artifacts_ArtifactId",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_evidence_outputs_artimation_evidence_materializa~",
                        column: x => x.MaterializationId,
                        principalTable: "artimation_evidence_materializations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_mapping_snapshots_MaterializationId_Ass~",
                table: "artimation_evidence_mapping_snapshots",
                columns: new[] { "MaterializationId", "AssessmentFrameworkNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_mapping_snapshots_SourceRequirementCont~",
                table: "artimation_evidence_mapping_snapshots",
                column: "SourceRequirementControlBindingId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_materializations_AssessmentArtifactRequ~",
                table: "artimation_evidence_materializations",
                columns: new[] { "AssessmentArtifactRequirementId", "CollectionVersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_materializations_AttemptId",
                table: "artimation_evidence_materializations",
                column: "AttemptId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_materializations_ExecutionBindingId",
                table: "artimation_evidence_materializations",
                column: "ExecutionBindingId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_materializations_ExecutionId",
                table: "artimation_evidence_materializations",
                column: "ExecutionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_materializations_JobId",
                table: "artimation_evidence_materializations",
                column: "JobId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_materializations_State_CreatedAtUtc",
                table: "artimation_evidence_materializations",
                columns: new[] { "State", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_materializations_TargetOrganizationId_A~",
                table: "artimation_evidence_materializations",
                columns: new[] { "TargetOrganizationId", "AssessmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_outputs_ArtifactId",
                table: "artimation_evidence_outputs",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_outputs_ArtifactVersionId",
                table: "artimation_evidence_outputs",
                column: "ArtifactVersionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_outputs_MaterializationId_FileName",
                table: "artimation_evidence_outputs",
                columns: new[] { "MaterializationId", "FileName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_outputs_MaterializationId_OutputKey",
                table: "artimation_evidence_outputs",
                columns: new[] { "MaterializationId", "OutputKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_outputs_UploadSessionId",
                table: "artimation_evidence_outputs",
                column: "UploadSessionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artimation_evidence_mapping_snapshots");

            migrationBuilder.DropTable(
                name: "artimation_evidence_outputs");

            migrationBuilder.DropTable(
                name: "artimation_evidence_materializations");
        }
    }
}
