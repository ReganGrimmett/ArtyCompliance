using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Step241GRunBatchManifest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artimation_run_batches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    Fingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ItemCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CancelledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_run_batches", x => x.Id);
                    table.UniqueConstraint("AK_artimation_run_batches_OwnerOrganizationId_Id", x => new { x.OwnerOrganizationId, x.Id });
                    table.CheckConstraint("CK_artimation_run_batches_bounds", "\"ItemCount\" BETWEEN 1 AND 100 AND \"Fingerprint\" ~ '^[0-9a-f]{64}$' AND \"RequestFingerprint\" ~ '^[0-9a-f]{64}$'");
                    table.CheckConstraint("CK_artimation_run_batches_time", "\"CancelledAtUtc\" IS NULL OR \"CancelledAtUtc\" >= \"CreatedAtUtc\"");
                    table.ForeignKey(
                        name: "FK_artimation_run_batches_organizations_OwnerOrganizationId",
                        column: x => x.OwnerOrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_run_batch_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Ordinal = table.Column<int>(type: "integer", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    MaxAttempts = table.Column<int>(type: "integer", nullable: true),
                    RetryBaseDelaySeconds = table.Column<int>(type: "integer", nullable: true),
                    TimeoutSeconds = table.Column<int>(type: "integer", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AuthorizerAssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Fingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    Outcome = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DiagnosticCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    LastAttemptAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NextAttemptAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AdmissionId = table.Column<Guid>(type: "uuid", nullable: true),
                    JobId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExecutionBindingId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_run_batch_items", x => x.Id);
                    table.CheckConstraint("CK_artimation_run_batch_items_bounds", "\"Ordinal\" BETWEEN 0 AND 99 AND \"Fingerprint\" ~ '^[0-9a-f]{64}$'");
                    table.CheckConstraint("CK_artimation_run_batch_items_outcome", "(\"Outcome\" = 'Queued' AND \"AdmissionId\" IS NOT NULL AND \"JobId\" IS NOT NULL AND \"ExecutionBindingId\" IS NOT NULL) OR (\"Outcome\" IN ('Pending','Blocked','Uncertain') AND \"AdmissionId\" IS NULL AND \"JobId\" IS NULL AND \"ExecutionBindingId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_artimation_run_batch_items_artimation_run_batches_OwnerOrga~",
                        columns: x => new { x.OwnerOrganizationId, x.BatchId },
                        principalTable: "artimation_run_batches",
                        principalColumns: new[] { "OwnerOrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_batch_items_organizations_TargetOrganization~",
                        column: x => x.TargetOrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_batch_items_BatchId_Ordinal",
                table: "artimation_run_batch_items",
                columns: new[] { "BatchId", "Ordinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_batch_items_BatchId_TargetOrganizationId",
                table: "artimation_run_batch_items",
                columns: new[] { "BatchId", "TargetOrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_batch_items_Outcome_NextAttemptAtUtc_LastAtt~",
                table: "artimation_run_batch_items",
                columns: new[] { "Outcome", "NextAttemptAtUtc", "LastAttemptAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_batch_items_OwnerOrganizationId_BatchId",
                table: "artimation_run_batch_items",
                columns: new[] { "OwnerOrganizationId", "BatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_batch_items_TargetOrganizationId",
                table: "artimation_run_batch_items",
                column: "TargetOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_batches_OwnerOrganizationId_Key",
                table: "artimation_run_batches",
                columns: new[] { "OwnerOrganizationId", "Key" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Durable accepted intent cannot be erased by rollback, even before any child commits.
            migrationBuilder.Sql("""
                DO $batch_history$
                BEGIN
                    IF EXISTS (SELECT 1 FROM artimation_run_batches) OR EXISTS (SELECT 1 FROM artimation_run_batch_items) THEN
                        RAISE EXCEPTION USING ERRCODE = 'P0001', MESSAGE = 'Immutable Artimation batch manifest history prevents rollback.';
                    END IF;
                END $batch_history$;
                """);
            migrationBuilder.DropTable(
                name: "artimation_run_batch_items");

            migrationBuilder.DropTable(
                name: "artimation_run_batches");
        }
    }
}
