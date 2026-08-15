using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations;

public partial class Step172ReadinessPermissions : Migration
{
    protected override void Up(
        MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            INSERT INTO permissions
                ("Id", "Name", "Module", "Description")
            VALUES
                ('10000000-0000-0000-0000-000000000045', 'readiness.view', 'Assessment Readiness', 'View operational assessment readiness snapshots and readiness trend history.'),
                ('10000000-0000-0000-0000-000000000046', 'readiness.recalculate', 'Assessment Readiness', 'Recalculate operational assessment readiness from authorized tenant assessment data.')
            ON CONFLICT ("Name") DO NOTHING;

            INSERT INTO role_permissions
                ("Id", "RoleId", "PermissionId")
            VALUES
                ('20000000-0000-0000-0000-000000000045', '11111111-1111-1111-1111-111111111111', '10000000-0000-0000-0000-000000000045'),
                ('20000000-0000-0000-0000-000000000046', '11111111-1111-1111-1111-111111111111', '10000000-0000-0000-0000-000000000046'),

                ('21000000-0000-0000-0000-000000000045', '22222222-2222-2222-2222-222222222222', '10000000-0000-0000-0000-000000000045'),
                ('21000000-0000-0000-0000-000000000046', '22222222-2222-2222-2222-222222222222', '10000000-0000-0000-0000-000000000046'),

                ('22000000-0000-0000-0000-000000000045', '33333333-3333-3333-3333-333333333333', '10000000-0000-0000-0000-000000000045'),

                ('23000000-0000-0000-0000-000000000045', '44444444-4444-4444-4444-444444444444', '10000000-0000-0000-0000-000000000045'),

                ('24000000-0000-0000-0000-000000000045', '55555555-5555-5555-5555-555555555555', '10000000-0000-0000-0000-000000000045')
            ON CONFLICT ("RoleId", "PermissionId") DO NOTHING;
            """);
    }

    protected override void Down(
        MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            DELETE FROM role_permissions
            WHERE "Id" IN (
                '20000000-0000-0000-0000-000000000045',
                '20000000-0000-0000-0000-000000000046',
                '21000000-0000-0000-0000-000000000045',
                '21000000-0000-0000-0000-000000000046',
                '22000000-0000-0000-0000-000000000045',
                '23000000-0000-0000-0000-000000000045',
                '24000000-0000-0000-0000-000000000045'
            );

            DELETE FROM permissions
            WHERE "Id" IN (
                '10000000-0000-0000-0000-000000000045',
                '10000000-0000-0000-0000-000000000046'
            );
            """);
    }
}