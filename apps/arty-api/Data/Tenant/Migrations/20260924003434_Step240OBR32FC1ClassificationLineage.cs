using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240OBR32FC1ClassificationLineage : Migration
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
                name: "DeviceClassificationHistoryId",
                table: "compliance_normalized_changes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UserClassificationHistoryId",
                table: "compliance_normalized_changes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DeviceClassificationHistoryId",
                table: "compliance_change_reviews",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UserClassificationHistoryId",
                table: "compliance_change_reviews",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_compliance_user_classification_history_TargetOrganizationId~",
                table: "compliance_user_classification_history",
                columns: new[] { "TargetOrganizationId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_compliance_device_classification_history_TargetOrganization~",
                table: "compliance_device_classification_history",
                columns: new[] { "TargetOrganizationId", "Id" });

            migrationBuilder.CreateIndex(
                name: "UX_comp_nc_device_classification_history",
                table: "compliance_normalized_changes",
                columns: new[] { "TargetOrganizationId", "DeviceClassificationHistoryId" },
                unique: true,
                filter: "\"DeviceClassificationHistoryId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_comp_nc_user_classification_history",
                table: "compliance_normalized_changes",
                columns: new[] { "TargetOrganizationId", "UserClassificationHistoryId" },
                unique: true,
                filter: "\"UserClassificationHistoryId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_normalized_changes_lineage",
                table: "compliance_normalized_changes",
                sql: "(((\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR (\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System') OR (\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NOT NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System') OR (\"ServiceAccountGovernanceHistoryId\" IS NOT NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System')) AND \"UserClassificationHistoryId\" IS NULL AND \"DeviceClassificationHistoryId\" IS NULL) OR (\"AutomationConditionId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System' AND \"UserClassificationHistoryId\" IS NOT NULL AND \"DeviceClassificationHistoryId\" IS NULL AND \"CategoryKey\" = 'Users' AND \"SubjectObjectKind\" = 'User' AND \"ChangeType\" = 'users.classification-changed') OR (\"AutomationConditionId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System' AND \"DeviceClassificationHistoryId\" IS NOT NULL AND \"UserClassificationHistoryId\" IS NULL AND \"CategoryKey\" = 'Devices' AND \"SubjectObjectKind\" = 'Device' AND \"ChangeType\" = 'devices.classification-changed')");

            migrationBuilder.CreateIndex(
                name: "UX_comp_cr_device_classification_history",
                table: "compliance_change_reviews",
                columns: new[] { "TargetOrganizationId", "DeviceClassificationHistoryId" },
                unique: true,
                filter: "\"DeviceClassificationHistoryId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_comp_cr_user_classification_history",
                table: "compliance_change_reviews",
                columns: new[] { "TargetOrganizationId", "UserClassificationHistoryId" },
                unique: true,
                filter: "\"UserClassificationHistoryId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_change_reviews_lineage",
                table: "compliance_change_reviews",
                sql: "(((\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR (\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System') OR (\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NOT NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System') OR (\"ServiceAccountGovernanceHistoryId\" IS NOT NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System')) AND \"UserClassificationHistoryId\" IS NULL AND \"DeviceClassificationHistoryId\" IS NULL) OR (\"AutomationConditionId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System' AND \"UserClassificationHistoryId\" IS NOT NULL AND \"DeviceClassificationHistoryId\" IS NULL AND \"CategoryKey\" = 'Users' AND \"SubjectObjectKind\" = 'User' AND \"ChangeType\" = 'users.classification-changed') OR (\"AutomationConditionId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System' AND \"DeviceClassificationHistoryId\" IS NOT NULL AND \"UserClassificationHistoryId\" IS NULL AND \"CategoryKey\" = 'Devices' AND \"SubjectObjectKind\" = 'Device' AND \"ChangeType\" = 'devices.classification-changed')");

            migrationBuilder.AddForeignKey(
                name: "FK_compliance_change_reviews_compliance_device_classification_~",
                table: "compliance_change_reviews",
                columns: new[] { "TargetOrganizationId", "DeviceClassificationHistoryId" },
                principalTable: "compliance_device_classification_history",
                principalColumns: new[] { "TargetOrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_compliance_change_reviews_compliance_user_classification_hi~",
                table: "compliance_change_reviews",
                columns: new[] { "TargetOrganizationId", "UserClassificationHistoryId" },
                principalTable: "compliance_user_classification_history",
                principalColumns: new[] { "TargetOrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_compliance_normalized_changes_compliance_device_classificat~",
                table: "compliance_normalized_changes",
                columns: new[] { "TargetOrganizationId", "DeviceClassificationHistoryId" },
                principalTable: "compliance_device_classification_history",
                principalColumns: new[] { "TargetOrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_compliance_normalized_changes_compliance_user_classificatio~",
                table: "compliance_normalized_changes",
                columns: new[] { "TargetOrganizationId", "UserClassificationHistoryId" },
                principalTable: "compliance_user_classification_history",
                principalColumns: new[] { "TargetOrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_compliance_change_reviews_compliance_device_classification_~",
                table: "compliance_change_reviews");

            migrationBuilder.DropForeignKey(
                name: "FK_compliance_change_reviews_compliance_user_classification_hi~",
                table: "compliance_change_reviews");

            migrationBuilder.DropForeignKey(
                name: "FK_compliance_normalized_changes_compliance_device_classificat~",
                table: "compliance_normalized_changes");

            migrationBuilder.DropForeignKey(
                name: "FK_compliance_normalized_changes_compliance_user_classificatio~",
                table: "compliance_normalized_changes");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_compliance_user_classification_history_TargetOrganizationId~",
                table: "compliance_user_classification_history");

            migrationBuilder.DropIndex(
                name: "UX_comp_nc_device_classification_history",
                table: "compliance_normalized_changes");

            migrationBuilder.DropIndex(
                name: "UX_comp_nc_user_classification_history",
                table: "compliance_normalized_changes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_normalized_changes_lineage",
                table: "compliance_normalized_changes");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_compliance_device_classification_history_TargetOrganization~",
                table: "compliance_device_classification_history");

            migrationBuilder.DropIndex(
                name: "UX_comp_cr_device_classification_history",
                table: "compliance_change_reviews");

            migrationBuilder.DropIndex(
                name: "UX_comp_cr_user_classification_history",
                table: "compliance_change_reviews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_change_reviews_lineage",
                table: "compliance_change_reviews");

            migrationBuilder.DropColumn(
                name: "DeviceClassificationHistoryId",
                table: "compliance_normalized_changes");

            migrationBuilder.DropColumn(
                name: "UserClassificationHistoryId",
                table: "compliance_normalized_changes");

            migrationBuilder.DropColumn(
                name: "DeviceClassificationHistoryId",
                table: "compliance_change_reviews");

            migrationBuilder.DropColumn(
                name: "UserClassificationHistoryId",
                table: "compliance_change_reviews");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_normalized_changes_lineage",
                table: "compliance_normalized_changes",
                sql: "(\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR (\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System') OR (\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NOT NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System') OR (\"ServiceAccountGovernanceHistoryId\" IS NOT NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_change_reviews_lineage",
                table: "compliance_change_reviews",
                sql: "(\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR (\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System') OR (\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NOT NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System') OR (\"ServiceAccountGovernanceHistoryId\" IS NOT NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System')");
        }
    }
}
