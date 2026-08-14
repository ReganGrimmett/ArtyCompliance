using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step160ArtifactRelationshipFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_artifact_definition_relationships_ArtifactDefinitionVersion~",
                table: "artifact_definition_relationships");

            migrationBuilder.AddColumn<Guid>(
                name: "LogicalNodeId",
                table: "artifact_definition_relationships",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceMode",
                table: "artifact_definition_relationships",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "TargetVersionId",
                table: "artifact_definition_relationships",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "artifact_relationship_replacements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RelationshipType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ReplacedTargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReplacementTargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_relationship_replacements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "assessment_artifact_relationships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentArtifactRequirementId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceDefinitionRelationshipId = table.Column<Guid>(type: "uuid", nullable: false),
                    RelationshipType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ReferenceMode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    LogicalNodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResolvedTargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResolvedTargetVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    WasReplacementResolved = table.Column<bool>(type: "boolean", nullable: false),
                    ResolvedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_artifact_relationships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_relationships_assessment_artifact_requi~",
                        column: x => x.AssessmentArtifactRequirementId,
                        principalTable: "assessment_artifact_requirements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_relationships_ArtifactDefinitionVersion~",
                table: "artifact_definition_relationships",
                columns: new[] { "ArtifactDefinitionVersionId", "RelationshipType", "TargetId", "ReferenceMode", "TargetVersionId", "LogicalNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_relationships_LogicalNodeId",
                table: "artifact_definition_relationships",
                column: "LogicalNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_relationships_TargetVersionId",
                table: "artifact_definition_relationships",
                column: "TargetVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_relationship_replacements_RelationshipType_Replac~1",
                table: "artifact_relationship_replacements",
                columns: new[] { "RelationshipType", "ReplacedTargetId", "EffectiveFromUtc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_relationship_replacements_RelationshipType_Replace~",
                table: "artifact_relationship_replacements",
                columns: new[] { "RelationshipType", "ReplacementTargetId" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_relationships_ArtifactDefinitionVersion~",
                table: "assessment_artifact_relationships",
                column: "ArtifactDefinitionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_relationships_AssessmentArtifactRequire~",
                table: "assessment_artifact_relationships",
                columns: new[] { "AssessmentArtifactRequirementId", "SourceDefinitionRelationshipId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_relationships_AssessmentId",
                table: "assessment_artifact_relationships",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_relationships_LogicalNodeId",
                table: "assessment_artifact_relationships",
                column: "LogicalNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_relationships_RelationshipType",
                table: "assessment_artifact_relationships",
                column: "RelationshipType");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_relationships_ResolvedTargetId",
                table: "assessment_artifact_relationships",
                column: "ResolvedTargetId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_relationships_TargetId",
                table: "assessment_artifact_relationships",
                column: "TargetId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artifact_relationship_replacements");

            migrationBuilder.DropTable(
                name: "assessment_artifact_relationships");

            migrationBuilder.DropIndex(
                name: "IX_artifact_definition_relationships_ArtifactDefinitionVersion~",
                table: "artifact_definition_relationships");

            migrationBuilder.DropIndex(
                name: "IX_artifact_definition_relationships_LogicalNodeId",
                table: "artifact_definition_relationships");

            migrationBuilder.DropIndex(
                name: "IX_artifact_definition_relationships_TargetVersionId",
                table: "artifact_definition_relationships");

            migrationBuilder.DropColumn(
                name: "LogicalNodeId",
                table: "artifact_definition_relationships");

            migrationBuilder.DropColumn(
                name: "ReferenceMode",
                table: "artifact_definition_relationships");

            migrationBuilder.DropColumn(
                name: "TargetVersionId",
                table: "artifact_definition_relationships");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_relationships_ArtifactDefinitionVersion~",
                table: "artifact_definition_relationships",
                columns: new[] { "ArtifactDefinitionVersionId", "RelationshipType", "TargetId" },
                unique: true);
        }
    }
}
