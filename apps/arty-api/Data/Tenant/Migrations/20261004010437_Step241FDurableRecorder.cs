using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241FDurableRecorder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RecordingFenceToken",
                table: "artimation_definitions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "artimation_recording_sessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipeDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    DraftConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    ContextJson = table.Column<string>(type: "jsonb", nullable: false),
                    ContextFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    SnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    SnapshotFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CompiledRecipeJson = table.Column<string>(type: "jsonb", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_recording_sessions", x => x.Id);
                    table.CheckConstraint("CK_artimation_recording_completion", "(\"State\" = 'Completed' AND \"CompiledRecipeJson\" IS NOT NULL) OR (\"State\" <> 'Completed' AND \"CompiledRecipeJson\" IS NULL)");
                    table.CheckConstraint("CK_artimation_recording_deadline", "\"ExpiresAtUtc\" > \"CreatedAtUtc\" AND \"ExpiresAtUtc\" <= \"CreatedAtUtc\" + interval '15 minutes'");
                    table.CheckConstraint("CK_artimation_recording_state", "\"State\" IN ('Recording','Completed','Cancelled')");
                    table.ForeignKey(
                        name: "FK_artimation_recording_sessions_artimation_connection_version~",
                        column: x => x.ConnectionVersionId,
                        principalTable: "artimation_connection_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_recording_sessions_artimation_connections_Connec~",
                        column: x => x.ConnectionId,
                        principalTable: "artimation_connections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_recording_sessions_artimation_definitions_Recipe~",
                        column: x => x.RecipeDefinitionId,
                        principalTable: "artimation_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recording_sessions_ConnectionId",
                table: "artimation_recording_sessions",
                column: "ConnectionId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recording_sessions_ConnectionVersionId",
                table: "artimation_recording_sessions",
                column: "ConnectionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recording_sessions_OwnerOrganizationId_ActorUser~",
                table: "artimation_recording_sessions",
                columns: new[] { "OwnerOrganizationId", "ActorUserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recording_sessions_RecipeDefinitionId_ActorUserId",
                table: "artimation_recording_sessions",
                columns: new[] { "RecipeDefinitionId", "ActorUserId" },
                unique: true,
                filter: "\"State\" = 'Recording'");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recording_sessions_RecipeDefinitionId_State",
                table: "artimation_recording_sessions",
                columns: new[] { "RecipeDefinitionId", "State" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artimation_recording_sessions");

            migrationBuilder.DropColumn(
                name: "RecordingFenceToken",
                table: "artimation_definitions");
        }
    }
}
