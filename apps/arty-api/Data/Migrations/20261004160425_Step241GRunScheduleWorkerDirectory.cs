using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Step241GRunScheduleWorkerDirectory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artimation_run_schedule_worker_checkpoint",
                columns: table => new
                {
                    PartitionKey = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    LastTargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    ClaimId = table.Column<Guid>(type: "uuid", nullable: true),
                    ClaimExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastFailureTargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastFailureCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_run_schedule_worker_checkpoint", x => x.PartitionKey);
                    table.CheckConstraint("CK_artimation_schedule_worker_claim", "(\"ClaimId\" IS NULL) = (\"ClaimExpiresAtUtc\" IS NULL)");
                    table.CheckConstraint("CK_artimation_schedule_worker_code", "\"LastFailureCode\" IS NULL OR \"LastFailureCode\" IN ('TenantUnavailable','WorkerUnavailable')");
                    table.CheckConstraint("CK_artimation_schedule_worker_partition", "\"PartitionKey\" = 'default'");
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artimation_run_schedule_worker_checkpoint");
        }
    }
}
