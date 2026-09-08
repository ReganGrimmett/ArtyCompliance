using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step236IRichTextImagePreviewDerivatives : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "PreviewBytes",
                table: "organization_artifact_rich_text_assets",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviewContentType",
                table: "organization_artifact_rich_text_assets",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviewErrorCode",
                table: "organization_artifact_rich_text_assets",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviewErrorMessage",
                table: "organization_artifact_rich_text_assets",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PreviewGeneratedAtUtc",
                table: "organization_artifact_rich_text_assets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PreviewGenerationStartedAtUtc",
                table: "organization_artifact_rich_text_assets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PreviewGenerationToken",
                table: "organization_artifact_rich_text_assets",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PreviewHeight",
                table: "organization_artifact_rich_text_assets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviewObjectVersion",
                table: "organization_artifact_rich_text_assets",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviewSha256",
                table: "organization_artifact_rich_text_assets",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviewStatus",
                table: "organization_artifact_rich_text_assets",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviewStorageObjectKey",
                table: "organization_artifact_rich_text_assets",
                type: "character varying(900)",
                maxLength: 900,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PreviewWidth",
                table: "organization_artifact_rich_text_assets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_org_artifact_rich_text_asset_preview",
                table: "organization_artifact_rich_text_assets",
                sql: "(\"PreviewBytes\" IS NULL OR \"PreviewBytes\" > 0) AND (\"PreviewWidth\" IS NULL OR \"PreviewWidth\" > 0) AND (\"PreviewHeight\" IS NULL OR \"PreviewHeight\" > 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_org_artifact_rich_text_asset_preview",
                table: "organization_artifact_rich_text_assets");

            migrationBuilder.DropColumn(
                name: "PreviewBytes",
                table: "organization_artifact_rich_text_assets");

            migrationBuilder.DropColumn(
                name: "PreviewContentType",
                table: "organization_artifact_rich_text_assets");

            migrationBuilder.DropColumn(
                name: "PreviewErrorCode",
                table: "organization_artifact_rich_text_assets");

            migrationBuilder.DropColumn(
                name: "PreviewErrorMessage",
                table: "organization_artifact_rich_text_assets");

            migrationBuilder.DropColumn(
                name: "PreviewGeneratedAtUtc",
                table: "organization_artifact_rich_text_assets");

            migrationBuilder.DropColumn(
                name: "PreviewGenerationStartedAtUtc",
                table: "organization_artifact_rich_text_assets");

            migrationBuilder.DropColumn(
                name: "PreviewGenerationToken",
                table: "organization_artifact_rich_text_assets");

            migrationBuilder.DropColumn(
                name: "PreviewHeight",
                table: "organization_artifact_rich_text_assets");

            migrationBuilder.DropColumn(
                name: "PreviewObjectVersion",
                table: "organization_artifact_rich_text_assets");

            migrationBuilder.DropColumn(
                name: "PreviewSha256",
                table: "organization_artifact_rich_text_assets");

            migrationBuilder.DropColumn(
                name: "PreviewStatus",
                table: "organization_artifact_rich_text_assets");

            migrationBuilder.DropColumn(
                name: "PreviewStorageObjectKey",
                table: "organization_artifact_rich_text_assets");

            migrationBuilder.DropColumn(
                name: "PreviewWidth",
                table: "organization_artifact_rich_text_assets");
        }
    }
}
