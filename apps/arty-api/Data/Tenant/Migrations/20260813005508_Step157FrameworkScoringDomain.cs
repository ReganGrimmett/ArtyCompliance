using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step157FrameworkScoringDomain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CurrentScore",
                table: "assessments",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MaximumScore",
                table: "assessments",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ScoringComplete",
                table: "assessments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "framework_audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkId = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    EventType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    DetailsJson = table.Column<string>(type: "text", nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_framework_audit_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "frameworks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Layer = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    OriginOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrentPublishedVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_frameworks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "framework_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionLabel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Revision = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Level = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Profile = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TerminologyJson = table.Column<string>(type: "text", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    PublishedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PublishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_framework_versions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_framework_versions_frameworks_FrameworkId",
                        column: x => x.FrameworkId,
                        principalTable: "frameworks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "framework_nodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LogicalNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentNodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    Key = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CanonicalType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DisplayType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Code = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    Guidance = table.Column<string>(type: "text", nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsAssessable = table.Column<bool>(type: "boolean", nullable: false),
                    IsScoreBearing = table.Column<bool>(type: "boolean", nullable: false),
                    AllowNotApplicable = table.Column<bool>(type: "boolean", nullable: false),
                    RollupFromChildren = table.Column<bool>(type: "boolean", nullable: false),
                    InheritanceAllowed = table.Column<bool>(type: "boolean", nullable: false),
                    IsSupplemental = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_framework_nodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_framework_nodes_framework_nodes_ParentNodeId",
                        column: x => x.ParentNodeId,
                        principalTable: "framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_framework_nodes_framework_versions_FrameworkVersionId",
                        column: x => x.FrameworkVersionId,
                        principalTable: "framework_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "framework_scoring_profiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PresetKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    InitialScore = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    AllowNegativeScores = table.Column<bool>(type: "boolean", nullable: false),
                    MinimumScore = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    MaximumScore = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_framework_scoring_profiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_framework_scoring_profiles_framework_versions_FrameworkVers~",
                        column: x => x.FrameworkVersionId,
                        principalTable: "framework_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_framework_nodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    LogicalNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentAssessmentNodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    NodeKey = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CanonicalType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DisplayType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Code = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsAssessable = table.Column<bool>(type: "boolean", nullable: false),
                    IsScoreBearing = table.Column<bool>(type: "boolean", nullable: false),
                    AllowNotApplicable = table.Column<bool>(type: "boolean", nullable: false),
                    RollupFromChildren = table.Column<bool>(type: "boolean", nullable: false),
                    InheritanceAllowed = table.Column<bool>(type: "boolean", nullable: false),
                    Determination = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    WorkflowState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ResponsibilityType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    InheritedFromOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    SharedResponsibilityNotes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ScoreContribution = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_framework_nodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_framework_nodes_assessment_framework_nodes_Paren~",
                        column: x => x.ParentAssessmentNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_framework_nodes_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_framework_nodes_framework_nodes_FrameworkNodeId",
                        column: x => x.FrameworkNodeId,
                        principalTable: "framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "framework_scoring_rules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkScoringProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    MetDelta = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    NotMetDelta = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    NeedsEvidenceDelta = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    NotApplicableDelta = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    IsRequiredForCompletion = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_framework_scoring_rules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_framework_scoring_rules_framework_nodes_FrameworkNodeId",
                        column: x => x.FrameworkNodeId,
                        principalTable: "framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_framework_scoring_rules_framework_scoring_profiles_Framewor~",
                        column: x => x.FrameworkScoringProfileId,
                        principalTable: "framework_scoring_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_framework_nodes_AssessmentId_FrameworkNodeId",
                table: "assessment_framework_nodes",
                columns: new[] { "AssessmentId", "FrameworkNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_framework_nodes_AssessmentId_LogicalNodeId",
                table: "assessment_framework_nodes",
                columns: new[] { "AssessmentId", "LogicalNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_framework_nodes_FrameworkNodeId",
                table: "assessment_framework_nodes",
                column: "FrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_framework_nodes_FrameworkVersionId",
                table: "assessment_framework_nodes",
                column: "FrameworkVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_framework_nodes_ParentAssessmentNodeId",
                table: "assessment_framework_nodes",
                column: "ParentAssessmentNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_framework_audit_events_FrameworkId",
                table: "framework_audit_events",
                column: "FrameworkId");

            migrationBuilder.CreateIndex(
                name: "IX_framework_audit_events_FrameworkVersionId",
                table: "framework_audit_events",
                column: "FrameworkVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_framework_audit_events_OccurredAtUtc",
                table: "framework_audit_events",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_framework_nodes_FrameworkVersionId_Key",
                table: "framework_nodes",
                columns: new[] { "FrameworkVersionId", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_framework_nodes_FrameworkVersionId_LogicalNodeId",
                table: "framework_nodes",
                columns: new[] { "FrameworkVersionId", "LogicalNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_framework_nodes_ParentNodeId",
                table: "framework_nodes",
                column: "ParentNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_framework_scoring_profiles_FrameworkVersionId",
                table: "framework_scoring_profiles",
                column: "FrameworkVersionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_framework_scoring_rules_FrameworkNodeId",
                table: "framework_scoring_rules",
                column: "FrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_framework_scoring_rules_FrameworkScoringProfileId_Framework~",
                table: "framework_scoring_rules",
                columns: new[] { "FrameworkScoringProfileId", "FrameworkNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_framework_versions_FrameworkId_VersionLabel",
                table: "framework_versions",
                columns: new[] { "FrameworkId", "VersionLabel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_framework_versions_Status",
                table: "framework_versions",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_frameworks_Code",
                table: "frameworks",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_frameworks_CurrentPublishedVersionId",
                table: "frameworks",
                column: "CurrentPublishedVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_frameworks_IsArchived",
                table: "frameworks",
                column: "IsArchived");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_framework_nodes");

            migrationBuilder.DropTable(
                name: "framework_audit_events");

            migrationBuilder.DropTable(
                name: "framework_scoring_rules");

            migrationBuilder.DropTable(
                name: "framework_nodes");

            migrationBuilder.DropTable(
                name: "framework_scoring_profiles");

            migrationBuilder.DropTable(
                name: "framework_versions");

            migrationBuilder.DropTable(
                name: "frameworks");

            migrationBuilder.DropColumn(
                name: "CurrentScore",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "MaximumScore",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "ScoringComplete",
                table: "assessments");
        }
    }
}
