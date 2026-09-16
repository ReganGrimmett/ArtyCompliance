using Arty.Api.Data.Tenant.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeDetectionFoundationTests
{
    [Fact]
    public void Source_driven_change_types_are_canonical_alert_types()
    {
        Assert.All(
            ComplianceOperationsChangeDetectionRules
                .SourceDrivenChangeTypes,
            changeType =>
                Assert.Contains(
                    changeType,
                    ComplianceOperationsSettingsDefaults
                        .SupportedChangeTypes));
    }

    [Fact]
    public void Source_driven_categories_are_canonical()
    {
        Assert.Equal(
            ComplianceOperationsChangeCategories.Users,
            ComplianceOperationsChangeDetectionRules
                .CategoryFor(
                    "users.new"));

        Assert.Equal(
            ComplianceOperationsChangeCategories.Devices,
            ComplianceOperationsChangeDetectionRules
                .CategoryFor(
                    "devices.new"));

        Assert.Equal(
            ComplianceOperationsChangeCategories.Groups,
            ComplianceOperationsChangeDetectionRules
                .CategoryFor(
                    "groups.member-added"));

        Assert.Equal(
            ComplianceOperationsChangeCategories.PrivilegedAccess,
            ComplianceOperationsChangeDetectionRules
                .CategoryFor(
                    "privileged.directory-role-changed"));

        Assert.Equal(
            ComplianceOperationsChangeCategories.Software,
            ComplianceOperationsChangeDetectionRules
                .CategoryFor(
                    "software.new-product"));
    }

    [Fact]
    public void Normalized_change_idempotency_is_observation_and_type_scoped()
    {
        var observationId =
            Guid.Parse(
                "11111111-2222-3333-4444-555555555555");

        var first =
            ComplianceOperationsChangeDetectionRules
                .BuildIdempotencyKey(
                    observationId,
                    "users.profile-changed");

        var replay =
            ComplianceOperationsChangeDetectionRules
                .BuildIdempotencyKey(
                    observationId,
                    "users.profile-changed");

        var otherType =
            ComplianceOperationsChangeDetectionRules
                .BuildIdempotencyKey(
                    observationId,
                    "users.license-changed");

        Assert.Equal(
            first,
            replay);

        Assert.NotEqual(
            first,
            otherType);
    }

    [Fact]
    public void Transition_fingerprint_is_stable_and_content_sensitive()
    {
        var subjectId =
            Guid.Parse(
                "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

        var first =
            ComplianceOperationsChangeDetectionRules
                .ComputeTransitionFingerprint(
                    "devices.new",
                    subjectId,
                    null,
                    """{"name":"device-a"}""");

        var replay =
            ComplianceOperationsChangeDetectionRules
                .ComputeTransitionFingerprint(
                    "devices.new",
                    subjectId,
                    null,
                    """{"name":"device-a"}""");

        var changed =
            ComplianceOperationsChangeDetectionRules
                .ComputeTransitionFingerprint(
                    "devices.new",
                    subjectId,
                    null,
                    """{"name":"device-b"}""");

        Assert.Equal(
            first,
            replay);

        Assert.NotEqual(
            first,
            changed);

        Assert.Equal(
            64,
            first.Length);
    }

    [Fact]
    public void Firmware_change_is_not_a_source_driven_review_type()
    {
        Assert.False(
            ComplianceOperationsChangeDetectionRules
                .IsSourceDrivenChangeType(
                    "devices.firmware-changed"));
    }

    [Fact]
    public void Human_and_phase_g_change_types_are_not_source_detector_owned()
    {
        foreach (
            var changeType
            in new[]
            {
                "devices.classification-changed",
                "devices.reconciliation-changed",
                "devices.missing-required-coverage",
                "service-accounts.candidate-detected",
                "service-accounts.classification-changed",
                "service-accounts.governance-changed",
                "software.unauthorized-detected",
                "software.authorization-changed",
                "users.inactive-threshold"
            })
        {
            Assert.False(
                ComplianceOperationsChangeDetectionRules
                    .IsSourceDrivenChangeType(
                        changeType));
        }
    }

    [Fact]
    public void Change_review_status_contract_preserves_pending_decision_and_resolution()
    {
        Assert.Equal(
            "Pending",
            ComplianceOperationsChangeReviewStatuses
                .Pending);

        Assert.Equal(
            "Approved",
            ComplianceOperationsChangeReviewStatuses
                .Approved);

        Assert.Equal(
            "Declined",
            ComplianceOperationsChangeReviewStatuses
                .Declined);

        Assert.Equal(
            "Resolved",
            ComplianceOperationsChangeReviewStatuses
                .Resolved);
    }

    [Fact]
    public void Change_review_event_contract_contains_required_audit_actions()
    {
        Assert.Equal(
            "Generated",
            ComplianceOperationsChangeReviewEventTypes
                .Generated);

        Assert.Equal(
            "Viewed",
            ComplianceOperationsChangeReviewEventTypes
                .Viewed);

        Assert.Equal(
            "Approved",
            ComplianceOperationsChangeReviewEventTypes
                .Approved);

        Assert.Equal(
            "Declined",
            ComplianceOperationsChangeReviewEventTypes
                .Declined);

        Assert.Equal(
            "Resolved",
            ComplianceOperationsChangeReviewEventTypes
                .Resolved);
    }

    [Fact]
    public void Change_review_model_enforces_normalized_change_and_friendly_number_uniqueness()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewModelConfiguration.cs");

        Assert.Contains(
            "compliance_normalized_changes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "compliance_change_reviews",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.IdempotencyKey",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.FriendlyNumber",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".IsUnique()",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Normalized_change_persists_before_after_observation_authority()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewEntities.cs");

        Assert.Contains(
            "BeforeObservationId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "TriggerObservationId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "BeforeSnapshotJson",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AfterSnapshotJson",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "TransitionFingerprint",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Ingestion_queues_normalized_changes_before_final_persistence()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsInventoryIngestionTenantService.cs");

        Assert.Matches(
            @"QueueNormalizedChangesAsync\s*\([\s\S]{0,600}?await _db\.SaveChangesAsync",
            source);
    }

    [Fact]
    public void Source_detector_does_not_materialize_change_reviews_directly()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsInventoryIngestionTenantService.ChangeDetection.cs");

        Assert.Contains(
            "ComplianceNormalizedChange",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "new ComplianceChangeReview",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "TargetFriendlyNumberAllocator",
            source,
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