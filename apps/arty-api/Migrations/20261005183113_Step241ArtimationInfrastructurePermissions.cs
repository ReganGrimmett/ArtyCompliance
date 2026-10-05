using Arty.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Arty.Api.Migrations;
[DbContext(typeof(ArtyDbContext))]
[Migration("20261005183113_Step241ArtimationInfrastructurePermissions")]
public sealed class Step241ArtimationInfrastructurePermissions:Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)=>migrationBuilder.Sql("""
        INSERT INTO permissions ("Id","Name","Module","Description") VALUES
        ('3a184dd8-e256-42db-882d-7b5225f82401','deployment.view','Deployment','Inspect target-scoped deployment readiness and persisted deployment history.'),
        ('3a184dd8-e256-42db-882d-7b5225f82402','deployment.manage','Deployment','Deploy approved target-scoped infrastructure and verify its configuration.'),
        ('3a184dd8-e256-42db-882d-7b5225f82403','storage.manage','Storage','Manage approved organization storage registrations.')
        ON CONFLICT ("Name") DO NOTHING;
        """);
    // Metadata only. Never backfill user/role grants or delete explicitly assigned
    // capabilities on downgrade; the previous application keeps them inert.
    protected override void Down(MigrationBuilder migrationBuilder){ }
}