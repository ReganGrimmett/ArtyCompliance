using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class Step157FrameworkPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO permissions ("Id", "Name", "Module", "Description")
                VALUES
                    ('10000000-0000-0000-0000-000000000014', 'framework.view', 'Framework', 'View framework definitions and published versions'),
                    ('10000000-0000-0000-0000-000000000015', 'framework.manage', 'Framework', 'Create and manage framework drafts and configuration'),
                    ('10000000-0000-0000-0000-000000000016', 'framework.publish', 'Framework', 'Publish immutable framework versions')
                ON CONFLICT ("Name") DO NOTHING;

                INSERT INTO arty_roles
                    ("Id", "Name", "Description", "Scope", "CreatedAtUtc")
                VALUES
                    (
                        '66666666-6666-6666-6666-666666666666',
                        'Framework / Template Admin',
                        'Manage and publish framework and reusable template definitions',
                        'Organization',
                        CURRENT_TIMESTAMP
                    )
                ON CONFLICT DO NOTHING;

                INSERT INTO role_permissions ("Id", "RoleId", "PermissionId")
                VALUES
                    -- Owner: full framework governance
                    ('20000000-0000-0000-0000-000000000014', '11111111-1111-1111-1111-111111111111', '10000000-0000-0000-0000-000000000014'),
                    ('20000000-0000-0000-0000-000000000015', '11111111-1111-1111-1111-111111111111', '10000000-0000-0000-0000-000000000015'),
                    ('20000000-0000-0000-0000-000000000016', '11111111-1111-1111-1111-111111111111', '10000000-0000-0000-0000-000000000016'),

                    -- Admin: authoring but publishing remains separate
                    ('21000000-0000-0000-0000-000000000014', '22222222-2222-2222-2222-222222222222', '10000000-0000-0000-0000-000000000014'),
                    ('21000000-0000-0000-0000-000000000015', '22222222-2222-2222-2222-222222222222', '10000000-0000-0000-0000-000000000015'),

                    -- Existing read-oriented roles
                    ('22000000-0000-0000-0000-000000000005', '33333333-3333-3333-3333-333333333333', '10000000-0000-0000-0000-000000000014'),
                    ('23000000-0000-0000-0000-000000000006', '44444444-4444-4444-4444-444444444444', '10000000-0000-0000-0000-000000000014'),
                    ('24000000-0000-0000-0000-000000000006', '55555555-5555-5555-5555-555555555555', '10000000-0000-0000-0000-000000000014'),

                    -- Dedicated Framework / Template Admin
                    ('26000000-0000-0000-0000-000000000001', '66666666-6666-6666-6666-666666666666', '10000000-0000-0000-0000-000000000001'),
                    ('26000000-0000-0000-0000-000000000002', '66666666-6666-6666-6666-666666666666', '10000000-0000-0000-0000-000000000005'),
                    ('26000000-0000-0000-0000-000000000003', '66666666-6666-6666-6666-666666666666', '10000000-0000-0000-0000-000000000008'),
                    ('26000000-0000-0000-0000-000000000004', '66666666-6666-6666-6666-666666666666', '10000000-0000-0000-0000-000000000012'),
                    ('26000000-0000-0000-0000-000000000005', '66666666-6666-6666-6666-666666666666', '10000000-0000-0000-0000-000000000014'),
                    ('26000000-0000-0000-0000-000000000006', '66666666-6666-6666-6666-666666666666', '10000000-0000-0000-0000-000000000015'),
                    ('26000000-0000-0000-0000-000000000007', '66666666-6666-6666-6666-666666666666', '10000000-0000-0000-0000-000000000016')
                ON CONFLICT ("RoleId", "PermissionId") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DELETE FROM role_permissions
                WHERE "PermissionId" IN (
                    '10000000-0000-0000-0000-000000000014',
                    '10000000-0000-0000-0000-000000000015',
                    '10000000-0000-0000-0000-000000000016'
                )
                OR "RoleId" =
                    '66666666-6666-6666-6666-666666666666';

                DELETE FROM arty_roles
                WHERE "Id" =
                    '66666666-6666-6666-6666-666666666666';

                DELETE FROM permissions
                WHERE "Id" IN (
                    '10000000-0000-0000-0000-000000000014',
                    '10000000-0000-0000-0000-000000000015',
                    '10000000-0000-0000-0000-000000000016'
                );
                """);
        }
    }
}
