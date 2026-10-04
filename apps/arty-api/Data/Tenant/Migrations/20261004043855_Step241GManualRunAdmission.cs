using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241GManualRunAdmission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_artimation_jobs_TargetOrganizationId_Id",
                table: "artimation_jobs",
                columns: new[] { "TargetOrganizationId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_artimation_jobs_TargetOrganizationId_Id_ExecutionBindingId",
                table: "artimation_jobs",
                columns: new[] { "TargetOrganizationId", "Id", "ExecutionBindingId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_artimation_execution_bindings_TargetOrganizationId_Id",
                table: "artimation_execution_bindings",
                columns: new[] { "TargetOrganizationId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_artimation_connections_TargetOrganizationId_Id",
                table: "artimation_connections",
                columns: new[] { "TargetOrganizationId", "Id" });

            migrationBuilder.CreateTable(
                name: "artimation_run_admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    RequestSchemaVersion = table.Column<int>(type: "integer", nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtimationDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtimationVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipeSourceType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RecipeOwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExecutionBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    JobId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationKind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ParentJobId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_run_admissions", x => x.Id);
                    table.CheckConstraint("CK_artimation_run_admissions_operation", "(\"OperationKind\" = 'Manual' AND \"ParentJobId\" IS NULL) OR (\"OperationKind\" IN ('Retry','Rerun') AND \"ParentJobId\" IS NOT NULL AND \"ParentJobId\" <> \"JobId\")");
                    table.CheckConstraint("CK_artimation_run_admissions_request", "\"RequestSchemaVersion\" = 1 AND \"RequestFingerprint\" ~ '^[0-9a-f]{64}$'");
                    table.ForeignKey(
                        name: "FK_artimation_run_admissions_artifact_definition_versions_Arti~",
                        columns: x => new { x.ArtifactDefinitionVersionId, x.ArtifactDefinitionId },
                        principalTable: "artifact_definition_versions",
                        principalColumns: new[] { "Id", "ArtifactDefinitionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_admissions_artimation_connection_versions_Co~",
                        columns: x => new { x.ConnectionVersionId, x.ConnectionId },
                        principalTable: "artimation_connection_versions",
                        principalColumns: new[] { "Id", "ArtimationConnectionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_admissions_artimation_connections_TargetOrga~",
                        columns: x => new { x.TargetOrganizationId, x.ConnectionId },
                        principalTable: "artimation_connections",
                        principalColumns: new[] { "TargetOrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_admissions_artimation_execution_bindings_Tar~",
                        columns: x => new { x.TargetOrganizationId, x.ExecutionBindingId },
                        principalTable: "artimation_execution_bindings",
                        principalColumns: new[] { "TargetOrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_admissions_artimation_jobs_TargetOrganizatio~",
                        columns: x => new { x.TargetOrganizationId, x.ParentJobId },
                        principalTable: "artimation_jobs",
                        principalColumns: new[] { "TargetOrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_admissions_artimation_jobs_TargetOrganizati~1",
                        columns: x => new { x.TargetOrganizationId, x.JobId, x.ExecutionBindingId },
                        principalTable: "artimation_jobs",
                        principalColumns: new[] { "TargetOrganizationId", "Id", "ExecutionBindingId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_admissions_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_admissions_ArtifactDefinitionVersionId_Artif~",
                table: "artimation_run_admissions",
                columns: new[] { "ArtifactDefinitionVersionId", "ArtifactDefinitionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_admissions_AssessmentId",
                table: "artimation_run_admissions",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_admissions_ConnectionVersionId_ConnectionId",
                table: "artimation_run_admissions",
                columns: new[] { "ConnectionVersionId", "ConnectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_admissions_ExecutionBindingId",
                table: "artimation_run_admissions",
                column: "ExecutionBindingId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_admissions_JobId",
                table: "artimation_run_admissions",
                column: "JobId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_admissions_TargetOrganizationId_ConnectionId",
                table: "artimation_run_admissions",
                columns: new[] { "TargetOrganizationId", "ConnectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_admissions_TargetOrganizationId_ExecutionBin~",
                table: "artimation_run_admissions",
                columns: new[] { "TargetOrganizationId", "ExecutionBindingId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_admissions_TargetOrganizationId_IdempotencyK~",
                table: "artimation_run_admissions",
                columns: new[] { "TargetOrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_admissions_TargetOrganizationId_JobId_Execut~",
                table: "artimation_run_admissions",
                columns: new[] { "TargetOrganizationId", "JobId", "ExecutionBindingId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_admissions_TargetOrganizationId_ParentJobId",
                table: "artimation_run_admissions",
                columns: new[] { "TargetOrganizationId", "ParentJobId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artimation_run_admissions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_artimation_jobs_TargetOrganizationId_Id",
                table: "artimation_jobs");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_artimation_jobs_TargetOrganizationId_Id_ExecutionBindingId",
                table: "artimation_jobs");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_artimation_execution_bindings_TargetOrganizationId_Id",
                table: "artimation_execution_bindings");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_artimation_connections_TargetOrganizationId_Id",
                table: "artimation_connections");
        }
    }
}
