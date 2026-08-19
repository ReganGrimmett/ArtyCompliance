using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class Step176ArtimationOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artimation_runner_registrations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RunnerInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    RunnerType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ScopeType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ScopeOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AllowedCloudEnvironmentsJson = table.Column<string>(type: "jsonb", nullable: false),
                    ApplicationVersion = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    BuildSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ProtocolVersion = table.Column<int>(type: "integer", nullable: false),
                    MaxConcurrentJobs = table.Column<int>(type: "integer", nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    RegisteredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastHeartbeatAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_runner_registrations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_runner_registrations_IsEnabled_RunnerType_LastHe~",
                table: "artimation_runner_registrations",
                columns: new[] { "IsEnabled", "RunnerType", "LastHeartbeatAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_runner_registrations_RunnerInstanceId",
                table: "artimation_runner_registrations",
                column: "RunnerInstanceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_runner_registrations_ScopeType_ScopeOrganization~",
                table: "artimation_runner_registrations",
                columns: new[] { "ScopeType", "ScopeOrganizationId" });

        migrationBuilder.Sql(
            """
            INSERT INTO permissions
                ("Id", "Name", "Module", "Description")
            VALUES
                (
                    '10000000-0000-0000-0000-000000000059',
                    'artimation.view',
                    'Artimation',
                    'View Artimation jobs, execution state, and authorized orchestration history'
                ),
                (
                    '10000000-0000-0000-0000-000000000060',
                    'artimation.execute',
                    'Artimation',
                    'Authorize and queue governed Artimation execution against an approved Target Organization connection'
                ),
                (
                    '10000000-0000-0000-0000-000000000061',
                    'artimation.manage',
                    'Artimation',
                    'Manage permitted Artimation orchestration and operational configuration'
                ),
                (
                    '10000000-0000-0000-0000-000000000062',
                    'artimation.cancel',
                    'Artimation',
                    'Request cancellation of active or queued Artimation jobs'
                )
            ON CONFLICT DO NOTHING;

            INSERT INTO role_permissions
                ("Id", "RoleId", "PermissionId")
            VALUES
                -- Organization Owner
                (
                    '20000000-0000-0000-0000-000000000059',
                    '11111111-1111-1111-1111-111111111111',
                    '10000000-0000-0000-0000-000000000059'
                ),
                (
                    '20000000-0000-0000-0000-000000000060',
                    '11111111-1111-1111-1111-111111111111',
                    '10000000-0000-0000-0000-000000000060'
                ),
                (
                    '20000000-0000-0000-0000-000000000061',
                    '11111111-1111-1111-1111-111111111111',
                    '10000000-0000-0000-0000-000000000061'
                ),
                (
                    '20000000-0000-0000-0000-000000000062',
                    '11111111-1111-1111-1111-111111111111',
                    '10000000-0000-0000-0000-000000000062'
                ),

                -- Organization Admin
                (
                    '21000000-0000-0000-0000-000000000059',
                    '22222222-2222-2222-2222-222222222222',
                    '10000000-0000-0000-0000-000000000059'
                ),
                (
                    '21000000-0000-0000-0000-000000000060',
                    '22222222-2222-2222-2222-222222222222',
                    '10000000-0000-0000-0000-000000000060'
                ),
                (
                    '21000000-0000-0000-0000-000000000061',
                    '22222222-2222-2222-2222-222222222222',
                    '10000000-0000-0000-0000-000000000061'
                ),
                (
                    '21000000-0000-0000-0000-000000000062',
                    '22222222-2222-2222-2222-222222222222',
                    '10000000-0000-0000-0000-000000000062'
                )
            ON CONFLICT DO NOTHING;
            """);
}

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artimation_runner_registrations");

        migrationBuilder.Sql(
            """
            DELETE FROM role_permissions
            WHERE "Id" IN (
                '20000000-0000-0000-0000-000000000059',
                '20000000-0000-0000-0000-000000000060',
                '20000000-0000-0000-0000-000000000061',
                '20000000-0000-0000-0000-000000000062',

                '21000000-0000-0000-0000-000000000059',
                '21000000-0000-0000-0000-000000000060',
                '21000000-0000-0000-0000-000000000061',
                '21000000-0000-0000-0000-000000000062'
            );

            DELETE FROM permissions
            WHERE "Id" IN (
                '10000000-0000-0000-0000-000000000059',
                '10000000-0000-0000-0000-000000000060',
                '10000000-0000-0000-0000-000000000061',
                '10000000-0000-0000-0000-000000000062'
            );
            """);
}
    }
}
