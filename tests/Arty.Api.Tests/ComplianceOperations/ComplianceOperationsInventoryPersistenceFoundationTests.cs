using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsInventoryPersistenceFoundationTests
{
    [Fact]
    public void Source_catalog_is_exact_and_stable()
    {
        Assert.Equal(
            new[]
            {
                "Entra",
                "Intune",
                "Defender",
                "Azure",
                "SharePoint"
            },
            ComplianceOperationsSourceKeys.All);
    }

    [Fact]
    public void Source_health_states_are_exact()
    {
        Assert.Equal(
            new[]
            {
                "Healthy",
                "Stale",
                "Failed",
                "Syncing",
                "NotConfigured"
            },
            ComplianceOperationsSourceHealthStatuses.All);
    }

    [Fact]
    public void Canonical_user_and_device_default_to_unclassified()
    {
        Assert.Equal(
            "Unclassified",
            new ComplianceUser().ClassificationKey);

        Assert.Equal(
            "Unclassified",
            new ComplianceDevice().ClassificationKey);

        Assert.Null(
            typeof(ComplianceUser)
                .GetProperty("Manager"));
    }

    [Fact]
    public void All_inventory_rows_are_explicitly_target_owned()
    {
        foreach (var type in TargetOwnedTypes())
        {
            var property =
                type.GetProperty(
                    "TargetOrganizationId");

            Assert.NotNull(property);

            Assert.Equal(
                typeof(Guid),
                property!.PropertyType);
        }
    }

    [Fact]
    public void Source_binding_has_unique_native_identity_boundary()
    {
        using var db = CreateDb();

        Assert.True(
            HasUniqueIndex<ComplianceSourceBinding>(
                db,
                nameof(ComplianceSourceBinding.TargetOrganizationId),
                nameof(ComplianceSourceBinding.SourceKey),
                nameof(ComplianceSourceBinding.SourceAuthorityKey),
                nameof(ComplianceSourceBinding.ObjectKind),
                nameof(ComplianceSourceBinding.SourceObjectId)));
    }

    [Fact]
    public void Source_observation_has_idempotency_and_jsonb_boundaries()
    {
        using var db = CreateDb();

        Assert.True(
            HasUniqueIndex<ComplianceSourceObservation>(
                db,
                nameof(ComplianceSourceObservation.TargetOrganizationId),
                nameof(ComplianceSourceObservation.SourceKey),
                nameof(ComplianceSourceObservation.SourceAuthorityKey),
                nameof(ComplianceSourceObservation.ObjectKind),
                nameof(ComplianceSourceObservation.IdempotencyKey)));

        var entity =
            Entity<ComplianceSourceObservation>(
                db);

        Assert.Equal(
            "jsonb",
            entity
                .FindProperty(
                    nameof(
                        ComplianceSourceObservation
                            .NormalizedPayloadJson))!
                .FindAnnotation("Relational:ColumnType")!.Value as string);

        Assert.Equal(
            "jsonb",
            entity
                .FindProperty(
                    nameof(
                        ComplianceSourceObservation
                            .TechnicalMetadataJson))!
                .FindAnnotation("Relational:ColumnType")!.Value as string);
    }

    [Fact]
    public void Source_observation_requires_source_binding()
    {
        using var db = CreateDb();

        var entity =
            Entity<ComplianceSourceObservation>(
                db);

        Assert.Contains(
            entity.GetForeignKeys(),
            foreignKey =>
                foreignKey.PrincipalEntityType.ClrType ==
                    typeof(ComplianceSourceBinding) &&
                foreignKey.Properties
                    .Single()
                    .Name ==
                    nameof(
                        ComplianceSourceObservation
                            .SourceBindingId));
    }

    [Fact]
    public void Sync_cursor_is_unique_per_authority_and_scope()
    {
        using var db = CreateDb();

        Assert.True(
            HasUniqueIndex<ComplianceSourceSyncCursor>(
                db,
                nameof(ComplianceSourceSyncCursor.TargetOrganizationId),
                nameof(ComplianceSourceSyncCursor.SourceKey),
                nameof(ComplianceSourceSyncCursor.SourceAuthorityKey),
                nameof(ComplianceSourceSyncCursor.ScopeKey)));
    }

    [Fact]
    public void Sync_run_has_retry_idempotency_boundary()
    {
        using var db = CreateDb();

        Assert.True(
            HasUniqueIndex<ComplianceSourceSyncRun>(
                db,
                nameof(ComplianceSourceSyncRun.TargetOrganizationId),
                nameof(ComplianceSourceSyncRun.SourceKey),
                nameof(ComplianceSourceSyncRun.SourceAuthorityKey),
                nameof(ComplianceSourceSyncRun.IdempotencyKey)));
    }

    [Fact]
    public void Source_health_is_unique_per_external_authority()
    {
        using var db = CreateDb();

        Assert.True(
            HasUniqueIndex<ComplianceSourceHealth>(
                db,
                nameof(ComplianceSourceHealth.TargetOrganizationId),
                nameof(ComplianceSourceHealth.SourceKey),
                nameof(ComplianceSourceHealth.SourceAuthorityKey)));
    }

    [Fact]
    public void Device_identifier_lookup_allows_ambiguity_but_dedupes_per_device()
    {
        using var db = CreateDb();

        var entity =
            Entity<ComplianceDeviceIdentifier>(
                db);

        var lookup =
            entity.GetIndexes()
                .Single(
                    index =>
                        PropertyNames(index)
                            .SequenceEqual(
                                new[]
                                {
                                    nameof(
                                        ComplianceDeviceIdentifier
                                            .TargetOrganizationId),
                                    nameof(
                                        ComplianceDeviceIdentifier
                                            .IdentifierKind),
                                    nameof(
                                        ComplianceDeviceIdentifier
                                            .NormalizedValue)
                                },
                                StringComparer.Ordinal));

        Assert.False(
            lookup.IsUnique);

        Assert.True(
            HasUniqueIndex<ComplianceDeviceIdentifier>(
                db,
                nameof(
                    ComplianceDeviceIdentifier
                        .TargetOrganizationId),
                nameof(
                    ComplianceDeviceIdentifier
                        .ComplianceDeviceId),
                nameof(
                    ComplianceDeviceIdentifier
                        .IdentifierKind),
                nameof(
                    ComplianceDeviceIdentifier
                        .NormalizedValue),
                nameof(
                    ComplianceDeviceIdentifier
                        .SourceKey)));
    }

    [Fact]
    public void Potential_duplicate_reconciliation_has_stable_unique_key()
    {
        using var db = CreateDb();

        Assert.True(
            HasUniqueIndex<ComplianceDeviceReconciliationItem>(
                db,
                nameof(
                    ComplianceDeviceReconciliationItem
                        .TargetOrganizationId),
                nameof(
                    ComplianceDeviceReconciliationItem
                        .ReconciliationKey)));

        Assert.Equal(
            "Open",
            new ComplianceDeviceReconciliationItem()
                .Status);
    }

    [Fact]
    public void Group_membership_and_owner_source_relationships_are_idempotent()
    {
        using var db = CreateDb();

        Assert.True(
            HasUniqueIndex<ComplianceGroupMembership>(
                db,
                nameof(
                    ComplianceGroupMembership
                        .TargetOrganizationId),
                nameof(
                    ComplianceGroupMembership
                        .SourceKey),
                nameof(
                    ComplianceGroupMembership
                        .SourceAuthorityKey),
                nameof(
                    ComplianceGroupMembership
                        .SourceRelationshipId)));

        Assert.True(
            HasUniqueIndex<ComplianceGroupOwner>(
                db,
                nameof(
                    ComplianceGroupOwner
                        .TargetOrganizationId),
                nameof(
                    ComplianceGroupOwner
                        .SourceKey),
                nameof(
                    ComplianceGroupOwner
                        .SourceAuthorityKey),
                nameof(
                    ComplianceGroupOwner
                        .SourceRelationshipId)));
    }

    [Fact]
    public void Privileged_assignment_preserves_required_assignment_semantics()
    {
        Assert.Equal(
            "Active",
            ComplianceOperationsPrivilegedAssignmentStates.Active);

        Assert.Equal(
            "Eligible",
            ComplianceOperationsPrivilegedAssignmentStates.Eligible);

        Assert.Equal(
            "Direct",
            ComplianceOperationsPrivilegedAssignmentPaths.Direct);

        Assert.Equal(
            "GroupBased",
            ComplianceOperationsPrivilegedAssignmentPaths.GroupBased);

        Assert.Null(
            typeof(CompliancePrivilegedAssignment)
                .GetProperty("ActivationSessionId"));

        Assert.Null(
            typeof(CompliancePrivilegedAssignment)
                .GetProperty("PimActivationId"));
    }

    [Fact]
    public void Service_account_profile_is_one_to_one_extension_of_user()
    {
        using var db = CreateDb();

        var entity =
            Entity<ComplianceServiceAccountProfile>(
                db);

        Assert.Contains(
            entity.GetForeignKeys(),
            foreignKey =>
                foreignKey.IsUnique &&
                foreignKey.PrincipalEntityType.ClrType ==
                    typeof(ComplianceUser));

        Assert.True(
            HasUniqueIndex<ComplianceServiceAccountProfile>(
                db,
                nameof(
                    ComplianceServiceAccountProfile
                        .ComplianceUserId)));
    }

    [Fact]
    public void Software_normalization_keys_are_unique()
    {
        using var db = CreateDb();

        Assert.True(
            HasUniqueIndex<ComplianceSoftwareProduct>(
                db,
                nameof(
                    ComplianceSoftwareProduct
                        .TargetOrganizationId),
                nameof(
                    ComplianceSoftwareProduct
                        .NormalizedKey)));

        Assert.True(
            HasUniqueIndex<ComplianceSoftwareVersion>(
                db,
                nameof(
                    ComplianceSoftwareVersion
                        .ComplianceSoftwareProductId),
                nameof(
                    ComplianceSoftwareVersion
                        .NormalizedVersion)));

        Assert.True(
            HasUniqueIndex<ComplianceSoftwareInstallation>(
                db,
                nameof(
                    ComplianceSoftwareInstallation
                        .TargetOrganizationId),
                nameof(
                    ComplianceSoftwareInstallation
                        .SourceKey),
                nameof(
                    ComplianceSoftwareInstallation
                        .SourceAuthorityKey),
                nameof(
                    ComplianceSoftwareInstallation
                        .SourceInstallationKey)));
    }

    [Fact]
    public void SharePoint_access_relationship_has_source_identity_boundary()
    {
        using var db = CreateDb();

        Assert.True(
            HasUniqueIndex<ComplianceSharePointAccessRelationship>(
                db,
                nameof(
                    ComplianceSharePointAccessRelationship
                        .TargetOrganizationId),
                nameof(
                    ComplianceSharePointAccessRelationship
                        .SourceKey),
                nameof(
                    ComplianceSharePointAccessRelationship
                        .SourceAuthorityKey),
                nameof(
                    ComplianceSharePointAccessRelationship
                        .SourceRelationshipId)));
    }

    [Fact]
    public void Governance_and_reconciliation_documents_use_jsonb()
    {
        using var db = CreateDb();

        Assert.Equal(
            "jsonb",
            Entity<ComplianceDeviceReconciliationItem>(
                db)
                .FindProperty(
                    nameof(
                        ComplianceDeviceReconciliationItem
                            .EvidenceJson))!
                .FindAnnotation("Relational:ColumnType")!.Value as string);

        Assert.Equal(
            "jsonb",
            Entity<ComplianceServiceAccountProfile>(
                db)
                .FindProperty(
                    nameof(
                        ComplianceServiceAccountProfile
                            .CandidateSignalsJson))!
                .FindAnnotation("Relational:ColumnType")!.Value as string);

        Assert.Equal(
            "jsonb",
            Entity<ComplianceSharePointAccessRelationship>(
                db)
                .FindProperty(
                    nameof(
                        ComplianceSharePointAccessRelationship
                            .PermissionSummaryJson))!
                .FindAnnotation("Relational:ColumnType")!.Value as string);
    }

    [Fact]
    public void Canonical_inventory_models_do_not_persist_secret_material()
    {
        var forbidden =
            new[]
            {
                "Password",
                "ClientSecret",
                "AccessToken",
                "RefreshToken",
                "CredentialValue",
                "SecretValue"
            };

        foreach (var type in TargetOwnedTypes())
        {
            foreach (var property in type.GetProperties())
            {
                Assert.DoesNotContain(
                    forbidden,
                    value =>
                        property.Name.Contains(
                            value,
                            StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    [Fact]
    public void Source_binding_retains_ordering_state_for_out_of_order_protection()
    {
        var properties =
            typeof(ComplianceSourceBinding)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            nameof(
                ComplianceSourceBinding
                    .LatestSourceModifiedAtUtc),
            properties);

        Assert.Contains(
            nameof(
                ComplianceSourceBinding
                    .LatestObservedAtUtc),
            properties);

        Assert.Contains(
            nameof(
                ComplianceSourceBinding
                    .LastContentFingerprint),
            properties);
    }

    [Fact]
    public void No_PIM_activation_session_persistence_is_introduced()
    {
        var types =
            typeof(CompliancePrivilegedAssignment)
                .Assembly
                .GetTypes()
                .Where(
                    type =>
                        string.Equals(
                            type.Namespace,
                            typeof(
                                CompliancePrivilegedAssignment)
                                .Namespace,
                            StringComparison.Ordinal))
                .Select(
                    type =>
                        type.Name)
                .ToArray();

        Assert.DoesNotContain(
            types,
            name =>
                name.Contains(
                    "PimActivation",
                    StringComparison.OrdinalIgnoreCase));

        Assert.DoesNotContain(
            types,
            name =>
                name.Contains(
                    "ActivationSession",
                    StringComparison.OrdinalIgnoreCase));
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    $"step240d-{Guid.NewGuid():N}")
                .Options;

        return new TenantDbContext(
            options);
    }

    private static IEntityType Entity<T>(
        TenantDbContext db)
        where T : class
    {
        var entity =
            db.Model.FindEntityType(
                typeof(T));

        Assert.NotNull(entity);

        return entity!;
    }

    private static bool HasUniqueIndex<T>(
        TenantDbContext db,
        params string[] propertyNames)
        where T : class
    {
        return Entity<T>(db)
            .GetIndexes()
            .Any(
                index =>
                    index.IsUnique &&
                    PropertyNames(index)
                        .SequenceEqual(
                            propertyNames,
                            StringComparer.Ordinal));
    }

    private static IEnumerable<string>
        PropertyNames(IIndex index)
    {
        return index.Properties
            .Select(
                property =>
                    property.Name);
    }

    private static IReadOnlyList<Type>
        TargetOwnedTypes()
    {
        return
        [
            typeof(ComplianceUser),
            typeof(ComplianceUserLicense),
            typeof(ComplianceUserClassificationHistory),
            typeof(ComplianceGroup),
            typeof(ComplianceGroupMembership),
            typeof(ComplianceGroupOwner),
            typeof(ComplianceDevice),
            typeof(ComplianceDeviceIdentifier),
            typeof(ComplianceDeviceClassificationHistory),
            typeof(ComplianceSourceBinding),
            typeof(ComplianceSourceObservation),
            typeof(ComplianceSourceSyncCursor),
            typeof(ComplianceSourceSyncRun),
            typeof(ComplianceSourceHealth),
            typeof(ComplianceDeviceReconciliationItem),
            typeof(CompliancePrivilegedAssignment),
            typeof(ComplianceServiceAccountProfile),
            typeof(ComplianceSoftwareProduct),
            typeof(ComplianceSoftwareVersion),
            typeof(ComplianceSoftwareInstallation),
            typeof(ComplianceSharePointAccessRelationship)
        ];
    }
}