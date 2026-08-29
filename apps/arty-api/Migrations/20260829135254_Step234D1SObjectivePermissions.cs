using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class Step234D1SObjectivePermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        migrationBuilder.Sql(
            """
            INSERT INTO permissions
                ("Id", "Name", "Module", "Description")
            VALUES
                (
                    '15000000-0000-0000-0000-000000000001',
                    'assessment.objective.view',
                    'Assessment Objective',
                    'View the canonical Assessment Objective workspace and authorized contextual projections.'
                ),
                (
                    '15000000-0000-0000-0000-000000000002',
                    'assessment.objective.preparation.edit',
                    'Assessment Objective',
                    'Edit Objective Preparation Status during an authorized Assessment preparation lifecycle.'
                ),
                (
                    '15000000-0000-0000-0000-000000000003',
                    'assessment.objective.trending.edit',
                    'Assessment Objective',
                    'Edit the preliminary Trending Determination for an Objective.'
                ),
                (
                    '15000000-0000-0000-0000-000000000004',
                    'assessment.objective.implementation.edit',
                    'Assessment Objective',
                    'Edit the Objective Implementation Statement.'
                ),
                (
                    '15000000-0000-0000-0000-000000000005',
                    'assessment.objective.notes.edit',
                    'Assessment Objective',
                    'Edit governed Objective Summary Notes.'
                ),
                (
                    '15000000-0000-0000-0000-000000000006',
                    'assessment.objective.c3pao.evidence.edit',
                    'Assessment Objective',
                    'Edit formal C3PAO Evidence Status for an Objective.'
                ),
                (
                    '15000000-0000-0000-0000-000000000007',
                    'assessment.objective.c3pao.determine',
                    'Assessment Objective',
                    'Set or clear the formal C3PAO Final Determination subject to Assessment lifecycle and assignment rules.'
                ),
                (
                    '15000000-0000-0000-0000-000000000008',
                    'assessment.objective.c3pao.notes.edit',
                    'Assessment Objective',
                    'Edit governed formal C3PAO Assessment Notes.'
                ),
                (
                    '15000000-0000-0000-0000-000000000009',
                    'assessment.objective.history.view',
                    'Assessment Objective',
                    'View authoritative Objective activity and audit history.'
                )
            ON CONFLICT ("Name") DO NOTHING;

            /*
             * Preserve existing role semantics without broadening
             * access. Any current or customer-defined role that
             * already possesses the legacy execution capability is
             * given only the corresponding new Objective capability.
             */
            INSERT INTO role_permissions
                ("Id", "RoleId", "PermissionId")
            SELECT
                md5(
                    legacy_role."RoleId"::text ||
                    ':' ||
                    objective_permission."Id"::text
                )::uuid,
                legacy_role."RoleId",
                objective_permission."Id"
            FROM role_permissions AS legacy_role
            INNER JOIN permissions AS legacy_permission
                ON legacy_permission."Id" =
                    legacy_role."PermissionId"
            CROSS JOIN permissions AS objective_permission
            WHERE
                legacy_permission."Name" =
                    'assessment.execution.view'
                AND objective_permission."Name" IN
                (
                    'assessment.objective.view',
                    'assessment.objective.history.view'
                )
            ON CONFLICT DO NOTHING;

            INSERT INTO role_permissions
                ("Id", "RoleId", "PermissionId")
            SELECT
                md5(
                    legacy_role."RoleId"::text ||
                    ':' ||
                    objective_permission."Id"::text
                )::uuid,
                legacy_role."RoleId",
                objective_permission."Id"
            FROM role_permissions AS legacy_role
            INNER JOIN permissions AS legacy_permission
                ON legacy_permission."Id" =
                    legacy_role."PermissionId"
            CROSS JOIN permissions AS objective_permission
            WHERE
                legacy_permission."Name" =
                    'assessment.execution.edit'
                AND objective_permission."Name" IN
                (
                    'assessment.objective.preparation.edit',
                    'assessment.objective.trending.edit',
                    'assessment.objective.implementation.edit',
                    'assessment.objective.notes.edit'
                )
            ON CONFLICT DO NOTHING;

            INSERT INTO role_permissions
                ("Id", "RoleId", "PermissionId")
            SELECT
                md5(
                    legacy_role."RoleId"::text ||
                    ':' ||
                    objective_permission."Id"::text
                )::uuid,
                legacy_role."RoleId",
                objective_permission."Id"
            FROM role_permissions AS legacy_role
            INNER JOIN permissions AS legacy_permission
                ON legacy_permission."Id" =
                    legacy_role."PermissionId"
            CROSS JOIN permissions AS objective_permission
            WHERE
                legacy_permission."Name" =
                    'assessment.execution.determine'
                AND objective_permission."Name" IN
                (
                    'assessment.objective.c3pao.evidence.edit',
                    'assessment.objective.c3pao.determine',
                    'assessment.objective.c3pao.notes.edit'
                )
            ON CONFLICT DO NOTHING;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
        {
        migrationBuilder.Sql(
            """
            DELETE FROM role_permissions
            WHERE "PermissionId" IN
            (
                SELECT "Id"
                FROM permissions
                WHERE "Name" IN
                (
                    'assessment.objective.view',
                    'assessment.objective.preparation.edit',
                    'assessment.objective.trending.edit',
                    'assessment.objective.implementation.edit',
                    'assessment.objective.notes.edit',
                    'assessment.objective.c3pao.evidence.edit',
                    'assessment.objective.c3pao.determine',
                    'assessment.objective.c3pao.notes.edit',
                    'assessment.objective.history.view'
                )
            );

            DELETE FROM permissions
            WHERE "Name" IN
            (
                'assessment.objective.view',
                'assessment.objective.preparation.edit',
                'assessment.objective.trending.edit',
                'assessment.objective.implementation.edit',
                'assessment.objective.notes.edit',
                'assessment.objective.c3pao.evidence.edit',
                'assessment.objective.c3pao.determine',
                'assessment.objective.c3pao.notes.edit',
                'assessment.objective.history.view'
            );
            """);
    }


    }
}
