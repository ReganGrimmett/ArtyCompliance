using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240GAutomationFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "CreatedByUserId",
                table: "assessment_findings",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "assessment_findings",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "ActorUserId",
                table: "assessment_finding_history",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateTable(
                name: "compliance_automation_conditions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConditionKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    RuleKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SubjectKind = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SubjectObjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    RelatedObjectKind = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RelatedObjectId = table.Column<Guid>(type: "uuid", nullable: true),
                    State = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    FindingId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastEvidenceFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    LastDetailsJson = table.Column<string>(type: "jsonb", nullable: false),
                    FirstDetectedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastDetectedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResolvedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_automation_conditions", x => x.Id);
                    table.CheckConstraint("CK_compliance_automation_condition_state", "\"State\" IN ('Active','Resolved')");
                    table.CheckConstraint("CK_compliance_automation_condition_version", "\"Version\" > 0");
                    table.ForeignKey(
                        name: "FK_compliance_automation_conditions_assessment_findings_Findin~",
                        column: x => x.FindingId,
                        principalTable: "assessment_findings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_automation_condition_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AutomationConditionId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RuleKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SubjectKind = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SubjectObjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    RelatedObjectKind = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RelatedObjectId = table.Column<Guid>(type: "uuid", nullable: true),
                    FindingId = table.Column<Guid>(type: "uuid", nullable: true),
                    DetailsJson = table.Column<string>(type: "jsonb", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_automation_condition_events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_automation_condition_events_assessment_findings_~",
                        column: x => x.FindingId,
                        principalTable: "assessment_findings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_automation_condition_events_compliance_automatio~",
                        column: x => x.AutomationConditionId,
                        principalTable: "compliance_automation_conditions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_assessment_findings_scope",
                table: "assessment_findings",
                sql: "\"AssessmentFrameworkNodeId\" IS NULL OR \"AssessmentId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_automation_condition_events_AutomationConditionI~",
                table: "compliance_automation_condition_events",
                columns: new[] { "AutomationConditionId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_automation_condition_events_FindingId",
                table: "compliance_automation_condition_events",
                column: "FindingId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_automation_condition_events_TargetOrganizationId~",
                table: "compliance_automation_condition_events",
                columns: new[] { "TargetOrganizationId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_automation_conditions_FindingId",
                table: "compliance_automation_conditions",
                column: "FindingId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_automation_conditions_TargetOrganizationId_State~",
                table: "compliance_automation_conditions",
                columns: new[] { "TargetOrganizationId", "State", "RuleKey" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_automation_conditions_TargetOrganizationId_Subje~",
                table: "compliance_automation_conditions",
                columns: new[] { "TargetOrganizationId", "SubjectKind", "SubjectObjectId" });

            migrationBuilder.CreateIndex(
                name: "UX_compliance_automation_condition_key",
                table: "compliance_automation_conditions",
                columns: new[] { "TargetOrganizationId", "ConditionKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compliance_automation_condition_events");

            migrationBuilder.DropTable(
                name: "compliance_automation_conditions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_assessment_findings_scope",
                table: "assessment_findings");

            migrationBuilder.AlterColumn<Guid>(
                name: "CreatedByUserId",
                table: "assessment_findings",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "assessment_findings",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "ActorUserId",
                table: "assessment_finding_history",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
