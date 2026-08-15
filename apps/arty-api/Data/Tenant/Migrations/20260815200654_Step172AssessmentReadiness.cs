using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step172AssessmentReadiness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "assessment_readiness_snapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<long>(type: "bigint", nullable: false),
                    PolicyProfile = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    StatusKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CompletionPercent = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    DeterminationHealthPercent = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    FindingHealthPercent = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    PoamHealthPercent = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    OverallPercent = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    TotalAssessmentNodes = table.Column<int>(type: "integer", nullable: false),
                    DeterminedAssessmentNodes = table.Column<int>(type: "integer", nullable: false),
                    MetAssessmentNodes = table.Column<int>(type: "integer", nullable: false),
                    NotMetAssessmentNodes = table.Column<int>(type: "integer", nullable: false),
                    NaAssessmentNodes = table.Column<int>(type: "integer", nullable: false),
                    OpenFindings = table.Column<int>(type: "integer", nullable: false),
                    UnderReviewFindings = table.Column<int>(type: "integer", nullable: false),
                    ResolvedFindings = table.Column<int>(type: "integer", nullable: false),
                    ClosedFindings = table.Column<int>(type: "integer", nullable: false),
                    ActivePoamItems = table.Column<int>(type: "integer", nullable: false),
                    OverduePoamItems = table.Column<int>(type: "integer", nullable: false),
                    CalculationSnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    CalculatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CalculatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_readiness_snapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_readiness_snapshots_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_readiness_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReadinessSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_readiness_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_readiness_history_assessment_readiness_snapshots~",
                        column: x => x.ReadinessSnapshotId,
                        principalTable: "assessment_readiness_snapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_readiness_history_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_readiness_history_AssessmentId",
                table: "assessment_readiness_history",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_readiness_history_ReadinessSnapshotId",
                table: "assessment_readiness_history",
                column: "ReadinessSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_readiness_history_TargetOrganizationId_CreatedAt~",
                table: "assessment_readiness_history",
                columns: new[] { "TargetOrganizationId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_readiness_snapshots_AssessmentId_CalculatedAtUtc",
                table: "assessment_readiness_snapshots",
                columns: new[] { "AssessmentId", "CalculatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_assessment_readiness_sequence",
                table: "assessment_readiness_snapshots",
                columns: new[] { "AssessmentId", "Sequence" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_readiness_history");

            migrationBuilder.DropTable(
                name: "assessment_readiness_snapshots");
        }
    }
}
