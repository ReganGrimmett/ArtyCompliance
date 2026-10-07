using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241MArtimationEvidenceReleasePolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ReleaseGateRequired",
                table: "artifact_malware_scans",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "HoldArtimationEvidenceForSecurityClearance",
                table: "artifact_evidence_governance_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM artifact_malware_scans
                        WHERE NOT "ReleaseGateRequired"
                    ) OR EXISTS (
                        SELECT 1
                        FROM artifact_evidence_governance_settings
                        WHERE NOT "HoldArtimationEvidenceForSecurityClearance"
                    ) THEN
                        RAISE EXCEPTION 'Cannot remove Artimation evidence release policy while immediate-release history exists.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropColumn(
                name: "ReleaseGateRequired",
                table: "artifact_malware_scans");

            migrationBuilder.DropColumn(
                name: "HoldArtimationEvidenceForSecurityClearance",
                table: "artifact_evidence_governance_settings");
        }
    }
}
