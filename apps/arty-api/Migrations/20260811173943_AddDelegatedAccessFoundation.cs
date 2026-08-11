using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDelegatedAccessFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "organization_relationships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RelationshipType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevokedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_relationships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_relationships_organizations_SourceOrganization~",
                        column: x => x.SourceOrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_relationships_organizations_TargetOrganization~",
                        column: x => x.TargetOrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "third_party_access_grants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationRelationshipId = table.Column<Guid>(type: "uuid", nullable: true),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevokedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_third_party_access_grants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_third_party_access_grants_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_third_party_access_grants_arty_roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "arty_roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_third_party_access_grants_organization_relationships_Organi~",
                        column: x => x.OrganizationRelationshipId,
                        principalTable: "organization_relationships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_third_party_access_grants_organizations_ActorOrganizationId",
                        column: x => x.ActorOrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_third_party_access_grants_organizations_TargetOrganizationId",
                        column: x => x.TargetOrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_org_relationship_active",
                table: "organization_relationships",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_org_relationship_source_target_type",
                table: "organization_relationships",
                columns: new[] { "SourceOrganizationId", "TargetOrganizationId", "RelationshipType" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_relationships_TargetOrganizationId",
                table: "organization_relationships",
                column: "TargetOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_access_grant_active",
                table: "third_party_access_grants",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_access_grant_actor_org",
                table: "third_party_access_grants",
                column: "ActorOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_access_grant_relationship",
                table: "third_party_access_grants",
                column: "OrganizationRelationshipId");

            migrationBuilder.CreateIndex(
                name: "IX_access_grant_user_target",
                table: "third_party_access_grants",
                columns: new[] { "UserId", "TargetOrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_third_party_access_grants_RoleId",
                table: "third_party_access_grants",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_third_party_access_grants_TargetOrganizationId",
                table: "third_party_access_grants",
                column: "TargetOrganizationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "third_party_access_grants");

            migrationBuilder.DropTable(
                name: "organization_relationships");
        }
    }
}
