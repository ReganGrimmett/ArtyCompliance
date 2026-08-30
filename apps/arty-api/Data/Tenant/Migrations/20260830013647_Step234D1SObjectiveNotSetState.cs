using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step234D1SObjectiveNotSetState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_assessment_objective_preparation_status_value",
                table: "assessment_objective_preparation_statuses");

            migrationBuilder.DropCheckConstraint(
                name: "CK_assessment_objective_operational_state_trending",
                table: "assessment_objective_operational_states");

            migrationBuilder.DropCheckConstraint(
                name: "CK_assessment_objective_c3pao_evidence_status_value",
                table: "assessment_objective_c3pao_evidence_statuses");

            migrationBuilder.AddCheckConstraint(
                name: "CK_assessment_objective_preparation_status_value",
                table: "assessment_objective_preparation_statuses",
                sql: "\"Status\" IN ('NotSet', 'Complete', 'NeedsDocumentation', 'NeedsTechnicalUpdate', 'NeedsArtifact', 'NeedMoreInformation')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_assessment_objective_operational_state_trending",
                table: "assessment_objective_operational_states",
                sql: "\"TrendingDetermination\" IS NULL OR \"TrendingDetermination\" IN ('NotSet', 'Met', 'NotMet', 'NotApplicable')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_assessment_objective_c3pao_evidence_status_value",
                table: "assessment_objective_c3pao_evidence_statuses",
                sql: "\"Status\" IN ('NotSet', 'Complete', 'NeedsDocumentation', 'NeedsTechnicalUpdate', 'NeedsArtifact', 'NeedMoreInformation')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_assessment_objective_preparation_status_value",
                table: "assessment_objective_preparation_statuses");

            migrationBuilder.DropCheckConstraint(
                name: "CK_assessment_objective_operational_state_trending",
                table: "assessment_objective_operational_states");

            migrationBuilder.DropCheckConstraint(
                name: "CK_assessment_objective_c3pao_evidence_status_value",
                table: "assessment_objective_c3pao_evidence_statuses");

            migrationBuilder.AddCheckConstraint(
                name: "CK_assessment_objective_preparation_status_value",
                table: "assessment_objective_preparation_statuses",
                sql: "\"Status\" IN ('Complete', 'NeedsDocumentation', 'NeedsTechnicalUpdate', 'NeedsArtifact', 'NeedMoreInformation')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_assessment_objective_operational_state_trending",
                table: "assessment_objective_operational_states",
                sql: "\"TrendingDetermination\" IS NULL OR \"TrendingDetermination\" IN ('Met', 'NotMet', 'NotApplicable')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_assessment_objective_c3pao_evidence_status_value",
                table: "assessment_objective_c3pao_evidence_statuses",
                sql: "\"Status\" IN ('Complete', 'NeedsDocumentation', 'NeedsTechnicalUpdate', 'NeedsArtifact', 'NeedMoreInformation')");
        }
    }
}
