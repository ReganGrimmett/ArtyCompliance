using Arty.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations;

[DbContext(typeof(ArtyDbContext))]
[Migration("20261001193000_Step241C3ArtimationGranularPermissionBackfill")]
public partial class Step241C3ArtimationGranularPermissionBackfill : Migration
{
    protected override void Up(
        MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
"""
INSERT INTO permissions
    ("Id", "Name", "Module", "Description")
SELECT
    md5(
        'arty:step241c3:permission:' ||
        seed."Name"
    )::uuid,
    seed."Name",
    'Artimation',
    seed."Description"
FROM (
    VALUES
    ('artimation.audit.export', 'Granular Artimation authority for artimation.audit.export.'),
    ('artimation.audit.view', 'Granular Artimation authority for artimation.audit.view.'),
    ('artimation.automation.activate', 'Granular Artimation authority for artimation.automation.activate.'),
    ('artimation.automation.deactivate', 'Granular Artimation authority for artimation.automation.deactivate.'),
    ('artimation.automation.edit', 'Granular Artimation authority for artimation.automation.edit.'),
    ('artimation.automation.publish', 'Granular Artimation authority for artimation.automation.publish.'),
    ('artimation.automation.view', 'Granular Artimation authority for artimation.automation.view.'),
    ('artimation.collect', 'Granular Artimation authority for artimation.collect.'),
    ('artimation.collect.bulk', 'Granular Artimation authority for artimation.collect.bulk.'),
    ('artimation.evidence.download', 'Granular Artimation authority for artimation.evidence.download.'),
    ('artimation.evidence.view', 'Granular Artimation authority for artimation.evidence.view.'),
    ('artimation.runner.admin', 'Granular Artimation authority for artimation.runner.admin.'),
    ('artimation.runs.cancel', 'Granular Artimation authority for artimation.runs.cancel.'),
    ('artimation.runs.diagnostics.view', 'Granular Artimation authority for artimation.runs.diagnostics.view.'),
    ('artimation.runs.rerun', 'Granular Artimation authority for artimation.runs.rerun.'),
    ('artimation.runs.retry', 'Granular Artimation authority for artimation.runs.retry.'),
    ('artimation.runs.view', 'Granular Artimation authority for artimation.runs.view.'),
    ('artimation.schedule.manage', 'Granular Artimation authority for artimation.schedule.manage.'),
    ('artimation.schedule.pause', 'Granular Artimation authority for artimation.schedule.pause.'),
    ('artimation.schedule.resume', 'Granular Artimation authority for artimation.schedule.resume.'),
    ('artimation.script.edit', 'Granular Artimation authority for artimation.script.edit.'),
    ('artimation.script.execute', 'Granular Artimation authority for artimation.script.execute.'),
    ('artimation.script.view', 'Granular Artimation authority for artimation.script.view.'),
    ('artimation.validation.manage', 'Granular Artimation authority for artimation.validation.manage.'),
    ('artimation.validation.test', 'Granular Artimation authority for artimation.validation.test.')
) AS seed("Name", "Description")
ON CONFLICT DO NOTHING;

INSERT INTO role_permissions
    ("Id", "RoleId", "PermissionId")
SELECT
    md5(
        'arty:step241c3:role-permission:' ||
        legacy_grant."RoleId"::text ||
        ':' ||
        granular."Id"::text
    )::uuid,
    legacy_grant."RoleId",
    granular."Id"
FROM role_permissions AS legacy_grant
INNER JOIN permissions AS legacy
    ON legacy."Id" =
        legacy_grant."PermissionId"
INNER JOIN permissions AS granular
    ON granular."Name" IN ('artimation.audit.view', 'artimation.automation.view', 'artimation.evidence.view', 'artimation.runs.diagnostics.view', 'artimation.runs.view', 'artimation.script.view')
WHERE legacy."Name" =
    'artimation.view'
ON CONFLICT ("RoleId", "PermissionId")
DO NOTHING;

INSERT INTO role_permissions
    ("Id", "RoleId", "PermissionId")
SELECT
    md5(
        'arty:step241c3:role-permission:' ||
        legacy_grant."RoleId"::text ||
        ':' ||
        granular."Id"::text
    )::uuid,
    legacy_grant."RoleId",
    granular."Id"
FROM role_permissions AS legacy_grant
INNER JOIN permissions AS legacy
    ON legacy."Id" =
        legacy_grant."PermissionId"
INNER JOIN permissions AS granular
    ON granular."Name" IN ('artimation.collect', 'artimation.collect.bulk', 'artimation.runs.rerun', 'artimation.runs.retry', 'artimation.script.execute', 'artimation.validation.test')
WHERE legacy."Name" =
    'artimation.execute'
ON CONFLICT ("RoleId", "PermissionId")
DO NOTHING;

INSERT INTO role_permissions
    ("Id", "RoleId", "PermissionId")
SELECT
    md5(
        'arty:step241c3:role-permission:' ||
        legacy_grant."RoleId"::text ||
        ':' ||
        granular."Id"::text
    )::uuid,
    legacy_grant."RoleId",
    granular."Id"
FROM role_permissions AS legacy_grant
INNER JOIN permissions AS legacy
    ON legacy."Id" =
        legacy_grant."PermissionId"
INNER JOIN permissions AS granular
    ON granular."Name" IN ('artimation.automation.activate', 'artimation.automation.deactivate', 'artimation.automation.edit', 'artimation.automation.publish', 'artimation.runner.admin', 'artimation.schedule.manage', 'artimation.schedule.pause', 'artimation.schedule.resume', 'artimation.script.edit', 'artimation.validation.manage')
WHERE legacy."Name" =
    'artimation.manage'
ON CONFLICT ("RoleId", "PermissionId")
DO NOTHING;

INSERT INTO role_permissions
    ("Id", "RoleId", "PermissionId")
SELECT
    md5(
        'arty:step241c3:role-permission:' ||
        legacy_grant."RoleId"::text ||
        ':' ||
        granular."Id"::text
    )::uuid,
    legacy_grant."RoleId",
    granular."Id"
FROM role_permissions AS legacy_grant
INNER JOIN permissions AS legacy
    ON legacy."Id" =
        legacy_grant."PermissionId"
INNER JOIN permissions AS granular
    ON granular."Name" IN ('artimation.runs.cancel')
WHERE legacy."Name" =
    'artimation.cancel'
ON CONFLICT ("RoleId", "PermissionId")
DO NOTHING;
""");
    }

    protected override void Down(
        MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
"""
DELETE FROM role_permissions AS role_permission
USING permissions AS permission
WHERE role_permission."PermissionId" =
    permission."Id"
AND permission."Name" IN (
    'artimation.audit.export', 'artimation.audit.view', 'artimation.automation.activate', 'artimation.automation.deactivate', 'artimation.automation.edit', 'artimation.automation.publish', 'artimation.automation.view', 'artimation.collect', 'artimation.collect.bulk', 'artimation.evidence.download', 'artimation.evidence.view', 'artimation.runner.admin', 'artimation.runs.cancel', 'artimation.runs.diagnostics.view', 'artimation.runs.rerun', 'artimation.runs.retry', 'artimation.runs.view', 'artimation.schedule.manage', 'artimation.schedule.pause', 'artimation.schedule.resume', 'artimation.script.edit', 'artimation.script.execute', 'artimation.script.view', 'artimation.validation.manage', 'artimation.validation.test'
)
AND role_permission."Id" =
    md5(
        'arty:step241c3:role-permission:' ||
        role_permission."RoleId"::text ||
        ':' ||
        permission."Id"::text
    )::uuid;

DELETE FROM permissions
WHERE "Name" IN (
    'artimation.audit.export', 'artimation.audit.view', 'artimation.automation.activate', 'artimation.automation.deactivate', 'artimation.automation.edit', 'artimation.automation.publish', 'artimation.automation.view', 'artimation.collect', 'artimation.collect.bulk', 'artimation.evidence.download', 'artimation.evidence.view', 'artimation.runner.admin', 'artimation.runs.cancel', 'artimation.runs.diagnostics.view', 'artimation.runs.rerun', 'artimation.runs.retry', 'artimation.runs.view', 'artimation.schedule.manage', 'artimation.schedule.pause', 'artimation.schedule.resume', 'artimation.script.edit', 'artimation.script.execute', 'artimation.script.view', 'artimation.validation.manage', 'artimation.validation.test'
)
AND "Id" =
    md5(
        'arty:step241c3:permission:' ||
        "Name"
    )::uuid;
""");
    }
}