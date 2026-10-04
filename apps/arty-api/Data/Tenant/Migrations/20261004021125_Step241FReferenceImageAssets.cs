using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241FReferenceImageAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artimation_reference_images",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipeDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordingSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CaptureOrdinal = table.Column<int>(type: "integer", nullable: false),
                    NodeId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    VersionJson = table.Column<string>(type: "jsonb", nullable: false),
                    VersionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    Bytes = table.Column<int>(type: "integer", nullable: false),
                    Sha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    Width = table.Column<int>(type: "integer", nullable: false),
                    Height = table.Column<int>(type: "integer", nullable: false),
                    StorageBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    StorageBindingFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    StorageObjectKey = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    ProviderSessionId = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    ProviderETag = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    ObjectVersion = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_reference_images", x => x.Id);
                    table.CheckConstraint("CK_artimation_reference_image_bounds", "\"CaptureOrdinal\" BETWEEN 1 AND 200 AND \"Bytes\" BETWEEN 45 AND 4194304 AND \"Width\" BETWEEN 1 AND 3840 AND \"Height\" BETWEEN 1 AND 2160");
                    table.CheckConstraint("CK_artimation_reference_image_deadline", "\"ExpiresAtUtc\" > \"CreatedAtUtc\" AND \"ExpiresAtUtc\" <= \"CreatedAtUtc\" + interval '15 minutes'");
                    table.CheckConstraint("CK_artimation_reference_image_ready", "(\"State\" = 'Ready' AND \"CompletedAtUtc\" IS NOT NULL AND \"ProviderSessionId\" IS NOT NULL AND \"ProviderETag\" IS NOT NULL AND \"CompletedAtUtc\" >= \"CreatedAtUtc\" AND \"CompletedAtUtc\" <= \"ExpiresAtUtc\") OR (\"State\" <> 'Ready' AND \"CompletedAtUtc\" IS NULL)");
                    table.CheckConstraint("CK_artimation_reference_image_state", "\"State\" IN ('Created','Uploading','Completing','Ready','Aborted')");
                    table.ForeignKey(
                        name: "FK_artimation_reference_images_artimation_definitions_RecipeDe~",
                        column: x => x.RecipeDefinitionId,
                        principalTable: "artimation_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_reference_images_artimation_recording_sessions_R~",
                        column: x => x.RecordingSessionId,
                        principalTable: "artimation_recording_sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_recipe_reference_image_bindings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipeVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ImageVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    NodeId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ImageFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_recipe_reference_image_bindings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_recipe_reference_image_bindings_artimation_refer~",
                        column: x => x.ImageVersionId,
                        principalTable: "artimation_reference_images",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_recipe_reference_image_bindings_artimation_versi~",
                        column: x => x.RecipeVersionId,
                        principalTable: "artimation_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_reference_image_bindings_ImageVersionId",
                table: "artimation_recipe_reference_image_bindings",
                column: "ImageVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_reference_image_bindings_RecipeVersionId_~",
                table: "artimation_recipe_reference_image_bindings",
                columns: new[] { "RecipeVersionId", "NodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_reference_images_OwnerOrganizationId_RecipeDefin~",
                table: "artimation_reference_images",
                columns: new[] { "OwnerOrganizationId", "RecipeDefinitionId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_reference_images_RecipeDefinitionId_CreatedAtUtc",
                table: "artimation_reference_images",
                columns: new[] { "RecipeDefinitionId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_reference_images_RecordingSessionId_CaptureOrdin~",
                table: "artimation_reference_images",
                columns: new[] { "RecordingSessionId", "CaptureOrdinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_reference_images_StorageObjectKey",
                table: "artimation_reference_images",
                column: "StorageObjectKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artimation_recipe_reference_image_bindings");

            migrationBuilder.DropTable(
                name: "artimation_reference_images");
        }
    }
}
