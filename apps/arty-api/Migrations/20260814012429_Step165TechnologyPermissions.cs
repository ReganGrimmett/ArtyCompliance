using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class Step165TechnologyPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO permissions ("Id", "Name", "Module", "Description")
                VALUES
                    (
                        '10000000-0000-0000-0000-000000000017',
                        'technology.view',
                        'Technology',
                        'View Technology Registry definitions, service offerings, mappings, and assessment scope'
                    ),
                    (
                        '10000000-0000-0000-0000-000000000018',
                        'technology.manage',
                        'Technology',
                        'Create and manage Technology Registry definitions, metadata, mappings, and configuration'
                    )
                ON CONFLICT ("Name") DO NOTHING;

                INSERT INTO arty_roles
                    ("Id", "Name", "Description", "Scope", "CreatedAtUtc")
                VALUES
                    (
                        '77777777-7777-7777-7777-777777777777',
                        'Technology Manager',
                        'Manage the Technology Registry, in-scope inventory, service metadata, and mappings',
                        'Organization',
                        CURRENT_TIMESTAMP
                    )
                ON CONFLICT DO NOTHING;

                INSERT INTO role_permissions ("Id", "RoleId", "PermissionId")
                VALUES
                    -- Organization Owner: full Technology Registry governance
                    (
                        '20000000-0000-0000-0000-000000000017',
                        '11111111-1111-1111-1111-111111111111',
                        '10000000-0000-0000-0000-000000000017'
                    ),
                    (
                        '20000000-0000-0000-0000-000000000018',
                        '11111111-1111-1111-1111-111111111111',
                        '10000000-0000-0000-0000-000000000018'
                    ),

                    -- Organization Admin: view and manage
                    (
                        '21000000-0000-0000-0000-000000000017',
                        '22222222-2222-2222-2222-222222222222',
                        '10000000-0000-0000-0000-000000000017'
                    ),
                    (
                        '21000000-0000-0000-0000-000000000018',
                        '22222222-2222-2222-2222-222222222222',
                        '10000000-0000-0000-0000-000000000018'
                    ),

                    -- Assessor: read only
                    (
                        '22000000-0000-0000-0000-000000000017',
                        '33333333-3333-3333-3333-333333333333',
                        '10000000-0000-0000-0000-000000000017'
                    ),

                    -- Reviewer: read only
                    (
                        '23000000-0000-0000-0000-000000000017',
                        '44444444-4444-4444-4444-444444444444',
                        '10000000-0000-0000-0000-000000000017'
                    ),

                    -- Standard User: read only
                    (
                        '24000000-0000-0000-0000-000000000017',
                        '55555555-5555-5555-5555-555555555555',
                        '10000000-0000-0000-0000-000000000017'
                    ),

                    -- Dedicated Technology Manager: full Technology Registry management
                    (
                        '27000000-0000-0000-0000-000000000017',
                        '77777777-7777-7777-7777-777777777777',
                        '10000000-0000-0000-0000-000000000017'
                    ),
                    (
                        '27000000-0000-0000-0000-000000000018',
                        '77777777-7777-7777-7777-777777777777',
                        '10000000-0000-0000-0000-000000000018'
                    )
                ON CONFLICT ("RoleId", "PermissionId") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DELETE FROM role_permissions
                WHERE "Id" IN (
                    '20000000-0000-0000-0000-000000000017',
                    '20000000-0000-0000-0000-000000000018',
                    '21000000-0000-0000-0000-000000000017',
                    '21000000-0000-0000-0000-000000000018',
                    '22000000-0000-0000-0000-000000000017',
                    '23000000-0000-0000-0000-000000000017',
                    '24000000-0000-0000-0000-000000000017',
                    '27000000-0000-0000-0000-000000000017',
                    '27000000-0000-0000-0000-000000000018'
                );

                DELETE FROM arty_roles
                WHERE "Id" =
                    '77777777-7777-7777-7777-777777777777';

                DELETE FROM permissions
                WHERE "Id" IN (
                    '10000000-0000-0000-0000-000000000017',
                    '10000000-0000-0000-0000-000000000018'
                );
                """);
        }
    }
}
