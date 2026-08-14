using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step165TechnologyRegistry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "technology_definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StableKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Scope = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    CurrentPublishedVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    NextVersionNumber = table.Column<int>(type: "integer", nullable: false),
                    IsSystemBaseline = table.Column<bool>(type: "boolean", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    ArchivedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ArchivedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_technology_definitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "technology_registry_audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TechnologyDefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    TechnologyDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssessmentTechnologyId = table.Column<Guid>(type: "uuid", nullable: true),
                    EventType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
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
                    table.PrimaryKey("PK_technology_registry_audit_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "technology_taxonomy_values",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    Scope = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsSystemBaseline = table.Column<bool>(type: "boolean", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_technology_taxonomy_values", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "technology_definition_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TechnologyDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    State = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Vendor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Product = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CategoryKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TypeKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    CustomFieldSchemaId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomFieldSchemaVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomFieldsJson = table.Column<string>(type: "jsonb", nullable: false),
                    Fingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    PublishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PublishedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_technology_definition_versions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_technology_definition_versions_technology_definitions_Techn~",
                        column: x => x.TechnologyDefinitionId,
                        principalTable: "technology_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "technology_connector_capabilities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TechnologyDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectorKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CapabilityKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CapabilityType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Direction = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MinimumEdition = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    MetadataJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_technology_connector_capabilities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_technology_connector_capabilities_technology_definition_ver~",
                        column: x => x.TechnologyDefinitionVersionId,
                        principalTable: "technology_definition_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "technology_mappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TechnologyDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    MappingType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    LogicalNodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReferenceMode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_technology_mappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_technology_mappings_technology_definition_versions_Technolo~",
                        column: x => x.TechnologyDefinitionVersionId,
                        principalTable: "technology_definition_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "technology_service_offerings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TechnologyDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CloudEnvironment = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ServiceModel = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OfferingName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Availability = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MetadataJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_technology_service_offerings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_technology_service_offerings_technology_definition_versions~",
                        column: x => x.TechnologyDefinitionVersionId,
                        principalTable: "technology_definition_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_technologies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    TechnologyDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    TechnologyDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    TechnologyServiceOfferingId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsInScope = table.Column<bool>(type: "boolean", nullable: false),
                    DisplayNameSnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    VendorSnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CategoryKeySnapshot = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TypeKeySnapshot = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CloudEnvironmentSnapshot = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    ScopeReason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    AddedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AddedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_technologies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_technologies_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_technologies_technology_definition_versions_Tech~",
                        column: x => x.TechnologyDefinitionVersionId,
                        principalTable: "technology_definition_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_technologies_technology_definitions_TechnologyDe~",
                        column: x => x.TechnologyDefinitionId,
                        principalTable: "technology_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_technologies_technology_service_offerings_Techno~",
                        column: x => x.TechnologyServiceOfferingId,
                        principalTable: "technology_service_offerings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_technologies_AssessmentId_IsInScope_IsArchived",
                table: "assessment_technologies",
                columns: new[] { "AssessmentId", "IsInScope", "IsArchived" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_technologies_AssessmentId_TechnologyDefinitionId~",
                table: "assessment_technologies",
                columns: new[] { "AssessmentId", "TechnologyDefinitionId", "TechnologyDefinitionVersionId", "TechnologyServiceOfferingId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_technologies_TechnologyDefinitionId",
                table: "assessment_technologies",
                column: "TechnologyDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_technologies_TechnologyDefinitionVersionId",
                table: "assessment_technologies",
                column: "TechnologyDefinitionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_technologies_TechnologyServiceOfferingId",
                table: "assessment_technologies",
                column: "TechnologyServiceOfferingId");

            migrationBuilder.CreateIndex(
                name: "IX_technology_connector_capabilities_TechnologyDefinitionVersi~",
                table: "technology_connector_capabilities",
                columns: new[] { "TechnologyDefinitionVersionId", "ConnectorKey", "CapabilityKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_technology_definition_versions_Fingerprint",
                table: "technology_definition_versions",
                column: "Fingerprint");

            migrationBuilder.CreateIndex(
                name: "IX_technology_definition_versions_TechnologyDefinitionId_Versi~",
                table: "technology_definition_versions",
                columns: new[] { "TechnologyDefinitionId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_technology_definitions_CurrentPublishedVersionId",
                table: "technology_definitions",
                column: "CurrentPublishedVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_technology_definitions_TargetOrganizationId_Scope_IsArchived",
                table: "technology_definitions",
                columns: new[] { "TargetOrganizationId", "Scope", "IsArchived" });

            migrationBuilder.CreateIndex(
                name: "IX_technology_definitions_TargetOrganizationId_StableKey",
                table: "technology_definitions",
                columns: new[] { "TargetOrganizationId", "StableKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_technology_mappings_TechnologyDefinitionVersionId_MappingTy~",
                table: "technology_mappings",
                columns: new[] { "TechnologyDefinitionVersionId", "MappingType", "TargetId", "TargetVersionId", "LogicalNodeId", "ReferenceMode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_technology_registry_audit_events_AssessmentTechnologyId",
                table: "technology_registry_audit_events",
                column: "AssessmentTechnologyId");

            migrationBuilder.CreateIndex(
                name: "IX_technology_registry_audit_events_TargetOrganizationId_Occur~",
                table: "technology_registry_audit_events",
                columns: new[] { "TargetOrganizationId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_technology_registry_audit_events_TechnologyDefinitionId",
                table: "technology_registry_audit_events",
                column: "TechnologyDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_technology_registry_audit_events_TechnologyDefinitionVersio~",
                table: "technology_registry_audit_events",
                column: "TechnologyDefinitionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_technology_service_offerings_TechnologyDefinitionVersionId_~",
                table: "technology_service_offerings",
                columns: new[] { "TechnologyDefinitionVersionId", "CloudEnvironment", "OfferingName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_technology_taxonomy_values_TargetOrganizationId_Kind_Key",
                table: "technology_taxonomy_values",
                columns: new[] { "TargetOrganizationId", "Kind", "Key" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_technologies");

            migrationBuilder.DropTable(
                name: "technology_connector_capabilities");

            migrationBuilder.DropTable(
                name: "technology_mappings");

            migrationBuilder.DropTable(
                name: "technology_registry_audit_events");

            migrationBuilder.DropTable(
                name: "technology_taxonomy_values");

            migrationBuilder.DropTable(
                name: "technology_service_offerings");

            migrationBuilder.DropTable(
                name: "technology_definition_versions");

            migrationBuilder.DropTable(
                name: "technology_definitions");
        }
    }
}
