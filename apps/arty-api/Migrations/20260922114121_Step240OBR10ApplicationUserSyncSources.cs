using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class Step240OBR10ApplicationUserSyncSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_organization_identity_providers_OrganizationId_Id",
                table: "organization_identity_providers",
                columns: new[] { "OrganizationId", "Id" });

            migrationBuilder.CreateTable(
                name: "application_user_sync_sources",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdentityProviderId = table.Column<Guid>(type: "uuid", nullable: false),
                    EnterpriseApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrentVersionNumber = table.Column<int>(type: "integer", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_application_user_sync_sources", x => x.Id);
                    table.UniqueConstraint("AK_application_user_sync_sources_TargetOrganizationId_Id", x => new { x.TargetOrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_application_user_sync_sources_organization_identity_provide~",
                        columns: x => new { x.TargetOrganizationId, x.IdentityProviderId },
                        principalTable: "organization_identity_providers",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "application_user_sync_source_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionFingerprint = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    DirectoryTenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorityIssuer = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ServicePrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApplicationName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    AssignmentRequired = table.Column<bool>(type: "boolean", nullable: false),
                    InitialRoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    InitialRoleName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RolePermissionsFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AssignmentPreviewCompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ApprovedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reason = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_application_user_sync_source_versions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_application_user_sync_source_versions_application_user_sync~",
                        columns: x => new { x.TargetOrganizationId, x.SourceId },
                        principalTable: "application_user_sync_sources",
                        principalColumns: new[] { "TargetOrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_application_user_sync_source_versions_arty_roles_InitialRol~",
                        column: x => x.InitialRoleId,
                        principalTable: "arty_roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_source_versions_InitialRoleId",
                table: "application_user_sync_source_versions",
                column: "InitialRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_source_versions_SourceId_IdempotencyK~",
                table: "application_user_sync_source_versions",
                columns: new[] { "SourceId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_source_versions_SourceId_VersionNumber",
                table: "application_user_sync_source_versions",
                columns: new[] { "SourceId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_source_versions_TargetOrganizationId_~",
                table: "application_user_sync_source_versions",
                columns: new[] { "TargetOrganizationId", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_sources_TargetOrganizationId_Identity~",
                table: "application_user_sync_sources",
                columns: new[] { "TargetOrganizationId", "IdentityProviderId", "EnterpriseApplicationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "application_user_sync_source_versions");

            migrationBuilder.DropTable(
                name: "application_user_sync_sources");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_organization_identity_providers_OrganizationId_Id",
                table: "organization_identity_providers");
        }
    }
}
