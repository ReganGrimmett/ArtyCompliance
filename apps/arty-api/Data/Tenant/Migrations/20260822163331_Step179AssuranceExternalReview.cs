using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step179AssuranceExternalReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "assessment_assurance_reviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewKey = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ReviewType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Notes = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    OpenedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpenedActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpenedAccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    OpenedDesignation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    OpenedAccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    OpenedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CancelledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_assurance_reviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_assurance_reviews_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_assurance_observations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TargetType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    Category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SeverityKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Body = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Resolution = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ResolvedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResolvedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    WithdrawnByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    WithdrawnAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_assurance_observations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_assurance_observations_assessment_assurance_revi~",
                        column: x => x.ReviewId,
                        principalTable: "assessment_assurance_reviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_assurance_observations_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_assurance_comments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObservationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Body = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_assurance_comments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_assurance_comments_assessment_assurance_observat~",
                        column: x => x.ObservationId,
                        principalTable: "assessment_assurance_observations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_assurance_comments_assessment_assurance_reviews_~",
                        column: x => x.ReviewId,
                        principalTable: "assessment_assurance_reviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_assurance_comments_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_assurance_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObservationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    FromState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ToState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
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
                    table.PrimaryKey("PK_assessment_assurance_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_assurance_history_assessment_assurance_observati~",
                        column: x => x.ObservationId,
                        principalTable: "assessment_assurance_observations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_assurance_history_assessment_assurance_reviews_R~",
                        column: x => x.ReviewId,
                        principalTable: "assessment_assurance_reviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_assurance_history_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assurance_comments_AccessGrantId",
                table: "assessment_assurance_comments",
                column: "AccessGrantId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assurance_comments_AssessmentId",
                table: "assessment_assurance_comments",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assurance_comments_ObservationId",
                table: "assessment_assurance_comments",
                column: "ObservationId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assurance_comments_ReviewId_CreatedAtUtc",
                table: "assessment_assurance_comments",
                columns: new[] { "ReviewId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assurance_history_AccessGrantId",
                table: "assessment_assurance_history",
                column: "AccessGrantId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assurance_history_AssessmentId",
                table: "assessment_assurance_history",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assurance_history_ObservationId",
                table: "assessment_assurance_history",
                column: "ObservationId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assurance_history_ReviewId_CreatedAtUtc",
                table: "assessment_assurance_history",
                columns: new[] { "ReviewId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assurance_observations_AccessGrantId",
                table: "assessment_assurance_observations",
                column: "AccessGrantId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assurance_observations_AssessmentId_Status",
                table: "assessment_assurance_observations",
                columns: new[] { "AssessmentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assurance_observations_TargetType_TargetId_Targe~",
                table: "assessment_assurance_observations",
                columns: new[] { "TargetType", "TargetId", "TargetVersionId" });

            migrationBuilder.CreateIndex(
                name: "UX_assurance_observation_review_reference",
                table: "assessment_assurance_observations",
                columns: new[] { "ReviewId", "ReferenceCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assurance_reviews_OpenedAccessGrantId",
                table: "assessment_assurance_reviews",
                column: "OpenedAccessGrantId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assurance_reviews_Status",
                table: "assessment_assurance_reviews",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_assurance_reviews_TargetOrganizationId_OpenedAtU~",
                table: "assessment_assurance_reviews",
                columns: new[] { "TargetOrganizationId", "OpenedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_assurance_review_assessment_key",
                table: "assessment_assurance_reviews",
                columns: new[] { "AssessmentId", "ReviewKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_assurance_comments");

            migrationBuilder.DropTable(
                name: "assessment_assurance_history");

            migrationBuilder.DropTable(
                name: "assessment_assurance_observations");

            migrationBuilder.DropTable(
                name: "assessment_assurance_reviews");
        }
    }
}
