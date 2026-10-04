using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241HAtomicArtifactStorageAdmission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StorageBindingFingerprint",
                table: "artifact_upload_sessions",
                type: "character(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "StorageBindingId",
                table: "artifact_upload_sessions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_artifact_upload_sessions_Id_OrganizationId",
                table: "artifact_upload_sessions",
                columns: new[] { "Id", "OrganizationId" });

            migrationBuilder.CreateTable(
                name: "artifact_storage_admission_budgets",
                columns: table => new
                {
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_storage_admission_budgets", x => x.TargetOrganizationId);
                    table.CheckConstraint("ck_artifact_storage_budget_target", "\"TargetOrganizationId\" <> '00000000-0000-0000-0000-000000000000'::uuid");
                });

            migrationBuilder.CreateTable(
                name: "artifact_storage_admission_reservations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SchemaVersion = table.Column<int>(type: "integer", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerKind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OwnerResourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactUploadSessionId = table.Column<Guid>(type: "uuid", nullable: true),
                    InvocationOutputStageId = table.Column<Guid>(type: "uuid", nullable: true),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExpectedBytes = table.Column<long>(type: "bigint", nullable: false),
                    ExpectedSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    StorageBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    StorageBindingFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    OwnerFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    AdmissionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    AdmittedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SettledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_storage_admission_reservations", x => x.Id);
                    table.UniqueConstraint("AK_artifact_storage_admission_reservations_Id_TargetOrganizati~", x => new { x.Id, x.TargetOrganizationId });
                    table.CheckConstraint("ck_artifact_storage_reservation_identity", "\"SchemaVersion\" = 1 AND \"ExpectedBytes\" > 0 AND \"OwnerResourceId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"OwnerId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"OperationId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"StorageBindingId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"ExpectedSha256\" ~ '^[0-9a-f]{64}$' AND \"StorageBindingFingerprint\" ~ '^[0-9a-f]{64}$' AND \"OwnerFingerprint\" ~ '^[0-9a-f]{64}$' AND \"AdmissionFingerprint\" ~ '^[0-9a-f]{64}$'");
                    table.CheckConstraint("ck_artifact_storage_reservation_owner", "(\"OwnerKind\" = 'OrdinaryUpload' AND \"ArtifactUploadSessionId\" IS NOT NULL AND \"ArtifactUploadSessionId\" = \"OwnerId\" AND \"InvocationOutputStageId\" IS NULL) OR (\"OwnerKind\" = 'InvocationStage' AND \"InvocationOutputStageId\" IS NOT NULL AND \"InvocationOutputStageId\" = \"OwnerId\" AND \"ArtifactUploadSessionId\" IS NULL AND \"BatchId\" IS NULL)");
                    table.CheckConstraint("ck_artifact_storage_reservation_state", "(\"State\" IN ('Reserved','CleanupPending') AND \"SettledAtUtc\" IS NULL AND \"ArtifactVersionId\" IS NULL) OR (\"State\" = 'Materialized' AND \"SettledAtUtc\" IS NOT NULL AND \"ArtifactVersionId\" IS NOT NULL) OR (\"State\" = 'Released' AND \"SettledAtUtc\" IS NOT NULL AND \"ArtifactVersionId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_artifact_storage_admission_reservations_artifact_storage_ad~",
                        column: x => x.TargetOrganizationId,
                        principalTable: "artifact_storage_admission_budgets",
                        principalColumn: "TargetOrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_storage_admission_reservations_artifact_upload_ses~",
                        columns: x => new { x.ArtifactUploadSessionId, x.TargetOrganizationId },
                        principalTable: "artifact_upload_sessions",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_storage_admission_reservations_artifact_versions_A~",
                        column: x => x.ArtifactVersionId,
                        principalTable: "artifact_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_storage_admission_reservations_artimation_invocati~",
                        columns: x => new { x.InvocationOutputStageId, x.TargetOrganizationId },
                        principalTable: "artimation_invocation_output_stages",
                        principalColumns: new[] { "Id", "TargetOrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_storage_admission_settlements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SequenceNumber = table.Column<int>(type: "integer", nullable: false),
                    FromState = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ToState = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AdmissionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ObservationFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    SettlementFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResultingConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_storage_admission_settlements", x => x.Id);
                    table.CheckConstraint("ck_artifact_storage_settlement_integrity", "\"AdmissionFingerprint\" ~ '^[0-9a-f]{64}$' AND \"ObservationFingerprint\" ~ '^[0-9a-f]{64}$' AND \"SettlementFingerprint\" ~ '^[0-9a-f]{64}$'");
                    table.CheckConstraint("ck_artifact_storage_settlement_transition", "\"SequenceNumber\" BETWEEN 1 AND 2 AND ((\"FromState\" = 'Reserved' AND \"ToState\" IN ('CleanupPending','Materialized')) OR (\"FromState\" = 'CleanupPending' AND \"ToState\" = 'Released'))");
                    table.ForeignKey(
                        name: "FK_artifact_storage_admission_settlements_artifact_storage_adm~",
                        columns: x => new { x.ReservationId, x.TargetOrganizationId },
                        principalTable: "artifact_storage_admission_reservations",
                        principalColumns: new[] { "Id", "TargetOrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_storage_admission_settlements_artifact_versions_Ar~",
                        column: x => x.ArtifactVersionId,
                        principalTable: "artifact_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_artifact_upload_storage_pin",
                table: "artifact_upload_sessions",
                sql: "(\"StorageBindingId\" IS NULL AND \"StorageBindingFingerprint\" IS NULL) OR (\"StorageBindingId\" IS NOT NULL AND \"StorageBindingId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"StorageBindingFingerprint\" IS NOT NULL AND \"StorageBindingFingerprint\" ~ '^[0-9a-f]{64}$')");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_storage_admission_reservations_ArtifactUploadSessi~",
                table: "artifact_storage_admission_reservations",
                columns: new[] { "ArtifactUploadSessionId", "TargetOrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_storage_admission_reservations_ArtifactVersionId",
                table: "artifact_storage_admission_reservations",
                column: "ArtifactVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_storage_admission_reservations_InvocationOutputSta~",
                table: "artifact_storage_admission_reservations",
                columns: new[] { "InvocationOutputStageId", "TargetOrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_storage_admission_reservations_TargetOrganization~1",
                table: "artifact_storage_admission_reservations",
                columns: new[] { "TargetOrganizationId", "BatchId", "State" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_storage_admission_reservations_TargetOrganization~2",
                table: "artifact_storage_admission_reservations",
                columns: new[] { "TargetOrganizationId", "OwnerKind", "OwnerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_storage_admission_reservations_TargetOrganization~3",
                table: "artifact_storage_admission_reservations",
                columns: new[] { "TargetOrganizationId", "OwnerKind", "OwnerResourceId", "OperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_storage_admission_reservations_TargetOrganizationI~",
                table: "artifact_storage_admission_reservations",
                columns: new[] { "TargetOrganizationId", "State" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_storage_admission_settlements_ArtifactVersionId",
                table: "artifact_storage_admission_settlements",
                column: "ArtifactVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_storage_admission_settlements_ReservationId_Sequen~",
                table: "artifact_storage_admission_settlements",
                columns: new[] { "ReservationId", "SequenceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_storage_admission_settlements_ReservationId_Target~",
                table: "artifact_storage_admission_settlements",
                columns: new[] { "ReservationId", "TargetOrganizationId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Guard first: neither physical charge nor immutable transfer history may
            // disappear through rollback. Empty budget serialization rows are safe.
            migrationBuilder.Sql("""
                DO $guard$
                BEGIN
                    IF EXISTS (SELECT 1 FROM artifact_storage_admission_reservations)
                       OR EXISTS (SELECT 1 FROM artifact_storage_admission_settlements)
                       OR EXISTS (SELECT 1 FROM artifact_upload_sessions
                           WHERE "StorageBindingId" IS NOT NULL OR "StorageBindingFingerprint" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Step241H storage admission rollback requires empty pinned transfer history';
                    END IF;
                END
                $guard$;
                """);
            migrationBuilder.DropTable(
                name: "artifact_storage_admission_settlements");

            migrationBuilder.DropTable(
                name: "artifact_storage_admission_reservations");

            migrationBuilder.DropTable(
                name: "artifact_storage_admission_budgets");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_artifact_upload_sessions_Id_OrganizationId",
                table: "artifact_upload_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_artifact_upload_storage_pin",
                table: "artifact_upload_sessions");

            migrationBuilder.DropColumn(
                name: "StorageBindingFingerprint",
                table: "artifact_upload_sessions");

            migrationBuilder.DropColumn(
                name: "StorageBindingId",
                table: "artifact_upload_sessions");
        }
    }
}
