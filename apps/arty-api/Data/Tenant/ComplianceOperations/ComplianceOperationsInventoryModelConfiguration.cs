using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class ComplianceOperationsInventoryModelConfiguration
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        ConfigureUsers(modelBuilder);
        ConfigureGroups(modelBuilder);
        ConfigureDevices(modelBuilder);
        ConfigureSourceIngestion(modelBuilder);
        ConfigurePrivilegedAccess(modelBuilder);
        ConfigureServiceAccounts(modelBuilder);
        ComplianceOperationsServiceAccountReviewScheduleModelConfiguration.Configure(modelBuilder);
        ConfigureServiceAccountClassificationHistory(modelBuilder);
        ConfigureSoftware(modelBuilder);
        ConfigureSoftwareGovernanceHistory(modelBuilder);
        ConfigureSharePoint(modelBuilder);
    }

    private static void ConfigureUsers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceUser>(
            entity =>
            {
                entity.ToTable(
                    "compliance_users",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_users_version",
                            "\"Version\" > 0");

                        table.HasCheckConstraint(
                            "CK_compliance_users_classification",
                            "\"ClassificationKey\" IN ('CUI','SPA','CRMA','OOS','Unclassified')");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.DisplayName)
                    .HasMaxLength(300)
                    .IsRequired();

                entity.Property(x => x.UserPrincipalName)
                    .HasMaxLength(500);

                entity.Property(x => x.Email)
                    .HasMaxLength(500);

                entity.Property(x => x.UserType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ClassificationKey)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.Department)
                    .HasMaxLength(250);

                entity.Property(x => x.AggregateFingerprint)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.UserPrincipalName
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.Status
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.ClassificationKey
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.LastObservedAtUtc
                        });
            });

        modelBuilder.Entity<ComplianceUserLicense>(
            entity =>
            {
                entity.ToTable(
                    "compliance_user_licenses");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.SourceKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceAuthorityKey)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.SourceLicenseId)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.SkuId)
                    .HasMaxLength(200);

                entity.Property(x => x.SkuPartNumber)
                    .HasMaxLength(200);

                entity.Property(x => x.DisplayName)
                    .HasMaxLength(300);

                entity.Property(x => x.State)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.ComplianceUserId,
                                x.SourceKey,
                                x.SourceAuthorityKey,
                                x.SourceLicenseId
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_user_license_source");

                entity.HasOne<ComplianceUser>()
                    .WithMany()
                    .HasForeignKey(x => x.ComplianceUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ComplianceUserClassificationHistory>(
            entity =>
            {
                entity.ToTable(
                    "compliance_user_classification_history");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.PreviousClassificationKey)
                    .HasMaxLength(20);

                entity.Property(x => x.ClassificationKey)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.Reason)
                    .HasMaxLength(2000);

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.ComplianceUserId,
                            x.OccurredAtUtc
                        });

                entity.HasOne<ComplianceUser>()
                    .WithMany()
                    .HasForeignKey(x => x.ComplianceUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }

    private static void ConfigureGroups(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceGroup>(
            entity =>
            {
                entity.ToTable(
                    "compliance_groups",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_groups_version",
                            "\"Version\" > 0");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.DisplayName)
                    .HasMaxLength(300)
                    .IsRequired();

                entity.Property(x => x.GroupType)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.MembershipType)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.Email)
                    .HasMaxLength(500);

                entity.Property(x => x.AggregateFingerprint)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.DisplayName
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.IsRoleAssignable
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.LastObservedAtUtc
                        });
            });

        modelBuilder.Entity<ComplianceGroupMembership>(
            entity =>
            {
                entity.ToTable(
                    "compliance_group_memberships");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.MemberKind)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.MembershipType)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.SourceKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceAuthorityKey)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.SourceRelationshipId)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.SourceKey,
                                x.SourceAuthorityKey,
                                x.SourceRelationshipId
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_group_membership_source");

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.ComplianceGroupId,
                            x.MemberKind,
                            x.MemberCanonicalId
                        });

                entity.HasOne<ComplianceGroup>()
                    .WithMany()
                    .HasForeignKey(x => x.ComplianceGroupId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ComplianceGroupOwner>(
            entity =>
            {
                entity.ToTable(
                    "compliance_group_owners");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.SourceKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceAuthorityKey)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.SourceRelationshipId)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.SourceKey,
                                x.SourceAuthorityKey,
                                x.SourceRelationshipId
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_group_owner_source");

                entity.HasOne<ComplianceGroup>()
                    .WithMany()
                    .HasForeignKey(x => x.ComplianceGroupId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ComplianceUser>()
                    .WithMany()
                    .HasForeignKey(x => x.ComplianceUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }

    private static void ConfigureDevices(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceDevice>(
            entity =>
            {
                entity.ToTable(
                    "compliance_devices",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_devices_version",
                            "\"Version\" > 0");

                        table.HasCheckConstraint(
                            "CK_compliance_devices_classification",
                            "\"ClassificationKey\" IN ('CUI','SPA','CRMA','SA','OT','GFE','OOS','Unclassified')");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.DisplayName)
                    .HasMaxLength(300)
                    .IsRequired();

                entity.Property(x => x.HostName)
                    .HasMaxLength(300);

                entity.Property(x => x.OperatingSystem)
                    .HasMaxLength(200);

                entity.Property(x => x.OperatingSystemVersion)
                    .HasMaxLength(200);

                entity.Property(x => x.Manufacturer)
                    .HasMaxLength(250);

                entity.Property(x => x.Model)
                    .HasMaxLength(250);

                entity.Property(x => x.SerialNumber)
                    .HasMaxLength(500);

                entity.Property(x => x.HardwareUuid)
                    .HasMaxLength(200);

                entity.Property(x => x.FirmwareVersion)
                    .HasMaxLength(300);

                entity.Property(x => x.ComplianceState)
                    .HasMaxLength(100);

                entity.Property(x => x.EncryptionState)
                    .HasMaxLength(100);

                entity.Property(x => x.ClassificationKey)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.AggregateFingerprint)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.HostName
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.SerialNumber
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.HardwareUuid
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.ClassificationKey
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.LastObservedAtUtc
                        });
            });

        modelBuilder.Entity<ComplianceDeviceIdentifier>(
            entity =>
            {
                entity.ToTable(
                    "compliance_device_identifiers",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_device_identifier_strength",
                            "\"StrengthRank\" >= 0 AND \"StrengthRank\" <= 100");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.IdentifierKind)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.NormalizedValue)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.Property(x => x.SourceKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceAuthorityKey)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.SourceObjectId)
                    .HasMaxLength(1000)
                    .IsRequired();

                /*
                 * Deliberately non-unique. A duplicate serial/UUID is
                 * evidence for reconciliation, not permission to merge.
                 */
                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.IdentifierKind,
                                x.NormalizedValue
                            })
                    .HasDatabaseName(
                        "IX_compliance_device_identifier_lookup");

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.ComplianceDeviceId,
                                x.IdentifierKind,
                                x.NormalizedValue,
                                x.SourceKey
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_device_identifier_per_device");

                entity.HasOne<ComplianceDevice>()
                    .WithMany()
                    .HasForeignKey(x => x.ComplianceDeviceId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ComplianceDeviceClassificationHistory>(
            entity =>
            {
                entity.ToTable(
                    "compliance_device_classification_history");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.PreviousClassificationKey)
                    .HasMaxLength(20);

                entity.Property(x => x.ClassificationKey)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.Reason)
                    .HasMaxLength(2000);

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.ComplianceDeviceId,
                            x.OccurredAtUtc
                        });

                entity.HasOne<ComplianceDevice>()
                    .WithMany()
                    .HasForeignKey(x => x.ComplianceDeviceId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ComplianceDeviceReconciliationItem>(
            entity =>
            {
                entity.ToTable(
                    "compliance_device_reconciliation_items",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_device_reconciliation_confidence",
                            "\"MatchConfidence\" IS NULL OR (\"MatchConfidence\" >= 0 AND \"MatchConfidence\" <= 100)");

                        table.HasCheckConstraint(
                            "CK_compliance_device_reconciliation_status",
                            "\"Status\" IN ('Open','Resolved')");

                        table.HasCheckConstraint(
                            "CK_compliance_device_reconciliation_disposition",
                            "\"Disposition\" IS NULL OR \"Disposition\" IN ('ConfirmedSameDevice','ConfirmedSeparateDevices','ExcludedDuplicate','NeedsMoreInformation')");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ReconciliationKey)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.Disposition)
                    .HasMaxLength(50);

                entity.Property(x => x.EvidenceJson)
                    .HasColumnType("jsonb")
                    .HasDefaultValue("{}")
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.ReconciliationKey
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_device_reconciliation_key");

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.Status,
                            x.CreatedAtUtc
                        });

                entity.HasOne<ComplianceDevice>()
                    .WithMany()
                    .HasForeignKey(x => x.PrimaryDeviceId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ComplianceDevice>()
                    .WithMany()
                    .HasForeignKey(x => x.CandidateDeviceId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ComplianceSourceObservation>()
                    .WithMany()
                    .HasForeignKey(x => x.TriggerObservationId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }

    private static void ConfigureSourceIngestion(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceSourceBinding>(
            entity =>
            {
                entity.ToTable(
                    "compliance_source_bindings",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_source_binding_version",
                            "\"Version\" > 0");

                        table.HasCheckConstraint(
                            "CK_compliance_source_binding_confidence",
                            "\"MatchConfidence\" IS NULL OR (\"MatchConfidence\" >= 0 AND \"MatchConfidence\" <= 100)");

                        table.HasCheckConstraint(
                            "CK_compliance_source_binding_state",
                            "\"BindingState\" IN ('Unbound','Bound','PotentialDuplicate','Excluded')");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.SourceKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceAuthorityKey)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.ObjectKind)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceObjectId)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.Property(x => x.BindingState)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.MatchMethod)
                    .HasMaxLength(80);

                entity.Property(x => x.LastContentFingerprint)
                    .HasMaxLength(64);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.SourceKey,
                                x.SourceAuthorityKey,
                                x.ObjectKind,
                                x.SourceObjectId
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_source_binding_identity");

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.CanonicalObjectId
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.BindingState
                        });
            });

        modelBuilder.Entity<ComplianceSourceSyncRun>(
            entity =>
            {
                entity.ToTable(
                    "compliance_source_sync_runs",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_source_sync_run_mode",
                            "\"Mode\" IN ('Event','Delta','Full','Manual')");

                        table.HasCheckConstraint(
                            "CK_compliance_source_sync_run_status",
                            "\"Status\" IN ('Pending','Running','Succeeded','Failed','Cancelled')");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.SourceKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceAuthorityKey)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.ScopeKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Mode)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.IdempotencyKey)
                    .HasMaxLength(200)
                    .IsRequired();
                    entity.Property(
                            x =>
                                x.CapabilityLimitationCode)
                        .HasMaxLength(250);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.FailureCode)
                    .HasMaxLength(250);

                entity.Property(x => x.FailureSummary)
                    .HasMaxLength(2000);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.SourceKey,
                                x.SourceAuthorityKey,
                                x.IdempotencyKey
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_source_sync_run_idempotency");

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.SourceKey,
                            x.Status,
                            x.StartedAtUtc
                        });
            });

        modelBuilder.Entity<ComplianceSourceObservation>(
            entity =>
            {
                entity.ToTable(
                    "compliance_source_observations");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.SourceKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceAuthorityKey)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.ObjectKind)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceObjectId)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.Property(x => x.IdempotencyKey)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.SourceEventId)
                    .HasMaxLength(500);

                entity.Property(x => x.SourceVersion)
                    .HasMaxLength(500);

                entity.Property(x => x.ContentFingerprint)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(x => x.NormalizedPayloadJson)
                    .HasColumnType("jsonb")
                    .HasDefaultValue("{}")
                    .IsRequired();

                entity.Property(x => x.TechnicalMetadataJson)
                    .HasColumnType("jsonb")
                    .HasDefaultValue("{}")
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.SourceKey,
                                x.SourceAuthorityKey,
                                x.ObjectKind,
                                x.IdempotencyKey
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_source_observation_idempotency");

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.SourceKey,
                            x.SourceAuthorityKey,
                            x.ObjectKind,
                            x.SourceObjectId,
                            x.ObservedAtUtc
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.SourceEventId
                        });

                entity.HasOne<ComplianceSourceBinding>()
                    .WithMany()
                    .HasForeignKey(x => x.SourceBindingId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ComplianceSourceSyncRun>()
                    .WithMany()
                    .HasForeignKey(x => x.SyncRunId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ComplianceSourceSyncCursor>(
            entity =>
            {
                entity.ToTable(
                    "compliance_source_sync_cursors");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.SourceKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceAuthorityKey)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.ScopeKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.CursorKind)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.CursorValue)
                    .HasColumnType("text")
                    .IsRequired();

                entity.Property(x => x.CursorFingerprint)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.SourceKey,
                                x.SourceAuthorityKey,
                                x.ScopeKey
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_source_sync_cursor_scope");
            });

        modelBuilder.Entity<ComplianceSourceHealth>(
            entity =>
            {
                entity.ToTable(
                    "compliance_source_health",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_source_health_status",
                            "\"Status\" IN ('Healthy','Stale','Failed','Syncing','NotConfigured')");

                        table.HasCheckConstraint(
                            "CK_compliance_source_health_stale_hours",
                            "\"EffectiveStaleAfterHours\" IS NULL OR \"EffectiveStaleAfterHours\" > 0");

                        table.HasCheckConstraint(
                            "CK_compliance_source_health_failures",
                            "\"ConsecutiveFailures\" >= 0");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.SourceKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceAuthorityKey)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.LastFailureCode)
                    .HasMaxLength(250);

                entity.Property(x => x.LastFailureSummary)
                    .HasMaxLength(2000);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.SourceKey,
                                x.SourceAuthorityKey
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_source_health_authority");

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.Status
                        });
            });
    }

    private static void ConfigurePrivilegedAccess(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CompliancePrivilegedAssignment>(
            entity =>
            {
                entity.ToTable(
                    "compliance_privileged_assignments",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_privileged_assignment_version",
                            "\"Version\" > 0");

                        table.HasCheckConstraint(
                            "CK_compliance_privileged_assignment_state",
                            "\"AssignmentState\" IN ('Active','Eligible')");

                        table.HasCheckConstraint(
                            "CK_compliance_privileged_assignment_path",
                            "\"AssignmentPath\" IN ('Direct','GroupBased')");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.SourceKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceAuthorityKey)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.SourceAssignmentId)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.Property(x => x.RoleStableKey)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.RoleDisplayName)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.AssignmentState)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.AssignmentPath)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ScopeType)
                    .HasMaxLength(100);

                entity.Property(x => x.ScopeObjectId)
                    .HasMaxLength(1000);

                entity.Property(x => x.ScopeDisplayName)
                    .HasMaxLength(500);

                entity.Property(x => x.ContentFingerprint)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.SourceKey,
                                x.SourceAuthorityKey,
                                x.SourceAssignmentId
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_privileged_assignment_source");

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.ComplianceUserId,
                            x.AssignmentState
                        });

                entity.HasOne<ComplianceUser>()
                    .WithMany()
                    .HasForeignKey(x => x.ComplianceUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ComplianceGroup>()
                    .WithMany()
                    .HasForeignKey(x => x.ComplianceGroupId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }

    private static void ConfigureServiceAccounts(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceServiceAccountProfile>(
            entity =>
            {
                entity.ToTable(
                    "compliance_service_account_profiles",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_service_account_detection_status",
                            "\"DetectionStatus\" IN ('Possible','Likely','Confirmed','NotServiceAccount')");

                        table.HasCheckConstraint(
                            "CK_compliance_service_account_confirmed_subtype",
                            "(\"DetectionStatus\" = 'Confirmed' AND \"Subtype\" IN ('BreakGlass','Automation','Application','Integration','SharedTechnical','Other','LegacyUnspecified')) OR (\"DetectionStatus\" <> 'Confirmed' AND \"Subtype\" IS NULL)");});

                entity.HasKey(x => x.Id);

                entity.Property(x => x.DetectionStatus)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.CandidateSignalsJson)
                    .HasColumnType("jsonb")
                    .HasDefaultValue("[]")
                    .IsRequired();

                entity.Property(x => x.IsActive)
                    .HasDefaultValue(true)
                    .IsRequired();

                entity.Property(x => x.Subtype)
                    .HasMaxLength(100);

                entity.Property(x => x.Purpose)
                    .HasMaxLength(2000);

                entity.Property(x => x.AssociatedApplicationService)
                    .HasMaxLength(500);

                entity.Property(x => x.ExpectedPrivilegeLevel)
                    .HasMaxLength(200);

                entity.Property(x => x.ExpectedSystemsJson)
                    .HasColumnType("jsonb")
                    .HasDefaultValue("[]")
                    .IsRequired();

                entity.Property(x => x.ReviewCadence)
                    .HasMaxLength(500);

                entity.Property(x => x.Notes)
                    .HasMaxLength(4000);

                entity.Property(x => x.ExceptionJustification)
                    .HasMaxLength(4000);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.ComplianceUserId)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_service_account_user");

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.IsActive,
                            x.DetectionStatus
                        });

                /*
                 * Service Account remains the canonical User.
                 * This row is governance metadata only.
                 */
                entity.HasOne<ComplianceUser>()
                    .WithOne()
                    .HasForeignKey<ComplianceServiceAccountProfile>(
                        x => x.ComplianceUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                /*
                 * Owner references are canonical Users in the same
                 * dedicated tenant database. The service layer also
                 * enforces TargetOrganizationId equality.
                 */
                entity.HasOne<ComplianceUser>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.BusinessOwnerUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ComplianceUser>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.TechnicalOwnerUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.BusinessOwnerUserId
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.TechnicalOwnerUserId
                        });
            });

        modelBuilder.Entity<
            ComplianceServiceAccountGovernanceHistory>(
                entity =>
                {
                    entity.ToTable(
                        "compliance_service_account_governance_history");

                    entity.HasKey(
                        x => x.Id);

                    entity.Property(
                            x => x.BeforeSnapshotJson)
                        .HasColumnType("jsonb")
                        .IsRequired();

                    entity.Property(
                            x => x.AfterSnapshotJson)
                        .HasColumnType("jsonb")
                        .IsRequired();

                    entity.Property(
                            x => x.AccessPath)
                        .HasMaxLength(50)
                        .IsRequired();

                    entity.Property(
                            x => x.Designation)
                        .HasMaxLength(50);

                    entity.Property(
                            x => x.Reason)
                        .HasMaxLength(2000);

                    entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.ComplianceServiceAccountProfileId,
                                x.OccurredAtUtc
                            });

                    entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.ComplianceUserId,
                                x.OccurredAtUtc
                            });

                    entity.HasOne<
                            ComplianceServiceAccountProfile>()
                        .WithMany()
                        .HasForeignKey(
                            x =>
                                x.ComplianceServiceAccountProfileId)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.HasOne<ComplianceUser>()
                        .WithMany()
                        .HasForeignKey(
                            x => x.ComplianceUserId)
                        .OnDelete(DeleteBehavior.Restrict);
                });
    }

    private static void ConfigureServiceAccountClassificationHistory(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            ComplianceServiceAccountClassificationHistory>(
                entity =>
                {
                    entity.ToTable(
                        "compliance_service_account_classification_history",
                        table =>
                        {
                            table.HasCheckConstraint(
                                "CK_compliance_service_account_history_status",
                                "\"DetectionStatus\" IN ('Confirmed','NotServiceAccount')");

                            table.HasCheckConstraint(
                                "CK_compliance_service_account_history_previous_status",
                                "\"PreviousDetectionStatus\" IS NULL OR \"PreviousDetectionStatus\" IN ('Possible','Likely','Confirmed','NotServiceAccount')");

                            table.HasCheckConstraint(
                                "CK_compliance_service_account_history_subtype",
                                "(\"DetectionStatus\" = 'Confirmed' AND \"Subtype\" IN ('BreakGlass','Automation','Application','Integration','SharedTechnical','Other','LegacyUnspecified')) OR (\"DetectionStatus\" = 'NotServiceAccount' AND \"Subtype\" IS NULL)");
                        });

                    entity.HasKey(
                        x =>
                            x.Id);

                    entity.Property(
                            x =>
                                x.PreviousDetectionStatus)
                        .HasMaxLength(30);

                    entity.Property(
                            x =>
                                x.DetectionStatus)
                        .HasMaxLength(30)
                        .IsRequired();

                    entity.Property(
                            x =>
                                x.PreviousSubtype)
                        .HasMaxLength(100);

                    entity.Property(
                            x =>
                                x.Subtype)
                        .HasMaxLength(100);

                    entity.Property(
                            x =>
                                x.AccessPath)
                        .HasMaxLength(50);

                    entity.Property(
                            x =>
                                x.Designation)
                        .HasMaxLength(50);

                    entity.Property(
                            x =>
                                x.Reason)
                        .HasMaxLength(2000);

                    entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.ComplianceServiceAccountProfileId,
                                x.OccurredAtUtc
                            });

                    entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.ComplianceUserId,
                                x.OccurredAtUtc
                            });

                    entity.HasOne<
                            ComplianceServiceAccountProfile>()
                        .WithMany()
                        .HasForeignKey(
                            x =>
                                x.ComplianceServiceAccountProfileId)
                        .OnDelete(
                            DeleteBehavior.Restrict);

                    entity.HasOne<
                            ComplianceUser>()
                        .WithMany()
                        .HasForeignKey(
                            x =>
                                x.ComplianceUserId)
                        .OnDelete(
                            DeleteBehavior.Restrict);
                });
    }
    private static void ConfigureSoftware(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceSoftwareProduct>(
            entity =>
            {
                entity.ToTable(
                    "compliance_software_products",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_software_product_version",
                            "\"Version\" > 0");

                        table.HasCheckConstraint(
                            "CK_compliance_software_product_status",
                            "\"GovernanceStatus\" IN ('ReviewRequired','Authorized','Unauthorized','Exception')");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.NormalizedKey)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.DisplayName)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.Publisher)
                    .HasMaxLength(500);

                entity.Property(x => x.GovernanceStatus)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.GovernanceReason)
                    .HasMaxLength(4000);

                entity.Property(x => x.AggregateFingerprint)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.NormalizedKey
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_software_product_key");

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.GovernanceStatus
                        });
            });

        modelBuilder.Entity<ComplianceSoftwareVersion>(
            entity =>
            {
                entity.ToTable(
                    "compliance_software_versions",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_software_version_version",
                            "\"Version\" > 0");

                        table.HasCheckConstraint(
                            "CK_compliance_software_version_status",
                            "\"GovernanceStatus\" IN ('ReviewRequired','Authorized','Unauthorized','Exception')");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.NormalizedVersion)
                    .HasMaxLength(300)
                    .IsRequired();

                entity.Property(x => x.DisplayVersion)
                    .HasMaxLength(300)
                    .IsRequired();

                entity.Property(x => x.GovernanceStatus)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.GovernanceReason)
                    .HasMaxLength(4000);

                entity.Property(x => x.AggregateFingerprint)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.ComplianceSoftwareProductId,
                                x.NormalizedVersion
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_software_version_key");

                entity.HasOne<ComplianceSoftwareProduct>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ComplianceSoftwareProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ComplianceSoftwareInstallation>(
            entity =>
            {
                entity.ToTable(
                    "compliance_software_installations");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.SourceKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceAuthorityKey)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.SourceInstallationKey)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.Property(x => x.ContentFingerprint)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.SourceKey,
                                x.SourceAuthorityKey,
                                x.SourceInstallationKey
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_software_installation_source");

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.ComplianceDeviceId,
                            x.ComplianceSoftwareProductId,
                            x.IsCurrent
                        });

                entity.HasOne<ComplianceDevice>()
                    .WithMany()
                    .HasForeignKey(x => x.ComplianceDeviceId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ComplianceSoftwareProduct>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ComplianceSoftwareProductId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ComplianceSoftwareVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ComplianceSoftwareVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }

    private static void ConfigureSoftwareGovernanceHistory(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceSoftwareGovernanceHistory>(
            entity =>
            {
                entity.ToTable(
                    "compliance_software_governance_history",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_software_governance_history_level",
                            "\"GovernanceLevel\" IN ('Product','Version')");

                        table.HasCheckConstraint(
                            "CK_compliance_software_governance_history_previous_status",
                            "\"PreviousGovernanceStatus\" IN ('ReviewRequired','Authorized','Unauthorized','Exception')");

                        table.HasCheckConstraint(
                            "CK_compliance_software_governance_history_status",
                            "\"GovernanceStatus\" IN ('ReviewRequired','Authorized','Unauthorized','Exception')");

                        table.HasCheckConstraint(
                            "CK_compliance_software_governance_history_scope",
                            "(\"GovernanceLevel\" = 'Product' AND \"ComplianceSoftwareVersionId\" IS NULL) OR (\"GovernanceLevel\" = 'Version' AND \"ComplianceSoftwareVersionId\" IS NOT NULL)");
                    });

                entity.HasKey(
                    value =>
                        value.Id);

                entity.Property(
                        value =>
                            value.GovernanceLevel)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.PreviousGovernanceStatus)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.GovernanceStatus)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.PreviousGovernanceReason)
                    .HasMaxLength(4000);

                entity.Property(
                        value =>
                            value.GovernanceReason)
                    .HasMaxLength(4000);

                entity.Property(
                        value =>
                            value.AccessPath)
                    .HasMaxLength(50);

                entity.Property(
                        value =>
                            value.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(
                    value =>
                        new
                        {
                            value.TargetOrganizationId,
                            value.ComplianceSoftwareProductId,
                            value.OccurredAtUtc
                        });

                entity.HasIndex(
                    value =>
                        new
                        {
                            value.TargetOrganizationId,
                            value.ComplianceSoftwareVersionId,
                            value.OccurredAtUtc
                        });

                entity.HasOne<ComplianceSoftwareProduct>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.ComplianceSoftwareProductId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ComplianceSoftwareVersion>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.ComplianceSoftwareVersionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }

    private static void ConfigureSharePoint(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceSharePointAccessRelationship>(
            entity =>
            {
                entity.ToTable(
                    "compliance_sharepoint_access_relationships",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_sharepoint_principal_kind",
                            "\"PrincipalKind\" IN ('User','Group')");

                        table.HasCheckConstraint(
                            "CK_compliance_sharepoint_resource_kind",
                            "\"ResourceKind\" IN ('Site','Library')");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.PrincipalKind)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.SourceKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceAuthorityKey)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.SourceRelationshipId)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.Property(x => x.ResourceKind)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.SourceResourceId)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.Property(x => x.ResourceDisplayName)
                    .HasMaxLength(500);

                entity.Property(x => x.PermissionSummaryJson)
                    .HasColumnType("jsonb")
                    .HasDefaultValue("{}")
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.SourceKey,
                                x.SourceAuthorityKey,
                                x.SourceRelationshipId
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_sharepoint_access_source");

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.PrincipalKind,
                            x.PrincipalCanonicalId,
                            x.IsCurrent
                        });
            });
    }
}