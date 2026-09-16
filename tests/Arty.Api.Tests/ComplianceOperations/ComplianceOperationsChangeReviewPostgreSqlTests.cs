using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Productivity;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewPostgreSqlTests
{
    private const string
        RequireEnvironmentVariable =
            "ARTY_REQUIRE_POSTGRES_REGRESSION";

    private const string
        ConnectionEnvironmentVariable =
            "ARTY_STEP240EB2C3_POSTGRES";

    private const string ChangeType =
        "users.new";

    private const string SourceKey =
        "Entra";

    private const string SourceAuthorityKey =
        "step240eb2c3-tenant";

    private const string ObjectKind =
        "User";

    [Fact]
    public async Task
        PostgreSql_materialization_is_atomic_idempotent_and_repeat_transition_safe()
    {
        if (
            !string.Equals(
                Environment.GetEnvironmentVariable(
                    RequireEnvironmentVariable),
                "1",
                StringComparison.Ordinal))
        {
            return;
        }

        var baseConnection =
            Environment.GetEnvironmentVariable(
                ConnectionEnvironmentVariable);

        Assert.False(
            string.IsNullOrWhiteSpace(
                baseConnection),
            $"{ConnectionEnvironmentVariable} is required when PostgreSQL regression validation is enabled.");

        await using var database =
            await TemporaryPostgreSqlDatabase
                .CreateAsync(
                    baseConnection!);

        await using var tenantDb =
            CreateTenantDb(
                database.ConnectionString);

        await tenantDb.Database
            .MigrateAsync();

        var targetOrganizationId =
            Guid.NewGuid();

        var recipientUserId =
            Guid.NewGuid();

        var roleId =
            Guid.NewGuid();

        await using var controlDb =
            CreateControlDb();

        await SeedControlPlaneAsync(
            controlDb,
            targetOrganizationId,
            recipientUserId,
            roleId);

        await SeedAlertRulesAsync(
            tenantDb,
            targetOrganizationId,
            recipientUserId);

        var binding =
            new ComplianceSourceBinding
            {
                TargetOrganizationId =
                    targetOrganizationId,

                SourceKey =
                    SourceKey,

                SourceAuthorityKey =
                    SourceAuthorityKey,

                ObjectKind =
                    ObjectKind,

                SourceObjectId =
                    "user-001",

                CanonicalObjectId =
                    Guid.NewGuid(),

                BindingState =
                    ComplianceOperationsSourceBindingStates
                        .Bound,

                MatchMethod =
                    "PostgreSqlRegression",

                Version =
                    1
            };

        tenantDb.Set<ComplianceSourceBinding>()
            .Add(
                binding);

        await tenantDb.SaveChangesAsync();

        var subjectObjectId =
            binding.CanonicalObjectId!.Value;

        var baseTime =
            DateTime.UtcNow
                .AddMinutes(-10);

        var stateA =
            new string(
                'a',
                64);

        var stateB =
            new string(
                'b',
                64);

        var firstObservation =
            Observation(
                binding,
                "observation-first",
                stateA,
                baseTime,
                sourceEventId:
                    "event-first",
                sourceVersion:
                    "version-1");

        var firstChange =
            Change(
                firstObservation,
                subjectObjectId,
                baseTime);

        tenantDb
            .Set<ComplianceSourceObservation>()
            .Add(
                firstObservation);

        tenantDb
            .Set<ComplianceNormalizedChange>()
            .Add(
                firstChange);

        await tenantDb.SaveChangesAsync();

        var materialization =
            new ComplianceOperationsChangeReviewMaterializationService(
                controlDb);

        /*
         * Force notification insertion to fail. Because CR, configured
         * recipients, generated event, notification and friendly-number
         * sequence advancement are one tenant transaction, none of them
         * may survive.
         */
        await tenantDb.Database.ExecuteSqlRawAsync(
            """
            CREATE FUNCTION step240eb2c3_fail_notification()
            RETURNS trigger
            LANGUAGE plpgsql
            AS $function$
            BEGIN
                RAISE EXCEPTION
                    'STEP240EB2C3_FORCED_NOTIFICATION_FAILURE';
            END;
            $function$;
            """);

        await tenantDb.Database.ExecuteSqlRawAsync(
            """
            CREATE TRIGGER step240eb2c3_fail_notification_trigger
            BEFORE INSERT ON tenant_notifications
            FOR EACH ROW
            WHEN (NEW."KindKey" = 'ChangeReview')
            EXECUTE FUNCTION step240eb2c3_fail_notification();
            """);

        _ =
            await Assert.ThrowsAnyAsync<Exception>(
                () =>
                    materialization.ProcessPendingAsync(
                        tenantDb,
                        targetOrganizationId,
                        100));

        tenantDb.ChangeTracker.Clear();

        Assert.Empty(
            await tenantDb
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .ToArrayAsync());

        Assert.Empty(
            await tenantDb
                .Set<ComplianceChangeReviewRecipient>()
                .AsNoTracking()
                .ToArrayAsync());

        Assert.Empty(
            await tenantDb
                .Set<ComplianceChangeReviewEvent>()
                .AsNoTracking()
                .ToArrayAsync());

        Assert.Empty(
            await tenantDb
                .Set<TenantNotification>()
                .AsNoTracking()
                .ToArrayAsync());

        var rolledBackChange =
            await tenantDb
                .Set<ComplianceNormalizedChange>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            firstChange.Id);

        Assert.Equal(
            ComplianceOperationsNormalizedChangeStates
                .Pending,
            rolledBackChange.ProcessingState);

        await tenantDb.Database.ExecuteSqlRawAsync(
            """
            DROP TRIGGER
            IF EXISTS step240eb2c3_fail_notification_trigger
            ON tenant_notifications;
            """);

        await tenantDb.Database.ExecuteSqlRawAsync(
            """
            DROP FUNCTION
            IF EXISTS step240eb2c3_fail_notification();
            """);

        /*
         * Retry after removing the injected fault.
         *
         * CR-000001 proves the friendly-number allocation performed
         * during the failed transaction was rolled back too.
         */
        _ =
            await materialization.ProcessPendingAsync(
                tenantDb,
                targetOrganizationId,
                100);

        tenantDb.ChangeTracker.Clear();

        var firstReview =
            Assert.Single(
                await tenantDb
                    .Set<ComplianceChangeReview>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            "CR-000001",
            firstReview.FriendlyNumber);

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses
                .Pending,
            firstReview.Status);

        Assert.Equal(
            recipientUserId,
            Assert.Single(
                    await tenantDb
                        .Set<TenantNotification>()
                        .AsNoTracking()
                        .ToArrayAsync())
                .RecipientUserId);

        Assert.Equal(
            ComplianceOperationsChangeReviewEventTypes
                .Generated,
            Assert.Single(
                    await tenantDb
                        .Set<ComplianceChangeReviewEvent>()
                        .AsNoTracking()
                        .ToArrayAsync())
                .EventType);

        /*
         * Reconciliation observes exactly the same source state.
         * Different observation identity must not create a second CR.
         */
        var duplicateObservation =
            Observation(
                binding,
                "observation-reconciliation",
                stateA,
                baseTime.AddMinutes(1),
                sourceEventId:
                    null,
                sourceVersion:
                    "version-1");

        var duplicateChange =
            Change(
                duplicateObservation,
                subjectObjectId,
                baseTime.AddMinutes(1));

        tenantDb
            .Set<ComplianceSourceObservation>()
            .Add(
                duplicateObservation);

        tenantDb
            .Set<ComplianceNormalizedChange>()
            .Add(
                duplicateChange);

        await tenantDb.SaveChangesAsync();

        _ =
            await materialization.ProcessPendingAsync(
                tenantDb,
                targetOrganizationId,
                100);

        tenantDb.ChangeTracker.Clear();

        var suppressedDuplicate =
            await tenantDb
                .Set<ComplianceNormalizedChange>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            duplicateChange.Id);

        Assert.Equal(
            ComplianceOperationsNormalizedChangeStates
                .Suppressed,
            suppressedDuplicate.ProcessingState);

        Assert.Single(
            await tenantDb
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .ToArrayAsync());

        /*
         * The authoritative source then transitions to B and later
         * returns to A. The second A is a real transition even though
         * its content fingerprint matches the first A.
         */
        var interveningObservation =
            Observation(
                binding,
                "observation-intervening",
                stateB,
                baseTime.AddMinutes(2),
                sourceEventId:
                    "event-intervening",
                sourceVersion:
                    "version-2");

        var repeatedObservation =
            Observation(
                binding,
                "observation-repeat",
                stateA,
                baseTime.AddMinutes(3),
                sourceEventId:
                    "event-repeat",
                sourceVersion:
                    "version-3");

        var repeatedChange =
            Change(
                repeatedObservation,
                subjectObjectId,
                baseTime.AddMinutes(3));

        tenantDb
            .Set<ComplianceSourceObservation>()
            .AddRange(
                interveningObservation,
                repeatedObservation);

        tenantDb
            .Set<ComplianceNormalizedChange>()
            .Add(
                repeatedChange);

        await tenantDb.SaveChangesAsync();

        _ =
            await materialization.ProcessPendingAsync(
                tenantDb,
                targetOrganizationId,
                100);

        tenantDb.ChangeTracker.Clear();

        var reviews =
            await tenantDb
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .OrderBy(
                    value =>
                        value.FriendlyNumber)
                .ToArrayAsync();

        Assert.Equal(
            2,
            reviews.Length);

        Assert.Equal(
            new[]
            {
                "CR-000001",
                "CR-000002"
            },
            reviews.Select(
                value =>
                    value.FriendlyNumber));

        var repeatedPersisted =
            await tenantDb
                .Set<ComplianceNormalizedChange>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            repeatedChange.Id);

        Assert.Equal(
            ComplianceOperationsNormalizedChangeStates
                .Materialized,
            repeatedPersisted.ProcessingState);

        var notifications =
            await tenantDb
                .Set<TenantNotification>()
                .AsNoTracking()
                .OrderBy(
                    value =>
                        value.CreatedAtUtc)
                .ToArrayAsync();

        Assert.Equal(
            2,
            notifications.Length);

        Assert.All(
            notifications,
            value =>
                Assert.Equal(
                    recipientUserId,
                    value.RecipientUserId));

        Assert.Equal(
            2,
            notifications
                .Select(
                    value =>
                        value.DedupeKey)
                .Distinct(
                    StringComparer.Ordinal)
                .Count());

        Assert.Equal(
            2,
            await tenantDb
                .Set<ComplianceChangeReviewRecipient>()
                .AsNoTracking()
                .CountAsync());

        Assert.Equal(
            2,
            await tenantDb
                .Set<ComplianceChangeReviewEvent>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.EventType ==
                        ComplianceOperationsChangeReviewEventTypes
                            .Generated));

        /*
         * Replay with no pending normalized work must remain a no-op.
         */
        _ =
            await materialization.ProcessPendingAsync(
                tenantDb,
                targetOrganizationId,
                100);

        tenantDb.ChangeTracker.Clear();

        Assert.Equal(
            2,
            await tenantDb
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .CountAsync());

        Assert.Equal(
            2,
            await tenantDb
                .Set<TenantNotification>()
                .AsNoTracking()
                .CountAsync());

        Assert.Equal(
            2,
            await tenantDb
                .Set<ComplianceChangeReviewEvent>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.EventType ==
                        ComplianceOperationsChangeReviewEventTypes
                            .Generated));
    }

    [Fact]
    public async Task
        PostgreSql_concurrent_materializers_converge_to_single_review_and_notification()
    {
        if (
            !string.Equals(
                Environment.GetEnvironmentVariable(
                    RequireEnvironmentVariable),
                "1",
                StringComparison.Ordinal))
        {
            return;
        }

        var baseConnection =
            Environment.GetEnvironmentVariable(
                ConnectionEnvironmentVariable);

        Assert.False(
            string.IsNullOrWhiteSpace(
                baseConnection),
            $"{ConnectionEnvironmentVariable} is required when PostgreSQL regression validation is enabled.");

        await using var database =
            await TemporaryPostgreSqlDatabase
                .CreateAsync(
                    baseConnection!);

        await using var setupTenant =
            CreateTenantDb(
                database.ConnectionString);

        await setupTenant.Database
            .MigrateAsync();

        var targetOrganizationId =
            Guid.NewGuid();

        var recipientUserId =
            Guid.NewGuid();

        var roleId =
            Guid.NewGuid();

        await using var controlDbA =
            CreateControlDb();

        await using var controlDbB =
            CreateControlDb();

        await SeedControlPlaneAsync(
            controlDbA,
            targetOrganizationId,
            recipientUserId,
            roleId);

        await SeedControlPlaneAsync(
            controlDbB,
            targetOrganizationId,
            recipientUserId,
            roleId);

        await SeedAlertRulesAsync(
            setupTenant,
            targetOrganizationId,
            recipientUserId);

        var binding =
            new ComplianceSourceBinding
            {
                TargetOrganizationId =
                    targetOrganizationId,

                SourceKey =
                    SourceKey,

                SourceAuthorityKey =
                    "step240ee-concurrent",

                ObjectKind =
                    ObjectKind,

                SourceObjectId =
                    "concurrent-user-001",

                CanonicalObjectId =
                    Guid.NewGuid(),

                BindingState =
                    ComplianceOperationsSourceBindingStates
                        .Bound,

                MatchMethod =
                    "Step240EEConcurrent",

                Version =
                    1
            };

        setupTenant
            .Set<ComplianceSourceBinding>()
            .Add(
                binding);

        await setupTenant.SaveChangesAsync();

        var detectedAtUtc =
            DateTime.UtcNow;

        var observation =
            Observation(
                binding,
                "step240ee-concurrent-observation",
                new string(
                    'c',
                    64),
                detectedAtUtc,
                sourceEventId:
                    "step240ee-concurrent-event",
                sourceVersion:
                    "1");

        var change =
            Change(
                observation,
                binding.CanonicalObjectId!.Value,
                detectedAtUtc);

        setupTenant
            .Set<ComplianceSourceObservation>()
            .Add(
                observation);

        setupTenant
            .Set<ComplianceNormalizedChange>()
            .Add(
                change);

        await setupTenant.SaveChangesAsync();

        await using var tenantDbA =
            CreateTenantDb(
                database.ConnectionString);

        await using var tenantDbB =
            CreateTenantDb(
                database.ConnectionString);

        var materializerA =
            new
                ComplianceOperationsChangeReviewMaterializationService(
                    controlDbA);

        var materializerB =
            new
                ComplianceOperationsChangeReviewMaterializationService(
                    controlDbB);

        await Task.WhenAll(
            materializerA.ProcessPendingAsync(
                tenantDbA,
                targetOrganizationId,
                maximumChanges:
                    1),
            materializerB.ProcessPendingAsync(
                tenantDbB,
                targetOrganizationId,
                maximumChanges:
                    1));

        await using var verificationDb =
            CreateTenantDb(
                database.ConnectionString);

        Assert.Single(
            await verificationDb
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .ToArrayAsync());

        Assert.Single(
            await verificationDb
                .Set<ComplianceChangeReviewRecipient>()
                .AsNoTracking()
                .ToArrayAsync());

        Assert.Equal(
            recipientUserId,
            Assert.Single(
                    await verificationDb
                        .Set<TenantNotification>()
                        .AsNoTracking()
                        .ToArrayAsync())
                .RecipientUserId);

        Assert.Single(
            await verificationDb
                .Set<ComplianceChangeReviewEvent>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.EventType ==
                        ComplianceOperationsChangeReviewEventTypes
                            .Generated)
                .ToArrayAsync());

        var persistedChange =
            await verificationDb
                .Set<ComplianceNormalizedChange>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            change.Id);

        Assert.Equal(
            ComplianceOperationsNormalizedChangeStates
                .Materialized,
            persistedChange.ProcessingState);
    }
    private static async Task SeedControlPlaneAsync(
        ArtyDbContext db,
        Guid organizationId,
        Guid userId,
        Guid roleId)
    {
        var organization =
            new Organization
            {
                Id =
                    organizationId,

                Name =
                    "Step 240EB2C PostgreSQL Target",

                Slug =
                    $"step240eb2c-{organizationId:N}",

                IsActive =
                    true
            };

        var user =
            new User
            {
                Id =
                    userId.ToString("D"),

                Email =
                    "step240eb2c@example.invalid",

                DisplayName =
                    "Step 240EB2C Reviewer",

                IsActive =
                    true
            };

        var role =
            new ArtyRole
            {
                Id =
                    roleId,

                Name =
                    "Step 240EB2C Reviewer",

                Description =
                    "PostgreSQL regression role",

                Scope =
                    "Organization"
            };

        // STEP240EEB_POSTGRES_RECIPIENT_PERMISSIONS
        var permissionNames =
            new[]
            {
                ArtyPermissions.ComplianceOperations
                    .Workspace.View,

                ArtyPermissions.ComplianceOperations
                    .ChangeReviews.View,

                ArtyPermissions.ComplianceOperations
                    .Users.View
            };

        foreach (
            var permissionName
            in permissionNames)
        {
            var permission =
                new Permission
                {
                    Name =
                        permissionName,

                    Module =
                        "ComplianceOperations",

                    Description =
                        "Step 240EE PostgreSQL Change Review recipient permission"
                };

            var rolePermission =
                new RolePermission
                {
                    Role =
                        role,

                    RoleId =
                        role.Id,

                    Permission =
                        permission,

                    PermissionId =
                        permission.Id
                };

            role.RolePermissions.Add(
                rolePermission);
        }
        var membership =
            new OrganizationMembership
            {
                UserId =
                    user.Id,

                OrganizationId =
                    organization.Id,

                RoleId =
                    role.Id,

                User =
                    user,

                Organization =
                    organization,

                Role =
                    role
            };

        db.AddRange(
            organization,
            user,
            role,
            membership);

        await db.SaveChangesAsync();
    }

    private static async Task SeedAlertRulesAsync(
        TenantDbContext db,
        Guid organizationId,
        Guid recipientUserId)
    {
        var configuration =
            new ComplianceAlertRulesConfiguration
            {
                Rules =
                [
                    new ComplianceAlertRuleDefinition
                    {
                        ChangeType =
                            ChangeType,

                        IsEnabled =
                            true,

                        Recipients =
                        [
                            new ComplianceSettingsPrincipalReference
                            {
                                Kind =
                                    ComplianceSettingsPrincipalKinds
                                        .User,

                                OrganizationId =
                                    organizationId,

                                Id =
                                    recipientUserId
                            }
                        ]
                    }
                ]
            };

        db.Set<ComplianceOperationsSettingsSection>()
            .Add(
                new ComplianceOperationsSettingsSection
                {
                    TargetOrganizationId =
                        organizationId,

                    SectionKey =
                        ComplianceOperationsSettingsSectionKeys
                            .AlertRules,

                    SchemaVersion =
                        1,

                    ConfigurationJson =
                        JsonSerializer.Serialize(
                            configuration,
                            ComplianceOperationsSettingsDefaults
                                .JsonOptions),

                    Version =
                        1,

                    CreatedByUserId =
                        recipientUserId,

                    UpdatedByUserId =
                        recipientUserId,

                    ConcurrencyToken =
                        Guid.NewGuid()
                });

        await db.SaveChangesAsync();
    }

    private static ComplianceSourceObservation Observation(
        ComplianceSourceBinding binding,
        string idempotencyKey,
        string fingerprint,
        DateTime ingestedAtUtc,
        string? sourceEventId,
        string? sourceVersion) =>
        new()
        {
            TargetOrganizationId =
                binding.TargetOrganizationId,

            SourceBindingId =
                binding.Id,

            SourceKey =
                binding.SourceKey,

            SourceAuthorityKey =
                binding.SourceAuthorityKey,

            ObjectKind =
                binding.ObjectKind,

            SourceObjectId =
                binding.SourceObjectId,

            IdempotencyKey =
                idempotencyKey,

            SourceEventId =
                sourceEventId,

            SourceVersion =
                sourceVersion,

            SourceModifiedAtUtc =
                ingestedAtUtc,

            ObservedAtUtc =
                ingestedAtUtc,

            IngestedAtUtc =
                ingestedAtUtc,

            IsDeleted =
                false,

            ContentFingerprint =
                fingerprint,

            NormalizedPayloadJson =
                """
                {
                  "displayName": "Step 240EB2C User",
                  "accountEnabled": true
                }
                """,

            TechnicalMetadataJson =
                "{}"
        };

    private static ComplianceNormalizedChange Change(
        ComplianceSourceObservation observation,
        Guid subjectObjectId,
        DateTime detectedAtUtc)
    {
        const string before =
            """
            {
              "present": false
            }
            """;

        const string after =
            """
            {
              "present": true
            }
            """;

        return new ComplianceNormalizedChange
        {
            TargetOrganizationId =
                observation.TargetOrganizationId,

            IdempotencyKey =
                ComplianceOperationsChangeDetectionRules
                    .BuildIdempotencyKey(
                        observation.Id,
                        ChangeType),

            ChangeType =
                ChangeType,

            CategoryKey =
                ComplianceOperationsChangeCategories
                    .Users,

            SubjectObjectKind =
                ObjectKind,

            SubjectObjectId =
                subjectObjectId,

            SourceKey =
                observation.SourceKey,

            SourceAuthorityKey =
                observation.SourceAuthorityKey,

            SourceBindingId =
                observation.SourceBindingId,

            TriggerObservationId =
                observation.Id,

            BeforeSnapshotJson =
                before,

            AfterSnapshotJson =
                after,

            TransitionFingerprint =
                ComplianceOperationsChangeDetectionRules
                    .ComputeTransitionFingerprint(
                        ChangeType,
                        subjectObjectId,
                        before,
                        after),

            DetectedAtUtc =
                detectedAtUtc,

            ProcessingState =
                ComplianceOperationsNormalizedChangeStates
                    .Pending,

            CreatedAtUtc =
                detectedAtUtc,

            ConcurrencyToken =
                Guid.NewGuid()
        };
    }

    private static ArtyDbContext CreateControlDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    ArtyDbContext>()
                .UseInMemoryDatabase(
                    "step240eb2c-control-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new ArtyDbContext(
            options);
    }

    private static TenantDbContext CreateTenantDb(
        string connectionString)
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseNpgsql(
                    connectionString)
                .Options;

        return new TenantDbContext(
            options);
    }

    private sealed class TemporaryPostgreSqlDatabase
        : IAsyncDisposable
    {
        private readonly string
            _adminConnectionString;

        private readonly string
            _databaseName;

        private bool
            _disposed;

        private TemporaryPostgreSqlDatabase(
            string adminConnectionString,
            string databaseName,
            string connectionString)
        {
            _adminConnectionString =
                adminConnectionString;

            _databaseName =
                databaseName;

            ConnectionString =
                connectionString;
        }

        public string ConnectionString { get; }

        public static async Task<
            TemporaryPostgreSqlDatabase>
            CreateAsync(
                string baseConnectionString)
        {
            var databaseName =
                "arty_step240eb2c3_" +
                Guid.NewGuid()
                    .ToString("N");

            var adminBuilder =
                new NpgsqlConnectionStringBuilder(
                    baseConnectionString)
                {
                    Database =
                        "postgres",
                    Pooling =
                        false
                };

            var tenantBuilder =
                new NpgsqlConnectionStringBuilder(
                    baseConnectionString)
                {
                    Database =
                        databaseName
                };

            await using (
                var connection =
                    new NpgsqlConnection(
                        adminBuilder.ConnectionString))
            {
                await connection.OpenAsync();

                await using var command =
                    connection.CreateCommand();

                command.CommandText =
                    $"""
                    CREATE DATABASE "{databaseName}";
                    """;

                await command.ExecuteNonQueryAsync();
            }

            return new(
                adminBuilder.ConnectionString,
                databaseName,
                tenantBuilder.ConnectionString);
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed =
                true;

            NpgsqlConnection.ClearAllPools();

            await using var connection =
                new NpgsqlConnection(
                    _adminConnectionString);

            await connection.OpenAsync();

            await using var command =
                connection.CreateCommand();

            command.CommandText =
                $"""
                DROP DATABASE
                IF EXISTS "{_databaseName}"
                WITH (FORCE);
                """;

            await command.ExecuteNonQueryAsync();
        }
    }
}