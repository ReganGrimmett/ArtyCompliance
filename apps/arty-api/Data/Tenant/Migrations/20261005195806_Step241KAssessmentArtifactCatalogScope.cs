using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241KAssessmentArtifactCatalogScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "assessment_artifact_scope_selections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactApplicabilityDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactApplicabilityValueId = table.Column<Guid>(type: "uuid", nullable: false),
                    DefinitionNameSnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ValueNameSnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_artifact_scope_selections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_scope_selections_artifact_applicability~",
                        column: x => x.ArtifactApplicabilityDefinitionId,
                        principalTable: "artifact_applicability_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_scope_selections_artifact_applicabilit~1",
                        column: x => x.ArtifactApplicabilityValueId,
                        principalTable: "artifact_applicability_values",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_scope_selections_assessments_Assessment~",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_scope_selections_ArtifactApplicabilityD~",
                table: "assessment_artifact_scope_selections",
                column: "ArtifactApplicabilityDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_scope_selections_ArtifactApplicabilityV~",
                table: "assessment_artifact_scope_selections",
                column: "ArtifactApplicabilityValueId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_scope_selections_AssessmentId",
                table: "assessment_artifact_scope_selections",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_scope_selections_TargetOrganizationId_A~",
                table: "assessment_artifact_scope_selections",
                columns: new[] { "TargetOrganizationId", "AssessmentId", "ArtifactApplicabilityDefinitionId", "ArtifactApplicabilityValueId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                  IF EXISTS (SELECT 1 FROM assessment_artifact_scope_selections) THEN
                    RAISE EXCEPTION 'Assessment scope selections exist; export and explicitly resolve them before rollback.';
                  END IF;
                END $$;
                """);
            migrationBuilder.DropTable(
                name: "assessment_artifact_scope_selections");
        }
    }
}
