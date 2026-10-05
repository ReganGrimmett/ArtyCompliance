using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241KAuthenticatedRecipeTestRunner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AdmissionToken",
                table: "artimation_recipe_test_invocations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_artimation_recipe_test_runs_Id_TargetOrganizationId",
                table: "artimation_recipe_test_runs",
                columns: new[] { "Id", "TargetOrganizationId" });

            migrationBuilder.CreateTable(
                name: "artimation_recipe_test_claims",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TestRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RunnerInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetMachineId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    LeaseToken = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkloadBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkloadIdentityFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ProtocolVersion = table.Column<int>(type: "integer", nullable: false),
                    ApplicationVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BuildSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    OriginalLeaseExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Fingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_recipe_test_claims", x => x.Id);
                    table.CheckConstraint("CK_recipe_test_claim_deadline", "\"OriginalLeaseExpiresAtUtc\" > \"CreatedAtUtc\" AND \"OriginalLeaseExpiresAtUtc\" <= \"CreatedAtUtc\" + interval '90 seconds'");
                    table.ForeignKey(
                        name: "FK_artimation_recipe_test_claims_artimation_recipe_test_runs_T~",
                        columns: x => new { x.TestRunId, x.TargetOrganizationId },
                        principalTable: "artimation_recipe_test_runs",
                        principalColumns: new[] { "Id", "TargetOrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_test_claims_TargetOrganizationId_RequestId",
                table: "artimation_recipe_test_claims",
                columns: new[] { "TargetOrganizationId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_test_claims_TestRunId",
                table: "artimation_recipe_test_claims",
                column: "TestRunId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_test_claims_TestRunId_TargetOrganizationId",
                table: "artimation_recipe_test_claims",
                columns: new[] { "TestRunId", "TargetOrganizationId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                  IF EXISTS (SELECT 1 FROM artimation_recipe_test_claims LIMIT 1)
                     OR EXISTS (SELECT 1 FROM artimation_recipe_test_invocations WHERE "AdmissionToken" IS NOT NULL LIMIT 1) THEN
                    RAISE EXCEPTION 'Cannot remove populated authenticated Recipe test claim or admission history';
                  END IF;
                END $$;
                """);
            migrationBuilder.DropTable(
                name: "artimation_recipe_test_claims");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_artimation_recipe_test_runs_Id_TargetOrganizationId",
                table: "artimation_recipe_test_runs");

            migrationBuilder.DropColumn(
                name: "AdmissionToken",
                table: "artimation_recipe_test_invocations");
        }
    }
}
