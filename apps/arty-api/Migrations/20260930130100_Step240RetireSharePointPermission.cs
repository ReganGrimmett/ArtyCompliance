using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations;

/// <summary>
/// Retires only the deferred SharePoint integration. Historical migrations and
/// all other providers remain intact. No external Microsoft permissions change.
/// </summary>
public partial class Step240RetireSharePointPermission : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            CREATE SCHEMA IF NOT EXISTS retired_integrations;

            CREATE TABLE IF NOT EXISTS retired_integrations.integration_retirement_records
            (
                "MigrationId" text NOT NULL,
                "ObjectKind" text NOT NULL,
                "ObjectId" uuid NOT NULL,
                "TargetOrganizationId" uuid NULL,
                "BeforeJson" jsonb NOT NULL,
                "AfterJson" jsonb NULL,
                "RecordedAtUtc" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
                PRIMARY KEY ("MigrationId", "ObjectKind", "ObjectId")
            );

            SET LOCAL lock_timeout = '15s';
            LOCK TABLE permissions, role_permissions IN SHARE ROW EXCLUSIVE MODE;

            DO $arty$
            BEGIN
                IF EXISTS
                (
                    SELECT 1 FROM permissions
                    WHERE "Name" = 'compliance.operations.inventory.sharepoint.view'
                      AND "Id" <> '954f8cdf-7a26-52e5-8d69-1bb8c4177500'::uuid
                )
                OR EXISTS
                (
                    SELECT 1 FROM permissions
                    WHERE "Id" = '954f8cdf-7a26-52e5-8d69-1bb8c4177500'::uuid
                      AND "Name" <> 'compliance.operations.inventory.sharepoint.view'
                ) THEN
                    RAISE EXCEPTION
                        'SharePoint permission retirement stopped: canonical permission identity mismatch';
                END IF;
            END;
            $arty$;

            -- Archive the retired permission and its grants, including any custom-role grant.
            -- Never delete role definitions, membership assignments, or another permission.
            INSERT INTO retired_integrations.integration_retirement_records
                ("MigrationId", "ObjectKind", "ObjectId", "BeforeJson")
            SELECT '20260930130100_Step240RetireSharePointPermission', 'Permission',
                   permission."Id", to_jsonb(permission)
            FROM permissions permission
            WHERE permission."Id" = '954f8cdf-7a26-52e5-8d69-1bb8c4177500'::uuid
              AND permission."Name" = 'compliance.operations.inventory.sharepoint.view'
            ON CONFLICT ("MigrationId", "ObjectKind", "ObjectId") DO NOTHING;

            INSERT INTO retired_integrations.integration_retirement_records
                ("MigrationId", "ObjectKind", "ObjectId", "BeforeJson")
            SELECT '20260930130100_Step240RetireSharePointPermission', 'RolePermission',
                   grant_row."Id", to_jsonb(grant_row)
            FROM role_permissions grant_row
            JOIN permissions permission ON permission."Id" = grant_row."PermissionId"
            WHERE permission."Id" = '954f8cdf-7a26-52e5-8d69-1bb8c4177500'::uuid
              AND permission."Name" = 'compliance.operations.inventory.sharepoint.view'
            ON CONFLICT ("MigrationId", "ObjectKind", "ObjectId") DO NOTHING;

            DELETE FROM role_permissions grant_row
            USING permissions permission
            WHERE grant_row."PermissionId" = permission."Id"
              AND permission."Id" = '954f8cdf-7a26-52e5-8d69-1bb8c4177500'::uuid
              AND permission."Name" = 'compliance.operations.inventory.sharepoint.view';

            DELETE FROM permissions
            WHERE "Id" = '954f8cdf-7a26-52e5-8d69-1bb8c4177500'::uuid
              AND "Name" = 'compliance.operations.inventory.sharepoint.view';
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        throw new InvalidOperationException(
            "This integration retirement is forward-only. Reintroduction requires " +
            "a reviewed forward migration; it must not silently reactivate legacy connections or grants.");
    }
}
