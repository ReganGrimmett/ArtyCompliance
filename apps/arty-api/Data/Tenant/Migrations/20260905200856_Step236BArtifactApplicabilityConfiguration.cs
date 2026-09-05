using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step236BArtifactApplicabilityConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artifact_applicability_definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    StableKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    SelectionMode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_applicability_definitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "artifact_applicability_values",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactApplicabilityDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    StableKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_applicability_values", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_applicability_values_artifact_applicability_defini~",
                        column: x => x.ArtifactApplicabilityDefinitionId,
                        principalTable: "artifact_applicability_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_applicability_configuration_audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactApplicabilityDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactApplicabilityValueId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_artifact_applicability_configuration_audit_events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_applicability_configuration_audit_events_artifact_~",
                        column: x => x.ArtifactApplicabilityDefinitionId,
                        principalTable: "artifact_applicability_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_applicability_configuration_audit_events_artifact~1",
                        column: x => x.ArtifactApplicabilityValueId,
                        principalTable: "artifact_applicability_values",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_applicability_configuration_audit_events_Artifact~1",
                table: "artifact_applicability_configuration_audit_events",
                columns: new[] { "ArtifactApplicabilityDefinitionId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_applicability_configuration_audit_events_ArtifactA~",
                table: "artifact_applicability_configuration_audit_events",
                column: "ArtifactApplicabilityValueId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_applicability_configuration_audit_events_TargetOrg~",
                table: "artifact_applicability_configuration_audit_events",
                columns: new[] { "TargetOrganizationId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_applicability_definitions_TargetOrganizationId_IsA~",
                table: "artifact_applicability_definitions",
                columns: new[] { "TargetOrganizationId", "IsArchived", "IsActive", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_applicability_definitions_TargetOrganizationId_Sta~",
                table: "artifact_applicability_definitions",
                columns: new[] { "TargetOrganizationId", "StableKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_applicability_values_ArtifactApplicabilityDefiniti~",
                table: "artifact_applicability_values",
                columns: new[] { "ArtifactApplicabilityDefinitionId", "StableKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_applicability_values_TargetOrganizationId_Artifact~",
                table: "artifact_applicability_values",
                columns: new[] { "TargetOrganizationId", "ArtifactApplicabilityDefinitionId", "IsArchived", "IsActive", "DisplayOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artifact_applicability_configuration_audit_events");

            migrationBuilder.DropTable(
                name: "artifact_applicability_values");

            migrationBuilder.DropTable(
                name: "artifact_applicability_definitions");
        }
    }
}
