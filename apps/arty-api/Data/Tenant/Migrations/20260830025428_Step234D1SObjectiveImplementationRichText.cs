using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step234D1SObjectiveImplementationRichText : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImplementationStatementJson",
                table: "assessment_objective_operational_states",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ImplementationStatementSchemaVersion",
                table: "assessment_objective_operational_states",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_assessment_objective_operational_state_implementation_schema",
                table: "assessment_objective_operational_states",
                sql: "\"ImplementationStatementSchemaVersion\" IS NULL OR \"ImplementationStatementSchemaVersion\" > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_assessment_objective_operational_state_implementation_schema",
                table: "assessment_objective_operational_states");

            migrationBuilder.DropColumn(
                name: "ImplementationStatementJson",
                table: "assessment_objective_operational_states");

            migrationBuilder.DropColumn(
                name: "ImplementationStatementSchemaVersion",
                table: "assessment_objective_operational_states");
        }
    }
}
