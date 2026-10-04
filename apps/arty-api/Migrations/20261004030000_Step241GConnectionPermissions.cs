using Arty.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations;

[DbContext(typeof(ArtyDbContext))]
[Migration("20261004030000_Step241GConnectionPermissions")]
public partial class Step241GConnectionPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            INSERT INTO permissions ("Id", "Name", "Module", "Description")
            VALUES
                ('5c5d8991-086f-46e5-a5de-f354618c6f01', 'artimation.connection.view', 'Artimation', 'View target-owned Connection configuration and immutable history.'),
                ('5c5d8991-086f-46e5-a5de-f354618c6f02', 'artimation.connection.create', 'Artimation', 'Create target-owned Connection definitions.'),
                ('5c5d8991-086f-46e5-a5de-f354618c6f03', 'artimation.connection.validate', 'Artimation', 'Validate target-owned Connection configuration.'),
                ('5c5d8991-086f-46e5-a5de-f354618c6f04', 'artimation.connection.publish', 'Artimation', 'Publish immutable target-owned Connection versions.'),
                ('5c5d8991-086f-46e5-a5de-f354618c6f05', 'artimation.connection.activate', 'Artimation', 'Activate target-owned Connection versions.'),
                ('5c5d8991-086f-46e5-a5de-f354618c6f06', 'artimation.connection.disable', 'Artimation', 'Disable target-owned Connections.'),
                ('5c5d8991-086f-46e5-a5de-f354618c6f07', 'artimation.connection.retire', 'Artimation', 'Retire target-owned Connections.')
            ON CONFLICT ("Name") DO NOTHING;
            """);
        // Registration only. No role assignment, legacy backfill or new grants.
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Preserve canonical rows and any explicitly assigned grants on rollback.
        // Unrecognized capabilities remain inert in the previous application.
    }
}
