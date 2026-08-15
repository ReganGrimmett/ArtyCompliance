using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations;

public partial class Step173AssessmentExecutionPermissions : Migration
{
    protected override void Up(
        MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            INSERT INTO permissions
                ("Id", "Name", "Module", "Description")
            VALUES
                ('10000000-0000-0000-0000-000000000047', 'assessment.execution.view', 'Assessment Execution', 'View the assessment execution workspace, control hierarchy, execution narratives, determinations, evidence status, findings, work items, and history.'),
                ('10000000-0000-0000-0000-000000000048', 'assessment.execution.edit', 'Assessment Execution', 'Edit assessment implementation statements and execution notes.'),
                ('10000000-0000-0000-0000-000000000049', 'assessment.execution.determine', 'Assessment Execution', 'Record assessment determinations, responsibility assignments, and determination rationale.')
            ON CONFLICT ("Name") DO NOTHING;

            INSERT INTO role_permissions
                ("Id", "RoleId", "PermissionId")
            VALUES
                ('20000000-0000-0000-0000-000000000047', '11111111-1111-1111-1111-111111111111', '10000000-0000-0000-0000-000000000047'),
                ('20000000-0000-0000-0000-000000000048', '11111111-1111-1111-1111-111111111111', '10000000-0000-0000-0000-000000000048'),
                ('20000000-0000-0000-0000-000000000049', '11111111-1111-1111-1111-111111111111', '10000000-0000-0000-0000-000000000049'),

                ('21000000-0000-0000-0000-000000000047', '22222222-2222-2222-2222-222222222222', '10000000-0000-0000-0000-000000000047'),
                ('21000000-0000-0000-0000-000000000048', '22222222-2222-2222-2222-222222222222', '10000000-0000-0000-0000-000000000048'),
                ('21000000-0000-0000-0000-000000000049', '22222222-2222-2222-2222-222222222222', '10000000-0000-0000-0000-000000000049'),

                ('22000000-0000-0000-0000-000000000047', '33333333-3333-3333-3333-333333333333', '10000000-0000-0000-0000-000000000047'),
                ('22000000-0000-0000-0000-000000000049', '33333333-3333-3333-3333-333333333333', '10000000-0000-0000-0000-000000000049'),

                ('23000000-0000-0000-0000-000000000047', '44444444-4444-4444-4444-444444444444', '10000000-0000-0000-0000-000000000047'),

                ('24000000-0000-0000-0000-000000000047', '55555555-5555-5555-5555-555555555555', '10000000-0000-0000-0000-000000000047'),
                ('24000000-0000-0000-0000-000000000048', '55555555-5555-5555-5555-555555555555', '10000000-0000-0000-0000-000000000048')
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
                '20000000-0000-0000-0000-000000000047',
                '20000000-0000-0000-0000-000000000048',
                '20000000-0000-0000-0000-000000000049',
                '21000000-0000-0000-0000-000000000047',
                '21000000-0000-0000-0000-000000000048',
                '21000000-0000-0000-0000-000000000049',
                '22000000-0000-0000-0000-000000000047',
                '22000000-0000-0000-0000-000000000049',
                '23000000-0000-0000-0000-000000000047',
                '24000000-0000-0000-0000-000000000047',
                '24000000-0000-0000-0000-000000000048'
            );

            DELETE FROM permissions
            WHERE "Id" IN (
                '10000000-0000-0000-0000-000000000047',
                '10000000-0000-0000-0000-000000000048',
                '10000000-0000-0000-0000-000000000049'
            );
            """);
    }
}