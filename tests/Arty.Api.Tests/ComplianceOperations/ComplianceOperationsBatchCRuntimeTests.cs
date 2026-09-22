using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Endpoints;
using Arty.Api.Services.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Contracts.ComplianceOperations;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsBatchCRuntimeTests
{
    private static readonly DateTime Now = new(2026, 9, 22, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Legacy_alert_rules_without_scope_resolve_workspace_default()
    {
        var configuration = AlertRules();
        configuration.Remove("pendingChangeBannerScope");
        Assert.Equal(CompliancePendingChangeBannerScopes.Workspace,
            ComplianceOperationsWorkspaceAttentionReadService.ReadBannerScope(configuration.ToJsonString()));
    }

    [Theory]
    [InlineData("Workspace")]
    [InlineData("OverviewOnly")]
    public void Supported_banner_scopes_round_trip_through_canonical_schema(string scope)
    {
        var configuration = AlertRules();
        configuration["pendingChangeBannerScope"] = scope;
        using var document = JsonDocument.Parse(configuration.ToJsonString());
        var normalized = ComplianceOperationsSettingsSchema.Normalize(
            ComplianceOperationsSettingsSectionKeys.AlertRules, document.RootElement);

        Assert.Equal(scope, ComplianceOperationsWorkspaceAttentionReadService.ReadBannerScope(
            normalized.ConfigurationJson));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("workspace")]
    [InlineData("All")]
    [InlineData(" Workspace ")]
    public void Unsupported_banner_scopes_fail_closed(string? scope)
    {
        var configuration = AlertRules();
        configuration["pendingChangeBannerScope"] = scope;
        var exception = Assert.Throws<ComplianceOperationsSettingsValidationException>(() =>
            ComplianceOperationsWorkspaceAttentionReadService.ReadBannerScope(configuration.ToJsonString()));
        Assert.Equal("compliance.settings.alert_rules.banner_scope_invalid", exception.Code);
    }

    [Fact]
    public void Invalid_persisted_json_does_not_silently_hide_pending_changes()
    {
        Assert.Throws<ComplianceOperationsSettingsValidationException>(() =>
            ComplianceOperationsWorkspaceAttentionReadService.ReadBannerScope("{"));
    }

    [Fact]
    public async Task Unpersisted_policy_reads_without_creating_settings_audit_or_sync_state()
    {
        await using var db = CreateDb();
        var result = await Project(db, Guid.NewGuid(), AllReviewPermissions());
        Assert.Equal("Workspace", result.BannerScope);
        Assert.Equal(0, result.PendingCount);
        Assert.Null(result.OldestPendingAtUtc);
        Assert.Empty(result.Categories);
        Assert.Empty(await db.Set<ComplianceOperationsSettingsSection>().ToArrayAsync());
        Assert.Empty(await db.Set<ComplianceOperationsSettingsAuditEvent>().ToArrayAsync());
        Assert.Empty(await db.Set<ComplianceSourceSyncRun>().ToArrayAsync());
    }

    [Fact]
    public async Task Saving_legacy_default_policy_is_a_semantic_noop_without_new_audits()
    {
        await using var db = CreateDb();
        var target = Guid.NewGuid();
        var configuration = AlertRules();
        configuration.Remove("pendingChangeBannerScope");
        var legacyJson = configuration.ToJsonString();
        var token = Guid.NewGuid();
        var persisted = new ComplianceOperationsSettingsSection
        {
            TargetOrganizationId = target,
            SectionKey = ComplianceOperationsSettingsSectionKeys.AlertRules,
            SchemaVersion = 1, Version = 1, ConcurrencyToken = token,
            ConfigurationJson = legacyJson, CreatedAtUtc = Now,
            UpdatedAtUtc = Now, CreatedByUserId = Guid.NewGuid(), UpdatedByUserId = Guid.NewGuid()
        };
        db.Set<ComplianceOperationsSettingsSection>().Add(persisted);
        await db.SaveChangesAsync();

        using var document = JsonDocument.Parse(legacyJson);
        var normalized = ComplianceOperationsSettingsSchema.Normalize(
            ComplianceOperationsSettingsSectionKeys.AlertRules, document.RootElement);
        var result = await new ComplianceOperationsSettingsTenantService(db).SaveSectionAsync(
            target, ComplianceOperationsSettingsSectionKeys.AlertRules, "Alert Rules",
            normalized.ConfigurationJson, token,
            new ComplianceOperationsSettingsActor(Guid.NewGuid(), target, "DirectMember", null, null));

        Assert.Equal(1, result.Version);
        Assert.Equal(token, result.ConcurrencyToken);
        Assert.Equal(legacyJson, persisted.ConfigurationJson);
        Assert.Empty(await db.Set<ComplianceOperationsSettingsAuditEvent>().ToArrayAsync());
        Assert.Empty(await db.Set<ComplianceOperationsSettingsChangedEvent>().ToArrayAsync());
    }

    [Fact]
    public async Task Attention_counts_all_six_authorized_categories_and_excludes_other_targets()
    {
        await using var db = CreateDb();
        var target = Guid.NewGuid();
        foreach (var category in ComplianceOperationsSettingsDefaults.ReviewScopeKeys)
            db.Set<ComplianceChangeReview>().Add(Review(target, category));
        db.Set<ComplianceChangeReview>().Add(Review(Guid.NewGuid(), "Users"));
        await db.SaveChangesAsync();

        var result = await Project(db, target, AllReviewPermissions());
        Assert.Equal(6, result.PendingCount);
        Assert.Equal(6, result.Categories.Count);
        Assert.Contains(result.Categories, value => value.CategoryKey == "Groups");
        Assert.Contains(result.Categories, value => value.CategoryKey == "ServiceAccounts");
        Assert.All(result.Categories, value => Assert.Equal(1, value.PendingCount));
        Assert.Equal(Now.AddHours(-2), result.OldestPendingAtUtc);
        Assert.DoesNotContain(db.ChangeTracker.Entries(), entry =>
            entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);
    }

    [Fact]
    public async Task Attention_does_not_require_dashboard_permission_but_obeys_subject_visibility()
    {
        await using var db = CreateDb();
        var target = Guid.NewGuid();
        db.Set<ComplianceChangeReview>().AddRange(
            Review(target, "Users"), Review(target, "Groups"), Review(target, "ServiceAccounts"));
        await db.SaveChangesAsync();

        var result = await Project(db, target, [P.Workspace.View, P.ChangeReviews.View, P.Users.View]);
        Assert.Equal(1, result.PendingCount);
        Assert.Equal("Users", Assert.Single(result.Categories).CategoryKey);
    }

    [Fact]
    public async Task Resolved_reviews_are_not_counted_as_pending()
    {
        await using var db = CreateDb();
        var target = Guid.NewGuid();
        var resolved = Review(target, "Users");
        resolved.Status = ComplianceOperationsChangeReviewStatuses.Resolved;
        db.Set<ComplianceChangeReview>().Add(resolved);
        await db.SaveChangesAsync();
        Assert.Equal(0, (await Project(db, target, AllReviewPermissions())).PendingCount);
    }

    [Fact]
    public async Task Policy_is_owned_by_the_requested_target_not_another_organization()
    {
        await using var db = CreateDb();
        var target = Guid.NewGuid();
        AddPolicy(db, Guid.NewGuid(), "OverviewOnly");
        await db.SaveChangesAsync();
        Assert.Equal("Workspace", (await Project(db, target, AllReviewPermissions())).BannerScope);
        AddPolicy(db, target, "OverviewOnly");
        await db.SaveChangesAsync();
        Assert.Equal("OverviewOnly", (await Project(db, target, AllReviewPermissions())).BannerScope);
    }

    [Fact]
    public async Task Read_without_change_review_permission_is_denied()
    {
        await using var db = CreateDb();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Project(db, Guid.NewGuid(), [P.Workspace.View, P.Users.View]));
    }

    [Fact]
    public async Task No_authorized_subject_exposes_no_category_or_count()
    {
        await using var db = CreateDb();
        var target = Guid.NewGuid();
        db.Set<ComplianceChangeReview>().Add(Review(target, "Users"));
        await db.SaveChangesAsync();
        var result = await Project(db, target, [P.Workspace.View, P.ChangeReviews.View]);
        Assert.Equal(0, result.PendingCount);
        Assert.Empty(result.Categories);
        Assert.Null(result.OldestPendingAtUtc);
    }

    [Fact]
    public async Task Invalid_persisted_policy_is_not_replaced_with_a_fabricated_success()
    {
        await using var db = CreateDb();
        var target = Guid.NewGuid();
        AddPolicy(db, target, "InvalidPolicy");
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ComplianceOperationsSettingsValidationException>(() =>
            Project(db, target, AllReviewPermissions()));
    }

    [Fact]
    public async Task Cancellation_is_observed_before_any_projection()
    {
        await using var db = CreateDb();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new ComplianceOperationsWorkspaceAttentionReadService().ProjectAsync(
                db, Guid.NewGuid(), AllReviewPermissions(), Now, cancellation.Token));
    }

    [Fact]
    public async Task Non_utc_evaluation_is_rejected()
    {
        await using var db = CreateDb();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            new ComplianceOperationsWorkspaceAttentionReadService().ProjectAsync(
                db, Guid.NewGuid(), AllReviewPermissions(), DateTime.SpecifyKind(Now, DateTimeKind.Unspecified)));
    }

    [Theory]
    [InlineData("user")]
    [InlineData("target")]
    [InlineData("actor")]
    [InlineData("grant")]
    [InlineData("assessment")]
    public void Changed_execution_identity_is_rejected(string change)
    {
        var context = Context();
        var changed = change switch
        {
            "user" => context with { UserId = Guid.NewGuid() },
            "target" => context with { TargetOrganizationId = Guid.NewGuid() },
            "actor" => context with { ActorOrganizationId = Guid.NewGuid() },
            "grant" => context with { AccessGrantId = Guid.NewGuid() },
            _ => context with { AssessmentId = Guid.NewGuid() }
        };
        Assert.False(ComplianceWorkspaceExecutionIdentity.Matches(context, changed));
    }

    [Fact]
    public void Unchanged_execution_identity_is_preserved()
    {
        var context = Context();
        Assert.True(ComplianceWorkspaceExecutionIdentity.Matches(context, context));
    }

    [Fact]
    public void Registered_target_routes_reuse_existing_dispatcher_and_live_authority()
    {
        var endpoint = ReadSource("apps", "arty-api", "Endpoints",
            "ComplianceOperationsWorkspaceRuntimeEndpoints.cs");
        var overview = ReadSource("apps", "arty-api", "Endpoints",
            "ComplianceOperationsOverviewEndpoints.cs");

        Assert.Contains("app.MapComplianceOperationsWorkspaceRuntimeEndpoints()", overview);
        Assert.Contains(".RequirePermission(P.ChangeReviews.View)", endpoint);
        Assert.Contains(".RequirePermission(P.Sources.ViewHealth)", endpoint);
        Assert.Contains(".RequirePermission(P.Sources.Sync)", endpoint);
        Assert.Contains("ComplianceOperationsSourceSyncDispatcherTenantService dispatcher", endpoint);
        Assert.Contains("ComplianceOperationsSourceSyncExecutionContextFactory.TryCreate(", endpoint);
        Assert.Contains("ComplianceWorkspaceExecutionIdentity.Matches(", endpoint);
        Assert.DoesNotContain("ApplicationUserSynchronizationService", endpoint);
        Assert.DoesNotContain("SaveChangesAsync", endpoint);
    }

    [Fact]
    public void Reconciliation_attempt_projection_is_bound_to_connection_and_version()
    {
        var source = ReadSource("apps", "arty-api", "Services", "ComplianceOperations",
            "ComplianceOperationsSourceOperationsTenantService.cs");
        var start = source.IndexOf("var latestReconciliationAttempt =", StringComparison.Ordinal);
        Assert.True(start >= 0);
        var end = source.IndexOf("var capabilityLimitationCodes =", start, StringComparison.Ordinal);
        Assert.True(end > start);
        var query = source[start..end];
        Assert.Matches(@"value\.ConnectionId\s*==\s*rule\.ConnectionId", query);
        Assert.Matches(@"value\.ConnectionVersionId\s*==\s*rule\.ConnectionVersionId", query);
        Assert.Contains("targetOrganizationId", query);
    }

    private static Task<CompliancePendingChangeAttention> Project(
        TenantDbContext db, Guid target, IEnumerable<string> permissions) =>
        new ComplianceOperationsWorkspaceAttentionReadService().ProjectAsync(db, target, permissions, Now);

    private static string[] AllReviewPermissions() =>
    [
        P.Workspace.View, P.ChangeReviews.View, P.Users.View, P.Devices.View,
        P.Groups.View, P.PrivilegedAccess.View, P.ServiceAccounts.View, P.Software.View
    ];

    private static JsonObject AlertRules() => JsonNode.Parse(
        ComplianceOperationsSettingsDefaults.GetConfigurationJson(
            ComplianceOperationsSettingsSectionKeys.AlertRules))!.AsObject();

    private static void AddPolicy(TenantDbContext db, Guid target, string scope)
    {
        var configuration = AlertRules();
        configuration["pendingChangeBannerScope"] = scope;
        db.Set<ComplianceOperationsSettingsSection>().Add(new()
        {
            TargetOrganizationId = target,
            SectionKey = ComplianceOperationsSettingsSectionKeys.AlertRules,
            SchemaVersion = 1, Version = 1, ConcurrencyToken = Guid.NewGuid(),
            ConfigurationJson = configuration.ToJsonString(), CreatedAtUtc = Now,
            UpdatedAtUtc = Now, CreatedByUserId = Guid.NewGuid(), UpdatedByUserId = Guid.NewGuid()
        });
    }

    private static ComplianceChangeReview Review(Guid target, string category) => new()
    {
        TargetOrganizationId = target, FriendlyNumber = "CR-" + Guid.NewGuid().ToString("N"),
        NormalizedChangeId = Guid.NewGuid(), ChangeType = "users.profile-changed",
        CategoryKey = category, SubjectObjectKind = "User", SubjectObjectId = Guid.NewGuid(),
        Title = "Batch C attention projection", SourceKey = ComplianceOperationsSourceKeys.Entra,
        SourceAuthorityKey = "test", Status = ComplianceOperationsChangeReviewStatuses.Pending,
        DetectedAtUtc = Now.AddHours(-2)
    };

    private static ActiveSecurityContext Context()
    {
        var target = Guid.NewGuid();
        return new(Guid.NewGuid(), target, target, null, AccessPath.DirectMember, null, null,
            new HashSet<string>([P.Workspace.View, P.Sources.Sync], StringComparer.Ordinal));
    }

    private static TenantDbContext CreateDb() => new(
        new DbContextOptionsBuilder<TenantDbContext>()
            .UseInMemoryDatabase("step240-batch-c-" + Guid.NewGuid().ToString("N")).Options);

    private static string ReadSource(params string[] segments)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "apps")) &&
                Directory.Exists(Path.Combine(directory.FullName, "shared")))
                return File.ReadAllText(Path.Combine([directory.FullName, .. segments]));
            directory = directory.Parent;
        }
        throw new InvalidOperationException("Repository root was not found.");
    }
}
