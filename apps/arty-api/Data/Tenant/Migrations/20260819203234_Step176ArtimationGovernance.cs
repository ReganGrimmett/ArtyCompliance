using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step176ArtimationGovernance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artimation_audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ArtimationDefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtimationVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExecutionBindingId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    MetadataJson = table.Column<string>(type: "jsonb", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_audit_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "artimation_connections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ServiceType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CurrentPublishedVersionNumber = table.Column<int>(type: "integer", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_connections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "artimation_definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SourceType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DraftRecipeJson = table.Column<string>(type: "jsonb", nullable: true),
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
                    table.PrimaryKey("PK_artimation_definitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "artimation_connection_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtimationConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    CloudEnvironment = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AuthenticationMode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CredentialReference = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ApprovedHostsJson = table.Column<string>(type: "jsonb", nullable: false),
                    ApprovedScopesJson = table.Column<string>(type: "jsonb", nullable: false),
                    ApprovedFileRootsJson = table.Column<string>(type: "jsonb", nullable: false),
                    ApprovedRegistryRootsJson = table.Column<string>(type: "jsonb", nullable: false),
                    MetadataJson = table.Column<string>(type: "jsonb", nullable: false),
                    Fingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    PublishedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    PublishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_connection_versions", x => x.Id);
                    table.UniqueConstraint("AK_artimation_connection_versions_Id_ArtimationConnectionId", x => new { x.Id, x.ArtimationConnectionId });
                    table.ForeignKey(
                        name: "FK_artimation_connection_versions_artimation_connections_Artim~",
                        column: x => x.ArtimationConnectionId,
                        principalTable: "artimation_connections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtimationDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    SchemaVersion = table.Column<int>(type: "integer", nullable: false),
                    RunnerType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ServiceType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    RecipeJson = table.Column<string>(type: "jsonb", nullable: false),
                    SupportedCloudEnvironmentsJson = table.Column<string>(type: "jsonb", nullable: false),
                    DestinationHostsJson = table.Column<string>(type: "jsonb", nullable: false),
                    Fingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    PublishedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    PublishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_versions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_versions_artimation_definitions_ArtimationDefini~",
                        column: x => x.ArtimationDefinitionId,
                        principalTable: "artimation_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_execution_bindings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CorrelationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    FrameworkId = table.Column<Guid>(type: "uuid", nullable: true),
                    FrameworkVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ArtifactMappingFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ArtimationDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtimationVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipeSourceType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RecipeOwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecipeFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RunnerType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ServiceType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    CloudEnvironment = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DestinationProfileFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    BindingFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    AuthorizedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_execution_bindings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_execution_bindings_artifact_definition_versions_~",
                        columns: x => new { x.ArtifactDefinitionVersionId, x.ArtifactDefinitionId },
                        principalTable: "artifact_definition_versions",
                        principalColumns: new[] { "Id", "ArtifactDefinitionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_execution_bindings_artimation_connection_version~",
                        columns: x => new { x.ConnectionVersionId, x.ConnectionId },
                        principalTable: "artimation_connection_versions",
                        principalColumns: new[] { "Id", "ArtimationConnectionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_execution_bindings_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_audit_events_ArtimationDefinitionId",
                table: "artimation_audit_events",
                column: "ArtimationDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_audit_events_AssessmentId",
                table: "artimation_audit_events",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_audit_events_ConnectionId",
                table: "artimation_audit_events",
                column: "ConnectionId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_audit_events_ExecutionBindingId",
                table: "artimation_audit_events",
                column: "ExecutionBindingId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_audit_events_OccurredAtUtc",
                table: "artimation_audit_events",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_audit_events_TargetOrganizationId",
                table: "artimation_audit_events",
                column: "TargetOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_connection_versions_ArtimationConnectionId_Finge~",
                table: "artimation_connection_versions",
                columns: new[] { "ArtimationConnectionId", "Fingerprint" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_connection_versions_ArtimationConnectionId_Versi~",
                table: "artimation_connection_versions",
                columns: new[] { "ArtimationConnectionId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_connection_versions_CloudEnvironment",
                table: "artimation_connection_versions",
                column: "CloudEnvironment");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_connections_Status",
                table: "artimation_connections",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_connections_TargetOrganizationId",
                table: "artimation_connections",
                column: "TargetOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_connections_TargetOrganizationId_Key",
                table: "artimation_connections",
                columns: new[] { "TargetOrganizationId", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_definitions_Key",
                table: "artimation_definitions",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_definitions_SourceType_OwnerOrganizationId",
                table: "artimation_definitions",
                columns: new[] { "SourceType", "OwnerOrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_definitions_Status",
                table: "artimation_definitions",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_execution_bindings_ActorOrganizationId",
                table: "artimation_execution_bindings",
                column: "ActorOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_execution_bindings_ArtifactDefinitionVersionId",
                table: "artimation_execution_bindings",
                column: "ArtifactDefinitionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_execution_bindings_ArtifactDefinitionVersionId_A~",
                table: "artimation_execution_bindings",
                columns: new[] { "ArtifactDefinitionVersionId", "ArtifactDefinitionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_execution_bindings_ArtimationVersionId",
                table: "artimation_execution_bindings",
                column: "ArtimationVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_execution_bindings_AssessmentId",
                table: "artimation_execution_bindings",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_execution_bindings_ConnectionVersionId",
                table: "artimation_execution_bindings",
                column: "ConnectionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_execution_bindings_ConnectionVersionId_Connectio~",
                table: "artimation_execution_bindings",
                columns: new[] { "ConnectionVersionId", "ConnectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_execution_bindings_CorrelationId",
                table: "artimation_execution_bindings",
                column: "CorrelationId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_execution_bindings_ExecutionId",
                table: "artimation_execution_bindings",
                column: "ExecutionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_execution_bindings_TargetOrganizationId",
                table: "artimation_execution_bindings",
                column: "TargetOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_versions_ArtimationDefinitionId_Fingerprint",
                table: "artimation_versions",
                columns: new[] { "ArtimationDefinitionId", "Fingerprint" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_versions_ArtimationDefinitionId_VersionNumber",
                table: "artimation_versions",
                columns: new[] { "ArtimationDefinitionId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_versions_RunnerType",
                table: "artimation_versions",
                column: "RunnerType");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_versions_ServiceType",
                table: "artimation_versions",
                column: "ServiceType");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artimation_audit_events");

            migrationBuilder.DropTable(
                name: "artimation_execution_bindings");

            migrationBuilder.DropTable(
                name: "artimation_versions");

            migrationBuilder.DropTable(
                name: "artimation_connection_versions");

            migrationBuilder.DropTable(
                name: "artimation_definitions");

            migrationBuilder.DropTable(
                name: "artimation_connections");
        }
    }
}
