using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsScheduledReviewFoundationTests
{
    [Theory]
    [InlineData(
        typeof(ComplianceScheduledReviewTemplateVersion),
        "compliance_scheduled_review_template_versions")]
    [InlineData(
        typeof(ComplianceScheduledReviewScheduleVersion),
        "compliance_scheduled_review_schedule_versions")]
    [InlineData(
        typeof(ComplianceScheduledReviewScheduleCursor),
        "compliance_scheduled_review_schedule_cursors")]
    [InlineData(
        typeof(ComplianceScheduledReview),
        "compliance_scheduled_reviews")]
    [InlineData(
        typeof(ComplianceScheduledReviewItem),
        "compliance_scheduled_review_items")]
    [InlineData(
        typeof(ComplianceScheduledReviewRecipient),
        "compliance_scheduled_review_recipients")]
    [InlineData(
        typeof(ComplianceScheduledReviewEvent),
        "compliance_scheduled_review_events")]
    public void
        Scheduled_review_entities_map_to_canonical_tables(
            Type entityType,
            string expectedTable)
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                entityType);

        Assert.NotNull(
            entity);

        Assert.Equal(
            expectedTable,
            entity!.GetTableName());
    }

    [Fact]
    public void
        Scheduled_review_friendly_numbers_use_canonical_sr_prefix()
    {
        Assert.Equal(
            "SR",
            TargetFriendlyNumberPrefixes
                .ScheduledReview);

        Assert.Equal(
            "SR-000001",
            TargetFriendlyNumberAllocator
                .Format(
                    TargetFriendlyNumberPrefixes
                        .ScheduledReview,
                    1));

        Assert.Contains(
            TargetFriendlyNumberPrefixes
                .ScheduledReview,
            TargetFriendlyNumberPrefixes
                .All);
    }

    [Fact]
    public void
        Version_and_occurrence_identity_indexes_are_unique()
    {
        using var db =
            CreateDb();

        Assert.True(
            HasUniqueIndex(
                RequireEntity<
                    ComplianceScheduledReviewTemplateVersion>(
                    db),
                nameof(ComplianceScheduledReviewTemplateVersion.TargetOrganizationId),
                nameof(ComplianceScheduledReviewTemplateVersion.ReviewTemplateId),
                nameof(ComplianceScheduledReviewTemplateVersion.VersionNumber)));

        Assert.True(
            HasUniqueIndex(
                RequireEntity<
                    ComplianceScheduledReviewTemplateVersion>(
                    db),
                nameof(ComplianceScheduledReviewTemplateVersion.TargetOrganizationId),
                nameof(ComplianceScheduledReviewTemplateVersion.ReviewTemplateId),
                nameof(ComplianceScheduledReviewTemplateVersion.DefinitionFingerprint)));

        Assert.True(
            HasUniqueIndex(
                RequireEntity<
                    ComplianceScheduledReviewScheduleVersion>(
                    db),
                nameof(ComplianceScheduledReviewScheduleVersion.TargetOrganizationId),
                nameof(ComplianceScheduledReviewScheduleVersion.ReviewScheduleId),
                nameof(ComplianceScheduledReviewScheduleVersion.VersionNumber)));

        Assert.True(
            HasUniqueIndex(
                RequireEntity<
                    ComplianceScheduledReviewScheduleVersion>(
                    db),
                nameof(ComplianceScheduledReviewScheduleVersion.TargetOrganizationId),
                nameof(ComplianceScheduledReviewScheduleVersion.ReviewScheduleId),
                nameof(ComplianceScheduledReviewScheduleVersion.DefinitionFingerprint)));

        Assert.True(
            HasUniqueIndex(
                RequireEntity<
                    ComplianceScheduledReview>(
                    db),
                nameof(ComplianceScheduledReview.TargetOrganizationId),
                nameof(ComplianceScheduledReview.ReviewScheduleId),
                nameof(ComplianceScheduledReview.OccurrenceKey)));

        Assert.True(
            HasUniqueIndex(
                RequireEntity<
                    ComplianceScheduledReviewItem>(
                    db),
                nameof(ComplianceScheduledReviewItem.TargetOrganizationId),
                nameof(ComplianceScheduledReviewItem.ScheduledReviewId),
                nameof(ComplianceScheduledReviewItem.SubjectKind),
                nameof(ComplianceScheduledReviewItem.SubjectObjectId)));
    }

    [Fact]
    public void
        Mutable_scheduled_review_state_uses_concurrency_tokens()
    {
        using var db =
            CreateDb();

        Assert.True(
            RequireEntity<
                    ComplianceScheduledReviewScheduleCursor>(
                    db)
                .FindProperty(
                    nameof(
                        ComplianceScheduledReviewScheduleCursor
                            .ConcurrencyToken))!
                .IsConcurrencyToken);

        Assert.True(
            RequireEntity<
                    ComplianceScheduledReview>(
                    db)
                .FindProperty(
                    nameof(
                        ComplianceScheduledReview
                            .ConcurrencyToken))!
                .IsConcurrencyToken);

        Assert.True(
            RequireEntity<
                    ComplianceScheduledReviewItem>(
                    db)
                .FindProperty(
                    nameof(
                        ComplianceScheduledReviewItem
                            .ConcurrencyToken))!
                .IsConcurrencyToken);
    }

    [Fact]
    public void
        Historical_definition_and_item_snapshots_use_jsonb()
    {
        using var db =
            CreateDb();

        Assert.Equal(
            "jsonb",
            ConfiguredColumnType(
                RequireEntity<
                        ComplianceScheduledReviewTemplateVersion>(
                        db)
                    .FindProperty(
                        nameof(
                            ComplianceScheduledReviewTemplateVersion
                                .ScopeFilterJson))!));

        Assert.Equal(
            "jsonb",
            ConfiguredColumnType(
                RequireEntity<
                        ComplianceScheduledReviewTemplateVersion>(
                        db)
                    .FindProperty(
                        nameof(
                            ComplianceScheduledReviewTemplateVersion
                                .DefinitionJson))!));

        Assert.Equal(
            "jsonb",
            ConfiguredColumnType(
                RequireEntity<
                        ComplianceScheduledReviewScheduleVersion>(
                        db)
                    .FindProperty(
                        nameof(
                            ComplianceScheduledReviewScheduleVersion
                                .ScopeFilterJson))!));

        Assert.Equal(
            "jsonb",
            ConfiguredColumnType(
                RequireEntity<
                        ComplianceScheduledReviewScheduleVersion>(
                        db)
                    .FindProperty(
                        nameof(
                            ComplianceScheduledReviewScheduleVersion
                                .DefinitionJson))!));

        Assert.Equal(
            "jsonb",
            ConfiguredColumnType(
                RequireEntity<
                        ComplianceScheduledReviewItem>(
                        db)
                    .FindProperty(
                        nameof(
                            ComplianceScheduledReviewItem
                                .SnapshotJson))!));
    }
    private static string? ConfiguredColumnType(
        IProperty property) =>
        property
            .FindAnnotation(
                RelationalAnnotationNames.ColumnType)?
            .Value as string;
    private static IEntityType
        RequireEntity<T>(
            TenantDbContext db)
        where T : class =>
        db.Model.FindEntityType(
            typeof(T))
        ??
        throw new InvalidOperationException(
            $"Entity '{typeof(T).Name}' is not registered.");

    private static bool HasUniqueIndex(
        IEntityType entity,
        params string[] propertyNames) =>
        entity.GetIndexes()
            .Any(
                index =>
                    index.IsUnique &&
                    index.Properties
                        .Select(
                            property =>
                                property.Name)
                        .SequenceEqual(
                            propertyNames,
                            StringComparer.Ordinal));

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "scheduled-review-foundation-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }
}