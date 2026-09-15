using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceMicrosoftGraphChangeNotificationTests
{
    [Fact]
    public void Users_resource_maps_to_users_scope()
    {
        Assert.True(
            ComplianceMicrosoftGraphChangeNotificationRules
                .TryResolveScope(
                    "Users/11111111-1111-1111-1111-111111111111",
                    out var scope));

        Assert.Equal(
            ComplianceOperationsSyncScopes.Users,
            scope);
    }

    [Fact]
    public void Groups_resource_maps_to_groups_scope()
    {
        Assert.True(
            ComplianceMicrosoftGraphChangeNotificationRules
                .TryResolveScope(
                    "/groups/11111111-1111-1111-1111-111111111111",
                    out var scope));

        Assert.Equal(
            ComplianceOperationsSyncScopes.Groups,
            scope);
    }

    [Fact]
    public void Unsupported_resource_is_not_promoted()
    {
        Assert.False(
            ComplianceMicrosoftGraphChangeNotificationRules
                .TryResolveScope(
                    "/devices/11111111-1111-1111-1111-111111111111",
                    out _));
    }

    [Fact]
    public void User_and_group_supported_change_types_are_update_and_delete()
    {
        Assert.True(
            ComplianceMicrosoftGraphChangeNotificationRules
                .IsSupportedChangeType(
                    "updated"));

        Assert.True(
            ComplianceMicrosoftGraphChangeNotificationRules
                .IsSupportedChangeType(
                    "deleted"));

        Assert.False(
            ComplianceMicrosoftGraphChangeNotificationRules
                .IsSupportedChangeType(
                    "created"));
    }

    [Fact]
    public void Lifecycle_notifications_are_not_inventory_change_triggers()
    {
        Assert.True(
            ComplianceMicrosoftGraphChangeNotificationRules
                .IsLifecycleNotification(
                    "reauthorizationRequired"));

        Assert.False(
            ComplianceMicrosoftGraphChangeNotificationRules
                .IsLifecycleNotification(
                    null));
    }

    [Fact]
    public void Event_idempotency_is_stable()
    {
        var first =
            ComplianceMicrosoftGraphChangeNotificationRules
                .BuildEventIdempotencyKey(
                    ComplianceOperationsSyncScopes.Users,
                    "subscription-1",
                    "notification-1",
                    "Users/user-1",
                    "updated",
                    "tenant-1");

        var second =
            ComplianceMicrosoftGraphChangeNotificationRules
                .BuildEventIdempotencyKey(
                    ComplianceOperationsSyncScopes.Users,
                    "subscription-1",
                    "notification-1",
                    "Users/user-1",
                    "updated",
                    "tenant-1");

        Assert.Equal(
            first,
            second);

        Assert.True(
            first.Length <=
                200);
    }

    [Fact]
    public void Different_notifications_have_distinct_event_keys()
    {
        var first =
            ComplianceMicrosoftGraphChangeNotificationRules
                .BuildEventIdempotencyKey(
                    ComplianceOperationsSyncScopes.Users,
                    "subscription-1",
                    "notification-1",
                    "Users/user-1",
                    "updated",
                    "tenant-1");

        var second =
            ComplianceMicrosoftGraphChangeNotificationRules
                .BuildEventIdempotencyKey(
                    ComplianceOperationsSyncScopes.Users,
                    "subscription-1",
                    "notification-2",
                    "Users/user-1",
                    "updated",
                    "tenant-1");

        Assert.NotEqual(
            first,
            second);
    }

    [Fact]
    public void Validation_token_is_returned_without_normalization()
    {
        const string token =
            "opaque%2BGraph-token_123";

        Assert.Equal(
            token,
            ComplianceMicrosoftGraphChangeNotificationRules
                .NormalizeValidationToken(
                    token));
    }

    [Fact]
    public void Validation_token_rejects_line_break_injection()
    {
        Assert.Throws<
            InvalidOperationException>(
                () =>
                    ComplianceMicrosoftGraphChangeNotificationRules
                        .NormalizeValidationToken(
                            "token\r\nInjected: value"));
    }

    [Fact]
    public void Entra_delta_collector_accepts_event_mode()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceEntraCollectors.cs");

        Assert.Contains(
            "ComplianceOperationsSyncModes.Event",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Full, Delta, Event, and Manual",
            source,
            StringComparison.Ordinal);
    }

        [Fact]
    public void Notification_queue_uses_existing_pending_event_sync_run()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftGraphChangeNotificationServices.cs");

        Assert.Contains(
            "new ComplianceSourceSyncRun",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            @"ComplianceOperationsSyncModes\s*\.\s*Event",
            source);

        Assert.Matches(
            @"ComplianceOperationsSyncRunStatuses\s*\.\s*Pending",
            source);
    }
[Fact]
    public void Event_processor_has_no_human_or_external_grant_actor()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftGraphChangeNotificationServices.cs");

        Assert.Contains(
            "STEP240DI2A_EVENT_SYSTEM_EXECUTION",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ICurrentSecurityContext",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "AccessPath.ExternalGrant",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "AccessPath.DirectMember",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Callback_is_anonymous_but_authenticated_before_tenant_resolution()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceMicrosoftGraphChangeNotificationEndpoints.cs");

        Assert.Contains(
            ".AllowAnonymous()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "routeSignature",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "validationToken",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "FixedTimeOpaqueEquals",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            source,
            StringComparison.Ordinal);

        var routeValidation =
            source.IndexOf(
                "ValidateRouteSignatureAsync",
                StringComparison.Ordinal);

        var tenantResolution =
            source.IndexOf(
                "CreateForTrustedMaintenanceAsync",
                StringComparison.Ordinal);

        Assert.True(
            routeValidation >=
                0);

        Assert.True(
            tenantResolution >
                routeValidation);
    }

    [Fact]
    public void Callback_security_uses_secret_reference_hmac_and_fixed_time_comparison()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftGraphChangeNotificationServices.cs");

        Assert.Contains(
            "ISecretReferenceResolver",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "HMACSHA256",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CryptographicOperations.FixedTimeEquals",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "secretref:",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ClientState =",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_registers_event_services_and_callback_endpoint()
    {
        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "ComplianceMicrosoftGraphChangeNotificationSecurity",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceEntraChangeNotificationQueueTenantService",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceEntraEventSyncTenantService",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceEntraEventSyncHostedService",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "MapComplianceMicrosoftGraphChangeNotificationEndpoints",
            program,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] segments) =>
        File.ReadAllText(
            Path.Combine(
                new[]
                {
                    FindRepositoryRoot()
                }
                .Concat(
                    segments)
                .ToArray()));

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "shared")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}