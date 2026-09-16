using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240FBScheduledReviewFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "compliance_scheduled_review_schedule_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceSettingsVersion = table.Column<int>(type: "integer", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    DefinitionFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ScopeKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ResponsibilityArea = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ReviewTemplateId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecurrenceRule = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    RecurrenceAnchorUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TimeZoneId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    DefinitionJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_scheduled_review_schedule_versions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "compliance_scheduled_review_template_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewTemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceSettingsVersion = table.Column<int>(type: "integer", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    DefinitionFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ScopeKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ResponsibilityArea = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    RecurrenceRule = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    TimeZoneId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ReminderOffsetsDaysJson = table.Column<string>(type: "jsonb", nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    DefinitionJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_scheduled_review_template_versions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "compliance_scheduled_review_schedule_cursors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrentScheduleVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    NextOccurrenceAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastMaterializedOccurrenceAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastEvaluatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_scheduled_review_schedule_cursors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_scheduled_review_schedule_cursors_compliance_sch~",
                        column: x => x.CurrentScheduleVersionId,
                        principalTable: "compliance_scheduled_review_schedule_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_scheduled_reviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    FriendlyNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ReviewScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewTemplateId = table.Column<Guid>(type: "uuid", nullable: true),
                    TemplateVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    OccurrenceKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ScopeKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ResponsibilityArea = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AssignedReviewerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ScheduledForUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    GeneratedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AttestedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    AttestedActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AttestedAccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AttestedDesignation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AttestedAccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AttestedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AttestationJson = table.Column<string>(type: "jsonb", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_scheduled_reviews", x => x.Id);
                    table.CheckConstraint("CK_compliance_scheduled_reviews_status", "\"Status\" IN ('Pending','InProgress','Completed','Cancelled')");
                    table.ForeignKey(
                        name: "FK_compliance_scheduled_reviews_compliance_scheduled_review_sc~",
                        column: x => x.ScheduleVersionId,
                        principalTable: "compliance_scheduled_review_schedule_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_scheduled_reviews_compliance_scheduled_review_te~",
                        column: x => x.TemplateVersionId,
                        principalTable: "compliance_scheduled_review_template_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_scheduled_review_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduledReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScopeKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    SubjectKind = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    SubjectObjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceVersion = table.Column<int>(type: "integer", nullable: false),
                    SourceConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    SnapshotSchemaVersion = table.Column<int>(type: "integer", nullable: false),
                    SnapshotFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    Disposition = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DispositionReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    DispositionDetailsJson = table.Column<string>(type: "jsonb", nullable: true),
                    DispositionByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    DispositionAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_scheduled_review_items", x => x.Id);
                    table.CheckConstraint("CK_compliance_scheduled_review_items_disposition", "\"Disposition\" IN ('Pending','Approved','Rejected','NotApplicable')");
                    table.ForeignKey(
                        name: "FK_compliance_scheduled_review_items_compliance_scheduled_revi~",
                        column: x => x.ScheduledReviewId,
                        principalTable: "compliance_scheduled_reviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_scheduled_review_recipients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduledReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    PrincipalKind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PrincipalOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResolutionSource = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_scheduled_review_recipients", x => x.Id);
                    table.CheckConstraint("CK_compliance_scheduled_review_recipients_kind", "\"PrincipalKind\" IN ('User','Role')");
                    table.ForeignKey(
                        name: "FK_compliance_scheduled_review_recipients_compliance_scheduled~",
                        column: x => x.ScheduledReviewId,
                        principalTable: "compliance_scheduled_reviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_scheduled_review_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduledReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduledReviewItemId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_compliance_scheduled_review_events", x => x.Id);
                    table.CheckConstraint("CK_compliance_scheduled_review_events_type", "\"EventType\" IN ('Generated','Viewed','ItemDispositioned','BulkDispositioned','Attested','Cancelled')");
                    table.ForeignKey(
                        name: "FK_compliance_scheduled_review_events_compliance_scheduled_rev~",
                        column: x => x.ScheduledReviewId,
                        principalTable: "compliance_scheduled_reviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_scheduled_review_events_compliance_scheduled_re~1",
                        column: x => x.ScheduledReviewItemId,
                        principalTable: "compliance_scheduled_review_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_events_ScheduledReviewId",
                table: "compliance_scheduled_review_events",
                column: "ScheduledReviewId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_events_ScheduledReviewItemId",
                table: "compliance_scheduled_review_events",
                column: "ScheduledReviewItemId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_events_TargetOrganizationId_Sch~",
                table: "compliance_scheduled_review_events",
                columns: new[] { "TargetOrganizationId", "ScheduledReviewId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_items_ScheduledReviewId",
                table: "compliance_scheduled_review_items",
                column: "ScheduledReviewId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_items_TargetOrganizationId_Sch~1",
                table: "compliance_scheduled_review_items",
                columns: new[] { "TargetOrganizationId", "ScheduledReviewId", "SubjectKind", "SubjectObjectId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_items_TargetOrganizationId_Sche~",
                table: "compliance_scheduled_review_items",
                columns: new[] { "TargetOrganizationId", "ScheduledReviewId", "Disposition" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_recipients_ScheduledReviewId",
                table: "compliance_scheduled_review_recipients",
                column: "ScheduledReviewId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_recipients_TargetOrganizationId~",
                table: "compliance_scheduled_review_recipients",
                columns: new[] { "TargetOrganizationId", "ScheduledReviewId", "PrincipalKind", "PrincipalOrganizationId", "PrincipalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_schedule_cursors_CurrentSchedul~",
                table: "compliance_scheduled_review_schedule_cursors",
                column: "CurrentScheduleVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_schedule_cursors_TargetOrganiz~1",
                table: "compliance_scheduled_review_schedule_cursors",
                columns: new[] { "TargetOrganizationId", "ReviewScheduleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_schedule_cursors_TargetOrganiza~",
                table: "compliance_scheduled_review_schedule_cursors",
                columns: new[] { "TargetOrganizationId", "NextOccurrenceAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_schedule_versions_TargetOrgani~1",
                table: "compliance_scheduled_review_schedule_versions",
                columns: new[] { "TargetOrganizationId", "ReviewScheduleId", "DefinitionFingerprint" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_schedule_versions_TargetOrgani~2",
                table: "compliance_scheduled_review_schedule_versions",
                columns: new[] { "TargetOrganizationId", "ReviewScheduleId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_schedule_versions_TargetOrganiz~",
                table: "compliance_scheduled_review_schedule_versions",
                columns: new[] { "TargetOrganizationId", "IsEnabled" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_template_versions_TargetOrgani~1",
                table: "compliance_scheduled_review_template_versions",
                columns: new[] { "TargetOrganizationId", "ReviewTemplateId", "DefinitionFingerprint" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_template_versions_TargetOrgani~2",
                table: "compliance_scheduled_review_template_versions",
                columns: new[] { "TargetOrganizationId", "ReviewTemplateId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_template_versions_TargetOrganiz~",
                table: "compliance_scheduled_review_template_versions",
                columns: new[] { "TargetOrganizationId", "IsEnabled" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_reviews_AssignedReviewerUserId",
                table: "compliance_scheduled_reviews",
                column: "AssignedReviewerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_reviews_ScheduleVersionId",
                table: "compliance_scheduled_reviews",
                column: "ScheduleVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_reviews_TargetOrganizationId_FriendlyN~",
                table: "compliance_scheduled_reviews",
                columns: new[] { "TargetOrganizationId", "FriendlyNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_reviews_TargetOrganizationId_ReviewSch~",
                table: "compliance_scheduled_reviews",
                columns: new[] { "TargetOrganizationId", "ReviewScheduleId", "OccurrenceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_reviews_TargetOrganizationId_Status_Du~",
                table: "compliance_scheduled_reviews",
                columns: new[] { "TargetOrganizationId", "Status", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_reviews_TemplateVersionId",
                table: "compliance_scheduled_reviews",
                column: "TemplateVersionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compliance_scheduled_review_events");

            migrationBuilder.DropTable(
                name: "compliance_scheduled_review_recipients");

            migrationBuilder.DropTable(
                name: "compliance_scheduled_review_schedule_cursors");

            migrationBuilder.DropTable(
                name: "compliance_scheduled_review_items");

            migrationBuilder.DropTable(
                name: "compliance_scheduled_reviews");

            migrationBuilder.DropTable(
                name: "compliance_scheduled_review_schedule_versions");

            migrationBuilder.DropTable(
                name: "compliance_scheduled_review_template_versions");
        }
    }
}
