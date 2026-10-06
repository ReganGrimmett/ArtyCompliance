using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241KRecipeTestOutputPreview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_artimation_recipe_test_invocations_Id_TestRunId_AttemptId",
                table: "artimation_recipe_test_invocations",
                columns: new[] { "Id", "TestRunId", "AttemptId" });

            migrationBuilder.CreateTable(
                name: "artimation_recipe_test_outputs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TestRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    InvocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    SnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    InputFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    OutputKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    OutputJson = table.Column<string>(type: "jsonb", nullable: false),
                    ExpectedBytes = table.Column<long>(type: "bigint", nullable: false),
                    StorageBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    StorageBindingFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    StorageObjectKey = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    AdmissionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UploadNotAfterUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RetainUntilUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ProviderSessionId = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    PartsJson = table.Column<string>(type: "jsonb", nullable: false),
                    ObjectVersion = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    ReceiptFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_recipe_test_outputs", x => x.Id);
                    table.CheckConstraint("CK_recipe_test_output_bounds", "\"ExpectedBytes\" BETWEEN 1 AND 104857600 AND \"UploadNotAfterUtc\" > \"CreatedAtUtc\" AND \"RetainUntilUtc\" = \"CreatedAtUtc\" + interval '7 days'");
                    table.CheckConstraint("CK_recipe_test_output_state", "\"State\" IN ('Created','Uploading','Completing','Quarantined')");
                    table.ForeignKey(
                        name: "FK_artimation_recipe_test_outputs_artimation_recipe_test_invoc~",
                        columns: x => new { x.InvocationId, x.TestRunId, x.AttemptId },
                        principalTable: "artimation_recipe_test_invocations",
                        principalColumns: new[] { "Id", "TestRunId", "AttemptId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_recipe_test_outputs_artimation_recipe_test_runs_~",
                        columns: x => new { x.TestRunId, x.TargetOrganizationId },
                        principalTable: "artimation_recipe_test_runs",
                        principalColumns: new[] { "Id", "TargetOrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_test_outputs_InvocationId_OutputKey",
                table: "artimation_recipe_test_outputs",
                columns: new[] { "InvocationId", "OutputKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_test_outputs_InvocationId_TestRunId_Attem~",
                table: "artimation_recipe_test_outputs",
                columns: new[] { "InvocationId", "TestRunId", "AttemptId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_test_outputs_TargetOrganizationId_TestRun~",
                table: "artimation_recipe_test_outputs",
                columns: new[] { "TargetOrganizationId", "TestRunId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_test_outputs_TestRunId_TargetOrganization~",
                table: "artimation_recipe_test_outputs",
                columns: new[] { "TestRunId", "TargetOrganizationId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DO $$ BEGIN IF EXISTS (SELECT 1 FROM artimation_recipe_test_outputs) THEN RAISE EXCEPTION 'Recipe test output history prevents destructive rollback'; END IF; END $$;");
            migrationBuilder.DropTable(
                name: "artimation_recipe_test_outputs");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_artimation_recipe_test_invocations_Id_TestRunId_AttemptId",
                table: "artimation_recipe_test_invocations");
        }
    }
}
