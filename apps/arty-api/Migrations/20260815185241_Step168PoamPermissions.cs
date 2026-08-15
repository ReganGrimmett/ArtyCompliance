using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class Step168PoamPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO permissions ("Id", "Name", "Module", "Description")
                VALUES
                    (
                        '10000000-0000-0000-0000-000000000033',
                        'poam.view',
                        'POA&M',
                        'View POA&M plans, remediation items, milestones, eligibility state, and history'
                    ),
                    (
                        '10000000-0000-0000-0000-000000000034',
                        'poam.create',
                        'POA&M',
                        'Create POA&M plans for assessment remediation and permitted conditional-status workflows'
                    ),
                    (
                        '10000000-0000-0000-0000-000000000035',
                        'poam.manage',
                        'POA&M',
                        'Manage POA&M plans, remediation items, milestones, assignments, and workflow'
                    ),
                    (
                        '10000000-0000-0000-0000-000000000036',
                        'poam.validate',
                        'POA&M',
                        'Validate remediation completion and POA&M closeout readiness'
                    ),
                    (
                        '10000000-0000-0000-0000-000000000037',
                        'poam.close',
                        'POA&M',
                        'Close or expire validated POA&M plans'
                    )
                ON CONFLICT ("Name") DO NOTHING;

                INSERT INTO arty_roles
                    ("Id", "Name", "Description", "Scope", "CreatedAtUtc")
                VALUES
                    (
                        'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
                        'POA&M Manager',
                        'Manage POA&M remediation plans, items, milestones, validation, and closeout',
                        'Organization',
                        CURRENT_TIMESTAMP
                    )
                ON CONFLICT DO NOTHING;

                INSERT INTO role_permissions
                    ("Id", "RoleId", "PermissionId")
                VALUES
                    -- Owner: complete POA&M lifecycle
                    (
                        '20000000-0000-0000-0000-000000000033',
                        '11111111-1111-1111-1111-111111111111',
                        '10000000-0000-0000-0000-000000000033'
                    ),
                    (
                        '20000000-0000-0000-0000-000000000034',
                        '11111111-1111-1111-1111-111111111111',
                        '10000000-0000-0000-0000-000000000034'
                    ),
                    (
                        '20000000-0000-0000-0000-000000000035',
                        '11111111-1111-1111-1111-111111111111',
                        '10000000-0000-0000-0000-000000000035'
                    ),
                    (
                        '20000000-0000-0000-0000-000000000036',
                        '11111111-1111-1111-1111-111111111111',
                        '10000000-0000-0000-0000-000000000036'
                    ),
                    (
                        '20000000-0000-0000-0000-000000000037',
                        '11111111-1111-1111-1111-111111111111',
                        '10000000-0000-0000-0000-000000000037'
                    ),

                    -- Admin: complete POA&M lifecycle
                    (
                        '21000000-0000-0000-0000-000000000033',
                        '22222222-2222-2222-2222-222222222222',
                        '10000000-0000-0000-0000-000000000033'
                    ),
                    (
                        '21000000-0000-0000-0000-000000000034',
                        '22222222-2222-2222-2222-222222222222',
                        '10000000-0000-0000-0000-000000000034'
                    ),
                    (
                        '21000000-0000-0000-0000-000000000035',
                        '22222222-2222-2222-2222-222222222222',
                        '10000000-0000-0000-0000-000000000035'
                    ),
                    (
                        '21000000-0000-0000-0000-000000000036',
                        '22222222-2222-2222-2222-222222222222',
                        '10000000-0000-0000-0000-000000000036'
                    ),
                    (
                        '21000000-0000-0000-0000-000000000037',
                        '22222222-2222-2222-2222-222222222222',
                        '10000000-0000-0000-0000-000000000037'
                    ),

                    -- Assessor: read only
                    (
                        '22000000-0000-0000-0000-000000000033',
                        '33333333-3333-3333-3333-333333333333',
                        '10000000-0000-0000-0000-000000000033'
                    ),

                    -- Reviewer: view and validate, but cannot manage or close
                    (
                        '23000000-0000-0000-0000-000000000033',
                        '44444444-4444-4444-4444-444444444444',
                        '10000000-0000-0000-0000-000000000033'
                    ),
                    (
                        '23000000-0000-0000-0000-000000000036',
                        '44444444-4444-4444-4444-444444444444',
                        '10000000-0000-0000-0000-000000000036'
                    ),

                    -- Standard User: read only by default
                    (
                        '24000000-0000-0000-0000-000000000033',
                        '55555555-5555-5555-5555-555555555555',
                        '10000000-0000-0000-0000-000000000033'
                    ),

                    -- Dedicated POA&M Manager: complete lifecycle
                    (
                        '30000000-0000-0000-0000-000000000033',
                        'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
                        '10000000-0000-0000-0000-000000000033'
                    ),
                    (
                        '30000000-0000-0000-0000-000000000034',
                        'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
                        '10000000-0000-0000-0000-000000000034'
                    ),
                    (
                        '30000000-0000-0000-0000-000000000035',
                        'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
                        '10000000-0000-0000-0000-000000000035'
                    ),
                    (
                        '30000000-0000-0000-0000-000000000036',
                        'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
                        '10000000-0000-0000-0000-000000000036'
                    ),
                    (
                        '30000000-0000-0000-0000-000000000037',
                        'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
                        '10000000-0000-0000-0000-000000000037'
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
                    '20000000-0000-0000-0000-000000000033',
                    '20000000-0000-0000-0000-000000000034',
                    '20000000-0000-0000-0000-000000000035',
                    '20000000-0000-0000-0000-000000000036',
                    '20000000-0000-0000-0000-000000000037',

                    '21000000-0000-0000-0000-000000000033',
                    '21000000-0000-0000-0000-000000000034',
                    '21000000-0000-0000-0000-000000000035',
                    '21000000-0000-0000-0000-000000000036',
                    '21000000-0000-0000-0000-000000000037',

                    '22000000-0000-0000-0000-000000000033',

                    '23000000-0000-0000-0000-000000000033',
                    '23000000-0000-0000-0000-000000000036',

                    '24000000-0000-0000-0000-000000000033',

                    '30000000-0000-0000-0000-000000000033',
                    '30000000-0000-0000-0000-000000000034',
                    '30000000-0000-0000-0000-000000000035',
                    '30000000-0000-0000-0000-000000000036',
                    '30000000-0000-0000-0000-000000000037'
                );

                DELETE FROM arty_roles
                WHERE "Id" =
                    'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa';

                DELETE FROM permissions
                WHERE "Id" IN (
                    '10000000-0000-0000-0000-000000000033',
                    '10000000-0000-0000-0000-000000000034',
                    '10000000-0000-0000-0000-000000000035',
                    '10000000-0000-0000-0000-000000000036',
                    '10000000-0000-0000-0000-000000000037'
                );
                """);
        }
    }
}