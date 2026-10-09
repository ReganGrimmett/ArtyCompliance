using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241MAssessmentArtifactRequirementVersionHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_assessment_artifact_requirement_control_bindings_Assessmen~1",
                table: "assessment_artifact_requirement_control_bindings");

            migrationBuilder.RenameIndex(
                name: "IX_assessment_artifact_requirement_control_bindings_Assessmen~2",
                table: "assessment_artifact_requirement_control_bindings",
                newName: "IX_assessment_artifact_requirement_control_bindings_Assessmen~1");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_requirement_control_bindings_Assessmen~2",
                table: "assessment_artifact_requirement_control_bindings",
                columns: new[] { "AssessmentArtifactRequirementId", "AssessmentFrameworkNodeId", "ArtifactDefinitionVersionId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_assessment_artifact_requirement_control_bindings_Assessmen~2",
                table: "assessment_artifact_requirement_control_bindings");

            migrationBuilder.Sql(
                """
                DELETE FROM assessment_artifact_requirement_control_bindings AS binding
                USING assessment_artifact_requirements AS requirement
                WHERE binding."AssessmentArtifactRequirementId" = requirement."Id"
                  AND binding."ArtifactDefinitionVersionId" <> requirement."ArtifactDefinitionVersionId";
                """);

            migrationBuilder.RenameIndex(
                name: "IX_assessment_artifact_requirement_control_bindings_Assessmen~1",
                table: "assessment_artifact_requirement_control_bindings",
                newName: "IX_assessment_artifact_requirement_control_bindings_Assessmen~2");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_requirement_control_bindings_Assessmen~1",
                table: "assessment_artifact_requirement_control_bindings",
                columns: new[] { "AssessmentArtifactRequirementId", "AssessmentFrameworkNodeId" },
                unique: true);
        }
    }
}
