using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class Step182BYOSSelfHostedBaseline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DatabaseCredentialReference",
                table: "organization_data_instances",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "organization_storage_bindings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RegistrationIdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    ValidationIdempotencyKey = table.Column<Guid>(type: "uuid", nullable: true),
                    DisableIdempotencyKey = table.Column<Guid>(type: "uuid", nullable: true),
                    BindingKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    BindingKind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ProviderKind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    AdapterBaseUri = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    CredentialReference = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    AllowedObjectHostsJson = table.Column<string>(type: "jsonb", nullable: false),
                    RootPrefix = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    State = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ValidatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DisabledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_storage_bindings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_storage_bindings_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_storage_binding_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationStorageBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    BindingKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    State = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_storage_binding_events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_storage_binding_events_organization_storage_bi~",
                        column: x => x.OrganizationStorageBindingId,
                        principalTable: "organization_storage_bindings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_storage_binding_events_organizations_Organizat~",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_organization_storage_binding_events_OrganizationId_Occurred~",
                table: "organization_storage_binding_events",
                columns: new[] { "OrganizationId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_storage_binding_events_OrganizationStorageBind~",
                table: "organization_storage_binding_events",
                column: "OrganizationStorageBindingId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_storage_bindings_OrganizationId_BindingKey",
                table: "organization_storage_bindings",
                columns: new[] { "OrganizationId", "BindingKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_storage_bindings_OrganizationId_RegistrationId~",
                table: "organization_storage_bindings",
                columns: new[] { "OrganizationId", "RegistrationIdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_storage_bindings_OrganizationId_State",
                table: "organization_storage_bindings",
                columns: new[] { "OrganizationId", "State" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "organization_storage_binding_events");

            migrationBuilder.DropTable(
                name: "organization_storage_bindings");

            migrationBuilder.DropColumn(
                name: "DatabaseCredentialReference",
                table: "organization_data_instances");
        }
    }
}
