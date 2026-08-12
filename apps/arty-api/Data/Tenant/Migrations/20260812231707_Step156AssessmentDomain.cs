using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step156AssessmentDomain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Revision",
                table: "assessments",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "Level",
                table: "assessments",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "Framework",
                table: "assessments",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AddColumn<Guid>(
                name: "ConcurrencyToken",
                table: "assessments",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                table: "assessments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreationMode",
                table: "assessments",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "assessments",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Determination",
                table: "assessments",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FinalizedAtUtc",
                table: "assessments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FinalizedByUserId",
                table: "assessments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FrameworkId",
                table: "assessments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FrameworkVersionId",
                table: "assessments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsFinalized",
                table: "assessments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Outcome",
                table: "assessments",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ProgressPercent",
                table: "assessments",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ReadinessPercent",
                table: "assessments",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReopenedAtUtc",
                table: "assessments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReopenedByUserId",
                table: "assessments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequireArtifactQaApproval",
                table: "assessments",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceAssessmentId",
                table: "assessments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceTemplateId",
                table: "assessments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceTemplateVersionId",
                table: "assessments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UpdatedByUserId",
                table: "assessments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VersionNumber",
                table: "assessments",
                type: "integer",
                nullable: false,
                defaultValue: 0);
            /*
             * Normalize pre-Step-156 assessment rows.
             *
             * Existing assessment identifiers provide a
             * deterministic unique initial concurrency
             * token. Future mutations replace the token.
             */
            migrationBuilder.Sql(
                """
                UPDATE assessments
                SET
                    "ConcurrencyToken" = "Id",
                    "CreationMode" = 'StartClean',
                    "VersionNumber" = 1,
                    "IsFinalized" =
                        CASE
                            WHEN "Status" = 'Completed'
                                THEN TRUE
                            ELSE FALSE
                        END,
                    "ProgressPercent" =
                        CASE
                            WHEN "Status" = 'Completed'
                                THEN 100.00
                            ELSE 0.00
                        END;
                """);

            /*
             * The defaults above were required only while
             * adding non-null columns to existing rows.
             * New application writes must provide explicit
             * domain values.
             */
            migrationBuilder.Sql(
                """
                ALTER TABLE assessments
                    ALTER COLUMN "ConcurrencyToken" DROP DEFAULT,
                    ALTER COLUMN "CreationMode" DROP DEFAULT,
                    ALTER COLUMN "IsFinalized" DROP DEFAULT,
                    ALTER COLUMN "ProgressPercent" DROP DEFAULT,
                    ALTER COLUMN "VersionNumber" DROP DEFAULT;
                """);

            migrationBuilder.CreateTable(
                name: "assessment_custom_fields",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Label = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ValueType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Value = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_custom_fields", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_custom_fields_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "assessment_lineage",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceAssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceFrameworkId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceFrameworkVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreationMode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ReconciliationMode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CopiedTeam = table.Column<bool>(type: "boolean", nullable: false),
                    CopiedCustomFields = table.Column<bool>(type: "boolean", nullable: false),
                    CopiedQaOverride = table.Column<bool>(type: "boolean", nullable: false),
                    CarryForwardOpenPoam = table.Column<bool>(type: "boolean", nullable: false),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_lineage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_lineage_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_revisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    EventType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SnapshotJson = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_revisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_revisions_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_team_members",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AddedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_team_members", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_team_members_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessments_AssessmentType",
                table: "assessments",
                column: "AssessmentType");

            migrationBuilder.CreateIndex(
                name: "IX_assessments_FrameworkId",
                table: "assessments",
                column: "FrameworkId");

            migrationBuilder.CreateIndex(
                name: "IX_assessments_FrameworkVersionId",
                table: "assessments",
                column: "FrameworkVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessments_SourceAssessmentId",
                table: "assessments",
                column: "SourceAssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessments_Status",
                table: "assessments",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_custom_fields_AssessmentId_Key",
                table: "assessment_custom_fields",
                columns: new[] { "AssessmentId", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_lineage_AssessmentId",
                table: "assessment_lineage",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_lineage_SourceAssessmentId",
                table: "assessment_lineage",
                column: "SourceAssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_revisions_AssessmentId_VersionNumber",
                table: "assessment_revisions",
                columns: new[] { "AssessmentId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_revisions_OccurredAtUtc",
                table: "assessment_revisions",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_team_members_AssessmentId_UserId",
                table: "assessment_team_members",
                columns: new[] { "AssessmentId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_team_members_UserId",
                table: "assessment_team_members",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_custom_fields");

            migrationBuilder.DropTable(
                name: "assessment_lineage");

            migrationBuilder.DropTable(
                name: "assessment_revisions");

            migrationBuilder.DropTable(
                name: "assessment_team_members");

            migrationBuilder.DropIndex(
                name: "IX_assessments_AssessmentType",
                table: "assessments");

            migrationBuilder.DropIndex(
                name: "IX_assessments_FrameworkId",
                table: "assessments");

            migrationBuilder.DropIndex(
                name: "IX_assessments_FrameworkVersionId",
                table: "assessments");

            migrationBuilder.DropIndex(
                name: "IX_assessments_SourceAssessmentId",
                table: "assessments");

            migrationBuilder.DropIndex(
                name: "IX_assessments_Status",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "ConcurrencyToken",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "CreationMode",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "Determination",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "FinalizedAtUtc",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "FinalizedByUserId",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "FrameworkId",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "FrameworkVersionId",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "IsFinalized",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "Outcome",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "ProgressPercent",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "ReadinessPercent",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "ReopenedAtUtc",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "ReopenedByUserId",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "RequireArtifactQaApproval",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "SourceAssessmentId",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "SourceTemplateId",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "SourceTemplateVersionId",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "VersionNumber",
                table: "assessments");

            migrationBuilder.AlterColumn<string>(
                name: "Revision",
                table: "assessments",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Level",
                table: "assessments",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Framework",
                table: "assessments",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250);
        }
    }
}
