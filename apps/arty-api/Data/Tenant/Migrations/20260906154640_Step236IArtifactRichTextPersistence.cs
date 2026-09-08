using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step236IArtifactRichTextPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CollectionInstructionsJson",
                table: "organization_artifact_configurations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CollectionInstructionsSchemaVersion",
                table: "organization_artifact_configurations",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewerGuidanceJson",
                table: "organization_artifact_configurations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReviewerGuidanceSchemaVersion",
                table: "organization_artifact_configurations",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DescriptionJson",
                table: "artifacts",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DescriptionSchemaVersion",
                table: "artifacts",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_organization_artifact_configuration_collection_rich_text_sc~",
                table: "organization_artifact_configurations",
                sql: "\"CollectionInstructionsSchemaVersion\" IS NULL OR \"CollectionInstructionsSchemaVersion\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_organization_artifact_configuration_reviewer_rich_text_sche~",
                table: "organization_artifact_configurations",
                sql: "\"ReviewerGuidanceSchemaVersion\" IS NULL OR \"ReviewerGuidanceSchemaVersion\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_artifacts_description_rich_text_schema",
                table: "artifacts",
                sql: "\"DescriptionSchemaVersion\" IS NULL OR \"DescriptionSchemaVersion\" > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_organization_artifact_configuration_collection_rich_text_sc~",
                table: "organization_artifact_configurations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_organization_artifact_configuration_reviewer_rich_text_sche~",
                table: "organization_artifact_configurations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_artifacts_description_rich_text_schema",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "CollectionInstructionsJson",
                table: "organization_artifact_configurations");

            migrationBuilder.DropColumn(
                name: "CollectionInstructionsSchemaVersion",
                table: "organization_artifact_configurations");

            migrationBuilder.DropColumn(
                name: "ReviewerGuidanceJson",
                table: "organization_artifact_configurations");

            migrationBuilder.DropColumn(
                name: "ReviewerGuidanceSchemaVersion",
                table: "organization_artifact_configurations");

            migrationBuilder.DropColumn(
                name: "DescriptionJson",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "DescriptionSchemaVersion",
                table: "artifacts");
        }
    }
}
