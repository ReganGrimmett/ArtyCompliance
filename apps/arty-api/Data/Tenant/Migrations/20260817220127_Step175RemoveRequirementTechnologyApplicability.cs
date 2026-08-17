using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step175RemoveRequirementTechnologyApplicability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_requirement_technology_scope");

            migrationBuilder.DropTable(
                name: "assessment_requirement_technology_scope_rules");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "assessment_requirement_technology_scope",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    InScopeTechnologyDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsInScope = table.Column<bool>(type: "boolean", nullable: false),
                    LogicalNodeIdSnapshot = table.Column<Guid>(type: "uuid", nullable: false),
                    NameSnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ScopeReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    StableKeySnapshot = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_requirement_technology_scope", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_requirement_technology_scope_assessment_framewor~",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_requirement_technology_scope_assessments_Assessm~",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_requirement_technology_scope_in_scope_technology~",
                        column: x => x.InScopeTechnologyDefinitionId,
                        principalTable: "in_scope_technology_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_requirement_technology_scope_rules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    LogicalNodeIdSnapshot = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_requirement_technology_scope_rules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_requirement_technology_scope_rules_assessment_fr~",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_requirement_technology_scope_rules_assessments_A~",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_requirement_technology_scope_AssessmentFramework~",
                table: "assessment_requirement_technology_scope",
                column: "AssessmentFrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_requirement_technology_scope_AssessmentId_Assess~",
                table: "assessment_requirement_technology_scope",
                columns: new[] { "AssessmentId", "AssessmentFrameworkNodeId", "InScopeTechnologyDefinitionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_requirement_technology_scope_AssessmentId_Logica~",
                table: "assessment_requirement_technology_scope",
                columns: new[] { "AssessmentId", "LogicalNodeIdSnapshot" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_requirement_technology_scope_InScopeTechnologyDe~",
                table: "assessment_requirement_technology_scope",
                column: "InScopeTechnologyDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_requirement_technology_scope_rules_AssessmentFra~",
                table: "assessment_requirement_technology_scope_rules",
                column: "AssessmentFrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_requirement_technology_scope_rules_AssessmentId_~",
                table: "assessment_requirement_technology_scope_rules",
                columns: new[] { "AssessmentId", "AssessmentFrameworkNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_requirement_technology_scope_rules_AssessmentId~1",
                table: "assessment_requirement_technology_scope_rules",
                columns: new[] { "AssessmentId", "LogicalNodeIdSnapshot" });
        }
    }
}
