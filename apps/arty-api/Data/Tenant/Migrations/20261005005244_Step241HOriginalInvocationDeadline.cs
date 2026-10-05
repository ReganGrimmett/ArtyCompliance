using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241HOriginalInvocationDeadline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AdmittedNotAfterUtc",
                table: "artimation_action_invocations",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $guard$
                BEGIN
                  IF EXISTS (SELECT 1 FROM artimation_action_invocations WHERE "AdmittedNotAfterUtc" IS NOT NULL) THEN
                    RAISE EXCEPTION 'Original invocation deadline history must be preserved before rollback';
                  END IF;
                END
                $guard$;
                """);
            migrationBuilder.DropColumn(
                name: "AdmittedNotAfterUtc",
                table: "artimation_action_invocations");
        }
    }
}
