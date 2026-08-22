using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step184Readiness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AssessmentConcurrencyTokenSnapshot",
                table: "assessment_readiness_snapshots",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AssessmentFinalizedAtCalculation",
                table: "assessment_readiness_snapshots",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AssessmentVersionNumberSnapshot",
                table: "assessment_readiness_snapshots",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DocumentHealthPercent",
                table: "assessment_readiness_snapshots",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EvidenceHealthPercent",
                table: "assessment_readiness_snapshots",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ExpiredArtifactRequirements",
                table: "assessment_readiness_snapshots",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FinalizedManagedDocumentCount",
                table: "assessment_readiness_snapshots",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FinalizedSystemSecurityPlanCount",
                table: "assessment_readiness_snapshots",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FrameworkVersionIdSnapshot",
                table: "assessment_readiness_snapshots",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InputFingerprint",
                table: "assessment_readiness_snapshots",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IssuesJson",
                table: "assessment_readiness_snapshots",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ManagedDocumentCount",
                table: "assessment_readiness_snapshots",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RequiredArtifactRequirements",
                table: "assessment_readiness_snapshots",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SatisfiedArtifactRequirements",
                table: "assessment_readiness_snapshots",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SspHealthPercent",
                table: "assessment_readiness_snapshots",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StaleArtifactRequirements",
                table: "assessment_readiness_snapshots",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SystemSecurityPlanCount",
                table: "assessment_readiness_snapshots",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_readiness_fingerprint",
                table: "assessment_readiness_snapshots",
                columns: new[] { "AssessmentId", "PolicyProfile", "InputFingerprint" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_assessment_readiness_fingerprint",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "AssessmentConcurrencyTokenSnapshot",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "AssessmentFinalizedAtCalculation",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "AssessmentVersionNumberSnapshot",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "DocumentHealthPercent",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "EvidenceHealthPercent",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "ExpiredArtifactRequirements",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "FinalizedManagedDocumentCount",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "FinalizedSystemSecurityPlanCount",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "FrameworkVersionIdSnapshot",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "InputFingerprint",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "IssuesJson",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "ManagedDocumentCount",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "RequiredArtifactRequirements",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "SatisfiedArtifactRequirements",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "SspHealthPercent",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "StaleArtifactRequirements",
                table: "assessment_readiness_snapshots");

            migrationBuilder.DropColumn(
                name: "SystemSecurityPlanCount",
                table: "assessment_readiness_snapshots");
        }
    }
}
