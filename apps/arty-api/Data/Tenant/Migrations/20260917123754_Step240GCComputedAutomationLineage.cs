using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240GCComputedAutomationLineage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "TriggerObservationId",
                table: "compliance_normalized_changes",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "SourceBindingId",
                table: "compliance_normalized_changes",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "AutomationConditionId",
                table: "compliance_normalized_changes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TriggerObservationId",
                table: "compliance_change_reviews",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "SourceBindingId",
                table: "compliance_change_reviews",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "AutomationConditionId",
                table: "compliance_change_reviews",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_normalized_changes_AutomationConditionId",
                table: "compliance_normalized_changes",
                column: "AutomationConditionId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_normalized_changes_lineage",
                table: "compliance_normalized_changes",
                sql: "(\"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR (\"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System')");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_change_reviews_AutomationConditionId",
                table: "compliance_change_reviews",
                column: "AutomationConditionId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_change_reviews_lineage",
                table: "compliance_change_reviews",
                sql: "(\"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR (\"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System')");

            migrationBuilder.AddForeignKey(
                name: "FK_compliance_change_reviews_compliance_automation_conditions_~",
                table: "compliance_change_reviews",
                column: "AutomationConditionId",
                principalTable: "compliance_automation_conditions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_compliance_normalized_changes_compliance_automation_conditi~",
                table: "compliance_normalized_changes",
                column: "AutomationConditionId",
                principalTable: "compliance_automation_conditions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_compliance_change_reviews_compliance_automation_conditions_~",
                table: "compliance_change_reviews");

            migrationBuilder.DropForeignKey(
                name: "FK_compliance_normalized_changes_compliance_automation_conditi~",
                table: "compliance_normalized_changes");

            migrationBuilder.DropIndex(
                name: "IX_compliance_normalized_changes_AutomationConditionId",
                table: "compliance_normalized_changes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_normalized_changes_lineage",
                table: "compliance_normalized_changes");

            migrationBuilder.DropIndex(
                name: "IX_compliance_change_reviews_AutomationConditionId",
                table: "compliance_change_reviews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_change_reviews_lineage",
                table: "compliance_change_reviews");

            migrationBuilder.DropColumn(
                name: "AutomationConditionId",
                table: "compliance_normalized_changes");

            migrationBuilder.DropColumn(
                name: "AutomationConditionId",
                table: "compliance_change_reviews");

            migrationBuilder.AlterColumn<Guid>(
                name: "TriggerObservationId",
                table: "compliance_normalized_changes",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "SourceBindingId",
                table: "compliance_normalized_changes",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TriggerObservationId",
                table: "compliance_change_reviews",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "SourceBindingId",
                table: "compliance_change_reviews",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
