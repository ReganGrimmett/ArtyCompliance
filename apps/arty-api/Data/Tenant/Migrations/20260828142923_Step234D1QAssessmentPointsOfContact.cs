using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step234D1QAssessmentPointsOfContact : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "organization_contacts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    Phone = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_contacts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "assessment_point_of_contact_assignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtyUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationContactId = table.Column<Guid>(type: "uuid", nullable: true),
                    DisplayNameSnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    EmailSnapshot = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    PhoneSnapshot = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TitleSnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AssignedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RemovedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    RemovedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_point_of_contact_assignments", x => x.Id);
                    table.CheckConstraint("CK_assessment_point_of_contact_assignments_source", "(\"ArtyUserId\" IS NOT NULL AND \"OrganizationContactId\" IS NULL) OR (\"ArtyUserId\" IS NULL AND \"OrganizationContactId\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_assessment_point_of_contact_assignments_assessments_Assessm~",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_point_of_contact_assignments_organization_contac~",
                        column: x => x.OrganizationContactId,
                        principalTable: "organization_contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_point_of_contact_assignments_AssessmentId",
                table: "assessment_point_of_contact_assignments",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_point_of_contact_assignments_AssessmentId_ArtyUs~",
                table: "assessment_point_of_contact_assignments",
                columns: new[] { "AssessmentId", "ArtyUserId" },
                unique: true,
                filter: "\"IsActive\" = TRUE AND \"ArtyUserId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_point_of_contact_assignments_AssessmentId_IsPrim~",
                table: "assessment_point_of_contact_assignments",
                columns: new[] { "AssessmentId", "IsPrimary" },
                unique: true,
                filter: "\"IsActive\" = TRUE AND \"IsPrimary\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_point_of_contact_assignments_AssessmentId_Organi~",
                table: "assessment_point_of_contact_assignments",
                columns: new[] { "AssessmentId", "OrganizationContactId" },
                unique: true,
                filter: "\"IsActive\" = TRUE AND \"OrganizationContactId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_point_of_contact_assignments_OrganizationContact~",
                table: "assessment_point_of_contact_assignments",
                column: "OrganizationContactId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_contacts_OrganizationId_Email",
                table: "organization_contacts",
                columns: new[] { "OrganizationId", "Email" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_contacts_OrganizationId_IsActive",
                table: "organization_contacts",
                columns: new[] { "OrganizationId", "IsActive" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_point_of_contact_assignments");

            migrationBuilder.DropTable(
                name: "organization_contacts");
        }
    }
}
