using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241GRunnerClaimRequestProvenance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WorkloadClaimRequestFingerprint",
                table: "artimation_job_attempts",
                type: "character(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkloadClaimRequestId",
                table: "artimation_job_attempts",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_artimation_attempt_workload_claim_request",
                table: "artimation_job_attempts",
                columns: new[] { "WorkloadBindingId", "WorkloadClaimRequestId" },
                unique: true,
                filter: "\"WorkloadClaimRequestId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_artimation_attempt_claim_request_pin",
                table: "artimation_job_attempts",
                sql: "(\"WorkloadClaimRequestId\" IS NULL AND \"WorkloadClaimRequestFingerprint\" IS NULL) OR (\"WorkloadClaimRequestId\" IS NOT NULL AND \"WorkloadClaimRequestId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"WorkloadClaimRequestFingerprint\" IS NOT NULL AND \"WorkloadClaimRequestFingerprint\" ~ '^[0-9a-f]{64}$' AND \"WorkloadBindingId\" IS NOT NULL AND \"WorkloadIdentityFingerprint\" IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $arty$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM artimation_job_attempts
                        WHERE "WorkloadClaimRequestId" IS NOT NULL
                           OR "WorkloadClaimRequestFingerprint" IS NOT NULL
                    ) THEN
                        RAISE EXCEPTION 'Cannot remove immutable runner claim request history.' USING ERRCODE = 'P0001';
                    END IF;
                END
                $arty$;
                """);
            migrationBuilder.DropIndex(
                name: "UX_artimation_attempt_workload_claim_request",
                table: "artimation_job_attempts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_artimation_attempt_claim_request_pin",
                table: "artimation_job_attempts");

            migrationBuilder.DropColumn(
                name: "WorkloadClaimRequestFingerprint",
                table: "artimation_job_attempts");

            migrationBuilder.DropColumn(
                name: "WorkloadClaimRequestId",
                table: "artimation_job_attempts");
        }
    }
}
