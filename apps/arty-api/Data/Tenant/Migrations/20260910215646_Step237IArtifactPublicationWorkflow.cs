using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step237IArtifactPublicationWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PublicationState",
                table: "artifacts",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Draft");

            migrationBuilder.CreateTable(
                name: "organization_artifact_publication_revisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    ReviewState = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    BaseApprovedRevisionId = table.Column<Guid>(type: "uuid", nullable: true),
                    SnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    ContentFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ChangeSummary = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    PublishedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    PublishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReviewedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReviewComment = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_artifact_publication_revisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_artifact_publication_revisions_artifacts_Artif~",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artifacts_PublicationState",
                table: "artifacts",
                column: "PublicationState");

            migrationBuilder.CreateIndex(
                name: "IX_org_artifact_publication_one_pending",
                table: "organization_artifact_publication_revisions",
                column: "ArtifactId",
                unique: true,
                filter: "\"ReviewState\" = 'Pending Approval'");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_publication_revisions_BaseApprovedRev~",
                table: "organization_artifact_publication_revisions",
                column: "BaseApprovedRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_publication_revisions_PublishedAtUtc",
                table: "organization_artifact_publication_revisions",
                column: "PublishedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_publication_revisions_TargetOrganiza~1",
                table: "organization_artifact_publication_revisions",
                columns: new[] { "TargetOrganizationId", "ArtifactId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_publication_revisions_TargetOrganizat~",
                table: "organization_artifact_publication_revisions",
                columns: new[] { "TargetOrganizationId", "ReviewState" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "organization_artifact_publication_revisions");

            migrationBuilder.DropIndex(
                name: "IX_artifacts_PublicationState",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "PublicationState",
                table: "artifacts");
        }
    }
}
