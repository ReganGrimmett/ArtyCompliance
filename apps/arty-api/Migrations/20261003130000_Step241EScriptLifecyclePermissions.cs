using Arty.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations;

[DbContext(typeof(ArtyDbContext))]
[Migration("20261003130000_Step241EScriptLifecyclePermissions")]
public partial class
    Step241EScriptLifecyclePermissions
    : Migration
{
    protected override void Up(
        MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            INSERT INTO permissions ("Id","Name","Module","Description")
            VALUES
                ('241e0001-0000-4000-8000-000000000001','artimation.script.create','Artimation','Create governed scripts'),
                ('241e0002-0000-4000-8000-000000000002','artimation.script.validate','Artimation','Validate governed script drafts'),
                ('241e0003-0000-4000-8000-000000000003','artimation.script.test','Artimation','Run governed script test executions'),
                ('241e0004-0000-4000-8000-000000000004','artimation.script.publish','Artimation','Publish immutable governed script versions'),
                ('241e0005-0000-4000-8000-000000000005','artimation.script.retire','Artimation','Retire governed scripts')
            ON CONFLICT ("Name") DO NOTHING;
            """);
    }

    protected override void Down(
        MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            DELETE FROM permissions
            WHERE "Name" IN (
                'artimation.script.create',
                'artimation.script.validate',
                'artimation.script.test',
                'artimation.script.publish',
                'artimation.script.retire'
            );
            """);
    }
}