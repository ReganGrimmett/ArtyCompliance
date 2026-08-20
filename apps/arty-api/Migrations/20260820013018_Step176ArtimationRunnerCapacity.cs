using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class Step176ArtimationRunnerCapacity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artimation_runner_capacity_leases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RunnerRegistrationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RunnerInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    JobId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    LeaseToken = table.Column<Guid>(type: "uuid", nullable: false),
                    AcquiredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastRenewedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReleasedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReleaseReason = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_runner_capacity_leases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_runner_capacity_leases_artimation_runner_registr~",
                        column: x => x.RunnerRegistrationId,
                        principalTable: "artimation_runner_registrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_runner_capacity_leases_LeaseToken",
                table: "artimation_runner_capacity_leases",
                column: "LeaseToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_runner_capacity_leases_RunnerRegistrationId_Atte~",
                table: "artimation_runner_capacity_leases",
                columns: new[] { "RunnerRegistrationId", "AttemptId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_runner_capacity_leases_RunnerRegistrationId_Rele~",
                table: "artimation_runner_capacity_leases",
                columns: new[] { "RunnerRegistrationId", "ReleasedAtUtc", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_runner_capacity_leases_TargetOrganizationId_JobId",
                table: "artimation_runner_capacity_leases",
                columns: new[] { "TargetOrganizationId", "JobId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artimation_runner_capacity_leases");
        }
    }
}
