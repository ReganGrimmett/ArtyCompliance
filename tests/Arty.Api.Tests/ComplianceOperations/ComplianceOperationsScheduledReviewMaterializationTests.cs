using System.Globalization;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsScheduledReviewMaterializationTests
{
    [Fact]
    public async Task Materializes_all_six_canonical_scopes()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var occurrence =
            Utc(
                2026,
                9,
                7,
                13);

        var user =
            User(
                organizationId,
                "Daniel");

        var device =
            Device(
                organizationId,
                "Device 1");

        var group =
            Group(
                organizationId,
                "Privileged Group");

        var privileged =
            new CompliancePrivilegedAssignment
            {
                TargetOrganizationId =
                    organizationId,

                ComplianceUserId =
                    user.Id,

                ComplianceGroupId =
                    group.Id,

                SourceKey =
                    ComplianceOperationsSourceKeys.Azure,

                SourceAuthorityKey =
                    "tenant",

                SourceAssignmentId =
                    "assignment-1",

                RoleStableKey =
                    "azure.owner",

                RoleDisplayName =
                    "Owner",

                AssignmentState =
                    ComplianceOperationsPrivilegedAssignmentStates
                        .Active,

                AssignmentPath =
                    ComplianceOperationsPrivilegedAssignmentPaths
                        .GroupBased,

                IsCurrent =
                    true,

                Version =
                    4,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var serviceAccount =
            new ComplianceServiceAccountProfile
            {
                TargetOrganizationId =
                    organizationId,

                ComplianceUserId =
                    user.Id,

                DetectionStatus =
                    ComplianceOperationsServiceAccountDetectionStatuses
                        .Confirmed,

                Subtype =
                    "ManagedIdentity",

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var software =
            new ComplianceSoftwareProduct
            {
                TargetOrganizationId =
                    organizationId,

                NormalizedKey =
                    "product",

                DisplayName =
                    "Product",

                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .ReviewRequired,

                Version =
                    3,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.AddRange(
            user,
            device,
            group,
            privileged,
            serviceAccount,
            software);

        foreach (
            var scopeKey in
            ComplianceScheduledReviewScopeKeys.All)
        {
            SeedSchedule(
                db,
                organizationId,
                scopeKey,
                occurrence);
        }

        await db.SaveChangesAsync();

        var service =
            Service();

        var result =
            await service.ProcessDueAsync(
                db,
                organizationId,
                occurrence,
                maximumOccurrences:
                    6);

        Assert.Equal(
            6,
            result.Materialized);

        Assert.Equal(
            6,
            await db.Set<
                    ComplianceScheduledReview>()
                .CountAsync());

        var kinds =
            await db.Set<
                    ComplianceScheduledReviewItem>()
                .Select(
                    value =>
                        value.SubjectKind)
                .ToArrayAsync();

        Assert.Contains(
            ComplianceScheduledReviewSubjectKinds.User,
            kinds);

        Assert.Contains(
            ComplianceScheduledReviewSubjectKinds.Device,
            kinds);

        Assert.Contains(
            ComplianceScheduledReviewSubjectKinds.Group,
            kinds);

        Assert.Contains(
            ComplianceScheduledReviewSubjectKinds.PrivilegedAssignment,
            kinds);

        Assert.Contains(
            ComplianceScheduledReviewSubjectKinds.ServiceAccount,
            kinds);

        Assert.Contains(
            ComplianceScheduledReviewSubjectKinds.SoftwareProduct,
            kinds);
    }

    [Fact]
    public async Task Same_occurrence_is_exactly_once_even_if_cursor_is_replayed()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var occurrence =
            Utc(
                2026,
                9,
                7,
                13);

        db.Add(
            User(
                organizationId,
                "User"));

        var cursor =
            SeedSchedule(
                db,
                organizationId,
                ComplianceScheduledReviewScopeKeys.Users,
                occurrence);

        await db.SaveChangesAsync();

        var service =
            Service();

        _ =
            await service.ProcessDueAsync(
                db,
                organizationId,
                occurrence,
                1);

        cursor =
            await db.Set<
                    ComplianceScheduledReviewScheduleCursor>()
                .SingleAsync(
                    value =>
                        value.Id ==
                            cursor.Id);

        cursor.NextOccurrenceAtUtc =
            occurrence;

        await db.SaveChangesAsync();

        var replay =
            await service.ProcessDueAsync(
                db,
                organizationId,
                occurrence,
                1);

        Assert.Equal(
            1,
            replay.Existing);

        Assert.Single(
            await db.Set<
                    ComplianceScheduledReview>()
                .ToArrayAsync());

        Assert.Single(
            await db.Set<
                    ComplianceScheduledReviewItem>()
                .ToArrayAsync());

        Assert.True(
            cursor.NextOccurrenceAtUtc >
            occurrence);
    }

    [Fact]
    public async Task Service_account_item_uses_canonical_user_identity_and_profile_token()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var occurrence =
            Utc(
                2026,
                9,
                7,
                13);

        var user =
            User(
                organizationId,
                "svc-api");

        user.Version =
            9;

        var profile =
            new ComplianceServiceAccountProfile
            {
                TargetOrganizationId =
                    organizationId,

                ComplianceUserId =
                    user.Id,

                DetectionStatus =
                    ComplianceOperationsServiceAccountDetectionStatuses
                        .Confirmed,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.AddRange(
            user,
            profile);

        SeedSchedule(
            db,
            organizationId,
            ComplianceScheduledReviewScopeKeys.ServiceAccounts,
            occurrence);

        await db.SaveChangesAsync();

        _ =
            await Service()
                .ProcessDueAsync(
                    db,
                    organizationId,
                    occurrence,
                    1);

        var item =
            Assert.Single(
                await db.Set<
                        ComplianceScheduledReviewItem>()
                    .ToArrayAsync());

        Assert.Equal(
            user.Id,
            item.SubjectObjectId);

        Assert.Equal(
            9,
            item.SourceVersion);

        Assert.Equal(
            profile.ConcurrencyToken,
            item.SourceConcurrencyToken);
    }

    [Fact]
    public async Task Software_version_scope_materializes_version_identity()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var occurrence =
            Utc(
                2026,
                9,
                7,
                13);

        var product =
            new ComplianceSoftwareProduct
            {
                TargetOrganizationId =
                    organizationId,

                NormalizedKey =
                    "software",

                DisplayName =
                    "Software",

                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .Authorized,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var version =
            new ComplianceSoftwareVersion
            {
                TargetOrganizationId =
                    organizationId,

                ComplianceSoftwareProductId =
                    product.Id,

                NormalizedVersion =
                    "1.0",

                DisplayVersion =
                    "1.0",

                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .Unauthorized,

                Version =
                    7,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.AddRange(
            product,
            version);

        SeedSchedule(
            db,
            organizationId,
            ComplianceScheduledReviewScopeKeys.Software,
            occurrence,
            "{\"softwareLevel\":\"Version\",\"governanceStatuses\":[\"Unauthorized\"]}");

        await db.SaveChangesAsync();

        _ =
            await Service()
                .ProcessDueAsync(
                    db,
                    organizationId,
                    occurrence,
                    1);

        var item =
            Assert.Single(
                await db.Set<
                        ComplianceScheduledReviewItem>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceScheduledReviewSubjectKinds
                .SoftwareVersion,
            item.SubjectKind);

        Assert.Equal(
            version.Id,
            item.SubjectObjectId);

        Assert.Equal(
            7,
            item.SourceVersion);
    }

    [Fact]
    public async Task Frozen_snapshot_does_not_change_when_live_inventory_changes()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var occurrence =
            Utc(
                2026,
                9,
                7,
                13);

        var user =
            User(
                organizationId,
                "Original Name");

        db.Add(
            user);

        SeedSchedule(
            db,
            organizationId,
            ComplianceScheduledReviewScopeKeys.Users,
            occurrence);

        await db.SaveChangesAsync();

        _ =
            await Service()
                .ProcessDueAsync(
                    db,
                    organizationId,
                    occurrence,
                    1);

        var item =
            Assert.Single(
                await db.Set<
                        ComplianceScheduledReviewItem>()
                    .AsNoTracking()
                    .ToArrayAsync());

        var frozen =
            item.SnapshotJson;

        user.DisplayName =
            "Changed Later";

        user.Version++;

        user.ConcurrencyToken =
            Guid.NewGuid();

        await db.SaveChangesAsync();

        var persisted =
            await db.Set<
                    ComplianceScheduledReviewItem>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            item.Id);

        Assert.Equal(
            frozen,
            persisted.SnapshotJson);

        Assert.Contains(
            "Original Name",
            persisted.SnapshotJson,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "Changed Later",
            persisted.SnapshotJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Responsibilities_are_frozen_as_routing_provenance()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var occurrence =
            Utc(
                2026,
                9,
                7,
                13);

        var primary =
            Guid.NewGuid();

        var backup =
            Guid.NewGuid();

        var role =
            Guid.NewGuid();

        db.Add(
            User(
                organizationId,
                "User"));

        SeedSchedule(
            db,
            organizationId,
            ComplianceScheduledReviewScopeKeys.Users,
            occurrence);

        var responsibilities =
            JsonSerializer.Deserialize<
                ComplianceResponsibilitiesConfiguration>(
                    ComplianceOperationsSettingsDefaults
                        .GetConfigurationJson(
                            ComplianceOperationsSettingsSectionKeys
                                .Responsibilities),
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions)
            ??
            throw new InvalidOperationException(
                "Canonical Compliance Operations responsibility defaults could not be deserialized.");

        var userResponsibility =
            responsibilities
                .Areas
                .Single(
                    value =>
                        value.OperationalArea ==
                            ComplianceScheduledReviewScopeKeys.Users);

        userResponsibility.PrimaryReviewer =
            Principal(
                organizationId,
                primary,
                ComplianceSettingsPrincipalKinds.User);

        userResponsibility.BackupReviewer =
            Principal(
                organizationId,
                backup,
                ComplianceSettingsPrincipalKinds.User);

        userResponsibility.ReviewerRoles =
        [
            Principal(
                organizationId,
                role,
                ComplianceSettingsPrincipalKinds.Role)
        ];

        AddSetting(
            db,
            organizationId,
            ComplianceOperationsSettingsSectionKeys
                .Responsibilities,
            responsibilities);

        await db.SaveChangesAsync();

        _ =
            await Service()
                .ProcessDueAsync(
                    db,
                    organizationId,
                    occurrence,
                    1);

        var review =
            Assert.Single(
                await db.Set<
                        ComplianceScheduledReview>()
                    .ToArrayAsync());

        /*
         * STEP240FEC_R1_TEST_ONLY_NO_AUTHORITY_FAILS_CLOSED
         *
         * The allocator-only compatibility constructor does
         * not supply live recipient authority. Configured
         * responsibility remains routing provenance but cannot
         * independently grant an active reviewer assignment.
         */
        Assert.Null(
            review.AssignedReviewerUserId);

        var recipients =
            await db.Set<
                    ComplianceScheduledReviewRecipient>()
                .OrderBy(
                    value =>
                        value.ResolutionSource)
                .ToArrayAsync();

        Assert.Equal(
            3,
            recipients.Length);

        Assert.Contains(
            recipients,
            value =>
                value.PrincipalId ==
                    primary &&
                value.ResolutionSource ==
                    "PrimaryReviewer");

        Assert.Contains(
            recipients,
            value =>
                value.PrincipalId ==
                    backup &&
                value.ResolutionSource ==
                    "BackupReviewer");

        Assert.Contains(
            recipients,
            value =>
                value.PrincipalId ==
                    role &&
                value.ResolutionSource ==
                    "ReviewerRole");
    }

    [Fact]
    public async Task Catch_up_is_bounded_and_advances_one_occurrence_per_transaction()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var firstOccurrence =
            Utc(
                2026,
                9,
                7,
                13);

        db.Add(
            User(
                organizationId,
                "User"));

        var cursor =
            SeedSchedule(
                db,
                organizationId,
                ComplianceScheduledReviewScopeKeys.Users,
                firstOccurrence);

        await db.SaveChangesAsync();

        var now =
            firstOccurrence
                .AddDays(
                    21);

        var result =
            await Service()
                .ProcessDueAsync(
                    db,
                    organizationId,
                    now,
                    maximumOccurrences:
                        2);

        Assert.Equal(
            2,
            result.Materialized);

        Assert.Equal(
            2,
            await db.Set<
                    ComplianceScheduledReview>()
                .CountAsync());

        cursor =
            await db.Set<
                    ComplianceScheduledReviewScheduleCursor>()
                .SingleAsync(
                    value =>
                        value.Id ==
                            cursor.Id);

        Assert.Equal(
            firstOccurrence.AddDays(7),
            cursor.LastMaterializedOccurrenceAtUtc);

        Assert.Equal(
            firstOccurrence.AddDays(14),
            cursor.NextOccurrenceAtUtc);
    }

    private static
        ComplianceOperationsScheduledReviewMaterializationService
        Service()
    {
        var next =
            0;

        return new(
            (db, cancellationToken) =>
            {
                next++;

                return Task.FromResult(
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"SR-{next:D6}"));
            });
    }

    private static
        ComplianceScheduledReviewScheduleCursor
        SeedSchedule(
            TenantDbContext db,
            Guid organizationId,
            string scopeKey,
            DateTime occurrence,
            string scopeFilterJson = "{}")
    {
        var scheduleId =
            Guid.NewGuid();

        var version =
            new ComplianceScheduledReviewScheduleVersion
            {
                Id =
                    Guid.NewGuid(),

                TargetOrganizationId =
                    organizationId,

                ReviewScheduleId =
                    scheduleId,

                SourceSettingsVersion =
                    1,

                VersionNumber =
                    1,

                DefinitionFingerprint =
                    Fingerprint(),

                Name =
                    scopeKey + " Review",

                ScopeKey =
                    scopeKey,

                ResponsibilityArea =
                    scopeKey,

                ReviewTemplateId =
                    null,

                RecurrenceRule =
                    "FREQ=WEEKLY",

                RecurrenceAnchorUtc =
                    occurrence,

                TimeZoneId =
                    "UTC",

                DueAfterDays =
                    7,

                ScopeFilterJson =
                    ComplianceScheduledReviewScopeFilters
                        .Normalize(
                            scopeKey,
                            scopeFilterJson),

                IsEnabled =
                    true,

                DefinitionJson =
                    "{}",

                CreatedAtUtc =
                    occurrence
            };

        var cursor =
            new ComplianceScheduledReviewScheduleCursor
            {
                Id =
                    Guid.NewGuid(),

                TargetOrganizationId =
                    organizationId,

                ReviewScheduleId =
                    scheduleId,

                CurrentScheduleVersionId =
                    version.Id,

                NextOccurrenceAtUtc =
                    occurrence,

                CreatedAtUtc =
                    occurrence,

                UpdatedAtUtc =
                    occurrence,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.AddRange(
            version,
            cursor);

        return cursor;
    }

    private static ComplianceUser User(
        Guid organizationId,
        string name) =>
        new()
        {
            TargetOrganizationId =
                organizationId,

            DisplayName =
                name,

            UserType =
                "Member",

            Status =
                "Enabled",

            ClassificationKey =
                "Unclassified",

            Version =
                1,

            ConcurrencyToken =
                Guid.NewGuid()
        };

    private static ComplianceDevice Device(
        Guid organizationId,
        string name) =>
        new()
        {
            TargetOrganizationId =
                organizationId,

            DisplayName =
                name,

            OperatingSystem =
                "Windows",

            ClassificationKey =
                "Unclassified",

            Version =
                1,

            ConcurrencyToken =
                Guid.NewGuid()
        };

    private static ComplianceGroup Group(
        Guid organizationId,
        string name) =>
        new()
        {
            TargetOrganizationId =
                organizationId,

            DisplayName =
                name,

            GroupType =
                "Security",

            MembershipType =
                "Assigned",

            IsRoleAssignable =
                true,

            IsSecurityEnabled =
                true,

            Version =
                1,

            ConcurrencyToken =
                Guid.NewGuid()
        };

    private static ComplianceSettingsPrincipalReference
        Principal(
            Guid organizationId,
            Guid id,
            string kind) =>
        new()
        {
            Kind =
                kind,

            OrganizationId =
                organizationId,

            Id =
                id
        };

    private static void AddSetting<T>(
        TenantDbContext db,
        Guid organizationId,
        string sectionKey,
        T value)
        where T : class
    {
        var configuration =
            JsonSerializer.SerializeToElement(
                value,
                ComplianceOperationsSettingsDefaults
                    .JsonOptions);

        var normalized =
            ComplianceOperationsSettingsSchema
                .Normalize(
                    sectionKey,
                    configuration);

        var userId =
            Guid.NewGuid();

        db.Add(
            new ComplianceOperationsSettingsSection
            {
                TargetOrganizationId =
                    organizationId,

                SectionKey =
                    sectionKey,

                SchemaVersion =
                    1,

                ConfigurationJson =
                    normalized.ConfigurationJson,

                Version =
                    1,

                CreatedByUserId =
                    userId,

                UpdatedByUserId =
                    userId,

                CreatedAtUtc =
                    DateTime.UtcNow,

                UpdatedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            });
    }

    private static string Fingerprint() =>
        Guid.NewGuid().ToString("N") +
        Guid.NewGuid().ToString("N");

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "scheduled-review-materialization-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static DateTime Utc(
        int year,
        int month,
        int day,
        int hour) =>
        new(
            year,
            month,
            day,
            hour,
            0,
            0,
            DateTimeKind.Utc);
}
