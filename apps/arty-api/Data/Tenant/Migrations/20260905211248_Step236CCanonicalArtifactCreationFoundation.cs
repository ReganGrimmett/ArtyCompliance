using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step236CCanonicalArtifactCreationFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "organization_artifact_configurations",
                columns: table => new
                {
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExpectedFileNamePattern = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ExpectedFileExtensionsJson = table.Column<string>(type: "jsonb", nullable: false, defaultValue: "[]"),
                    CollectionInstructions = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: true),
                    ReviewerGuidance = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: true),
                    ArtimationDefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtimationVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    IntegrationConnectionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ScheduleExpression = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    AutomationConfigurationJson = table.Column<string>(type: "jsonb", nullable: false, defaultValue: "{}"),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_artifact_configurations", x => x.ArtifactId);
                    table.ForeignKey(
                        name: "FK_organization_artifact_configurations_artifacts_ArtifactId",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_artifact_configurations_artimation_definitions~",
                        column: x => x.ArtimationDefinitionId,
                        principalTable: "artimation_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_artifact_configurations_artimation_versions_Ar~",
                        column: x => x.ArtimationVersionId,
                        principalTable: "artimation_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_artifact_objective_mappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkId = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    LogicalNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveCodeSnapshot = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ObjectiveTitleSnapshot = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ControlCodeSnapshot = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    ControlTitleSnapshot = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DomainTitleSnapshot = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    MappingRationale = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_artifact_objective_mappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_artifact_objective_mappings_artifacts_Artifact~",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_artifact_objective_mappings_framework_nodes_Fr~",
                        column: x => x.FrameworkNodeId,
                        principalTable: "framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_artifact_objective_mappings_framework_versions~",
                        column: x => x.FrameworkVersionId,
                        principalTable: "framework_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_artifact_objective_mappings_frameworks_Framewo~",
                        column: x => x.FrameworkId,
                        principalTable: "frameworks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_configurations_ArtimationDefinitionId",
                table: "organization_artifact_configurations",
                column: "ArtimationDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_configurations_ArtimationVersionId",
                table: "organization_artifact_configurations",
                column: "ArtimationVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_configurations_IntegrationConnectionId",
                table: "organization_artifact_configurations",
                column: "IntegrationConnectionId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_configurations_TargetOrganizationId",
                table: "organization_artifact_configurations",
                column: "TargetOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_objective_mappings_ArtifactId",
                table: "organization_artifact_objective_mappings",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_objective_mappings_ArtifactId_Framewo~",
                table: "organization_artifact_objective_mappings",
                columns: new[] { "ArtifactId", "FrameworkVersionId", "LogicalNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_objective_mappings_FrameworkId",
                table: "organization_artifact_objective_mappings",
                column: "FrameworkId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_objective_mappings_FrameworkNodeId",
                table: "organization_artifact_objective_mappings",
                column: "FrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_objective_mappings_FrameworkVersionId",
                table: "organization_artifact_objective_mappings",
                column: "FrameworkVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_objective_mappings_LogicalNodeId",
                table: "organization_artifact_objective_mappings",
                column: "LogicalNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_objective_mappings_TargetOrganization~",
                table: "organization_artifact_objective_mappings",
                column: "TargetOrganizationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "organization_artifact_configurations");

            migrationBuilder.DropTable(
                name: "organization_artifact_objective_mappings");
        }
    }
}
