using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240DComplianceOperationsInventoryFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "compliance_devices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    HostName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    OperatingSystem = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    OperatingSystemVersion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Manufacturer = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    Model = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    SerialNumber = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    HardwareUuid = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    FirmwareVersion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    ComplianceState = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    EncryptionState = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ClassificationKey = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    FirstObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AggregateFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_devices", x => x.Id);
                    table.CheckConstraint("CK_compliance_devices_classification", "\"ClassificationKey\" IN ('CUI','SPA','CRMA','SA','OT','GFE','OOS','Unclassified')");
                    table.CheckConstraint("CK_compliance_devices_version", "\"Version\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "compliance_groups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    GroupType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    MembershipType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Email = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsRoleAssignable = table.Column<bool>(type: "boolean", nullable: false),
                    IsSecurityEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    FirstObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AggregateFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_groups", x => x.Id);
                    table.CheckConstraint("CK_compliance_groups_version", "\"Version\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "compliance_sharepoint_access_relationships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PrincipalKind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    PrincipalCanonicalId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceAuthorityKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SourceRelationshipId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    ResourceKind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    SourceResourceId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    ResourceDisplayName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    PermissionSummaryJson = table.Column<string>(type: "jsonb", nullable: false, defaultValue: "{}"),
                    FirstObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsCurrent = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_sharepoint_access_relationships", x => x.Id);
                    table.CheckConstraint("CK_compliance_sharepoint_principal_kind", "\"PrincipalKind\" IN ('User','Group')");
                    table.CheckConstraint("CK_compliance_sharepoint_resource_kind", "\"ResourceKind\" IN ('Site','Library')");
                });

            migrationBuilder.CreateTable(
                name: "compliance_software_products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    NormalizedKey = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Publisher = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    GovernanceStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    GovernanceReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    FirstObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    AggregateFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_software_products", x => x.Id);
                    table.CheckConstraint("CK_compliance_software_product_status", "\"GovernanceStatus\" IN ('ReviewRequired','Authorized','Unauthorized','Exception')");
                    table.CheckConstraint("CK_compliance_software_product_version", "\"Version\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "compliance_source_bindings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceAuthorityKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ObjectKind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceObjectId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CanonicalObjectId = table.Column<Guid>(type: "uuid", nullable: true),
                    BindingState = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MatchMethod = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    MatchConfidence = table.Column<int>(type: "integer", nullable: true),
                    LatestSourceModifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LatestObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastContentFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_source_bindings", x => x.Id);
                    table.CheckConstraint("CK_compliance_source_binding_confidence", "\"MatchConfidence\" IS NULL OR (\"MatchConfidence\" >= 0 AND \"MatchConfidence\" <= 100)");
                    table.CheckConstraint("CK_compliance_source_binding_state", "\"BindingState\" IN ('Unbound','Bound','PotentialDuplicate','Excluded')");
                    table.CheckConstraint("CK_compliance_source_binding_version", "\"Version\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "compliance_source_health",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceAuthorityKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActiveSyncRunId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastSuccessfulSyncAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastEventReceivedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastAttemptAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastFailureAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastReconciliationAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NextReconciliationAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EffectiveStaleAfterHours = table.Column<int>(type: "integer", nullable: true),
                    ConsecutiveFailures = table.Column<int>(type: "integer", nullable: false),
                    LastFailureCode = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    LastFailureSummary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_source_health", x => x.Id);
                    table.CheckConstraint("CK_compliance_source_health_failures", "\"ConsecutiveFailures\" >= 0");
                    table.CheckConstraint("CK_compliance_source_health_stale_hours", "\"EffectiveStaleAfterHours\" IS NULL OR \"EffectiveStaleAfterHours\" > 0");
                    table.CheckConstraint("CK_compliance_source_health_status", "\"Status\" IN ('Healthy','Stale','Failed','Syncing','NotConfigured')");
                });

            migrationBuilder.CreateTable(
                name: "compliance_source_sync_cursors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceAuthorityKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ScopeKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CursorKind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CursorValue = table.Column<string>(type: "text", nullable: false),
                    CursorFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_source_sync_cursors", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "compliance_source_sync_runs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceAuthorityKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ScopeKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Mode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ObservationsReceived = table.Column<int>(type: "integer", nullable: false),
                    ObservationsAccepted = table.Column<int>(type: "integer", nullable: false),
                    DuplicateObservations = table.Column<int>(type: "integer", nullable: false),
                    OutOfOrderObservations = table.Column<int>(type: "integer", nullable: false),
                    CanonicalObjectsCreated = table.Column<int>(type: "integer", nullable: false),
                    CanonicalObjectsUpdated = table.Column<int>(type: "integer", nullable: false),
                    AmbiguousMatches = table.Column<int>(type: "integer", nullable: false),
                    FailureCode = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    FailureSummary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_source_sync_runs", x => x.Id);
                    table.CheckConstraint("CK_compliance_source_sync_run_mode", "\"Mode\" IN ('Event','Delta','Full','Manual')");
                    table.CheckConstraint("CK_compliance_source_sync_run_status", "\"Status\" IN ('Pending','Running','Succeeded','Failed','Cancelled')");
                });

            migrationBuilder.CreateTable(
                name: "compliance_users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    UserPrincipalName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Email = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    UserType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ClassificationKey = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Department = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    LastSignInAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastNonInteractiveSignInAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SourceCreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FirstObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    AggregateFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_users", x => x.Id);
                    table.CheckConstraint("CK_compliance_users_classification", "\"ClassificationKey\" IN ('CUI','SPA','CRMA','OOS','Unclassified')");
                    table.CheckConstraint("CK_compliance_users_version", "\"Version\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "compliance_device_classification_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceDeviceId = table.Column<Guid>(type: "uuid", nullable: false),
                    PreviousClassificationKey = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ClassificationKey = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ChangeReviewId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_device_classification_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_device_classification_history_compliance_devices~",
                        column: x => x.ComplianceDeviceId,
                        principalTable: "compliance_devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_device_identifiers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceDeviceId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdentifierKind = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    NormalizedValue = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceAuthorityKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SourceObjectId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    StrengthRank = table.Column<int>(type: "integer", nullable: false),
                    FirstObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsCurrent = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_device_identifiers", x => x.Id);
                    table.CheckConstraint("CK_compliance_device_identifier_strength", "\"StrengthRank\" >= 0 AND \"StrengthRank\" <= 100");
                    table.ForeignKey(
                        name: "FK_compliance_device_identifiers_compliance_devices_Compliance~",
                        column: x => x.ComplianceDeviceId,
                        principalTable: "compliance_devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_group_memberships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberKind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MemberCanonicalId = table.Column<Guid>(type: "uuid", nullable: false),
                    MembershipType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceAuthorityKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SourceRelationshipId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    AddedAtSourceUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FirstObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsCurrent = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_group_memberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_group_memberships_compliance_groups_ComplianceGr~",
                        column: x => x.ComplianceGroupId,
                        principalTable: "compliance_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_software_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceSoftwareProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    NormalizedVersion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    DisplayVersion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    GovernanceStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    GovernanceReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    FirstObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    AggregateFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_software_versions", x => x.Id);
                    table.CheckConstraint("CK_compliance_software_version_status", "\"GovernanceStatus\" IN ('ReviewRequired','Authorized','Unauthorized','Exception')");
                    table.CheckConstraint("CK_compliance_software_version_version", "\"Version\" > 0");
                    table.ForeignKey(
                        name: "FK_compliance_software_versions_compliance_software_products_C~",
                        column: x => x.ComplianceSoftwareProductId,
                        principalTable: "compliance_software_products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_source_observations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceAuthorityKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ObjectKind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceObjectId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SourceEventId = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SourceVersion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    SyncRunId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceModifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IngestedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    ContentFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    NormalizedPayloadJson = table.Column<string>(type: "jsonb", nullable: false, defaultValue: "{}"),
                    TechnicalMetadataJson = table.Column<string>(type: "jsonb", nullable: false, defaultValue: "{}")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_source_observations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_source_observations_compliance_source_bindings_S~",
                        column: x => x.SourceBindingId,
                        principalTable: "compliance_source_bindings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_source_observations_compliance_source_sync_runs_~",
                        column: x => x.SyncRunId,
                        principalTable: "compliance_source_sync_runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_group_owners",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceAuthorityKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SourceRelationshipId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    FirstObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsCurrent = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_group_owners", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_group_owners_compliance_groups_ComplianceGroupId",
                        column: x => x.ComplianceGroupId,
                        principalTable: "compliance_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_group_owners_compliance_users_ComplianceUserId",
                        column: x => x.ComplianceUserId,
                        principalTable: "compliance_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_privileged_assignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceGroupId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceAuthorityKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SourceAssignmentId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    RoleStableKey = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    RoleDisplayName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    AssignmentState = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    AssignmentPath = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ScopeType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ScopeObjectId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ScopeDisplayName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsPimAssignment = table.Column<bool>(type: "boolean", nullable: false),
                    AssignmentDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExpirationUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FirstObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsCurrent = table.Column<bool>(type: "boolean", nullable: false),
                    ContentFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_privileged_assignments", x => x.Id);
                    table.CheckConstraint("CK_compliance_privileged_assignment_path", "\"AssignmentPath\" IN ('Direct','GroupBased')");
                    table.CheckConstraint("CK_compliance_privileged_assignment_state", "\"AssignmentState\" IN ('Active','Eligible')");
                    table.CheckConstraint("CK_compliance_privileged_assignment_version", "\"Version\" > 0");
                    table.ForeignKey(
                        name: "FK_compliance_privileged_assignments_compliance_groups_Complia~",
                        column: x => x.ComplianceGroupId,
                        principalTable: "compliance_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_privileged_assignments_compliance_users_Complian~",
                        column: x => x.ComplianceUserId,
                        principalTable: "compliance_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_service_account_profiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DetectionStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CandidateSignalsJson = table.Column<string>(type: "jsonb", nullable: false, defaultValue: "[]"),
                    Subtype = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Purpose = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    BusinessOwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    TechnicalOwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssociatedApplicationService = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    InteractiveSignInAllowed = table.Column<bool>(type: "boolean", nullable: true),
                    ExpectedPrivilegeLevel = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ExpectedSystemsJson = table.Column<string>(type: "jsonb", nullable: false, defaultValue: "[]"),
                    ExpirationOrReviewDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReviewCadence = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ExceptionJustification = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ConfirmedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConfirmedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExcludedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExcludedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastReviewedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NextReviewAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_service_account_profiles", x => x.Id);
                    table.CheckConstraint("CK_compliance_service_account_detection_status", "\"DetectionStatus\" IN ('Candidate','Confirmed','Excluded')");
                    table.ForeignKey(
                        name: "FK_compliance_service_account_profiles_compliance_users_Compli~",
                        column: x => x.ComplianceUserId,
                        principalTable: "compliance_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_user_classification_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PreviousClassificationKey = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ClassificationKey = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ChangeReviewId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_user_classification_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_user_classification_history_compliance_users_Com~",
                        column: x => x.ComplianceUserId,
                        principalTable: "compliance_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_user_licenses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceAuthorityKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SourceLicenseId = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    SkuId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    SkuPartNumber = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DisplayName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    State = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    FirstObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsCurrent = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_user_licenses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_user_licenses_compliance_users_ComplianceUserId",
                        column: x => x.ComplianceUserId,
                        principalTable: "compliance_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_software_installations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceDeviceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceSoftwareProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceSoftwareVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceAuthorityKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SourceInstallationKey = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    FirstObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsCurrent = table.Column<bool>(type: "boolean", nullable: false),
                    ContentFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_software_installations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_software_installations_compliance_devices_Compli~",
                        column: x => x.ComplianceDeviceId,
                        principalTable: "compliance_devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_software_installations_compliance_software_produ~",
                        column: x => x.ComplianceSoftwareProductId,
                        principalTable: "compliance_software_products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_software_installations_compliance_software_versi~",
                        column: x => x.ComplianceSoftwareVersionId,
                        principalTable: "compliance_software_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_device_reconciliation_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReconciliationKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PrimaryDeviceId = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidateDeviceId = table.Column<Guid>(type: "uuid", nullable: true),
                    TriggerObservationId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Disposition = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    MatchConfidence = table.Column<int>(type: "integer", nullable: true),
                    EvidenceJson = table.Column<string>(type: "jsonb", nullable: false, defaultValue: "{}"),
                    ResolvedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResolvedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_device_reconciliation_items", x => x.Id);
                    table.CheckConstraint("CK_compliance_device_reconciliation_confidence", "\"MatchConfidence\" IS NULL OR (\"MatchConfidence\" >= 0 AND \"MatchConfidence\" <= 100)");
                    table.CheckConstraint("CK_compliance_device_reconciliation_disposition", "\"Disposition\" IS NULL OR \"Disposition\" IN ('ConfirmedSameDevice','ConfirmedSeparateDevices','ExcludedDuplicate','NeedsMoreInformation')");
                    table.CheckConstraint("CK_compliance_device_reconciliation_status", "\"Status\" IN ('Open','Resolved')");
                    table.ForeignKey(
                        name: "FK_compliance_device_reconciliation_items_compliance_devices_C~",
                        column: x => x.CandidateDeviceId,
                        principalTable: "compliance_devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_device_reconciliation_items_compliance_devices_P~",
                        column: x => x.PrimaryDeviceId,
                        principalTable: "compliance_devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_device_reconciliation_items_compliance_source_ob~",
                        column: x => x.TriggerObservationId,
                        principalTable: "compliance_source_observations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_device_classification_history_ComplianceDeviceId",
                table: "compliance_device_classification_history",
                column: "ComplianceDeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_device_classification_history_TargetOrganization~",
                table: "compliance_device_classification_history",
                columns: new[] { "TargetOrganizationId", "ComplianceDeviceId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_device_identifier_lookup",
                table: "compliance_device_identifiers",
                columns: new[] { "TargetOrganizationId", "IdentifierKind", "NormalizedValue" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_device_identifiers_ComplianceDeviceId",
                table: "compliance_device_identifiers",
                column: "ComplianceDeviceId");

            migrationBuilder.CreateIndex(
                name: "UX_compliance_device_identifier_per_device",
                table: "compliance_device_identifiers",
                columns: new[] { "TargetOrganizationId", "ComplianceDeviceId", "IdentifierKind", "NormalizedValue", "SourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_device_reconciliation_items_CandidateDeviceId",
                table: "compliance_device_reconciliation_items",
                column: "CandidateDeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_device_reconciliation_items_PrimaryDeviceId",
                table: "compliance_device_reconciliation_items",
                column: "PrimaryDeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_device_reconciliation_items_TargetOrganizationId~",
                table: "compliance_device_reconciliation_items",
                columns: new[] { "TargetOrganizationId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_device_reconciliation_items_TriggerObservationId",
                table: "compliance_device_reconciliation_items",
                column: "TriggerObservationId");

            migrationBuilder.CreateIndex(
                name: "UX_compliance_device_reconciliation_key",
                table: "compliance_device_reconciliation_items",
                columns: new[] { "TargetOrganizationId", "ReconciliationKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_devices_TargetOrganizationId_ClassificationKey",
                table: "compliance_devices",
                columns: new[] { "TargetOrganizationId", "ClassificationKey" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_devices_TargetOrganizationId_HardwareUuid",
                table: "compliance_devices",
                columns: new[] { "TargetOrganizationId", "HardwareUuid" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_devices_TargetOrganizationId_HostName",
                table: "compliance_devices",
                columns: new[] { "TargetOrganizationId", "HostName" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_devices_TargetOrganizationId_LastObservedAtUtc",
                table: "compliance_devices",
                columns: new[] { "TargetOrganizationId", "LastObservedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_devices_TargetOrganizationId_SerialNumber",
                table: "compliance_devices",
                columns: new[] { "TargetOrganizationId", "SerialNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_group_memberships_ComplianceGroupId",
                table: "compliance_group_memberships",
                column: "ComplianceGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_group_memberships_TargetOrganizationId_Complianc~",
                table: "compliance_group_memberships",
                columns: new[] { "TargetOrganizationId", "ComplianceGroupId", "MemberKind", "MemberCanonicalId" });

            migrationBuilder.CreateIndex(
                name: "UX_compliance_group_membership_source",
                table: "compliance_group_memberships",
                columns: new[] { "TargetOrganizationId", "SourceKey", "SourceAuthorityKey", "SourceRelationshipId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_group_owners_ComplianceGroupId",
                table: "compliance_group_owners",
                column: "ComplianceGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_group_owners_ComplianceUserId",
                table: "compliance_group_owners",
                column: "ComplianceUserId");

            migrationBuilder.CreateIndex(
                name: "UX_compliance_group_owner_source",
                table: "compliance_group_owners",
                columns: new[] { "TargetOrganizationId", "SourceKey", "SourceAuthorityKey", "SourceRelationshipId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_groups_TargetOrganizationId_DisplayName",
                table: "compliance_groups",
                columns: new[] { "TargetOrganizationId", "DisplayName" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_groups_TargetOrganizationId_IsRoleAssignable",
                table: "compliance_groups",
                columns: new[] { "TargetOrganizationId", "IsRoleAssignable" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_groups_TargetOrganizationId_LastObservedAtUtc",
                table: "compliance_groups",
                columns: new[] { "TargetOrganizationId", "LastObservedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_privileged_assignments_ComplianceGroupId",
                table: "compliance_privileged_assignments",
                column: "ComplianceGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_privileged_assignments_ComplianceUserId",
                table: "compliance_privileged_assignments",
                column: "ComplianceUserId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_privileged_assignments_TargetOrganizationId_Comp~",
                table: "compliance_privileged_assignments",
                columns: new[] { "TargetOrganizationId", "ComplianceUserId", "AssignmentState" });

            migrationBuilder.CreateIndex(
                name: "UX_compliance_privileged_assignment_source",
                table: "compliance_privileged_assignments",
                columns: new[] { "TargetOrganizationId", "SourceKey", "SourceAuthorityKey", "SourceAssignmentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_profiles_TargetOrganizationId_De~",
                table: "compliance_service_account_profiles",
                columns: new[] { "TargetOrganizationId", "DetectionStatus" });

            migrationBuilder.CreateIndex(
                name: "UX_compliance_service_account_user",
                table: "compliance_service_account_profiles",
                column: "ComplianceUserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_sharepoint_access_relationships_TargetOrganizati~",
                table: "compliance_sharepoint_access_relationships",
                columns: new[] { "TargetOrganizationId", "PrincipalKind", "PrincipalCanonicalId", "IsCurrent" });

            migrationBuilder.CreateIndex(
                name: "UX_compliance_sharepoint_access_source",
                table: "compliance_sharepoint_access_relationships",
                columns: new[] { "TargetOrganizationId", "SourceKey", "SourceAuthorityKey", "SourceRelationshipId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_software_installations_ComplianceDeviceId",
                table: "compliance_software_installations",
                column: "ComplianceDeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_software_installations_ComplianceSoftwareProduct~",
                table: "compliance_software_installations",
                column: "ComplianceSoftwareProductId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_software_installations_ComplianceSoftwareVersion~",
                table: "compliance_software_installations",
                column: "ComplianceSoftwareVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_software_installations_TargetOrganizationId_Comp~",
                table: "compliance_software_installations",
                columns: new[] { "TargetOrganizationId", "ComplianceDeviceId", "ComplianceSoftwareProductId", "IsCurrent" });

            migrationBuilder.CreateIndex(
                name: "UX_compliance_software_installation_source",
                table: "compliance_software_installations",
                columns: new[] { "TargetOrganizationId", "SourceKey", "SourceAuthorityKey", "SourceInstallationKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_software_products_TargetOrganizationId_Governanc~",
                table: "compliance_software_products",
                columns: new[] { "TargetOrganizationId", "GovernanceStatus" });

            migrationBuilder.CreateIndex(
                name: "UX_compliance_software_product_key",
                table: "compliance_software_products",
                columns: new[] { "TargetOrganizationId", "NormalizedKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_compliance_software_version_key",
                table: "compliance_software_versions",
                columns: new[] { "ComplianceSoftwareProductId", "NormalizedVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_source_bindings_TargetOrganizationId_BindingState",
                table: "compliance_source_bindings",
                columns: new[] { "TargetOrganizationId", "BindingState" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_source_bindings_TargetOrganizationId_CanonicalOb~",
                table: "compliance_source_bindings",
                columns: new[] { "TargetOrganizationId", "CanonicalObjectId" });

            migrationBuilder.CreateIndex(
                name: "UX_compliance_source_binding_identity",
                table: "compliance_source_bindings",
                columns: new[] { "TargetOrganizationId", "SourceKey", "SourceAuthorityKey", "ObjectKind", "SourceObjectId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_source_health_TargetOrganizationId_Status",
                table: "compliance_source_health",
                columns: new[] { "TargetOrganizationId", "Status" });

            migrationBuilder.CreateIndex(
                name: "UX_compliance_source_health_authority",
                table: "compliance_source_health",
                columns: new[] { "TargetOrganizationId", "SourceKey", "SourceAuthorityKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_source_observations_SourceBindingId",
                table: "compliance_source_observations",
                column: "SourceBindingId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_source_observations_SyncRunId",
                table: "compliance_source_observations",
                column: "SyncRunId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_source_observations_TargetOrganizationId_SourceE~",
                table: "compliance_source_observations",
                columns: new[] { "TargetOrganizationId", "SourceEventId" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_source_observations_TargetOrganizationId_SourceK~",
                table: "compliance_source_observations",
                columns: new[] { "TargetOrganizationId", "SourceKey", "SourceAuthorityKey", "ObjectKind", "SourceObjectId", "ObservedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_compliance_source_observation_idempotency",
                table: "compliance_source_observations",
                columns: new[] { "TargetOrganizationId", "SourceKey", "SourceAuthorityKey", "ObjectKind", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_compliance_source_sync_cursor_scope",
                table: "compliance_source_sync_cursors",
                columns: new[] { "TargetOrganizationId", "SourceKey", "SourceAuthorityKey", "ScopeKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_source_sync_runs_TargetOrganizationId_SourceKey_~",
                table: "compliance_source_sync_runs",
                columns: new[] { "TargetOrganizationId", "SourceKey", "Status", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_compliance_source_sync_run_idempotency",
                table: "compliance_source_sync_runs",
                columns: new[] { "TargetOrganizationId", "SourceKey", "SourceAuthorityKey", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_user_classification_history_ComplianceUserId",
                table: "compliance_user_classification_history",
                column: "ComplianceUserId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_user_classification_history_TargetOrganizationId~",
                table: "compliance_user_classification_history",
                columns: new[] { "TargetOrganizationId", "ComplianceUserId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_user_licenses_ComplianceUserId",
                table: "compliance_user_licenses",
                column: "ComplianceUserId");

            migrationBuilder.CreateIndex(
                name: "UX_compliance_user_license_source",
                table: "compliance_user_licenses",
                columns: new[] { "TargetOrganizationId", "ComplianceUserId", "SourceKey", "SourceAuthorityKey", "SourceLicenseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_users_TargetOrganizationId_ClassificationKey",
                table: "compliance_users",
                columns: new[] { "TargetOrganizationId", "ClassificationKey" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_users_TargetOrganizationId_LastObservedAtUtc",
                table: "compliance_users",
                columns: new[] { "TargetOrganizationId", "LastObservedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_users_TargetOrganizationId_Status",
                table: "compliance_users",
                columns: new[] { "TargetOrganizationId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_users_TargetOrganizationId_UserPrincipalName",
                table: "compliance_users",
                columns: new[] { "TargetOrganizationId", "UserPrincipalName" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compliance_device_classification_history");

            migrationBuilder.DropTable(
                name: "compliance_device_identifiers");

            migrationBuilder.DropTable(
                name: "compliance_device_reconciliation_items");

            migrationBuilder.DropTable(
                name: "compliance_group_memberships");

            migrationBuilder.DropTable(
                name: "compliance_group_owners");

            migrationBuilder.DropTable(
                name: "compliance_privileged_assignments");

            migrationBuilder.DropTable(
                name: "compliance_service_account_profiles");

            migrationBuilder.DropTable(
                name: "compliance_sharepoint_access_relationships");

            migrationBuilder.DropTable(
                name: "compliance_software_installations");

            migrationBuilder.DropTable(
                name: "compliance_source_health");

            migrationBuilder.DropTable(
                name: "compliance_source_sync_cursors");

            migrationBuilder.DropTable(
                name: "compliance_user_classification_history");

            migrationBuilder.DropTable(
                name: "compliance_user_licenses");

            migrationBuilder.DropTable(
                name: "compliance_source_observations");

            migrationBuilder.DropTable(
                name: "compliance_groups");

            migrationBuilder.DropTable(
                name: "compliance_devices");

            migrationBuilder.DropTable(
                name: "compliance_software_versions");

            migrationBuilder.DropTable(
                name: "compliance_users");

            migrationBuilder.DropTable(
                name: "compliance_source_bindings");

            migrationBuilder.DropTable(
                name: "compliance_source_sync_runs");

            migrationBuilder.DropTable(
                name: "compliance_software_products");
        }
    }
}
