using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240PDefenderConnectionEnrollment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "compliance_defender_connection_enrollments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtyInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectorType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    IsCurrent = table.Column<bool>(type: "boolean", nullable: false),
                    IdentityProviderId = table.Column<Guid>(type: "uuid", nullable: false),
                    EnterpriseApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DirectoryTenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServicePrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CloudEnvironment = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RequiredPermissionsJson = table.Column<string>(type: "jsonb", nullable: false),
                    EnrollmentTokenSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    PackageFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    IssuedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    IssuedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConsumedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevokedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ObservedDirectoryTenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ObservedClientId = table.Column<Guid>(type: "uuid", nullable: true),
                    ObservedEnterpriseApplicationId = table.Column<Guid>(type: "uuid", nullable: true),
                    ObservedServicePrincipalId = table.Column<Guid>(type: "uuid", nullable: true),
                    ObservedPermissionsJson = table.Column<string>(type: "jsonb", nullable: true),
                    CompletionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    FailedCompletionAttempts = table.Column<int>(type: "integer", nullable: false),
                    LastFailureAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastFailureCode = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    DefenderConnectionId = table.Column<Guid>(type: "uuid", nullable: true),
                    DefenderConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_defender_connection_enrollments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_defender_connection_enrollments_artimation_conne~",
                        columns: x => new { x.SourceConnectionVersionId, x.SourceConnectionId },
                        principalTable: "artimation_connection_versions",
                        principalColumns: new[] { "Id", "ArtimationConnectionId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_defender_connection_enrollments_ArtyInstanceId",
                table: "compliance_defender_connection_enrollments",
                column: "ArtyInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_defender_connection_enrollments_EnrollmentTokenS~",
                table: "compliance_defender_connection_enrollments",
                column: "EnrollmentTokenSha256",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_defender_connection_enrollments_ExpiresAtUtc",
                table: "compliance_defender_connection_enrollments",
                column: "ExpiresAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_defender_connection_enrollments_SourceConnection~",
                table: "compliance_defender_connection_enrollments",
                columns: new[] { "SourceConnectionVersionId", "SourceConnectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_defender_connection_enrollments_Status",
                table: "compliance_defender_connection_enrollments",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_defender_connection_enrollments_TargetOrganizati~",
                table: "compliance_defender_connection_enrollments",
                columns: new[] { "TargetOrganizationId", "ConnectorType" },
                unique: true,
                filter: "\"IsCurrent\" = TRUE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compliance_defender_connection_enrollments");
        }
    }
}
