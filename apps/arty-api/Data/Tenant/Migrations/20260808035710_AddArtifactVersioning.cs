using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class AddArtifactVersioning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CurrentVersionId",
                table: "artifacts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAtUtc",
                table: "artifacts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "artifacts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "artifact_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    FileName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    StorageObjectKey = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256Hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    CreatedBy = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_versions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_versions_artifacts_ArtifactId",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artifacts_CurrentVersionId",
                table: "artifacts",
                column: "CurrentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifacts_IsDeleted",
                table: "artifacts",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_versions_ArtifactId",
                table: "artifact_versions",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_versions_ArtifactId_VersionNumber",
                table: "artifact_versions",
                columns: new[] { "ArtifactId", "VersionNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artifact_versions");

            migrationBuilder.DropIndex(
                name: "IX_artifacts_CurrentVersionId",
                table: "artifacts");

            migrationBuilder.DropIndex(
                name: "IX_artifacts_IsDeleted",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "CurrentVersionId",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "DeletedAtUtc",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "artifacts");
        }
    }
}
