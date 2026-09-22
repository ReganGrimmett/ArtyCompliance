using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class Step240OBR14ApplicationUserSynchronization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "application_user_sync_runs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceVersionNumber = table.Column<int>(type: "integer", nullable: false),
                    SourceConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reason = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    ObservedUserCount = table.Column<int>(type: "integer", nullable: false),
                    EligibleDirectoryUserCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedUserCount = table.Column<int>(type: "integer", nullable: false),
                    UpdatedUserCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedIdentityCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedMembershipCount = table.Column<int>(type: "integer", nullable: false),
                    RemovedMembershipCount = table.Column<int>(type: "integer", nullable: false),
                    PreservedMembershipCount = table.Column<int>(type: "integer", nullable: false),
                    CanonicalInactiveUserCount = table.Column<int>(type: "integer", nullable: false),
                    DisabledDirectoryUserCount = table.Column<int>(type: "integer", nullable: false),
                    CurrentPrincipalCount = table.Column<int>(type: "integer", nullable: false),
                    PagesRead = table.Column<int>(type: "integer", nullable: false),
                    IgnoredServicePrincipalAssignments = table.Column<int>(type: "integer", nullable: false),
                    IgnoredNonUserGroupMembers = table.Column<int>(type: "integer", nullable: false),
                    FailureStatusCode = table.Column<int>(type: "integer", nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    FailureMessage = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_application_user_sync_runs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_application_user_sync_runs_application_user_sync_source_ver~",
                        column: x => x.SourceVersionId,
                        principalTable: "application_user_sync_source_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_application_user_sync_runs_application_user_sync_sources_Ta~",
                        columns: x => new { x.TargetOrganizationId, x.SourceId },
                        principalTable: "application_user_sync_sources",
                        principalColumns: new[] { "TargetOrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "application_user_sync_managed_principals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DirectoryObjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    MembershipId = table.Column<Guid>(type: "uuid", nullable: true),
                    OwnsMembership = table.Column<bool>(type: "boolean", nullable: false),
                    ManagedRoleId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsCurrent = table.Column<bool>(type: "boolean", nullable: false),
                    DirectoryAccountEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    FirstSeenRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastSeenRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    FirstSeenAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastSeenAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RemovedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_application_user_sync_managed_principals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_application_user_sync_managed_principals_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_application_user_sync_managed_principals_application_user_s~",
                        column: x => x.FirstSeenRunId,
                        principalTable: "application_user_sync_runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_application_user_sync_managed_principals_application_user_~1",
                        column: x => x.LastSeenRunId,
                        principalTable: "application_user_sync_runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_application_user_sync_managed_principals_application_user_~2",
                        columns: x => new { x.TargetOrganizationId, x.SourceId },
                        principalTable: "application_user_sync_sources",
                        principalColumns: new[] { "TargetOrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_application_user_sync_managed_principals_arty_roles_Managed~",
                        column: x => x.ManagedRoleId,
                        principalTable: "arty_roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_application_user_sync_managed_principals_organization_membe~",
                        column: x => x.MembershipId,
                        principalTable: "organization_memberships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_managed_principals_FirstSeenRunId",
                table: "application_user_sync_managed_principals",
                column: "FirstSeenRunId");

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_managed_principals_LastSeenRunId",
                table: "application_user_sync_managed_principals",
                column: "LastSeenRunId");

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_managed_principals_ManagedRoleId",
                table: "application_user_sync_managed_principals",
                column: "ManagedRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_managed_principals_MembershipId",
                table: "application_user_sync_managed_principals",
                column: "MembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_managed_principals_SourceId_Directory~",
                table: "application_user_sync_managed_principals",
                columns: new[] { "SourceId", "DirectoryObjectId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_managed_principals_SourceId_UserId",
                table: "application_user_sync_managed_principals",
                columns: new[] { "SourceId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_managed_principals_TargetOrganizatio~1",
                table: "application_user_sync_managed_principals",
                columns: new[] { "TargetOrganizationId", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_managed_principals_TargetOrganizatio~2",
                table: "application_user_sync_managed_principals",
                columns: new[] { "TargetOrganizationId", "UserId" },
                unique: true,
                filter: "\"OwnsMembership\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_managed_principals_TargetOrganization~",
                table: "application_user_sync_managed_principals",
                columns: new[] { "TargetOrganizationId", "IsCurrent" });

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_managed_principals_UserId",
                table: "application_user_sync_managed_principals",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_runs_SourceId",
                table: "application_user_sync_runs",
                column: "SourceId",
                unique: true,
                filter: "\"Status\" = 'Running'");

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_runs_SourceId_IdempotencyKey",
                table: "application_user_sync_runs",
                columns: new[] { "SourceId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_runs_SourceVersionId",
                table: "application_user_sync_runs",
                column: "SourceVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_application_user_sync_runs_TargetOrganizationId_SourceId_St~",
                table: "application_user_sync_runs",
                columns: new[] { "TargetOrganizationId", "SourceId", "StartedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "application_user_sync_managed_principals");

            migrationBuilder.DropTable(
                name: "application_user_sync_runs");
        }
    }
}
