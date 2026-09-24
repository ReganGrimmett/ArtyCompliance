using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using Xunit;
using C = Arty.Api.Data.Tenant.ComplianceOperations.ComplianceOperationsClassificationChangeContracts;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsClassificationLineageTests
{
    private static readonly DateTime Occurred =
        new(2026, 9, 23, 23, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Factory_uses_existing_history_without_source_fabrication(bool device)
    {
        var fixture = NewFixture(device);
        var first = fixture.CreateChange();
        var replay = fixture.CreateChange();

        Assert.True(C.IsClassificationLineage(first));
        Assert.Equal(fixture.Target, first.TargetOrganizationId);
        Assert.Equal(fixture.Subject, first.SubjectObjectId);
        Assert.Equal(device ? C.DeviceChangeType : C.UserChangeType, first.ChangeType);
        Assert.Equal(first.IdempotencyKey, replay.IdempotencyKey);
        Assert.Equal(first.TransitionFingerprint, replay.TransitionFingerprint);
        Assert.Equal(64, first.TransitionFingerprint.Length);
        Assert.Equal(ComplianceOperationsNormalizedChangeStates.Pending, first.ProcessingState);
        Assert.Equal(Occurred, first.DetectedAtUtc);
        Assert.Null(first.SourceBindingId);
        Assert.Null(first.BeforeObservationId);
        Assert.Null(first.TriggerObservationId);
        Assert.Null(first.AutomationConditionId);
        Assert.Null(first.SoftwareGovernanceHistoryId);
        Assert.Null(first.ServiceAccountGovernanceHistoryId);
        Assert.Equal<Guid?>(device ? null : fixture.HistoryId, first.UserClassificationHistoryId);
        Assert.Equal<Guid?>(device ? fixture.HistoryId : null, first.DeviceClassificationHistoryId);
        Assert.Contains("\"schemaVersion\":1", first.BeforeSnapshotJson!);
        Assert.Contains("\"classificationKey\":\"Unclassified\"", first.BeforeSnapshotJson!);
        Assert.Contains("\"classificationKey\":\"CUI\"", first.AfterSnapshotJson!);
    }

    [Fact]
    public void Idempotency_is_target_history_and_change_type_scoped()
    {
        var target = Guid.NewGuid();
        var history = Guid.NewGuid();
        var key = C.BuildIdempotencyKey(target, history, C.UserChangeType);
        Assert.NotEqual(key, C.BuildIdempotencyKey(Guid.NewGuid(), history, C.UserChangeType));
        Assert.NotEqual(key, C.BuildIdempotencyKey(target, Guid.NewGuid(), C.UserChangeType));
        Assert.NotEqual(key, C.BuildIdempotencyKey(target, history, C.DeviceChangeType));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => C.BuildIdempotencyKey(Guid.Empty, history, C.UserChangeType));
        Assert.Throws<ArgumentException>(
            () => C.BuildIdempotencyKey(target, history, "unsupported"));
    }

    [Theory]
    [InlineData("automation")]
    [InlineData("software")]
    [InlineData("service-account")]
    [InlineData("binding")]
    [InlineData("before-observation")]
    [InlineData("trigger-observation")]
    [InlineData("both-classifications")]
    public void Mixed_lineage_is_rejected_by_new_and_existing_authorities(string field)
    {
        var change = NewFixture(false).CreateChange();
        switch (field)
        {
            case "automation": change.AutomationConditionId = Guid.NewGuid(); break;
            case "software": change.SoftwareGovernanceHistoryId = Guid.NewGuid(); break;
            case "service-account": change.ServiceAccountGovernanceHistoryId = Guid.NewGuid(); break;
            case "binding": change.SourceBindingId = Guid.NewGuid(); break;
            case "before-observation": change.BeforeObservationId = Guid.NewGuid(); break;
            case "trigger-observation": change.TriggerObservationId = Guid.NewGuid(); break;
            case "both-classifications": change.DeviceClassificationHistoryId = Guid.NewGuid(); break;
            default: throw new ArgumentOutOfRangeException(nameof(field));
        }

        Assert.False(C.IsClassificationLineage(change));
        Assert.False(ComplianceOperationsAutomationChangeContracts.IsAutomationLineage(change));
        Assert.False(ComplianceOperationsGovernanceChangeContracts.IsSoftwareGovernanceLineage(change));
        Assert.False(ComplianceOperationsServiceAccountGovernanceChangeContracts
            .IsServiceAccountGovernanceLineage(change));
    }

    [Theory]
    [InlineData(false, "snapshot")]
    [InlineData(true, "snapshot")]
    [InlineData(false, "fingerprint")]
    [InlineData(true, "fingerprint")]
    [InlineData(false, "subject")]
    [InlineData(true, "subject")]
    [InlineData(false, "idempotency")]
    [InlineData(true, "idempotency")]
    [InlineData(false, "category")]
    [InlineData(true, "category")]
    [InlineData(false, "time")]
    [InlineData(true, "time")]
    public async Task Persisted_history_validation_rejects_tampering(bool device, string field)
    {
        await using var db = CreateDb();
        var fixture = await SeedAsync(db, device);
        var change = fixture.CreateChange();

        switch (field)
        {
            case "snapshot": change.AfterSnapshotJson = "{}"; break;
            case "fingerprint": change.TransitionFingerprint = new string('0', 64); break;
            case "subject": change.SubjectObjectId = Guid.NewGuid(); break;
            case "idempotency": change.IdempotencyKey = "other"; break;
            case "category": change.CategoryKey = "Software"; break;
            case "time": change.DetectedAtUtc = change.DetectedAtUtc.AddMinutes(1); break;
            default: throw new ArgumentOutOfRangeException(nameof(field));
        }

        await Assert.ThrowsAsync<ComplianceOperationsClassificationLineageException>(
            () => C.ValidatePersistedAsync(db, fixture.Target, change));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Historical_transition_is_independent_of_later_current_classification(bool device)
    {
        await using var db = CreateDb();
        var fixture = await SeedAsync(db, device);

        // The stored current subject is SPA; its historical transition was Unclassified -> CUI.
        await C.ValidatePersistedAsync(db, fixture.Target, fixture.CreateChange());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Foreign_target_and_missing_history_fail_closed(bool device)
    {
        await using var db = CreateDb();
        var fixture = await SeedAsync(db, device);
        var change = fixture.CreateChange();

        await Assert.ThrowsAsync<ComplianceOperationsClassificationLineageException>(
            () => C.ValidatePersistedAsync(db, Guid.NewGuid(), change));

        if (device) change.DeviceClassificationHistoryId = Guid.NewGuid();
        else change.UserClassificationHistoryId = Guid.NewGuid();

        await Assert.ThrowsAsync<ComplianceOperationsClassificationLineageException>(
            () => C.ValidatePersistedAsync(db, fixture.Target, change));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Canonical_subject_must_belong_to_the_history_target(bool device)
    {
        await using var db = CreateDb();
        var fixture = await SeedAsync(db, device, subjectTarget: Guid.NewGuid());

        await Assert.ThrowsAsync<ComplianceOperationsClassificationLineageException>(
            () => C.ValidatePersistedAsync(db, fixture.Target, fixture.CreateChange()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Review_link_is_idempotent_and_preserves_historical_facts(bool device)
    {
        await using var db = CreateDb();
        var fixture = await SeedAsync(db, device);
        var change = fixture.CreateChange();
        var before = fixture.CreateChange().TransitionFingerprint;
        var review = Review(change);
        db.Add(change);
        db.Add(review);

        await C.AttachReviewAsync(db, fixture.Target, change, review);
        await C.AttachReviewAsync(db, fixture.Target, change, review);
        await db.SaveChangesAsync();

        Assert.Equal(review.Id, fixture.ReviewId);
        Assert.Equal(before, fixture.CreateChange().TransitionFingerprint);

        // A second review cannot repoint the history association.
        var replacement = Review(change);
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => C.AttachReviewAsync(db, fixture.Target, change, replacement));
        Assert.Equal(review.Id, fixture.ReviewId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Review_copy_cannot_change_originating_scope_or_snapshots(bool device)
    {
        await using var db = CreateDb();
        var fixture = await SeedAsync(db, device);
        var change = fixture.CreateChange();
        var review = Review(change);
        review.AfterSnapshotJson = "{}";

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => C.AttachReviewAsync(db, fixture.Target, change, review));
        Assert.Null(fixture.ReviewId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Relational_mapping_has_target_scoped_restrict_foreign_keys_and_unique_links(bool review)
    {
        using var db = CreateDb();
        var entity = db.Model.FindEntityType(
            review ? typeof(ComplianceChangeReview) : typeof(ComplianceNormalizedChange))!;

        foreach (var (principal, reference) in new[]
        {
            (typeof(ComplianceUserClassificationHistory), "UserClassificationHistoryId"),
            (typeof(ComplianceDeviceClassificationHistory), "DeviceClassificationHistoryId")
        })
        {
            var foreignKey = Assert.Single(
                entity.GetForeignKeys().Where(value => value.PrincipalEntityType.ClrType == principal));
            Assert.Equal(new[] { "TargetOrganizationId", reference },
                foreignKey.Properties.Select(value => value.Name).ToArray());
            Assert.Equal(new[] { "TargetOrganizationId", "Id" },
                foreignKey.PrincipalKey.Properties.Select(value => value.Name).ToArray());
            Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
            Assert.False(foreignKey.IsRequired);

            var index = Assert.Single(entity.GetIndexes().Where(
                value => value.Properties.Select(property => property.Name)
                    .SequenceEqual(new[] { "TargetOrganizationId", reference })));
            Assert.True(index.IsUnique);
        }
    }

    [Theory]
    [InlineData("SA")]
    [InlineData("Unknown")]
    [InlineData("cui")]
    public void User_history_reuses_canonical_supported_key_catalog(string classification)
    {
        var fixture = NewFixture(false);
        fixture.UserHistory!.ClassificationKey = classification;
        Assert.Throws<InvalidOperationException>(() => fixture.CreateChange());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Oos_transition_cannot_be_published_without_justification(bool device)
    {
        var fixture = NewFixture(device);
        if (device)
        {
            fixture.DeviceHistory!.ClassificationKey = "OOS";
            fixture.DeviceHistory.Reason = " ";
        }
        else
        {
            fixture.UserHistory!.ClassificationKey = "OOS";
            fixture.UserHistory.Reason = " ";
        }
        Assert.Throws<InvalidOperationException>(() => fixture.CreateChange());
    }

    [Fact]
    public void History_publication_requires_attributed_internal_actor_context()
    {
        var fixture = NewFixture(false);
        fixture.UserHistory!.ChangedByUserId = null;
        Assert.Throws<InvalidOperationException>(() => fixture.CreateChange());

        fixture.UserHistory.ChangedByUserId = Guid.NewGuid();
        fixture.UserHistory.AccessPath = "ExternalGrant";
        Assert.Throws<InvalidOperationException>(() => fixture.CreateChange());

        fixture.UserHistory.AccessPath = "ProviderDelegated";
        fixture.UserHistory.ActorOrganizationId = Guid.NewGuid();
        Assert.Throws<InvalidOperationException>(() => fixture.CreateChange());

        fixture.UserHistory.AccessGrantId = Guid.NewGuid();
        Assert.True(C.IsClassificationLineage(fixture.CreateChange()));
    }

    [Fact]
    public void New_event_is_canonical_but_not_provider_detector_owned()
    {
        Assert.Contains(C.UserChangeType, ComplianceOperationsSettingsDefaults.SupportedChangeTypes);
        Assert.Contains(C.DeviceChangeType, ComplianceOperationsSettingsDefaults.SupportedChangeTypes);
        Assert.False(ComplianceOperationsChangeDetectionRules.IsSourceDrivenChangeType(C.UserChangeType));
        Assert.False(ComplianceOperationsChangeDetectionRules.IsSourceDrivenChangeType(C.DeviceChangeType));
    }

    private static TenantDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TenantDbContext>()
            .UseInMemoryDatabase("step240obr32fc1-" + Guid.NewGuid().ToString("N"))
            .Options);

    private static Fixture NewFixture(bool device)
    {
        var target = Guid.NewGuid();
        var subject = Guid.NewGuid();
        var actor = Guid.NewGuid();

        return device
            ? new Fixture(target, subject, null, new ComplianceDeviceClassificationHistory
            {
                TargetOrganizationId = target,
                ComplianceDeviceId = subject,
                PreviousClassificationKey = "Unclassified",
                ClassificationKey = "CUI",
                ChangedByUserId = actor,
                ActorOrganizationId = target,
                AccessPath = "DirectMember",
                Reason = "Authorized scope determination.",
                OccurredAtUtc = Occurred
            })
            : new Fixture(target, subject, new ComplianceUserClassificationHistory
            {
                TargetOrganizationId = target,
                ComplianceUserId = subject,
                PreviousClassificationKey = "Unclassified",
                ClassificationKey = "CUI",
                ChangedByUserId = actor,
                ActorOrganizationId = target,
                AccessPath = "DirectMember",
                Reason = "Authorized scope determination.",
                OccurredAtUtc = Occurred
            }, null);
    }

    private static async Task<Fixture> SeedAsync(
        TenantDbContext db, bool device, Guid? subjectTarget = null)
    {
        var fixture = NewFixture(device);
        if (device)
        {
            db.Add(new ComplianceDevice
            {
                Id = fixture.Subject,
                TargetOrganizationId = subjectTarget ?? fixture.Target,
                DisplayName = "Classification test device",
                ClassificationKey = "SPA"
            });
            db.Add(fixture.DeviceHistory!);
        }
        else
        {
            db.Add(new ComplianceUser
            {
                Id = fixture.Subject,
                TargetOrganizationId = subjectTarget ?? fixture.Target,
                DisplayName = "Classification test user",
                ClassificationKey = "SPA"
            });
            db.Add(fixture.UserHistory!);
        }
        await db.SaveChangesAsync();
        return fixture;
    }

    private static ComplianceChangeReview Review(ComplianceNormalizedChange change) =>
        new()
        {
            TargetOrganizationId = change.TargetOrganizationId,
            NormalizedChangeId = change.Id,
            FriendlyNumber = "CR-CLASSIFICATION-TEST",
            ChangeType = change.ChangeType,
            CategoryKey = change.CategoryKey,
            SubjectObjectKind = change.SubjectObjectKind,
            SubjectObjectId = change.SubjectObjectId,
            UserClassificationHistoryId = change.UserClassificationHistoryId,
            DeviceClassificationHistoryId = change.DeviceClassificationHistoryId,
            SourceKey = change.SourceKey,
            SourceAuthorityKey = change.SourceAuthorityKey,
            BeforeSnapshotJson = change.BeforeSnapshotJson,
            AfterSnapshotJson = change.AfterSnapshotJson,
            DetectedAtUtc = change.DetectedAtUtc
        };

    private sealed record Fixture(
        Guid Target,
        Guid Subject,
        ComplianceUserClassificationHistory? UserHistory,
        ComplianceDeviceClassificationHistory? DeviceHistory)
    {
        public Guid HistoryId => UserHistory?.Id ?? DeviceHistory!.Id;
        public Guid? ReviewId => UserHistory is not null
            ? UserHistory.ChangeReviewId : DeviceHistory!.ChangeReviewId;
        public ComplianceNormalizedChange CreateChange() => UserHistory is not null
            ? C.CreateForUser(UserHistory) : C.CreateForDevice(DeviceHistory!);
    }
}
