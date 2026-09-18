using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240GEServiceAccountHardening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_compliance_service_account_profiles_TargetOrganizationId_De~",
                table: "compliance_service_account_profiles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_normalized_changes_lineage",
                table: "compliance_normalized_changes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_change_reviews_lineage",
                table: "compliance_change_reviews");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "compliance_service_account_profiles",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ServiceAccountGovernanceHistoryId",
                table: "compliance_normalized_changes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ServiceAccountGovernanceHistoryId",
                table: "compliance_change_reviews",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "compliance_service_account_governance_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceServiceAccountProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    BeforeSnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    AfterSnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_service_account_governance_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_service_account_governance_history_compliance_se~",
                        column: x => x.ComplianceServiceAccountProfileId,
                        principalTable: "compliance_service_account_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_service_account_governance_history_compliance_us~",
                        column: x => x.ComplianceUserId,
                        principalTable: "compliance_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_profiles_BusinessOwnerUserId",
                table: "compliance_service_account_profiles",
                column: "BusinessOwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_profiles_TargetOrganizationId_Bu~",
                table: "compliance_service_account_profiles",
                columns: new[] { "TargetOrganizationId", "BusinessOwnerUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_profiles_TargetOrganizationId_Is~",
                table: "compliance_service_account_profiles",
                columns: new[] { "TargetOrganizationId", "IsActive", "DetectionStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_profiles_TargetOrganizationId_Te~",
                table: "compliance_service_account_profiles",
                columns: new[] { "TargetOrganizationId", "TechnicalOwnerUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_profiles_TechnicalOwnerUserId",
                table: "compliance_service_account_profiles",
                column: "TechnicalOwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_normalized_changes_ServiceAccountGovernanceHisto~",
                table: "compliance_normalized_changes",
                column: "ServiceAccountGovernanceHistoryId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_normalized_changes_lineage",
                table: "compliance_normalized_changes",
                sql: "(\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR (\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System') OR (\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NOT NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System') OR (\"ServiceAccountGovernanceHistoryId\" IS NOT NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System')");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_change_reviews_ServiceAccountGovernanceHistoryId",
                table: "compliance_change_reviews",
                column: "ServiceAccountGovernanceHistoryId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_change_reviews_lineage",
                table: "compliance_change_reviews",
                sql: "(\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR (\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System') OR (\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NOT NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System') OR (\"ServiceAccountGovernanceHistoryId\" IS NOT NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System')");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_governance_history_ComplianceSer~",
                table: "compliance_service_account_governance_history",
                column: "ComplianceServiceAccountProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_governance_history_ComplianceUse~",
                table: "compliance_service_account_governance_history",
                column: "ComplianceUserId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_governance_history_TargetOrgani~1",
                table: "compliance_service_account_governance_history",
                columns: new[] { "TargetOrganizationId", "ComplianceUserId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_governance_history_TargetOrganiz~",
                table: "compliance_service_account_governance_history",
                columns: new[] { "TargetOrganizationId", "ComplianceServiceAccountProfileId", "OccurredAtUtc" });

            migrationBuilder.AddForeignKey(
                name: "FK_compliance_change_reviews_compliance_service_account_govern~",
                table: "compliance_change_reviews",
                column: "ServiceAccountGovernanceHistoryId",
                principalTable: "compliance_service_account_governance_history",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_compliance_normalized_changes_compliance_service_account_go~",
                table: "compliance_normalized_changes",
                column: "ServiceAccountGovernanceHistoryId",
                principalTable: "compliance_service_account_governance_history",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_compliance_service_account_profiles_compliance_users_Busine~",
                table: "compliance_service_account_profiles",
                column: "BusinessOwnerUserId",
                principalTable: "compliance_users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_compliance_service_account_profiles_compliance_users_Techni~",
                table: "compliance_service_account_profiles",
                column: "TechnicalOwnerUserId",
                principalTable: "compliance_users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            /*
             * service-account-hardening rollback requires explicit historical remediation
             *
             * Once metadata governance has been exercised, this table is immutable
             * audit evidence. Dropping it during rollback would silently destroy
             * attributed governance history and orphan the semantic meaning of
             * Service Account governance Change Review lineage.
             *
             * Fail closed instead. A rollback remains supported while the feature
             * has not yet produced governance history.
             */
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM compliance_service_account_governance_history
                    ) THEN
                        RAISE EXCEPTION
                            'Cannot roll back Step240GEServiceAccountHardening while immutable Service Account governance history exists. Explicit remediation is required before rollback.';
                    END IF;
                END
                $$;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_compliance_change_reviews_compliance_service_account_govern~",
                table: "compliance_change_reviews");

            migrationBuilder.DropForeignKey(
                name: "FK_compliance_normalized_changes_compliance_service_account_go~",
                table: "compliance_normalized_changes");

            migrationBuilder.DropForeignKey(
                name: "FK_compliance_service_account_profiles_compliance_users_Busine~",
                table: "compliance_service_account_profiles");

            migrationBuilder.DropForeignKey(
                name: "FK_compliance_service_account_profiles_compliance_users_Techni~",
                table: "compliance_service_account_profiles");

            migrationBuilder.DropTable(
                name: "compliance_service_account_governance_history");

            migrationBuilder.DropIndex(
                name: "IX_compliance_service_account_profiles_BusinessOwnerUserId",
                table: "compliance_service_account_profiles");

            migrationBuilder.DropIndex(
                name: "IX_compliance_service_account_profiles_TargetOrganizationId_Bu~",
                table: "compliance_service_account_profiles");

            migrationBuilder.DropIndex(
                name: "IX_compliance_service_account_profiles_TargetOrganizationId_Is~",
                table: "compliance_service_account_profiles");

            migrationBuilder.DropIndex(
                name: "IX_compliance_service_account_profiles_TargetOrganizationId_Te~",
                table: "compliance_service_account_profiles");

            migrationBuilder.DropIndex(
                name: "IX_compliance_service_account_profiles_TechnicalOwnerUserId",
                table: "compliance_service_account_profiles");

            migrationBuilder.DropIndex(
                name: "IX_compliance_normalized_changes_ServiceAccountGovernanceHisto~",
                table: "compliance_normalized_changes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_normalized_changes_lineage",
                table: "compliance_normalized_changes");

            migrationBuilder.DropIndex(
                name: "IX_compliance_change_reviews_ServiceAccountGovernanceHistoryId",
                table: "compliance_change_reviews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_change_reviews_lineage",
                table: "compliance_change_reviews");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "compliance_service_account_profiles");

            migrationBuilder.DropColumn(
                name: "ServiceAccountGovernanceHistoryId",
                table: "compliance_normalized_changes");

            migrationBuilder.DropColumn(
                name: "ServiceAccountGovernanceHistoryId",
                table: "compliance_change_reviews");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_profiles_TargetOrganizationId_De~",
                table: "compliance_service_account_profiles",
                columns: new[] { "TargetOrganizationId", "DetectionStatus" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_normalized_changes_lineage",
                table: "compliance_normalized_changes",
                sql: "(\"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR (\"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System') OR (\"SoftwareGovernanceHistoryId\" IS NOT NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_change_reviews_lineage",
                table: "compliance_change_reviews",
                sql: "(\"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR (\"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System') OR (\"SoftwareGovernanceHistoryId\" IS NOT NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System')");
        }
    }
}
