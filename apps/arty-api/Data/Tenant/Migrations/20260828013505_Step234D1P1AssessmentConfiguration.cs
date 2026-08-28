using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step234D1P1AssessmentConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ArtifactDueDate",
                table: "assessments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "C3PaoOrganizationId",
                table: "assessments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReadinessReviewDueDate",
                table: "assessments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TenantReviewDueDate",
                table: "assessments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "assessment_assessor_assignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsLead = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AssignedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RemovedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    RemovedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_assessor_assignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_assessor_assignments_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessments_ArtifactDueDate",
                table: "assessments",
                column: "ArtifactDueDate");

            migrationBuilder.CreateIndex(
                name: "IX_assessments_C3PaoOrganizationId",
                table: "assessments",
                column: "C3PaoOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_assessments_ReadinessReviewDueDate",
                table: "assessments",
                column: "ReadinessReviewDueDate");

            migrationBuilder.CreateIndex(
                name: "IX_assessments_TenantReviewDueDate",
                table: "assessments",
                column: "TenantReviewDueDate");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assessor_assignments_AssessmentId",
                table: "assessment_assessor_assignments",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assessor_assignments_AssessmentId_AssessorUserId~",
                table: "assessment_assessor_assignments",
                columns: new[] { "AssessmentId", "AssessorUserId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assessor_assignments_AssessmentId_IsLead_IsActive",
                table: "assessment_assessor_assignments",
                columns: new[] { "AssessmentId", "IsLead", "IsActive" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_assessor_assignments");

            migrationBuilder.DropIndex(
                name: "IX_assessments_ArtifactDueDate",
                table: "assessments");

            migrationBuilder.DropIndex(
                name: "IX_assessments_C3PaoOrganizationId",
                table: "assessments");

            migrationBuilder.DropIndex(
                name: "IX_assessments_ReadinessReviewDueDate",
                table: "assessments");

            migrationBuilder.DropIndex(
                name: "IX_assessments_TenantReviewDueDate",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "ArtifactDueDate",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "C3PaoOrganizationId",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "ReadinessReviewDueDate",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "TenantReviewDueDate",
                table: "assessments");
        }
    }
}
