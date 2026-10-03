using Arty.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations;

[DbContext(typeof(ArtyDbContext))]
[Migration("20261002180000_Step241D5HumanReviewPermissions")]
public partial class Step241D5HumanReviewPermissions : Migration
{
    // STEP241D5EC_REVIEW_PERMISSION_REGISTRATION
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            INSERT INTO permissions ("Id", "Name", "Module", "Description")
            VALUES
                ('6c5d8991-086f-46e5-a5de-f354618c6f01', 'artimation.human-review.view', 'Artimation', 'View governed human-review requests and decisions.'),
                ('6c5d8991-086f-46e5-a5de-f354618c6f02', 'artimation.human-review.continue', 'Artimation', 'Authorize eligible workflow continuation after human review; not evidence approval.'),
                ('6c5d8991-086f-46e5-a5de-f354618c6f03', 'artimation.human-review.reject', 'Artimation', 'Reject a pending governed human review.')
            ON CONFLICT ("Name") DO NOTHING;
            """);
        // No role_permissions insertion or legacy-grant expansion.
        // Existing assignments do not acquire review decision authority.
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Preserve canonical registry rows and any explicitly assigned grants.
        // Application rollback must not destroy later authorization decisions.
        // Retained rows are inert in code that does not recognize these keys.
    }
}
