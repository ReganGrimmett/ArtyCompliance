using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceMicrosoftGraphSubscriptionTests
{
    [Fact]
    public void Users_subscription_uses_users_resource()
    {
        Assert.Equal(
            "users",
            ComplianceMicrosoftGraphSubscriptionRules
                .ResourceForScope(
                    ComplianceOperationsSyncScopes.Users));
    }

    [Fact]
    public void Groups_subscription_uses_groups_resource()
    {
        Assert.Equal(
            "groups",
            ComplianceMicrosoftGraphSubscriptionRules
                .ResourceForScope(
                    ComplianceOperationsSyncScopes.Groups));
    }

    [Fact]
    public void Directory_subscription_change_types_are_updated_and_deleted()
    {
        Assert.Equal(
            "updated,deleted",
            ComplianceMicrosoftGraphSubscriptionRules
                .ChangeType);
    }

    [Fact]
    public void Subscription_lifetime_keeps_graph_safety_margin()
    {
        Assert.Equal(
            TimeSpan.FromDays(
                27),
            ComplianceMicrosoftGraphSubscriptionRules
                .DesiredLifetime);

        Assert.True(
            ComplianceMicrosoftGraphSubscriptionRules
                .DesiredLifetime <
            TimeSpan.FromMinutes(
                41760));
    }

    [Fact]
    public void Subscription_renews_two_days_before_expiration()
    {
        Assert.Equal(
            TimeSpan.FromDays(
                2),
            ComplianceMicrosoftGraphSubscriptionRules
                .RenewalLeadTime);
    }

    [Fact]
    public void Subscription_lease_is_ten_minutes()
    {
        Assert.Equal(
            TimeSpan.FromMinutes(
                10),
            ComplianceMicrosoftGraphSubscriptionRules
                .LeaseDuration);
    }

    [Fact]
    public void Subscription_cursor_scopes_are_reserved_and_distinct()
    {
        Assert.Equal(
            "Events.Subscription.Users",
            ComplianceMicrosoftGraphSubscriptionRules
                .CursorScope(
                    ComplianceOperationsSyncScopes.Users));

        Assert.Equal(
            "Events.Subscription.Groups",
            ComplianceMicrosoftGraphSubscriptionRules
                .CursorScope(
                    ComplianceOperationsSyncScopes.Groups));
    }

    [Fact]
    public void Lifecycle_contract_recognizes_supported_graph_events()
    {
        Assert.True(
            ComplianceMicrosoftGraphSubscriptionRules
                .IsKnownLifecycleEvent(
                    "reauthorizationRequired"));

        Assert.True(
            ComplianceMicrosoftGraphSubscriptionRules
                .IsKnownLifecycleEvent(
                    "subscriptionRemoved"));

        Assert.True(
            ComplianceMicrosoftGraphSubscriptionRules
                .IsKnownLifecycleEvent(
                    "missed"));

        Assert.False(
            ComplianceMicrosoftGraphSubscriptionRules
                .IsKnownLifecycleEvent(
                    "unknown"));
    }

    [Fact]
    public void Subscription_failure_retry_backoff_is_bounded()
    {
        Assert.Equal(
            TimeSpan.FromMinutes(
                5),
            ComplianceMicrosoftGraphSubscriptionRules
                .FailureRetryDelay(
                    1));

        Assert.Equal(
            TimeSpan.FromMinutes(
                15),
            ComplianceMicrosoftGraphSubscriptionRules
                .FailureRetryDelay(
                    2));

        Assert.Equal(
            TimeSpan.FromHours(
                1),
            ComplianceMicrosoftGraphSubscriptionRules
                .FailureRetryDelay(
                    3));

        Assert.Equal(
            TimeSpan.FromHours(
                4),
            ComplianceMicrosoftGraphSubscriptionRules
                .FailureRetryDelay(
                    25));
    }

    [Fact]
    public void Subscription_api_uses_graph_v1_post_and_patch()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftGraphSubscriptionServices.cs");

        Assert.Contains(
            "/v1.0/subscriptions",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "HttpMethod.Post",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "HttpMethod.Patch",
            source,
            StringComparison.Ordinal);
    }

        [Fact]
    public void Renewal_uses_single_patch_operation()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftGraphSubscriptionServices.cs");

        var renewIndex =
            source.IndexOf(
                "RenewAsync(",
                StringComparison.Ordinal);

        Assert.True(
            renewIndex >= 0,
            "RenewAsync was not found.");

        var nextMethodIndex =
            source.IndexOf(
                "private async Task<string>",
                renewIndex,
                StringComparison.Ordinal);

        Assert.True(
            nextMethodIndex > renewIndex,
            "RenewAsync end boundary was not found.");

        var renewMethod =
            source[
                renewIndex..
                nextMethodIndex];

        Assert.Contains(
            "HttpMethod.Patch",
            renewMethod,
            StringComparison.Ordinal);

        Assert.Contains(
            "expirationDateTime",
            renewMethod,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "HttpMethod.Post",
            renewMethod,
            StringComparison.Ordinal);

        Assert.Single(
            System.Text.RegularExpressions.Regex
                .Matches(
                    renewMethod,
                    @"\bSendJsonAsync\s*\(")
                .Cast<System.Text.RegularExpressions.Match>());
    }
[Fact]
    public void Subscription_creation_registers_lifecycle_callback()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftGraphSubscriptionServices.cs");

        Assert.Contains(
            "lifecycleNotificationUrl",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "latestSupportedTlsVersion",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Callback_url_authority_requires_configured_https_base()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftGraphSubscriptionServices.cs");

        Assert.Contains(
            "PublicBaseUrlConfigurationKey",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Uri.UriSchemeHttps",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateRouteSignatureAsync",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "request.Host",
            source,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Provider_subscription_state_reuses_source_cursor_persistence()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftGraphSubscriptionServices.cs");

        Assert.Contains(
            "ComplianceSourceSyncCursor",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "MicrosoftGraphSubscriptionV1",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CursorFingerprint",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Multi_instance_maintenance_uses_lease_and_crash_adoption()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftGraphSubscriptionServices.cs");

        Assert.Contains(
            "TryAcquireLeaseAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "DbUpdateConcurrencyException",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "FindExistingOrCreateAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ListAsync(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Lifecycle_removed_and_missed_queue_event_delta_recovery()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftGraphSubscriptionServices.cs");

        Assert.Contains(
            "QueueRecoveryAsync",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            @"ComplianceOperationsSyncModes\s*\.\s*Event",
            source);
    }

    [Fact]
    public void Lifecycle_state_is_integrated_with_DI2A_callback_queue()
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
            "ComplianceMicrosoftGraphSubscriptionStateTenantService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ApplyLifecycleAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Lifecycle = 0",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Subscription_worker_uses_trusted_maintenance_without_user_impersonation()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftGraphSubscriptionServices.cs");

        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationAuthorityStates",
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
    public void Subscription_runtime_retains_system_execution_metadata()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftGraphSubscriptionServices.cs");

        Assert.Matches(
            @"RequestedByUserId\s*:\s*null",
            source);

        Assert.Matches(
            @"ActorOrganizationId\s*:\s*null",
            source);

        Assert.Matches(
            @"AccessGrantId\s*:\s*null",
            source);
    }

    [Fact]
    public void Program_registers_subscription_authority_manager_and_worker()
    {
        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "ComplianceMicrosoftGraphCallbackUriAuthority",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceMicrosoftGraphSubscriptionApiClient",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceMicrosoftGraphSubscriptionStateTenantService",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceMicrosoftGraphSubscriptionTenantService",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceMicrosoftGraphSubscriptionHostedService",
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