using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241KArtifactExecutionOrigin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artifact_artimation_origins",
                columns: table => new
                {
                    ArtifactDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_artimation_origins", x => x.ArtifactDefinitionId);
                    table.CheckConstraint("ck_artifact_artimation_origin_identity", "\"ArtifactDefinitionId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"ArtifactId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"TargetOrganizationId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"CreatedByUserId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"ActorOrganizationId\" = \"TargetOrganizationId\"");
                    table.ForeignKey(
                        name: "FK_artifact_artimation_origins_artifact_definitions_ArtifactDe~",
                        column: x => x.ArtifactDefinitionId,
                        principalTable: "artifact_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_artimation_origins_artifacts_ArtifactId",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_artimation_origins_ArtifactId",
                table: "artifact_artimation_origins",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_artimation_origins_TargetOrganizationId_ArtifactId",
                table: "artifact_artimation_origins",
                columns: new[] { "TargetOrganizationId", "ArtifactId" });
            // No inference from keys/configuration alone. Recover only an exact authorized publication
            // audit linked to its immutable Definition/Recipe version and existing Target-owned Artifact.
            migrationBuilder.Sql("""
                INSERT INTO artifact_artimation_origins
                    ("ArtifactDefinitionId", "ArtifactId", "TargetOrganizationId", "CreatedAtUtc", "CreatedByUserId", "ActorOrganizationId")
                SELECT DISTINCT ON (definition."Id") definition."Id", artifact."Id", audit."TargetOrganizationId",
                    audit."OccurredAtUtc", audit."UserId", audit."ActorOrganizationId"
                FROM artimation_audit_events audit
                CROSS JOIN LATERAL (
                    SELECT CASE WHEN audit."MetadataJson" ->> 'artifactId' ~ '^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$'
                        THEN (audit."MetadataJson" ->> 'artifactId')::uuid END AS artifact_id,
                        CASE WHEN audit."MetadataJson" ->> 'artifactDefinitionId' ~ '^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$'
                        THEN (audit."MetadataJson" ->> 'artifactDefinitionId')::uuid END AS definition_id,
                        CASE WHEN audit."MetadataJson" ->> 'artifactDefinitionVersionId' ~ '^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$'
                        THEN (audit."MetadataJson" ->> 'artifactDefinitionVersionId')::uuid END AS version_id
                ) proof
                JOIN artifacts artifact ON artifact."Id" = proof.artifact_id
                    AND artifact."OwnerOrganizationId" = audit."TargetOrganizationId" AND artifact."OwnershipKind" = 'Organization'
                JOIN artifact_definitions definition ON definition."Id" = proof.definition_id
                    AND definition."SourceType" = 'Customer' AND definition."SourceOrganizationId" = audit."TargetOrganizationId"
                    AND definition."Key" = 'artifact.' || replace(artifact."Id"::text, '-', '') || '.automation'
                JOIN artifact_definition_versions version ON version."Id" = proof.version_id AND version."ArtifactDefinitionId" = definition."Id"
                    AND version."ArtimationDefinitionId" = audit."ArtimationDefinitionId" AND version."ArtimationVersionId" = audit."ArtimationVersionId"
                    AND audit."MetadataJson" ->> 'recipeVersionId' = version."ArtimationVersionId"::text
                WHERE audit."EventType" = 'artimation.artifact_binding.published' AND audit."UserId" IS NOT NULL
                    AND audit."UserId" <> '00000000-0000-0000-0000-000000000000'::uuid
                    AND audit."ActorOrganizationId" = audit."TargetOrganizationId"
                ORDER BY definition."Id", audit."OccurredAtUtc", audit."Id"
                ON CONFLICT ("ArtifactDefinitionId") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artifact_artimation_origins");
        }
    }
}
