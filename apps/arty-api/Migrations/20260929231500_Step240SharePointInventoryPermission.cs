using Arty.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations;

[DbContext(typeof(ArtyDbContext))]
[Migration("20260929231500_Step240SharePointInventoryPermission")]
public partial class Step240SharePointInventoryPermission : Migration
{
    private const string PermissionKey =
        "compliance.operations.inventory.sharepoint.view";

    protected override void Up(
        MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            DO $arty$
            BEGIN
                IF EXISTS
                (
                    SELECT 1
                    FROM permissions
                    WHERE
                        "Name" =
                            'compliance.operations.inventory.sharepoint.view'
                        AND
                        "Id" <>
                            '954f8cdf-7a26-52e5-8d69-1bb8c4177500'::uuid
                )
                THEN
                    RAISE EXCEPTION
                        'SharePoint inventory permission name is already bound to another identity';
                END IF;

                IF EXISTS
                (
                    SELECT 1
                    FROM permissions
                    WHERE
                        "Id" =
                            '954f8cdf-7a26-52e5-8d69-1bb8c4177500'::uuid
                        AND
                        "Name" <>
                            'compliance.operations.inventory.sharepoint.view'
                )
                THEN
                    RAISE EXCEPTION
                        'SharePoint inventory permission identity is already bound to another permission';
                END IF;

                IF EXISTS
                (
                    SELECT 1
                    FROM permissions
                    WHERE
                        "Id" =
                            '954f8cdf-7a26-52e5-8d69-1bb8c4177500'::uuid
                        AND
                        (
                            "Module" <>
                                'Compliance Operations / SharePoint'
                            OR
                            "Description" <>
                                'View SharePoint site inventory and directory-derived membership evidence'
                        )
                )
                THEN
                    RAISE EXCEPTION
                        'SharePoint inventory permission metadata conflicts with the canonical definition';
                END IF;

                IF NOT EXISTS
                (
                    SELECT 1
                    FROM arty_roles
                    WHERE
                        "Id" =
                            '11111111-1111-1111-1111-111111111111'::uuid
                        AND
                        "Name" =
                            'Owner'
                )
                THEN
                    RAISE EXCEPTION
                        'Canonical Owner role is unavailable';
                END IF;

                IF NOT EXISTS
                (
                    SELECT 1
                    FROM arty_roles
                    WHERE
                        "Id" =
                            '22222222-2222-2222-2222-222222222222'::uuid
                        AND
                        "Name" =
                            'Admin'
                )
                THEN
                    RAISE EXCEPTION
                        'Canonical Admin role is unavailable';
                END IF;

                IF NOT EXISTS
                (
                    SELECT 1
                    FROM arty_roles
                    WHERE
                        "Id" =
                            '89ac30a2-2479-50ec-90aa-cb0afd1a6290'::uuid
                        AND
                        "Name" =
                            'Compliance Operations Viewer'
                )
                THEN
                    RAISE EXCEPTION
                        'Canonical Compliance Operations Viewer role is unavailable';
                END IF;

                IF NOT EXISTS
                (
                    SELECT 1
                    FROM arty_roles
                    WHERE
                        "Id" =
                            'bbe708ac-8957-5d3c-a7fe-5829735d227e'::uuid
                        AND
                        "Name" =
                            'Compliance Operations Reviewer'
                )
                THEN
                    RAISE EXCEPTION
                        'Canonical Compliance Operations Reviewer role is unavailable';
                END IF;

                IF NOT EXISTS
                (
                    SELECT 1
                    FROM arty_roles
                    WHERE
                        "Id" =
                            '8a1cbd08-200a-5f32-acaa-733ee0806cb2'::uuid
                        AND
                        "Name" =
                            'Compliance Inventory Steward'
                )
                THEN
                    RAISE EXCEPTION
                        'Canonical Compliance Inventory Steward role is unavailable';
                END IF;

                IF EXISTS
                (
                    SELECT 1
                    FROM role_permissions
                    WHERE
                        "Id" =
                            '341bcee7-825f-5cf4-b4ba-b235dda2900f'::uuid
                        AND
                        "RoleId" <>
                            '11111111-1111-1111-1111-111111111111'::uuid
                )
                OR EXISTS
                (
                    SELECT 1
                    FROM role_permissions
                    WHERE
                        "Id" =
                            '9ed67fdf-fc69-5b9c-8ebc-432d21147b59'::uuid
                        AND
                        "RoleId" <>
                            '22222222-2222-2222-2222-222222222222'::uuid
                )
                OR EXISTS
                (
                    SELECT 1
                    FROM role_permissions
                    WHERE
                        "Id" =
                            '299378c8-ac0f-55ce-8e81-13c87c6c570a'::uuid
                        AND
                        "RoleId" <>
                            '89ac30a2-2479-50ec-90aa-cb0afd1a6290'::uuid
                )
                OR EXISTS
                (
                    SELECT 1
                    FROM role_permissions
                    WHERE
                        "Id" =
                            '5f6f1879-766e-53bb-9876-29ca67af8d76'::uuid
                        AND
                        "RoleId" <>
                            'bbe708ac-8957-5d3c-a7fe-5829735d227e'::uuid
                )
                OR EXISTS
                (
                    SELECT 1
                    FROM role_permissions
                    WHERE
                        "Id" =
                            '460e7e9b-11e5-51d7-8c2d-e286205fe61f'::uuid
                        AND
                        "RoleId" <>
                            '8a1cbd08-200a-5f32-acaa-733ee0806cb2'::uuid
                )
                THEN
                    RAISE EXCEPTION
                        'SharePoint inventory built-in role grant identity conflict';
                END IF;
            END;
            $arty$;

            INSERT INTO permissions
                (
                    "Id",
                    "Name",
                    "Module",
                    "Description"
                )
            VALUES
                (
                    '954f8cdf-7a26-52e5-8d69-1bb8c4177500',
                    'compliance.operations.inventory.sharepoint.view',
                    'Compliance Operations / SharePoint',
                    'View SharePoint site inventory and directory-derived membership evidence'
                )
            ON CONFLICT ("Name") DO NOTHING;

            WITH seed(
                "Id",
                "RoleId"
            ) AS
            (
                VALUES
                    (
                        '341bcee7-825f-5cf4-b4ba-b235dda2900f',
                        '11111111-1111-1111-1111-111111111111'
                    ),
                    (
                        '9ed67fdf-fc69-5b9c-8ebc-432d21147b59',
                        '22222222-2222-2222-2222-222222222222'
                    ),
                    (
                        '299378c8-ac0f-55ce-8e81-13c87c6c570a',
                        '89ac30a2-2479-50ec-90aa-cb0afd1a6290'
                    ),
                    (
                        '5f6f1879-766e-53bb-9876-29ca67af8d76',
                        'bbe708ac-8957-5d3c-a7fe-5829735d227e'
                    ),
                    (
                        '460e7e9b-11e5-51d7-8c2d-e286205fe61f',
                        '8a1cbd08-200a-5f32-acaa-733ee0806cb2'
                    )
            )
            INSERT INTO role_permissions
                (
                    "Id",
                    "RoleId",
                    "PermissionId"
                )
            SELECT
                seed."Id"::uuid,
                seed."RoleId"::uuid,
                permission."Id"
            FROM seed
            JOIN permissions permission
                ON
                    permission."Id" =
                        '954f8cdf-7a26-52e5-8d69-1bb8c4177500'::uuid
                    AND
                    permission."Name" =
                        'compliance.operations.inventory.sharepoint.view'
            ON CONFLICT
                (
                    "RoleId",
                    "PermissionId"
                )
            DO NOTHING;
            """);
    }

    protected override void Down(
        MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            DELETE FROM role_permissions
            WHERE
                (
                    "Id",
                    "RoleId"
                )
                IN
                (
                    (
                        '341bcee7-825f-5cf4-b4ba-b235dda2900f'::uuid,
                        '11111111-1111-1111-1111-111111111111'::uuid
                    ),
                    (
                        '9ed67fdf-fc69-5b9c-8ebc-432d21147b59'::uuid,
                        '22222222-2222-2222-2222-222222222222'::uuid
                    ),
                    (
                        '299378c8-ac0f-55ce-8e81-13c87c6c570a'::uuid,
                        '89ac30a2-2479-50ec-90aa-cb0afd1a6290'::uuid
                    ),
                    (
                        '5f6f1879-766e-53bb-9876-29ca67af8d76'::uuid,
                        'bbe708ac-8957-5d3c-a7fe-5829735d227e'::uuid
                    ),
                    (
                        '460e7e9b-11e5-51d7-8c2d-e286205fe61f'::uuid,
                        '8a1cbd08-200a-5f32-acaa-733ee0806cb2'::uuid
                    )
                )
                AND
                "PermissionId" =
                    '954f8cdf-7a26-52e5-8d69-1bb8c4177500'::uuid;

            DELETE FROM permissions permission
            WHERE
                permission."Id" =
                    '954f8cdf-7a26-52e5-8d69-1bb8c4177500'::uuid
                AND
                permission."Name" =
                    'compliance.operations.inventory.sharepoint.view'
                AND
                NOT EXISTS
                (
                    SELECT 1
                    FROM role_permissions grant_row
                    WHERE
                        grant_row."PermissionId" =
                            permission."Id"
                );
            """);
    }
}
