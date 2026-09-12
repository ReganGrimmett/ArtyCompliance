using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step238ECmmcAuthoritativeSourceFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Discussion",
                table: "framework_nodes",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DiscussionSourcePage",
                table: "framework_nodes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FurtherDiscussion",
                table: "framework_nodes",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FurtherDiscussionSourcePageEnd",
                table: "framework_nodes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FurtherDiscussionSourcePageStart",
                table: "framework_nodes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ObjectiveSourcePage",
                table: "framework_nodes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceDocument",
                table: "framework_nodes",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourcePageEnd",
                table: "framework_nodes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourcePageStart",
                table: "framework_nodes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourcePublication",
                table: "framework_nodes",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceReference",
                table: "framework_nodes",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceSha256",
                table: "framework_nodes",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceUrl",
                table: "framework_nodes",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceVersion",
                table: "framework_nodes",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Discussion",
                table: "framework_nodes");

            migrationBuilder.DropColumn(
                name: "DiscussionSourcePage",
                table: "framework_nodes");

            migrationBuilder.DropColumn(
                name: "FurtherDiscussion",
                table: "framework_nodes");

            migrationBuilder.DropColumn(
                name: "FurtherDiscussionSourcePageEnd",
                table: "framework_nodes");

            migrationBuilder.DropColumn(
                name: "FurtherDiscussionSourcePageStart",
                table: "framework_nodes");

            migrationBuilder.DropColumn(
                name: "ObjectiveSourcePage",
                table: "framework_nodes");

            migrationBuilder.DropColumn(
                name: "SourceDocument",
                table: "framework_nodes");

            migrationBuilder.DropColumn(
                name: "SourcePageEnd",
                table: "framework_nodes");

            migrationBuilder.DropColumn(
                name: "SourcePageStart",
                table: "framework_nodes");

            migrationBuilder.DropColumn(
                name: "SourcePublication",
                table: "framework_nodes");

            migrationBuilder.DropColumn(
                name: "SourceReference",
                table: "framework_nodes");

            migrationBuilder.DropColumn(
                name: "SourceSha256",
                table: "framework_nodes");

            migrationBuilder.DropColumn(
                name: "SourceUrl",
                table: "framework_nodes");

            migrationBuilder.DropColumn(
                name: "SourceVersion",
                table: "framework_nodes");
        }
    }
}
