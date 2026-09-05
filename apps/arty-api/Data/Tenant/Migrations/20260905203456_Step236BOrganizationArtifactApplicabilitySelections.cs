using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step236BOrganizationArtifactApplicabilitySelections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "organization_artifact_applicability_selections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactApplicabilityDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactApplicabilityValueId = table.Column<Guid>(type: "uuid", nullable: false),
                    DefinitionStableKeySnapshot = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    DefinitionNameSnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SelectionModeSnapshot = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ValueStableKeySnapshot = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ValueNameSnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    AddedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AddedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_artifact_applicability_selections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_artifact_applicability_selections_artifact_app~",
                        column: x => x.ArtifactApplicabilityDefinitionId,
                        principalTable: "artifact_applicability_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_artifact_applicability_selections_artifact_ap~1",
                        column: x => x.ArtifactApplicabilityValueId,
                        principalTable: "artifact_applicability_values",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_artifact_applicability_selections_artifacts_Ar~",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_applicability_selections_ArtifactApp~1",
                table: "organization_artifact_applicability_selections",
                column: "ArtifactApplicabilityValueId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_applicability_selections_ArtifactAppl~",
                table: "organization_artifact_applicability_selections",
                column: "ArtifactApplicabilityDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_applicability_selections_ArtifactId_A~",
                table: "organization_artifact_applicability_selections",
                columns: new[] { "ArtifactId", "ArtifactApplicabilityDefinitionId", "ArtifactApplicabilityValueId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_applicability_selections_TargetOrgan~1",
                table: "organization_artifact_applicability_selections",
                columns: new[] { "TargetOrganizationId", "DefinitionStableKeySnapshot", "ValueStableKeySnapshot", "ArtifactId" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_applicability_selections_TargetOrgani~",
                table: "organization_artifact_applicability_selections",
                columns: new[] { "TargetOrganizationId", "ArtifactApplicabilityDefinitionId", "ArtifactApplicabilityValueId", "ArtifactId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "organization_artifact_applicability_selections");
        }
    }
}
