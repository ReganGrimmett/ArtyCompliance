using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step167AssessmentFindings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "assessment_findings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReferenceCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FindingTypeKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Statement = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Impact = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Recommendation = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    SeverityKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    LifecycleState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DeterminationSnapshot = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SourceType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SourceReference = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ResolvedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResolvedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ClosedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ClosedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    ArchivedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArchivedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_findings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_findings_assessment_framework_nodes_AssessmentFr~",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_findings_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_finding_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FromState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ToState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    SnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    DetailJson = table.Column<string>(type: "jsonb", nullable: true),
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
                    table.PrimaryKey("PK_assessment_finding_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_finding_history_assessment_findings_FindingId",
                        column: x => x.FindingId,
                        principalTable: "assessment_findings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_finding_links",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    LinkType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetStableKey = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    RelationshipType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_finding_links", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_finding_links_assessment_findings_FindingId",
                        column: x => x.FindingId,
                        principalTable: "assessment_findings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_finding_history_AccessGrantId",
                table: "assessment_finding_history",
                column: "AccessGrantId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_finding_history_ActorUserId",
                table: "assessment_finding_history",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_finding_history_FindingId",
                table: "assessment_finding_history",
                column: "FindingId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_finding_history_TargetOrganizationId_CreatedAtUtc",
                table: "assessment_finding_history",
                columns: new[] { "TargetOrganizationId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_finding_links_FindingId",
                table: "assessment_finding_links",
                column: "FindingId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_finding_links_LinkType_TargetId",
                table: "assessment_finding_links",
                columns: new[] { "LinkType", "TargetId" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_finding_links_TargetVersionId",
                table: "assessment_finding_links",
                column: "TargetVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_findings_AssessmentFrameworkNodeId",
                table: "assessment_findings",
                column: "AssessmentFrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_findings_AssessmentId_LifecycleState_IsArchived",
                table: "assessment_findings",
                columns: new[] { "AssessmentId", "LifecycleState", "IsArchived" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_findings_FindingTypeKey",
                table: "assessment_findings",
                column: "FindingTypeKey");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_findings_SeverityKey",
                table: "assessment_findings",
                column: "SeverityKey");

            migrationBuilder.CreateIndex(
                name: "UX_assessment_finding_reference",
                table: "assessment_findings",
                columns: new[] { "AssessmentId", "ReferenceCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_finding_history");

            migrationBuilder.DropTable(
                name: "assessment_finding_links");

            migrationBuilder.DropTable(
                name: "assessment_findings");
        }
    }
}
