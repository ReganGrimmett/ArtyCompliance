using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class Step170CalendarPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO permissions ("Id", "Name", "Module", "Description")
                VALUES
                    (
                        '10000000-0000-0000-0000-000000000038',
                        'calendar.view',
                        'Calendar',
                        'View compliance calendar items, deadlines, reminders, recurrence information, ownership, and history'
                    ),
                    (
                        '10000000-0000-0000-0000-000000000039',
                        'calendar.create',
                        'Calendar',
                        'Create organization and assessment calendar items and scheduling records'
                    ),
                    (
                        '10000000-0000-0000-0000-000000000040',
                        'calendar.manage',
                        'Calendar',
                        'Manage calendar items, lifecycle, assignments, reminders, recurrence, archive state, and scheduling metadata'
                    )
                ON CONFLICT ("Name") DO NOTHING;

                INSERT INTO arty_roles
                    ("Id", "Name", "Description", "Scope", "CreatedAtUtc")
                VALUES
                    (
                        'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb',
                        'Scheduler / Resource Manager',
                        'Manage assessment dates, compliance deadlines, reminders, calendar scheduling, and resource ownership',
                        'Organization',
                        CURRENT_TIMESTAMP
                    )
                ON CONFLICT DO NOTHING;

                INSERT INTO role_permissions
                    ("Id", "RoleId", "PermissionId")
                VALUES
                    -- Owner: complete calendar lifecycle
                    (
                        '20000000-0000-0000-0000-000000000038',
                        '11111111-1111-1111-1111-111111111111',
                        '10000000-0000-0000-0000-000000000038'
                    ),
                    (
                        '20000000-0000-0000-0000-000000000039',
                        '11111111-1111-1111-1111-111111111111',
                        '10000000-0000-0000-0000-000000000039'
                    ),
                    (
                        '20000000-0000-0000-0000-000000000040',
                        '11111111-1111-1111-1111-111111111111',
                        '10000000-0000-0000-0000-000000000040'
                    ),

                    -- Admin: complete calendar lifecycle
                    (
                        '21000000-0000-0000-0000-000000000038',
                        '22222222-2222-2222-2222-222222222222',
                        '10000000-0000-0000-0000-000000000038'
                    ),
                    (
                        '21000000-0000-0000-0000-000000000039',
                        '22222222-2222-2222-2222-222222222222',
                        '10000000-0000-0000-0000-000000000039'
                    ),
                    (
                        '21000000-0000-0000-0000-000000000040',
                        '22222222-2222-2222-2222-222222222222',
                        '10000000-0000-0000-0000-000000000040'
                    ),

                    -- Assessor: read only
                    (
                        '22000000-0000-0000-0000-000000000038',
                        '33333333-3333-3333-3333-333333333333',
                        '10000000-0000-0000-0000-000000000038'
                    ),

                    -- Reviewer: read only
                    (
                        '23000000-0000-0000-0000-000000000038',
                        '44444444-4444-4444-4444-444444444444',
                        '10000000-0000-0000-0000-000000000038'
                    ),

                    -- Standard User: read only by default
                    (
                        '24000000-0000-0000-0000-000000000038',
                        '55555555-5555-5555-5555-555555555555',
                        '10000000-0000-0000-0000-000000000038'
                    ),

                    -- Dedicated Scheduler / Resource Manager
                    (
                        '31000000-0000-0000-0000-000000000038',
                        'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb',
                        '10000000-0000-0000-0000-000000000038'
                    ),
                    (
                        '31000000-0000-0000-0000-000000000039',
                        'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb',
                        '10000000-0000-0000-0000-000000000039'
                    ),
                    (
                        '31000000-0000-0000-0000-000000000040',
                        'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb',
                        '10000000-0000-0000-0000-000000000040'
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
                    '20000000-0000-0000-0000-000000000038',
                    '20000000-0000-0000-0000-000000000039',
                    '20000000-0000-0000-0000-000000000040',

                    '21000000-0000-0000-0000-000000000038',
                    '21000000-0000-0000-0000-000000000039',
                    '21000000-0000-0000-0000-000000000040',

                    '22000000-0000-0000-0000-000000000038',
                    '23000000-0000-0000-0000-000000000038',
                    '24000000-0000-0000-0000-000000000038',

                    '31000000-0000-0000-0000-000000000038',
                    '31000000-0000-0000-0000-000000000039',
                    '31000000-0000-0000-0000-000000000040'
                );

                DELETE FROM arty_roles
                WHERE "Id" =
                    'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb';

                DELETE FROM permissions
                WHERE "Id" IN (
                    '10000000-0000-0000-0000-000000000038',
                    '10000000-0000-0000-0000-000000000039',
                    '10000000-0000-0000-0000-000000000040'
                );
                """);
        }
    }
}