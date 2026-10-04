using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class Step241GRunnerWorkloadBindings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artimation_runner_workload_bindings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RunnerRegistrationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationIdentityProviderId = table.Column<Guid>(type: "uuid", nullable: true),
                    AuthorityProfileKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Issuer = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServicePrincipalObjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    EnrolledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DisabledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_runner_workload_bindings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_runner_workload_bindings_artimation_runner_regis~",
                        column: x => x.RunnerRegistrationId,
                        principalTable: "artimation_runner_registrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_runner_workload_bindings_organization_identity_p~",
                        column: x => x.OrganizationIdentityProviderId,
                        principalTable: "organization_identity_providers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_runner_workload_bindings_OrganizationIdentityPro~",
                table: "artimation_runner_workload_bindings",
                column: "OrganizationIdentityProviderId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_runner_workload_bindings_RunnerRegistrationId_En~",
                table: "artimation_runner_workload_bindings",
                columns: new[] { "RunnerRegistrationId", "EnrolledAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_artimation_runner_workload_active_principal",
                table: "artimation_runner_workload_bindings",
                columns: new[] { "Issuer", "TenantId", "ServicePrincipalObjectId", "ApplicationId" },
                unique: true,
                filter: "\"IsEnabled\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "UX_artimation_runner_workload_active_registration",
                table: "artimation_runner_workload_bindings",
                column: "RunnerRegistrationId",
                unique: true,
                filter: "\"IsEnabled\" = TRUE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artimation_runner_workload_bindings");
        }
    }
}
