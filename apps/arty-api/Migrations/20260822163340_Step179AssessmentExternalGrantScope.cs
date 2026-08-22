using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class Step179AssessmentExternalGrantScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_third_party_access_grants_TargetOrganizationId",
                table: "third_party_access_grants");

            migrationBuilder.AddColumn<Guid>(
                name: "AssessmentId",
                table: "third_party_access_grants",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_access_grant_target_assessment_active",
                table: "third_party_access_grants",
                columns: new[] { "TargetOrganizationId", "AssessmentId", "IsActive" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_access_grant_target_assessment_active",
                table: "third_party_access_grants");

            migrationBuilder.DropColumn(
                name: "AssessmentId",
                table: "third_party_access_grants");

            migrationBuilder.CreateIndex(
                name: "IX_third_party_access_grants_TargetOrganizationId",
                table: "third_party_access_grants",
                column: "TargetOrganizationId");
        }
    }
}
