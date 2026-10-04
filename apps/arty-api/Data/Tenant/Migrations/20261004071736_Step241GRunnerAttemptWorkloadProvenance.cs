using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241GRunnerAttemptWorkloadProvenance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "WorkloadBindingId",
                table: "artimation_job_attempts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkloadIdentityFingerprint",
                table: "artimation_job_attempts",
                type: "character(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_artimation_attempt_workload_pin",
                table: "artimation_job_attempts",
                sql: "(\"WorkloadBindingId\" IS NULL AND \"WorkloadIdentityFingerprint\" IS NULL) OR (\"WorkloadBindingId\" IS NOT NULL AND \"WorkloadBindingId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"WorkloadIdentityFingerprint\" IS NOT NULL AND \"WorkloadIdentityFingerprint\" ~ '^[0-9a-f]{64}$')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_artimation_attempt_workload_pin",
                table: "artimation_job_attempts");

            migrationBuilder.DropColumn(
                name: "WorkloadBindingId",
                table: "artimation_job_attempts");

            migrationBuilder.DropColumn(
                name: "WorkloadIdentityFingerprint",
                table: "artimation_job_attempts");
        }
    }
}
