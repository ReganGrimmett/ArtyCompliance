using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step178SystemSecurityPlan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "EditLeaseId",
                table: "managed_document_content_revisions",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateTable(
                name: "assessment_system_security_plans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagedDocumentDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastGeneratedContentRevisionId = table.Column<Guid>(type: "uuid", nullable: true),
                    GenerationNumber = table.Column<int>(type: "integer", nullable: false),
                    LastGeneratedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastGeneratedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_system_security_plans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_system_security_plans_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_system_security_plans_managed_document_content_r~",
                        column: x => x.LastGeneratedContentRevisionId,
                        principalTable: "managed_document_content_revisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_system_security_plans_managed_document_definitio~",
                        column: x => x.ManagedDocumentDefinitionVersionId,
                        principalTable: "managed_document_definition_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_system_security_plans_managed_documents_ManagedD~",
                        column: x => x.ManagedDocumentId,
                        principalTable: "managed_documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_system_security_plans_LastGeneratedContentRevisi~",
                table: "assessment_system_security_plans",
                column: "LastGeneratedContentRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_system_security_plans_ManagedDocumentDefinitionV~",
                table: "assessment_system_security_plans",
                column: "ManagedDocumentDefinitionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_system_security_plans_TargetOrganizationId_Updat~",
                table: "assessment_system_security_plans",
                columns: new[] { "TargetOrganizationId", "UpdatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_assessment_ssp_assessment",
                table: "assessment_system_security_plans",
                column: "AssessmentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_assessment_ssp_document",
                table: "assessment_system_security_plans",
                column: "ManagedDocumentId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_system_security_plans");

            migrationBuilder.AlterColumn<Guid>(
                name: "EditLeaseId",
                table: "managed_document_content_revisions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
