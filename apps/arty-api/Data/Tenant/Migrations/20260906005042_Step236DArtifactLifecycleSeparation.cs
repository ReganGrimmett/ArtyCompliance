using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step236DArtifactLifecycleSeparation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "artifacts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

                        // STEP236D_LEGACY_ARCHIVE_BACKFILL
            migrationBuilder.Sql(
                """
                UPDATE "artifacts"
                SET
                    "IsArchived" = TRUE,
                    "IsDeleted" = FALSE,
                    "DeletedAtUtc" = NULL
                WHERE
                    "IsDeleted" = TRUE AND
                    "Status" = 'Archived';
                """);
migrationBuilder.CreateIndex(
                name: "IX_artifacts_IsArchived",
                table: "artifacts",
                column: "IsArchived");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
                        // STEP236D_LEGACY_ARCHIVE_ROLLBACK
            migrationBuilder.Sql(
                """
                UPDATE "artifacts"
                SET
                    "IsDeleted" = TRUE,
                    "DeletedAtUtc" = COALESCE(
                        "DeletedAtUtc",
                        CURRENT_TIMESTAMP)
                WHERE
                    "IsArchived" = TRUE;
                """);
migrationBuilder.DropIndex(
                name: "IX_artifacts_IsArchived",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "artifacts");
        }
    }
}
