using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations;

/// <summary>
/// Retires only the deferred SharePoint integration. Historical migrations and
/// all other providers remain intact. No external Microsoft permissions change.
/// </summary>
public partial class Step240RetireSharePointRuntime : Migration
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

            -- Fail rather than wait indefinitely for another application instance.
            SET LOCAL lock_timeout = '15s';

            -- Hold current connection and configuration inputs stable while checking shared
            -- use and retiring selected connections. No generic provider rows are rewritten.
            LOCK TABLE artimation_connections, artimation_connection_versions,
                compliance_operations_settings_sections IN SHARE ROW EXCLUSIVE MODE;

            -- This migration runs in ONE canonical tenant database through TenantDbContext.
            -- It does not resolve or iterate organization databases, or contact Microsoft.
            -- The service type alone is NOT a retirement selector: it is shared with Entra.
            CREATE TEMP TABLE arty_step240_sp_retiring_connections ON COMMIT DROP AS
            SELECT c."Id", c."TargetOrganizationId", to_jsonb(c) AS "BeforeJson"
            FROM artimation_connections c
            WHERE c."ServiceType" = 'microsoft.graph'
              AND c."Status" <> 'Retired'
              AND
              (
                  EXISTS
                  (
                      SELECT 1
                      FROM artimation_connection_versions v
                      WHERE v."ArtimationConnectionId" = c."Id"
                        AND v."VersionNumber" = c."CurrentPublishedVersionNumber"
                        AND
                        (
                            (
                                v."MetadataJson"->>'schema' =
                                    'compliance.sharepoint.tenant-inventory.v1'
                                AND v."MetadataJson"->>'inventoryMode' = 'TenantWideReadOnly'
                            )
                            OR
                            (
                                jsonb_typeof(v."MetadataJson"->'sharePointSiteId') = 'string'
                                AND length(v."MetadataJson"->>'sharePointSiteId') > 0
                                AND jsonb_typeof(v."MetadataJson"->'sharePointDriveId') = 'string'
                                AND length(v."MetadataJson"->>'sharePointDriveId') > 0
                                AND v."ApprovedScopesJson" @> '["Sites.Selected"]'::jsonb
                            )
                        )
                  )
                  OR
                  (
                      c."Key" = 'compliance.sharepoint.graph'
                      AND c."Status" = 'Draft'
                      AND c."CurrentPublishedVersionNumber" IS NULL
                  )
              );

            -- Do not retire a connection that is also configured for another provider.
            -- A conflict aborts the transaction before ANY current state is changed.
            DO $arty$
            BEGIN
                IF EXISTS
                (
                    SELECT 1
                    FROM compliance_operations_settings_sections settings
                    CROSS JOIN LATERAL jsonb_array_elements(
                        CASE WHEN jsonb_typeof(settings."ConfigurationJson"->'sources') = 'array'
                             THEN settings."ConfigurationJson"->'sources'
                             ELSE '[]'::jsonb END) AS source_rule(value)
                    JOIN pg_temp.arty_step240_sp_retiring_connections candidate
                      ON candidate."TargetOrganizationId" = settings."TargetOrganizationId"
                     AND lower(source_rule.value->>'connectionId') = candidate."Id"::text
                    WHERE settings."SectionKey" = 'data-sources'
                      AND source_rule.value->>'sourceKey' IS DISTINCT FROM 'SharePoint'
                ) THEN
                    RAISE EXCEPTION
                        'SharePoint retirement stopped: a candidate connection is shared by another configured provider';
                END IF;
            END;
            $arty$;

            INSERT INTO retired_integrations.integration_retirement_records
                ("MigrationId", "ObjectKind", "ObjectId", "TargetOrganizationId", "BeforeJson")
            SELECT '20260930130000_Step240RetireSharePointRuntime', 'ArtimationConnection',
                   "Id", "TargetOrganizationId", "BeforeJson"
            FROM pg_temp.arty_step240_sp_retiring_connections
            ON CONFLICT ("MigrationId", "ObjectKind", "ObjectId") DO NOTHING;

            UPDATE artimation_connections c
            SET "Status" = 'Retired',
                "UpdatedAtUtc" = CURRENT_TIMESTAMP,
                "UpdatedByUserId" = NULL,
                "ConcurrencyToken" = gen_random_uuid()
            FROM pg_temp.arty_step240_sp_retiring_connections candidate
            WHERE c."Id" = candidate."Id"
              AND c."TargetOrganizationId" = candidate."TargetOrganizationId";

            -- Published connection versions, credentials, Microsoft sources, and existing
            -- documents/versions/import provenance are intentionally NEVER modified.
            INSERT INTO artimation_audit_events
                ("Id", "EventType", "ConnectionId", "TargetOrganizationId",
                 "ActorOrganizationId", "AccessPath", "Designation", "MetadataJson", "OccurredAtUtc")
            SELECT gen_random_uuid(), 'artimation.connection.status_changed',
                   candidate."Id", candidate."TargetOrganizationId",
                   '00000000-0000-0000-0000-000000000000'::uuid,
                   'SystemMigration', 'Step240SharePointRemoval',
                   jsonb_build_object(
                       'migrationId', '20260930130000_Step240RetireSharePointRuntime',
                       'previousStatus', candidate."BeforeJson"->>'Status',
                       'status', 'Retired', 'reason', 'Integration removed from active product scope'),
                   CURRENT_TIMESTAMP
            FROM pg_temp.arty_step240_sp_retiring_connections candidate;

            -- Update ONLY current configuration. Preserve every other source/rule value and
            -- array order. Original configurations remain in the immutable audit trail.
            DO $arty$
            DECLARE
                settings record;
                array_key text;
                before_config jsonb;
                after_config jsonb;
                kept_values jsonb;
            BEGIN
                FOR settings IN
                    SELECT *
                    FROM compliance_operations_settings_sections
                    WHERE "SectionKey" IN ('data-sources', 'device-coverage-rules', 'alert-rules')
                    FOR UPDATE
                LOOP
                    before_config := settings."ConfigurationJson";

                    array_key := CASE settings."SectionKey"
                        WHEN 'data-sources' THEN 'sources'
                        WHEN 'device-coverage-rules' THEN 'requiredSourceKeys'
                        ELSE 'rules'
                    END;

                    IF NOT (before_config ? array_key) THEN
                        CONTINUE;
                    END IF;

                    IF jsonb_typeof(before_config->array_key) <> 'array' THEN
                        RAISE EXCEPTION
                            'SharePoint retirement stopped: current % configuration has a non-array %',
                            settings."SectionKey", array_key;
                    END IF;

                    SELECT COALESCE(jsonb_agg(item.value ORDER BY item.ordinality), '[]'::jsonb)
                    INTO kept_values
                    FROM jsonb_array_elements(before_config->array_key)
                        WITH ORDINALITY AS item(value, ordinality)
                    WHERE CASE settings."SectionKey"
                        WHEN 'data-sources' THEN
                            item.value->>'sourceKey' IS DISTINCT FROM 'SharePoint'
                        WHEN 'device-coverage-rules' THEN
                            item.value IS DISTINCT FROM '"SharePoint"'::jsonb
                        ELSE
                            item.value->>'changeType' IS DISTINCT FROM 'groups.sharepoint-access-changed'
                    END;

                    after_config := jsonb_set(before_config, ARRAY[array_key], kept_values, false);
                    IF after_config = before_config THEN
                        CONTINUE;
                    END IF;

                    INSERT INTO retired_integrations.integration_retirement_records
                        ("MigrationId", "ObjectKind", "ObjectId", "TargetOrganizationId", "BeforeJson", "AfterJson")
                    VALUES
                        ('20260930130000_Step240RetireSharePointRuntime', 'SettingsSection',
                         settings."Id", settings."TargetOrganizationId", to_jsonb(settings),
                         jsonb_build_object('configuration', after_config, 'version', settings."Version" + 1))
                    ON CONFLICT ("MigrationId", "ObjectKind", "ObjectId") DO NOTHING;

                    UPDATE compliance_operations_settings_sections
                    SET "ConfigurationJson" = after_config,
                        "Version" = settings."Version" + 1,
                        "UpdatedAtUtc" = CURRENT_TIMESTAMP,
                        "UpdatedByUserId" = '00000000-0000-0000-0000-000000000000'::uuid,
                        "ConcurrencyToken" = gen_random_uuid()
                    WHERE "Id" = settings."Id"
                      AND "TargetOrganizationId" = settings."TargetOrganizationId";

                    INSERT INTO compliance_operations_settings_audit_events
                        ("Id", "TargetOrganizationId", "SectionKey", "EventType", "Version",
                         "UserId", "ActorOrganizationId", "AccessPath", "Designation",
                         "BeforeJson", "AfterJson", "OccurredAtUtc")
                    VALUES
                        (gen_random_uuid(), settings."TargetOrganizationId", settings."SectionKey",
                         'compliance.settings.updated', settings."Version" + 1,
                         '00000000-0000-0000-0000-000000000000'::uuid,
                         '00000000-0000-0000-0000-000000000000'::uuid,
                         'SystemMigration', 'Step240SharePointRemoval',
                         before_config, after_config, CURRENT_TIMESTAMP);

                    INSERT INTO compliance_operations_settings_changed_events
                        ("Id", "EventName", "EventSchemaVersion", "TargetOrganizationId",
                         "SectionKey", "SettingsVersion", "ChangeKind", "UserId",
                         "ActorOrganizationId", "AccessPath", "Designation",
                         "BeforeJson", "AfterJson", "OccurredAtUtc")
                    VALUES
                        (gen_random_uuid(), 'ComplianceSettingsChanged', 1,
                         settings."TargetOrganizationId", settings."SectionKey", settings."Version" + 1,
                         'Updated', '00000000-0000-0000-0000-000000000000'::uuid,
                         '00000000-0000-0000-0000-000000000000'::uuid,
                         'SystemMigration', 'Step240SharePointRemoval',
                         before_config, after_config, CURRENT_TIMESTAMP);
                END LOOP;
            END;
            $arty$;

            -- Retain completed runs, observations, bindings, decisions and all linked work.
            -- Pending/running jobs for ONLY the removed source receive a terminal state.
            INSERT INTO retired_integrations.integration_retirement_records
                ("MigrationId", "ObjectKind", "ObjectId", "TargetOrganizationId", "BeforeJson")
            SELECT '20260930130000_Step240RetireSharePointRuntime', 'SourceSyncRun',
                   run."Id", run."TargetOrganizationId", to_jsonb(run)
            FROM compliance_source_sync_runs run
            WHERE run."SourceKey" = 'SharePoint' AND run."Status" IN ('Pending', 'Running')
            ON CONFLICT ("MigrationId", "ObjectKind", "ObjectId") DO NOTHING;

            UPDATE compliance_source_sync_runs
            SET "Status" = 'Cancelled',
                "CompletedAtUtc" = CURRENT_TIMESTAMP,
                "FailureCode" = 'compliance.integration.retired',
                "FailureSummary" = 'SharePoint was removed from active product scope.',
                "ConcurrencyToken" = gen_random_uuid()
            WHERE "SourceKey" = 'SharePoint' AND "Status" IN ('Pending', 'Running');

            INSERT INTO retired_integrations.integration_retirement_records
                ("MigrationId", "ObjectKind", "ObjectId", "TargetOrganizationId", "BeforeJson")
            SELECT '20260930130000_Step240RetireSharePointRuntime', 'NormalizedChange',
                   change."Id", change."TargetOrganizationId", to_jsonb(change)
            FROM compliance_normalized_changes change
            WHERE change."SourceKey" = 'SharePoint'
              AND change."ProcessingState" IN ('Pending', 'Failed')
            ON CONFLICT ("MigrationId", "ObjectKind", "ObjectId") DO NOTHING;

            UPDATE compliance_normalized_changes
            SET "ProcessingState" = 'Suppressed',
                "ProcessingFailureCode" = 'compliance.integration.retired',
                "ProcessedAtUtc" = CURRENT_TIMESTAMP,
                "ConcurrencyToken" = gen_random_uuid()
            WHERE "SourceKey" = 'SharePoint' AND "ProcessingState" IN ('Pending', 'Failed');

            -- These are current runtime pointers, not immutable evidence. Archive them first.
            INSERT INTO retired_integrations.integration_retirement_records
                ("MigrationId", "ObjectKind", "ObjectId", "TargetOrganizationId", "BeforeJson")
            SELECT '20260930130000_Step240RetireSharePointRuntime', 'SourceHealth',
                   health."Id", health."TargetOrganizationId", to_jsonb(health)
            FROM compliance_source_health health
            WHERE health."SourceKey" = 'SharePoint'
            ON CONFLICT ("MigrationId", "ObjectKind", "ObjectId") DO NOTHING;

            DELETE FROM compliance_source_health WHERE "SourceKey" = 'SharePoint';

            INSERT INTO retired_integrations.integration_retirement_records
                ("MigrationId", "ObjectKind", "ObjectId", "TargetOrganizationId", "BeforeJson")
            SELECT '20260930130000_Step240RetireSharePointRuntime', 'SourceSyncCursor',
                   cursor_row."Id", cursor_row."TargetOrganizationId", to_jsonb(cursor_row)
            FROM compliance_source_sync_cursors cursor_row
            WHERE cursor_row."SourceKey" = 'SharePoint'
            ON CONFLICT ("MigrationId", "ObjectKind", "ObjectId") DO NOTHING;

            DELETE FROM compliance_source_sync_cursors WHERE "SourceKey" = 'SharePoint';

            -- Move the two connector-only tables out of the active schema, without dropping
            -- records or following a destructive CASCADE. Their EF mappings are removed.
            ALTER TABLE compliance_sharepoint_access_relationships SET SCHEMA retired_integrations;
            ALTER TABLE compliance_sharepoint_connection_enrollments SET SCHEMA retired_integrations;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        throw new InvalidOperationException(
            "This integration retirement is forward-only. Reintroduction requires " +
            "a reviewed forward migration; it must not silently reactivate legacy connections or grants.");
    }
}
