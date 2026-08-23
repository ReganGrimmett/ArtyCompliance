using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step191FinalBackendCompletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssessmentClosureSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Outcome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FinalScore = table.Column<decimal>(type: "numeric", nullable: false),
                    RequirementStateSnapshot = table.Column<string>(type: "text", nullable: false),
                    EvidenceReferenceSnapshot = table.Column<string>(type: "text", nullable: false),
                    ConfigurationSnapshot = table.Column<string>(type: "text", nullable: false),
                    AssessorNotes = table.Column<string>(type: "text", nullable: false),
                    ProviderNotes = table.Column<string>(type: "text", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SnapshotHash = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentClosureSnapshots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentLifecycleTransitionHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromStatus = table.Column<string>(type: "text", nullable: false),
                    ToStatus = table.Column<string>(type: "text", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentLifecycleTransitionHistories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentPortfolioReadModels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Score = table.Column<decimal>(type: "numeric", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentPortfolioReadModels", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EvidenceHealthReadModels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TotalArtifacts = table.Column<int>(type: "integer", nullable: false),
                    MissingArtifacts = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvidenceHealthReadModels", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentClosureSnapshots_AssessmentId",
                table: "AssessmentClosureSnapshots",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentPortfolioReadModels_AssessmentId",
                table: "AssessmentPortfolioReadModels",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentPortfolioReadModels_OrganizationId",
                table: "AssessmentPortfolioReadModels",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_EvidenceHealthReadModels_OrganizationId",
                table: "EvidenceHealthReadModels",
                column: "OrganizationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssessmentClosureSnapshots");

            migrationBuilder.DropTable(
                name: "AssessmentLifecycleTransitionHistories");

            migrationBuilder.DropTable(
                name: "AssessmentPortfolioReadModels");

            migrationBuilder.DropTable(
                name: "EvidenceHealthReadModels");
        }
    }
}
