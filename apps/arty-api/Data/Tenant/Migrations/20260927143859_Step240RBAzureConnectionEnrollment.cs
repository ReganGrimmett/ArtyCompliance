using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240RBAzureConnectionEnrollment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "compliance_azure_connection_enrollments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtyInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectorType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    IsCurrent = table.Column<bool>(type: "boolean", nullable: false),
                    IdentityProviderId = table.Column<Guid>(type: "uuid", nullable: false),
                    EnterpriseApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DirectoryTenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServicePrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CloudEnvironment = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    RequiredActionsJson = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    SelectedSubscriptionIdsJson = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    ObservedServicePrincipalId = table.Column<Guid>(type: "uuid", nullable: true),
                    ObservedReaderRoleDefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    EnrollmentTokenSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PackageFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IssuedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ValidatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ActivatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConsumedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevokedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FailedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FailedCompletionAttempts = table.Column<int>(type: "integer", nullable: false),
                    LastFailureCode = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    LastFailureMessage = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    AzureConnectionId = table.Column<Guid>(type: "uuid", nullable: true),
                    AzureConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_azure_connection_enrollments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_azure_connection_enrollments_artimation_connecti~",
                        columns: x => new { x.SourceConnectionVersionId, x.SourceConnectionId },
                        principalTable: "artimation_connection_versions",
                        principalColumns: new[] { "Id", "ArtimationConnectionId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_azure_connection_enrollments_EnrollmentTokenSha2~",
                table: "compliance_azure_connection_enrollments",
                column: "EnrollmentTokenSha256",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_azure_connection_enrollments_SourceConnectionId_~",
                table: "compliance_azure_connection_enrollments",
                columns: new[] { "SourceConnectionId", "SourceConnectionVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_azure_connection_enrollments_SourceConnectionVer~",
                table: "compliance_azure_connection_enrollments",
                columns: new[] { "SourceConnectionVersionId", "SourceConnectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_azure_connection_enrollments_TargetOrganization~1",
                table: "compliance_azure_connection_enrollments",
                columns: new[] { "TargetOrganizationId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_azure_connection_enrollments_TargetOrganizationI~",
                table: "compliance_azure_connection_enrollments",
                columns: new[] { "TargetOrganizationId", "ConnectorType" },
                unique: true,
                filter: "\"IsCurrent\" = TRUE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compliance_azure_connection_enrollments");
        }
    }
}
