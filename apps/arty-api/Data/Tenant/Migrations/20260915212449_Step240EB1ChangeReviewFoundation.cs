using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240EB1ChangeReviewFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "compliance_normalized_changes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ChangeType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CategoryKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SubjectObjectKind = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SubjectObjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceAuthorityKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SourceBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    BeforeObservationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TriggerObservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    BeforeSnapshotJson = table.Column<string>(type: "jsonb", nullable: true),
                    AfterSnapshotJson = table.Column<string>(type: "jsonb", nullable: true),
                    TransitionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    DetectedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProcessingState = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ProcessingFailureCode = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    ProcessedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_normalized_changes", x => x.Id);
                    table.CheckConstraint("CK_compliance_normalized_changes_processing_state", "\"ProcessingState\" IN ('Pending','Materialized','Suppressed','Failed')");
                    table.ForeignKey(
                        name: "FK_compliance_normalized_changes_compliance_source_bindings_So~",
                        column: x => x.SourceBindingId,
                        principalTable: "compliance_source_bindings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_normalized_changes_compliance_source_observation~",
                        column: x => x.BeforeObservationId,
                        principalTable: "compliance_source_observations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_normalized_changes_compliance_source_observatio~1",
                        column: x => x.TriggerObservationId,
                        principalTable: "compliance_source_observations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_change_reviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    FriendlyNumber = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    NormalizedChangeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChangeType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CategoryKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SubjectObjectKind = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SubjectObjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceAuthorityKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SourceBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    BeforeObservationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TriggerObservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DetectedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    BeforeSnapshotJson = table.Column<string>(type: "jsonb", nullable: true),
                    AfterSnapshotJson = table.Column<string>(type: "jsonb", nullable: true),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    AssignedReviewerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    DueAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SupportCaseReference = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SupportCaseUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    LinkedWorkKind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    LinkedWorkId = table.Column<Guid>(type: "uuid", nullable: true),
                    DecisionReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    DecidedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    DecidedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ResolvedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_change_reviews", x => x.Id);
                    table.CheckConstraint("CK_compliance_change_reviews_status", "\"Status\" IN ('Pending','Approved','Declined','Resolved')");
                    table.ForeignKey(
                        name: "FK_compliance_change_reviews_compliance_normalized_changes_Nor~",
                        column: x => x.NormalizedChangeId,
                        principalTable: "compliance_normalized_changes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_change_reviews_compliance_source_bindings_Source~",
                        column: x => x.SourceBindingId,
                        principalTable: "compliance_source_bindings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_change_reviews_compliance_source_observations_Be~",
                        column: x => x.BeforeObservationId,
                        principalTable: "compliance_source_observations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_change_reviews_compliance_source_observations_Tr~",
                        column: x => x.TriggerObservationId,
                        principalTable: "compliance_source_observations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_change_review_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChangeReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    DetailsJson = table.Column<string>(type: "jsonb", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_change_review_events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_change_review_events_compliance_change_reviews_C~",
                        column: x => x.ChangeReviewId,
                        principalTable: "compliance_change_reviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_change_review_recipients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChangeReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    PrincipalKind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PrincipalOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResolutionSource = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_change_review_recipients", x => x.Id);
                    table.CheckConstraint("CK_compliance_change_review_recipients_kind", "\"PrincipalKind\" IN ('User','Role')");
                    table.ForeignKey(
                        name: "FK_compliance_change_review_recipients_compliance_change_revie~",
                        column: x => x.ChangeReviewId,
                        principalTable: "compliance_change_reviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_change_review_events_ChangeReviewId",
                table: "compliance_change_review_events",
                column: "ChangeReviewId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_change_review_events_TargetOrganizationId_Change~",
                table: "compliance_change_review_events",
                columns: new[] { "TargetOrganizationId", "ChangeReviewId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_change_review_recipients_ChangeReviewId_Principa~",
                table: "compliance_change_review_recipients",
                columns: new[] { "ChangeReviewId", "PrincipalKind", "PrincipalOrganizationId", "PrincipalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_change_review_recipients_TargetOrganizationId_Pr~",
                table: "compliance_change_review_recipients",
                columns: new[] { "TargetOrganizationId", "PrincipalKind", "PrincipalId" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_change_reviews_BeforeObservationId",
                table: "compliance_change_reviews",
                column: "BeforeObservationId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_change_reviews_NormalizedChangeId",
                table: "compliance_change_reviews",
                column: "NormalizedChangeId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_change_reviews_SourceBindingId",
                table: "compliance_change_reviews",
                column: "SourceBindingId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_change_reviews_TargetOrganizationId_CategoryKey_~",
                table: "compliance_change_reviews",
                columns: new[] { "TargetOrganizationId", "CategoryKey", "DetectedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_change_reviews_TargetOrganizationId_FriendlyNumb~",
                table: "compliance_change_reviews",
                columns: new[] { "TargetOrganizationId", "FriendlyNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_change_reviews_TargetOrganizationId_Status_Detec~",
                table: "compliance_change_reviews",
                columns: new[] { "TargetOrganizationId", "Status", "DetectedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_change_reviews_TriggerObservationId",
                table: "compliance_change_reviews",
                column: "TriggerObservationId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_normalized_changes_BeforeObservationId",
                table: "compliance_normalized_changes",
                column: "BeforeObservationId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_normalized_changes_SourceBindingId",
                table: "compliance_normalized_changes",
                column: "SourceBindingId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_normalized_changes_TargetOrganizationId_Category~",
                table: "compliance_normalized_changes",
                columns: new[] { "TargetOrganizationId", "CategoryKey", "SubjectObjectId", "DetectedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_normalized_changes_TargetOrganizationId_Idempote~",
                table: "compliance_normalized_changes",
                columns: new[] { "TargetOrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_normalized_changes_TargetOrganizationId_Processi~",
                table: "compliance_normalized_changes",
                columns: new[] { "TargetOrganizationId", "ProcessingState", "DetectedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_normalized_changes_TriggerObservationId",
                table: "compliance_normalized_changes",
                column: "TriggerObservationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compliance_change_review_events");

            migrationBuilder.DropTable(
                name: "compliance_change_review_recipients");

            migrationBuilder.DropTable(
                name: "compliance_change_reviews");

            migrationBuilder.DropTable(
                name: "compliance_normalized_changes");
        }
    }
}
