using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241EScriptLibraryFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ArtimationScriptDefinitionId",
                table: "artimation_audit_events",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ArtimationScriptVersionId",
                table: "artimation_audit_events",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "artimation_script_definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SourceType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DraftMetadataJson = table.Column<string>(type: "jsonb", nullable: true),
                    DraftContentCiphertext = table.Column<string>(type: "text", nullable: true),
                    DraftContentProtectionKeyId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    DraftContentProtectionAlgorithm = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    DraftContentSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    DraftContractFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    DraftFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    DraftBaseVersionNumber = table.Column<int>(type: "integer", nullable: true),
                    CurrentPublishedVersionNumber = table.Column<int>(type: "integer", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_script_definitions", x => x.Id);
                    table.CheckConstraint("CK_artimation_script_definition_draft_envelope", "(\"DraftContentCiphertext\" IS NULL AND \"DraftContentProtectionKeyId\" IS NULL AND \"DraftContentProtectionAlgorithm\" IS NULL AND \"DraftContentSha256\" IS NULL AND \"DraftContractFingerprint\" IS NULL AND \"DraftFingerprint\" IS NULL AND \"DraftMetadataJson\" IS NULL) OR (\"DraftContentCiphertext\" IS NOT NULL AND \"DraftContentProtectionKeyId\" IS NOT NULL AND \"DraftContentProtectionAlgorithm\" IS NOT NULL AND \"DraftContentSha256\" IS NOT NULL AND \"DraftContractFingerprint\" IS NOT NULL AND \"DraftFingerprint\" IS NOT NULL AND \"DraftMetadataJson\" IS NOT NULL)");
                    table.CheckConstraint("CK_artimation_script_definition_status", "\"Status\" IN ('Draft','Published','Retired')");
                });

            migrationBuilder.CreateTable(
                name: "artimation_script_validation_snapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ScriptDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    DraftFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ContentSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ContractFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ValidatorContractVersion = table.Column<int>(type: "integer", nullable: false),
                    Succeeded = table.Column<bool>(type: "boolean", nullable: false),
                    DiagnosticsJson = table.Column<string>(type: "jsonb", nullable: false),
                    ValidatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ValidatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SnapshotFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_script_validation_snapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_script_validation_snapshots_artimation_script_de~",
                        column: x => x.ScriptDefinitionId,
                        principalTable: "artimation_script_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_script_test_snapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ScriptDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ValidationSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    DraftFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ContentSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ContractFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ExecutionId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RunnerInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    RunnerType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RunnerApplicationVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RunnerBuildSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RuntimeEngine = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Succeeded = table.Column<bool>(type: "boolean", nullable: false),
                    OutputManifestJson = table.Column<string>(type: "jsonb", nullable: false),
                    OutputManifestFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    FailureCode = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    TestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TestedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SnapshotFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_script_test_snapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_script_test_snapshots_artimation_script_definiti~",
                        column: x => x.ScriptDefinitionId,
                        principalTable: "artimation_script_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_script_test_snapshots_artimation_script_validati~",
                        column: x => x.ValidationSnapshotId,
                        principalTable: "artimation_script_validation_snapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_script_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ScriptDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    RuntimeEngine = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ContentCiphertext = table.Column<string>(type: "text", nullable: false),
                    ContentProtectionKeyId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ContentProtectionAlgorithm = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ContentSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ParametersJson = table.Column<string>(type: "jsonb", nullable: false),
                    OutputsJson = table.Column<string>(type: "jsonb", nullable: false),
                    RequiredModulesJson = table.Column<string>(type: "jsonb", nullable: false),
                    RequiredRunnerCapabilitiesJson = table.Column<string>(type: "jsonb", nullable: false),
                    ContractFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    PublicationFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ValidationSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    TestSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    PublishedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PublishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_script_versions", x => x.Id);
                    table.CheckConstraint("CK_artimation_script_version_number", "\"VersionNumber\" > 0");
                    table.ForeignKey(
                        name: "FK_artimation_script_versions_artimation_script_definitions_Sc~",
                        column: x => x.ScriptDefinitionId,
                        principalTable: "artimation_script_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_script_versions_artimation_script_test_snapshots~",
                        column: x => x.TestSnapshotId,
                        principalTable: "artimation_script_test_snapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_script_versions_artimation_script_validation_sna~",
                        column: x => x.ValidationSnapshotId,
                        principalTable: "artimation_script_validation_snapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_audit_events_ArtimationScriptDefinitionId",
                table: "artimation_audit_events",
                column: "ArtimationScriptDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_audit_events_ArtimationScriptVersionId",
                table: "artimation_audit_events",
                column: "ArtimationScriptVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_definitions_Key",
                table: "artimation_script_definitions",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_definitions_SourceType_OwnerOrganizationId",
                table: "artimation_script_definitions",
                columns: new[] { "SourceType", "OwnerOrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_definitions_Status",
                table: "artimation_script_definitions",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_test_snapshots_ScriptDefinitionId_DraftFi~",
                table: "artimation_script_test_snapshots",
                columns: new[] { "ScriptDefinitionId", "DraftFingerprint" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_test_snapshots_TargetOrganizationId_Execu~",
                table: "artimation_script_test_snapshots",
                columns: new[] { "TargetOrganizationId", "ExecutionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_test_snapshots_TestedAtUtc",
                table: "artimation_script_test_snapshots",
                column: "TestedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_test_snapshots_ValidationSnapshotId",
                table: "artimation_script_test_snapshots",
                column: "ValidationSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_validation_snapshots_ScriptDefinitionId_D~",
                table: "artimation_script_validation_snapshots",
                columns: new[] { "ScriptDefinitionId", "DraftFingerprint" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_validation_snapshots_ValidatedAtUtc",
                table: "artimation_script_validation_snapshots",
                column: "ValidatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_versions_ContentSha256",
                table: "artimation_script_versions",
                column: "ContentSha256");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_versions_ScriptDefinitionId_PublicationFi~",
                table: "artimation_script_versions",
                columns: new[] { "ScriptDefinitionId", "PublicationFingerprint" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_versions_ScriptDefinitionId_VersionNumber",
                table: "artimation_script_versions",
                columns: new[] { "ScriptDefinitionId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_versions_TestSnapshotId",
                table: "artimation_script_versions",
                column: "TestSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_versions_ValidationSnapshotId",
                table: "artimation_script_versions",
                column: "ValidationSnapshotId");
        }

        /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        throw new global::System.NotSupportedException(
            "Step 241E governed Script Library persistence is forward-only.");
    }
    }
}
