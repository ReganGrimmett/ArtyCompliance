using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step170ResourcesAndWorkItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "resource_role_definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    IsSystemDefined = table.Column<bool>(type: "boolean", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_resource_role_definitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "assessment_resource_assignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResourceRoleDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignedUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EffectiveToUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AssignmentReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    AssignedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    EndedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_resource_assignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_resource_assignments_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_resource_assignments_resource_role_definitions_R~",
                        column: x => x.ResourceRoleDefinitionId,
                        principalTable: "resource_role_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_work_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    WorkItemKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Priority = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    OwnerResourceRoleDefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    StartAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DueAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    ArchivedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArchivedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_work_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_work_items_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_work_items_resource_role_definitions_OwnerResour~",
                        column: x => x.OwnerResourceRoleDefinitionId,
                        principalTable: "resource_role_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_work_item_assignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignedUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignmentKind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EffectiveToUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AssignedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    EndedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ChangeReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_work_item_assignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_work_item_assignments_assessment_work_items_Work~",
                        column: x => x.WorkItemId,
                        principalTable: "assessment_work_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_work_item_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    DetailJson = table.Column<string>(type: "jsonb", nullable: true),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_work_item_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_work_item_history_assessment_work_items_WorkItem~",
                        column: x => x.WorkItemId,
                        principalTable: "assessment_work_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_work_item_links",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    LinkType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetStableKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsRevoked = table.Column<bool>(type: "boolean", nullable: false),
                    RevokedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevokedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_work_item_links", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_work_item_links_assessment_work_items_WorkItemId",
                        column: x => x.WorkItemId,
                        principalTable: "assessment_work_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_resource_assignments_AssessmentId",
                table: "assessment_resource_assignments",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_resource_assignments_AssessmentId_ResourceRoleDe~",
                table: "assessment_resource_assignments",
                columns: new[] { "AssessmentId", "ResourceRoleDefinitionId", "AssignedUserId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_resource_assignments_ResourceRoleDefinitionId",
                table: "assessment_resource_assignments",
                column: "ResourceRoleDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_work_item_assignments_WorkItemId",
                table: "assessment_work_item_assignments",
                column: "WorkItemId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_work_item_assignments_WorkItemId_AssignedUserId_~",
                table: "assessment_work_item_assignments",
                columns: new[] { "WorkItemId", "AssignedUserId", "AssignmentKind", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_work_item_history_AccessGrantId",
                table: "assessment_work_item_history",
                column: "AccessGrantId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_work_item_history_TargetOrganizationId_CreatedAt~",
                table: "assessment_work_item_history",
                columns: new[] { "TargetOrganizationId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_work_item_history_WorkItemId",
                table: "assessment_work_item_history",
                column: "WorkItemId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_work_item_links_LinkType_TargetId_TargetVersionId",
                table: "assessment_work_item_links",
                columns: new[] { "LinkType", "TargetId", "TargetVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_work_item_links_WorkItemId",
                table: "assessment_work_item_links",
                column: "WorkItemId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_work_items_AssessmentId_Status_IsArchived_DueAtU~",
                table: "assessment_work_items",
                columns: new[] { "AssessmentId", "Status", "IsArchived", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_work_items_OwnerResourceRoleDefinitionId",
                table: "assessment_work_items",
                column: "OwnerResourceRoleDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_work_items_OwnerUserId",
                table: "assessment_work_items",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "UX_assessment_work_item_key",
                table: "assessment_work_items",
                columns: new[] { "AssessmentId", "WorkItemKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_resource_role_definitions_RoleKey",
                table: "resource_role_definitions",
                column: "RoleKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_resource_assignments");

            migrationBuilder.DropTable(
                name: "assessment_work_item_assignments");

            migrationBuilder.DropTable(
                name: "assessment_work_item_history");

            migrationBuilder.DropTable(
                name: "assessment_work_item_links");

            migrationBuilder.DropTable(
                name: "assessment_work_items");

            migrationBuilder.DropTable(
                name: "resource_role_definitions");
        }
    }
}
