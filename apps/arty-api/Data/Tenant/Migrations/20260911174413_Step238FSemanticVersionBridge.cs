using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step238FSemanticVersionBridge : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "framework_version_semantic_bridges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameworkId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceFrameworkVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetFrameworkVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RelationshipType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SemanticFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SourceNodeCount = table.Column<int>(type: "integer", nullable: false),
                    TargetNodeCount = table.Column<int>(type: "integer", nullable: false),
                    MatchedLogicalNodeCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_framework_version_semantic_bridges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_framework_version_semantic_bridges_framework_versions_Sourc~",
                        column: x => x.SourceFrameworkVersionId,
                        principalTable: "framework_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_framework_version_semantic_bridges_framework_versions_Targe~",
                        column: x => x.TargetFrameworkVersionId,
                        principalTable: "framework_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_framework_version_semantic_bridges_frameworks_FrameworkId",
                        column: x => x.FrameworkId,
                        principalTable: "frameworks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_framework_version_semantic_bridges_FrameworkId",
                table: "framework_version_semantic_bridges",
                column: "FrameworkId");

            migrationBuilder.CreateIndex(
                name: "IX_framework_version_semantic_bridges_SemanticFingerprint",
                table: "framework_version_semantic_bridges",
                column: "SemanticFingerprint");

            migrationBuilder.CreateIndex(
                name: "IX_framework_version_semantic_bridges_SourceFrameworkVersionId~",
                table: "framework_version_semantic_bridges",
                columns: new[] { "SourceFrameworkVersionId", "TargetFrameworkVersionId", "RelationshipType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_framework_version_semantic_bridges_TargetFrameworkVersionId",
                table: "framework_version_semantic_bridges",
                column: "TargetFrameworkVersionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "framework_version_semantic_bridges");
        }
    }
}
