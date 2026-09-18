using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240GGSoftwareGovernanceChangeLineage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_normalized_changes_lineage",
                table: "compliance_normalized_changes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_change_reviews_lineage",
                table: "compliance_change_reviews");

            migrationBuilder.AddColumn<Guid>(
                name: "SoftwareGovernanceHistoryId",
                table: "compliance_normalized_changes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SoftwareGovernanceHistoryId",
                table: "compliance_change_reviews",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_normalized_changes_SoftwareGovernanceHistoryId",
                table: "compliance_normalized_changes",
                column: "SoftwareGovernanceHistoryId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_normalized_changes_lineage",
                table: "compliance_normalized_changes",
                sql: "(\"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR (\"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System') OR (\"SoftwareGovernanceHistoryId\" IS NOT NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System')");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_change_reviews_SoftwareGovernanceHistoryId",
                table: "compliance_change_reviews",
                column: "SoftwareGovernanceHistoryId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_change_reviews_lineage",
                table: "compliance_change_reviews",
                sql: "(\"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR (\"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System') OR (\"SoftwareGovernanceHistoryId\" IS NOT NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System')");

            migrationBuilder.AddForeignKey(
                name: "FK_compliance_change_reviews_compliance_software_governance_hi~",
                table: "compliance_change_reviews",
                column: "SoftwareGovernanceHistoryId",
                principalTable: "compliance_software_governance_history",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_compliance_normalized_changes_compliance_software_governanc~",
                table: "compliance_normalized_changes",
                column: "SoftwareGovernanceHistoryId",
                principalTable: "compliance_software_governance_history",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_compliance_change_reviews_compliance_software_governance_hi~",
                table: "compliance_change_reviews");

            migrationBuilder.DropForeignKey(
                name: "FK_compliance_normalized_changes_compliance_software_governanc~",
                table: "compliance_normalized_changes");

            migrationBuilder.DropIndex(
                name: "IX_compliance_normalized_changes_SoftwareGovernanceHistoryId",
                table: "compliance_normalized_changes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_normalized_changes_lineage",
                table: "compliance_normalized_changes");

            migrationBuilder.DropIndex(
                name: "IX_compliance_change_reviews_SoftwareGovernanceHistoryId",
                table: "compliance_change_reviews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_change_reviews_lineage",
                table: "compliance_change_reviews");

            migrationBuilder.DropColumn(
                name: "SoftwareGovernanceHistoryId",
                table: "compliance_normalized_changes");

            migrationBuilder.DropColumn(
                name: "SoftwareGovernanceHistoryId",
                table: "compliance_change_reviews");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_normalized_changes_lineage",
                table: "compliance_normalized_changes",
                sql: "(\"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR (\"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_change_reviews_lineage",
                table: "compliance_change_reviews",
                sql: "(\"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR (\"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System')");
        }
    }
}
