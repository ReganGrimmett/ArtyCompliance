using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step174ArtifactApplicability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artifact_applicability_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequireTechnologyAssociations = table.Column<bool>(type: "boolean", nullable: false),
                    RequireServiceAgreementAssociations = table.Column<bool>(type: "boolean", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_applicability_settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "artifact_definition_applicability_rules",
                columns: table => new
                {
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    TechnologyMode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ServiceAgreementMode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_definition_applicability_rules", x => x.ArtifactDefinitionVersionId);
                    table.ForeignKey(
                        name: "FK_artifact_definition_applicability_rules_artifact_definition~",
                        column: x => x.ArtifactDefinitionVersionId,
                        principalTable: "artifact_definition_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_artifact_requirement_control_bindings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentArtifactRequirementId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkVersionIdSnapshot = table.Column<Guid>(type: "uuid", nullable: false),
                    LogicalNodeIdSnapshot = table.Column<Guid>(type: "uuid", nullable: false),
                    NodeKeySnapshot = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CodeSnapshot = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    TitleSnapshot = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_artifact_requirement_control_bindings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_requirement_control_bindings_artifact_d~",
                        column: x => x.ArtifactDefinitionVersionId,
                        principalTable: "artifact_definition_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_requirement_control_bindings_assessment~",
                        column: x => x.AssessmentArtifactRequirementId,
                        principalTable: "assessment_artifact_requirements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_requirement_control_bindings_assessmen~1",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_requirement_control_bindings_assessmen~2",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_requirement_technology_scope_rules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    LogicalNodeIdSnapshot = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_requirement_technology_scope_rules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_requirement_technology_scope_rules_assessment_fr~",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_requirement_technology_scope_rules_assessments_A~",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "in_scope_technology_definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StableKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    SourceType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsBuiltIn = table.Column<bool>(type: "boolean", nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_in_scope_technology_definitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "service_agreement_definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StableKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    SourceType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_agreement_definitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "artifact_definition_technology_applicability",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    InScopeTechnologyDefinitionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_definition_technology_applicability", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_definition_technology_applicability_artifact_defin~",
                        column: x => x.ArtifactDefinitionVersionId,
                        principalTable: "artifact_definition_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_definition_technology_applicability_in_scope_techn~",
                        column: x => x.InScopeTechnologyDefinitionId,
                        principalTable: "in_scope_technology_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_in_scope_technologies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    InScopeTechnologyDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    StableKeySnapshot = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NameSnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SourceTypeSnapshot = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OwnerOrganizationIdSnapshot = table.Column<Guid>(type: "uuid", nullable: true),
                    IsInScope = table.Column<bool>(type: "boolean", nullable: false),
                    ScopeReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    AddedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AddedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_in_scope_technologies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_in_scope_technologies_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_in_scope_technologies_in_scope_technology_defini~",
                        column: x => x.InScopeTechnologyDefinitionId,
                        principalTable: "in_scope_technology_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_requirement_technology_scope",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    LogicalNodeIdSnapshot = table.Column<Guid>(type: "uuid", nullable: false),
                    InScopeTechnologyDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    StableKeySnapshot = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NameSnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IsInScope = table.Column<bool>(type: "boolean", nullable: false),
                    ScopeReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_requirement_technology_scope", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_requirement_technology_scope_assessment_framewor~",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_requirement_technology_scope_assessments_Assessm~",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_requirement_technology_scope_in_scope_technology~",
                        column: x => x.InScopeTechnologyDefinitionId,
                        principalTable: "in_scope_technology_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_definition_service_agreement_applicability",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceAgreementDefinitionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_definition_service_agreement_applicability", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_definition_service_agreement_applicability_artifac~",
                        column: x => x.ArtifactDefinitionVersionId,
                        principalTable: "artifact_definition_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_definition_service_agreement_applicability_service~",
                        column: x => x.ServiceAgreementDefinitionId,
                        principalTable: "service_agreement_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_service_agreements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceAgreementDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    StableKeySnapshot = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NameSnapshot = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    SourceTypeSnapshot = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OwnerOrganizationIdSnapshot = table.Column<Guid>(type: "uuid", nullable: false),
                    ScopeReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    AddedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AddedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_service_agreements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_service_agreements_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_service_agreements_service_agreement_definitions~",
                        column: x => x.ServiceAgreementDefinitionId,
                        principalTable: "service_agreement_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

                        // Step 174 controlled legacy Artifact Definition applicability backfill.
            //
            // Explicitly preserve fail-closed semantics:
            // ambiguous, framework-wide, stale, container-node, or otherwise
            // invalid historical mappings receive no applicability rule.
            migrationBuilder.Sql(
                """
                INSERT INTO artifact_definition_applicability_rules
                    (
                        "ArtifactDefinitionVersionId",
                        "TechnologyMode",
                        "ServiceAgreementMode"
                    )
                SELECT
                    adv."Id",
                    'Unrestricted',
                    'Unrestricted'
                FROM artifact_definition_versions AS adv
                WHERE
                    NOT EXISTS (
                        SELECT 1
                        FROM artifact_definition_applicability_rules AS existing_rule
                        WHERE
                            existing_rule."ArtifactDefinitionVersionId" =
                                adv."Id"
                    )
                    AND EXISTS (
                        SELECT 1
                        FROM artifact_definition_framework_mappings AS existing_mapping
                        WHERE
                            existing_mapping."ArtifactDefinitionVersionId" =
                                adv."Id"
                    )
                    AND NOT EXISTS (
                        SELECT 1
                        FROM artifact_definition_framework_mappings AS mapping
                        LEFT JOIN framework_versions AS framework_version
                            ON
                                framework_version."Id" =
                                    mapping."FrameworkVersionId"
                                AND framework_version."FrameworkId" =
                                    mapping."FrameworkId"
                        LEFT JOIN framework_nodes AS node
                            ON
                                node."FrameworkVersionId" =
                                    mapping."FrameworkVersionId"
                                AND node."LogicalNodeId" =
                                    mapping."LogicalNodeId"
                        WHERE
                            mapping."ArtifactDefinitionVersionId" =
                                adv."Id"
                            AND (
                                mapping."MappingScope" <> 'Node'
                                OR mapping."LogicalNodeId" IS NULL
                                OR framework_version."Id" IS NULL
                                OR node."Id" IS NULL
                                OR node."IsAssessable" = FALSE
                                OR node."CanonicalType" NOT IN (
                                    'Control',
                                    'Requirement'
                                )
                            )
                    )
                ON CONFLICT ("ArtifactDefinitionVersionId") DO NOTHING;
                """);
migrationBuilder.CreateIndex(
                name: "IX_artifact_applicability_settings_TargetOrganizationId",
                table: "artifact_applicability_settings",
                column: "TargetOrganizationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_service_agreement_applicability_Artifac~",
                table: "artifact_definition_service_agreement_applicability",
                columns: new[] { "ArtifactDefinitionVersionId", "ServiceAgreementDefinitionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_service_agreement_applicability_Service~",
                table: "artifact_definition_service_agreement_applicability",
                column: "ServiceAgreementDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_technology_applicability_ArtifactDefini~",
                table: "artifact_definition_technology_applicability",
                columns: new[] { "ArtifactDefinitionVersionId", "InScopeTechnologyDefinitionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_definition_technology_applicability_InScopeTechnol~",
                table: "artifact_definition_technology_applicability",
                column: "InScopeTechnologyDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_requirement_control_bindings_ArtifactDe~",
                table: "assessment_artifact_requirement_control_bindings",
                column: "ArtifactDefinitionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_requirement_control_bindings_Assessmen~1",
                table: "assessment_artifact_requirement_control_bindings",
                columns: new[] { "AssessmentArtifactRequirementId", "AssessmentFrameworkNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_requirement_control_bindings_Assessmen~2",
                table: "assessment_artifact_requirement_control_bindings",
                columns: new[] { "AssessmentId", "LogicalNodeIdSnapshot" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_requirement_control_bindings_Assessment~",
                table: "assessment_artifact_requirement_control_bindings",
                column: "AssessmentFrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_in_scope_technologies_AssessmentId_InScopeTechno~",
                table: "assessment_in_scope_technologies",
                columns: new[] { "AssessmentId", "InScopeTechnologyDefinitionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_in_scope_technologies_InScopeTechnologyDefinitio~",
                table: "assessment_in_scope_technologies",
                column: "InScopeTechnologyDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_requirement_technology_scope_AssessmentFramework~",
                table: "assessment_requirement_technology_scope",
                column: "AssessmentFrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_requirement_technology_scope_AssessmentId_Assess~",
                table: "assessment_requirement_technology_scope",
                columns: new[] { "AssessmentId", "AssessmentFrameworkNodeId", "InScopeTechnologyDefinitionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_requirement_technology_scope_AssessmentId_Logica~",
                table: "assessment_requirement_technology_scope",
                columns: new[] { "AssessmentId", "LogicalNodeIdSnapshot" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_requirement_technology_scope_InScopeTechnologyDe~",
                table: "assessment_requirement_technology_scope",
                column: "InScopeTechnologyDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_requirement_technology_scope_rules_AssessmentFra~",
                table: "assessment_requirement_technology_scope_rules",
                column: "AssessmentFrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_requirement_technology_scope_rules_AssessmentId_~",
                table: "assessment_requirement_technology_scope_rules",
                columns: new[] { "AssessmentId", "AssessmentFrameworkNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_requirement_technology_scope_rules_AssessmentId~1",
                table: "assessment_requirement_technology_scope_rules",
                columns: new[] { "AssessmentId", "LogicalNodeIdSnapshot" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_service_agreements_AssessmentId_ServiceAgreement~",
                table: "assessment_service_agreements",
                columns: new[] { "AssessmentId", "ServiceAgreementDefinitionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_service_agreements_ServiceAgreementDefinitionId",
                table: "assessment_service_agreements",
                column: "ServiceAgreementDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_in_scope_technology_definitions_OwnerOrganizationId",
                table: "in_scope_technology_definitions",
                column: "OwnerOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_in_scope_technology_definitions_TargetOrganizationId_IsEnab~",
                table: "in_scope_technology_definitions",
                columns: new[] { "TargetOrganizationId", "IsEnabled", "IsArchived" });

            migrationBuilder.CreateIndex(
                name: "IX_in_scope_technology_definitions_TargetOrganizationId_Stable~",
                table: "in_scope_technology_definitions",
                columns: new[] { "TargetOrganizationId", "StableKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_service_agreement_definitions_OwnerOrganizationId",
                table: "service_agreement_definitions",
                column: "OwnerOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_service_agreement_definitions_TargetOrganizationId_IsEnable~",
                table: "service_agreement_definitions",
                columns: new[] { "TargetOrganizationId", "IsEnabled", "IsArchived" });

            migrationBuilder.CreateIndex(
                name: "IX_service_agreement_definitions_TargetOrganizationId_StableKey",
                table: "service_agreement_definitions",
                columns: new[] { "TargetOrganizationId", "StableKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artifact_applicability_settings");

            migrationBuilder.DropTable(
                name: "artifact_definition_applicability_rules");

            migrationBuilder.DropTable(
                name: "artifact_definition_service_agreement_applicability");

            migrationBuilder.DropTable(
                name: "artifact_definition_technology_applicability");

            migrationBuilder.DropTable(
                name: "assessment_artifact_requirement_control_bindings");

            migrationBuilder.DropTable(
                name: "assessment_in_scope_technologies");

            migrationBuilder.DropTable(
                name: "assessment_requirement_technology_scope");

            migrationBuilder.DropTable(
                name: "assessment_requirement_technology_scope_rules");

            migrationBuilder.DropTable(
                name: "assessment_service_agreements");

            migrationBuilder.DropTable(
                name: "in_scope_technology_definitions");

            migrationBuilder.DropTable(
                name: "service_agreement_definitions");
        }
    }
}
