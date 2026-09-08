using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step236IOrganizationArtifactRichTextAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "organization_artifact_rich_text_assets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    SecurityState = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    NormalizedExtension = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ExpectedBytes = table.Column<long>(type: "bigint", nullable: false),
                    ExpectedSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PartSizeBytes = table.Column<int>(type: "integer", nullable: false),
                    PartCount = table.Column<int>(type: "integer", nullable: false),
                    StorageObjectKey = table.Column<string>(type: "character varying(900)", maxLength: 900, nullable: false),
                    ObjectVersion = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ProviderSessionId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    SignatureVerified = table.Column<bool>(type: "boolean", nullable: false),
                    SignatureVerifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MalwareScanId = table.Column<Guid>(type: "uuid", nullable: true),
                    ScanAttemptNumber = table.Column<int>(type: "integer", nullable: false),
                    ScanStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    ProviderScanId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    EngineName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    EngineVersion = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    SignatureVersion = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    DetectionName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ScanErrorCode = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    ScanErrorMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    VerifiedStorageObjectKey = table.Column<string>(type: "character varying(900)", maxLength: 900, nullable: true),
                    VerifiedBytes = table.Column<long>(type: "bigint", nullable: true),
                    VerifiedSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReleasedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RejectedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AbortedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_artifact_rich_text_assets", x => x.Id);
                    table.CheckConstraint("CK_org_artifact_rich_text_asset_bytes", "\"ExpectedBytes\" > 0");
                    table.CheckConstraint("CK_org_artifact_rich_text_asset_parts", "\"PartSizeBytes\" > 0 AND \"PartCount\" > 0");
                    table.ForeignKey(
                        name: "FK_organization_artifact_rich_text_assets_artifacts_ArtifactId",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_artifact_rich_text_asset_parts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationArtifactRichTextAssetId = table.Column<Guid>(type: "uuid", nullable: false),
                    PartNumber = table.Column<int>(type: "integer", nullable: false),
                    ExpectedBytes = table.Column<long>(type: "bigint", nullable: false),
                    ReportedBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ProviderETag = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_artifact_rich_text_asset_parts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_artifact_rich_text_asset_parts_organization_ar~",
                        column: x => x.OrganizationArtifactRichTextAssetId,
                        principalTable: "organization_artifact_rich_text_assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_rich_text_asset_parts_OrganizationArt~",
                table: "organization_artifact_rich_text_asset_parts",
                columns: new[] { "OrganizationArtifactRichTextAssetId", "PartNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_rich_text_assets_ArtifactId",
                table: "organization_artifact_rich_text_assets",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_rich_text_assets_OrganizationId_Arti~1",
                table: "organization_artifact_rich_text_assets",
                columns: new[] { "OrganizationId", "ArtifactId", "SecurityState" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_rich_text_assets_OrganizationId_Artif~",
                table: "organization_artifact_rich_text_assets",
                columns: new[] { "OrganizationId", "ArtifactId", "OperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_rich_text_assets_OrganizationId_Statu~",
                table: "organization_artifact_rich_text_assets",
                columns: new[] { "OrganizationId", "Status", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_artifact_rich_text_assets_StorageObjectKey",
                table: "organization_artifact_rich_text_assets",
                column: "StorageObjectKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "organization_artifact_rich_text_asset_parts");

            migrationBuilder.DropTable(
                name: "organization_artifact_rich_text_assets");
        }
    }
}
