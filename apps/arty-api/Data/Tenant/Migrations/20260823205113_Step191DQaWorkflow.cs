using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step191DQaWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssessmentQaReviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    AssignedUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentQaReviews", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentQaComments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentQaReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    Message = table.Column<string>(type: "text", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentQaComments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssessmentQaComments_AssessmentQaReviews_AssessmentQaReview~",
                        column: x => x.AssessmentQaReviewId,
                        principalTable: "AssessmentQaReviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentQaFlags",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentQaReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentQaFlags", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssessmentQaFlags_AssessmentQaReviews_AssessmentQaReviewId",
                        column: x => x.AssessmentQaReviewId,
                        principalTable: "AssessmentQaReviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentQaHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "text", nullable: false),
                    Details = table.Column<string>(type: "text", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AssessmentQaReviewId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentQaHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssessmentQaHistory_AssessmentQaReviews_AssessmentQaReviewId",
                        column: x => x.AssessmentQaReviewId,
                        principalTable: "AssessmentQaReviews",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AssessmentQaUpdateRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentQaReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetType = table.Column<string>(type: "text", nullable: false),
                    Request = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentQaUpdateRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssessmentQaUpdateRequests_AssessmentQaReviews_AssessmentQa~",
                        column: x => x.AssessmentQaReviewId,
                        principalTable: "AssessmentQaReviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentQaComments_AssessmentQaReviewId",
                table: "AssessmentQaComments",
                column: "AssessmentQaReviewId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentQaFlags_AssessmentQaReviewId",
                table: "AssessmentQaFlags",
                column: "AssessmentQaReviewId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentQaHistory_AssessmentQaReviewId",
                table: "AssessmentQaHistory",
                column: "AssessmentQaReviewId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentQaUpdateRequests_AssessmentQaReviewId",
                table: "AssessmentQaUpdateRequests",
                column: "AssessmentQaReviewId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssessmentQaComments");

            migrationBuilder.DropTable(
                name: "AssessmentQaFlags");

            migrationBuilder.DropTable(
                name: "AssessmentQaHistory");

            migrationBuilder.DropTable(
                name: "AssessmentQaUpdateRequests");

            migrationBuilder.DropTable(
                name: "AssessmentQaReviews");
        }
    }
}
