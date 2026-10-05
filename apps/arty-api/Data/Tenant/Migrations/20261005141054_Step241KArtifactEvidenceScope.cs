using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241KArtifactEvidenceScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "artimation_evidence_materializations",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentArtifactRequirementId",
                table: "artimation_evidence_materializations",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "OriginArtifactId",
                table: "artimation_evidence_materializations",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_evidence_materializations_OriginArtifactId_Colle~",
                table: "artimation_evidence_materializations",
                columns: new[] { "OriginArtifactId", "CollectionVersionNumber" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_artimation_evidence_scope",
                table: "artimation_evidence_materializations",
                sql: "(\"AssessmentId\" IS NOT NULL AND \"AssessmentArtifactRequirementId\" IS NOT NULL) OR (\"AssessmentId\" IS NULL AND \"AssessmentArtifactRequirementId\" IS NULL AND \"OriginArtifactId\" IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_artimation_evidence_materializations_artifacts_OriginArtifa~",
                table: "artimation_evidence_materializations",
                column: "OriginArtifactId",
                principalTable: "artifacts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Never erase immutable Artifact-origin provenance or manufacture an Assessment during rollback.
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    LOCK TABLE artimation_evidence_materializations IN ACCESS EXCLUSIVE MODE;
                    IF EXISTS (SELECT 1 FROM artimation_evidence_materializations WHERE "OriginArtifactId" IS NOT NULL OR "AssessmentId" IS NULL OR "AssessmentArtifactRequirementId" IS NULL) THEN
                        RAISE EXCEPTION 'Artifact-origin evidence history prevents destructive scope rollback.';
                    END IF;
                END $$;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_artimation_evidence_materializations_artifacts_OriginArtifa~",
                table: "artimation_evidence_materializations");

            migrationBuilder.DropIndex(
                name: "IX_artimation_evidence_materializations_OriginArtifactId_Colle~",
                table: "artimation_evidence_materializations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_artimation_evidence_scope",
                table: "artimation_evidence_materializations");

            migrationBuilder.DropColumn(
                name: "OriginArtifactId",
                table: "artimation_evidence_materializations");

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "artimation_evidence_materializations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentArtifactRequirementId",
                table: "artimation_evidence_materializations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
