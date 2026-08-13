using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step158SharedDefinitionPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "definition_schema_registries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TargetType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    DraftSchemaJson = table.Column<string>(type: "jsonb", nullable: true),
                    DraftBaseVersionNumber = table.Column<int>(type: "integer", nullable: true),
                    CurrentPublishedVersionNumber = table.Column<int>(type: "integer", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_definition_schema_registries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "custom_field_value_sets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DefinitionSchemaRegistryId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrentRevisionNumber = table.Column<int>(type: "integer", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_custom_field_value_sets", x => x.Id);
                    table.UniqueConstraint("AK_custom_field_value_sets_Id_DefinitionSchemaRegistryId", x => new { x.Id, x.DefinitionSchemaRegistryId });
                    table.ForeignKey(
                        name: "FK_custom_field_value_sets_definition_schema_registries_Defini~",
                        column: x => x.DefinitionSchemaRegistryId,
                        principalTable: "definition_schema_registries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "definition_schema_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DefinitionSchemaRegistryId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    TargetType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SchemaJson = table.Column<string>(type: "jsonb", nullable: false),
                    Fingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    PublishedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    PublishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_definition_schema_versions", x => x.Id);
                    table.UniqueConstraint("AK_definition_schema_versions_Id_DefinitionSchemaRegistryId", x => new { x.Id, x.DefinitionSchemaRegistryId });
                    table.ForeignKey(
                        name: "FK_definition_schema_versions_definition_schema_registries_Def~",
                        column: x => x.DefinitionSchemaRegistryId,
                        principalTable: "definition_schema_registries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "custom_field_value_revisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomFieldValueSetId = table.Column<Guid>(type: "uuid", nullable: false),
                    DefinitionSchemaRegistryId = table.Column<Guid>(type: "uuid", nullable: false),
                    DefinitionSchemaVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RevisionNumber = table.Column<int>(type: "integer", nullable: false),
                    ValuesJson = table.Column<string>(type: "jsonb", nullable: false),
                    ValuesHash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ContainsSensitiveValues = table.Column<bool>(type: "boolean", nullable: false),
                    ChangeReason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_custom_field_value_revisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_custom_field_value_revisions_custom_field_value_sets_Custom~",
                        columns: x => new { x.CustomFieldValueSetId, x.DefinitionSchemaRegistryId },
                        principalTable: "custom_field_value_sets",
                        principalColumns: new[] { "Id", "DefinitionSchemaRegistryId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_custom_field_value_revisions_definition_schema_versions_Def~",
                        columns: x => new { x.DefinitionSchemaVersionId, x.DefinitionSchemaRegistryId },
                        principalTable: "definition_schema_versions",
                        principalColumns: new[] { "Id", "DefinitionSchemaRegistryId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_custom_field_value_revisions_ChangedByUserId",
                table: "custom_field_value_revisions",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_custom_field_value_revisions_CreatedAtUtc",
                table: "custom_field_value_revisions",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_custom_field_value_revisions_CustomFieldValueSetId_Definiti~",
                table: "custom_field_value_revisions",
                columns: new[] { "CustomFieldValueSetId", "DefinitionSchemaRegistryId" });

            migrationBuilder.CreateIndex(
                name: "IX_custom_field_value_revisions_CustomFieldValueSetId_Revision~",
                table: "custom_field_value_revisions",
                columns: new[] { "CustomFieldValueSetId", "RevisionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_custom_field_value_revisions_DefinitionSchemaVersionId",
                table: "custom_field_value_revisions",
                column: "DefinitionSchemaVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_custom_field_value_revisions_DefinitionSchemaVersionId_Defi~",
                table: "custom_field_value_revisions",
                columns: new[] { "DefinitionSchemaVersionId", "DefinitionSchemaRegistryId" });

            migrationBuilder.CreateIndex(
                name: "IX_custom_field_value_sets_DefinitionSchemaRegistryId_TargetTy~",
                table: "custom_field_value_sets",
                columns: new[] { "DefinitionSchemaRegistryId", "TargetType", "TargetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_custom_field_value_sets_TargetType_TargetId",
                table: "custom_field_value_sets",
                columns: new[] { "TargetType", "TargetId" });

            migrationBuilder.CreateIndex(
                name: "IX_definition_schema_registries_Key",
                table: "definition_schema_registries",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_definition_schema_registries_Status",
                table: "definition_schema_registries",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_definition_schema_registries_TargetType",
                table: "definition_schema_registries",
                column: "TargetType");

            migrationBuilder.CreateIndex(
                name: "IX_definition_schema_versions_DefinitionSchemaRegistryId_Finge~",
                table: "definition_schema_versions",
                columns: new[] { "DefinitionSchemaRegistryId", "Fingerprint" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_definition_schema_versions_DefinitionSchemaRegistryId_Versi~",
                table: "definition_schema_versions",
                columns: new[] { "DefinitionSchemaRegistryId", "VersionNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "custom_field_value_revisions");

            migrationBuilder.DropTable(
                name: "custom_field_value_sets");

            migrationBuilder.DropTable(
                name: "definition_schema_versions");

            migrationBuilder.DropTable(
                name: "definition_schema_registries");
        }
    }
}
