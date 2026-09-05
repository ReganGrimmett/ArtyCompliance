using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step235D23ArtifactTypeDefinitions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artifact_type_definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Scope = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    StableKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_type_definitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "artifact_type_audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactTypeDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    MetadataJson = table.Column<string>(type: "jsonb", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_type_audit_events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_type_audit_events_artifact_type_definitions_Artifa~",
                        column: x => x.ArtifactTypeDefinitionId,
                        principalTable: "artifact_type_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_type_audit_events_ArtifactTypeDefinitionId_Occurre~",
                table: "artifact_type_audit_events",
                columns: new[] { "ArtifactTypeDefinitionId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_type_audit_events_TargetOrganizationId_OccurredAtU~",
                table: "artifact_type_audit_events",
                columns: new[] { "TargetOrganizationId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_type_definitions_OwnerOrganizationId_Scope_IsActive",
                table: "artifact_type_definitions",
                columns: new[] { "OwnerOrganizationId", "Scope", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_type_definitions_TargetOrganizationId_Scope_IsActi~",
                table: "artifact_type_definitions",
                columns: new[] { "TargetOrganizationId", "Scope", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_type_definitions_TargetOrganizationId_StableKey",
                table: "artifact_type_definitions",
                columns: new[] { "TargetOrganizationId", "StableKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artifact_type_audit_events");

            migrationBuilder.DropTable(
                name: "artifact_type_definitions");
        }
    }
}
