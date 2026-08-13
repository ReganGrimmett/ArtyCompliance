using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step159ArtifactDefinitionFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artifact_definition_audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ArtifactDefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    MetadataJson = table.Column<string>(type: "jsonb", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_definition_audit_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "artifact_definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SourceType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    SourceOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DraftDefinitionJson = table.Column<string>(type: "jsonb", nullable: true),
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
                    table.PrimaryKey("PK_artifact_definitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "artifact_definition_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ArtifactType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    RequirementLevel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CollectionMethod = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CollectionInstructions = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: true),
                    ExpectedEvidenceMetadataJson = table.Column<string>(type: "jsonb", nullable: false),
                    CustomFieldSchemaRegistryId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomFieldSchemaVersionNumber = table.Column<int>(type: "integer", nullable: true),
                    ArtimationDefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtimationVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    EffectiveFromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EffectiveToUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Fingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    PublishedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    PublishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_definition_versions", x => x.Id);
                    table.UniqueConstraint("AK_artifact_definition_versions_Id_ArtifactDefinitionId", x => new { x.Id, x.ArtifactDefinitionId });
                    table.ForeignKey(
                        name: "FK_artifact_definition_versions_artifact_definitions_ArtifactD~",
                        column: x => x.ArtifactDefinitionId,
                        principalTable: "artifact_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_definition_framework_mappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkId = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    LogicalNodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    MappingScope = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_definition_framework_mappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_definition_framework_mappings_artifact_definition_~",
                        column: x => x.ArtifactDefinitionVersionId,
                        principalTable: "artifact_definition_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_definition_relationships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RelationshipType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_definition_relationships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_definition_relationships_artifact_definition_versi~",
                        column: x => x.ArtifactDefinitionVersionId,
                        principalTable: "artifact_definition_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_artifact_requirements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: true),
                    DefinitionKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    ArtifactType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    RequirementLevel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CollectionMethod = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CollectionInstructions = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: true),
                    ExpectedEvidenceMetadataJson = table.Column<string>(type: "jsonb", nullable: false),
                    CustomFieldSchemaRegistryId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomFieldSchemaVersionNumber = table.Column<int>(type: "integer", nullable: true),
                    ArtimationDefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtimationVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MaterializedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SatisfiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_artifact_requirements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_requirements_artifact_definition_versio~",
                        columns: x => new { x.ArtifactDefinitionVersionId, x.ArtifactDefinitionId },
                        principalTable: "artifact_definition_versions",
                        principalColumns: new[] { "Id", "ArtifactDefinitionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_requirements_artifact_definitions_Artif~",
                        column: x => x.ArtifactDefinitionId,
                        principalTable: "artifact_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_requirements_artifacts_ArtifactId",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_requirements_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_audit_events_ArtifactDefinitionId",
                table: "artifact_definition_audit_events",
                column: "ArtifactDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_audit_events_ArtifactDefinitionId_Occur~",
                table: "artifact_definition_audit_events",
                columns: new[] { "ArtifactDefinitionId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_audit_events_ArtifactDefinitionVersionId",
                table: "artifact_definition_audit_events",
                column: "ArtifactDefinitionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_audit_events_AssessmentId",
                table: "artifact_definition_audit_events",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_audit_events_OccurredAtUtc",
                table: "artifact_definition_audit_events",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_audit_events_UserId",
                table: "artifact_definition_audit_events",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_framework_mappings_ArtifactDefinitionVe~",
                table: "artifact_definition_framework_mappings",
                columns: new[] { "ArtifactDefinitionVersionId", "FrameworkId", "FrameworkVersionId", "MappingScope", "LogicalNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_framework_mappings_FrameworkVersionId",
                table: "artifact_definition_framework_mappings",
                column: "FrameworkVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_framework_mappings_LogicalNodeId",
                table: "artifact_definition_framework_mappings",
                column: "LogicalNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_relationships_ArtifactDefinitionVersion~",
                table: "artifact_definition_relationships",
                columns: new[] { "ArtifactDefinitionVersionId", "RelationshipType", "TargetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_relationships_RelationshipType_TargetId",
                table: "artifact_definition_relationships",
                columns: new[] { "RelationshipType", "TargetId" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_versions_ArtifactDefinitionId_Fingerpri~",
                table: "artifact_definition_versions",
                columns: new[] { "ArtifactDefinitionId", "Fingerprint" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_versions_ArtifactDefinitionId_VersionNu~",
                table: "artifact_definition_versions",
                columns: new[] { "ArtifactDefinitionId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_versions_ArtifactType",
                table: "artifact_definition_versions",
                column: "ArtifactType");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_versions_ArtimationVersionId",
                table: "artifact_definition_versions",
                column: "ArtimationVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_versions_CollectionMethod",
                table: "artifact_definition_versions",
                column: "CollectionMethod");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_versions_CustomFieldSchemaRegistryId",
                table: "artifact_definition_versions",
                column: "CustomFieldSchemaRegistryId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_versions_EffectiveFromUtc_EffectiveToUtc",
                table: "artifact_definition_versions",
                columns: new[] { "EffectiveFromUtc", "EffectiveToUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_versions_RequirementLevel",
                table: "artifact_definition_versions",
                column: "RequirementLevel");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definitions_Key",
                table: "artifact_definitions",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definitions_SourceType_SourceOrganizationId",
                table: "artifact_definitions",
                columns: new[] { "SourceType", "SourceOrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definitions_Status",
                table: "artifact_definitions",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_requirements_ArtifactDefinitionId",
                table: "assessment_artifact_requirements",
                column: "ArtifactDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_requirements_ArtifactDefinitionVersionI~",
                table: "assessment_artifact_requirements",
                columns: new[] { "ArtifactDefinitionVersionId", "ArtifactDefinitionId" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_requirements_ArtifactDefinitionVersionId",
                table: "assessment_artifact_requirements",
                column: "ArtifactDefinitionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_requirements_ArtifactId",
                table: "assessment_artifact_requirements",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_requirements_AssessmentId_ArtifactDefin~",
                table: "assessment_artifact_requirements",
                columns: new[] { "AssessmentId", "ArtifactDefinitionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_requirements_Status",
                table: "assessment_artifact_requirements",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artifact_definition_audit_events");

            migrationBuilder.DropTable(
                name: "artifact_definition_framework_mappings");

            migrationBuilder.DropTable(
                name: "artifact_definition_relationships");

            migrationBuilder.DropTable(
                name: "assessment_artifact_requirements");

            migrationBuilder.DropTable(
                name: "artifact_definition_versions");

            migrationBuilder.DropTable(
                name: "artifact_definitions");
        }
    }
}
