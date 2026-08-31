using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step234D1TArtifactWorkspaceSecureIngestion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "artifacts",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "AccessClassification",
                table: "artifacts",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Standard");

            migrationBuilder.AddColumn<Guid>(
                name: "ArtifactDefinitionId",
                table: "artifacts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ArtifactDefinitionVersionId",
                table: "artifacts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ArtifactType",
                table: "artifacts",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "Evidence");

            migrationBuilder.AddColumn<long>(
                name: "AuthorityEpoch",
                table: "artifacts",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<string>(
                name: "CollectionMethod",
                table: "artifacts",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "Manual");

            migrationBuilder.AddColumn<string>(
                name: "MetadataJson",
                table: "artifacts",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<Guid>(
                name: "OriginOperationId",
                table: "artifacts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerOrganizationId",
                table: "artifacts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OwnershipKind",
                table: "artifacts",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Organization");

            migrationBuilder.AddColumn<string>(
                name: "ProvenanceJson",
                table: "artifacts",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<long>(
                name: "ReplicationSequence",
                table: "artifacts",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceDataInstanceId",
                table: "artifacts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceSystem",
                table: "artifacts",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceType",
                table: "artifacts",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "Legacy");

            migrationBuilder.AddColumn<long>(
                name: "AuthorityEpoch",
                table: "artifact_versions",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<string>(
                name: "ObjectVersion",
                table: "artifact_versions",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProvenanceJson",
                table: "artifact_versions",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<long>(
                name: "ReplicationSequence",
                table: "artifact_versions",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceDataInstanceId",
                table: "artifact_versions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "artifact_upload_sessions",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "OperationId",
                table: "artifact_upload_sessions",
                type: "uuid",
                nullable: true);

            /*
             * Historical upload sessions predate stable caller
             * operation identities. Existing session IDs are
             * already unique and provide deterministic,
             * collision-free historical identities.
             */
            migrationBuilder.Sql(
                "UPDATE \"artifact_upload_sessions\" SET \"OperationId\" = \"Id\" WHERE \"OperationId\" IS NULL;");

            migrationBuilder.AlterColumn<Guid>(
                name: "OperationId",
                table: "artifact_upload_sessions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "artifact_storage_state_transitions",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "artifact_malware_scans",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "artifact_lifecycle_events",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "artifact_evidence_retention_policies",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateTable(
                name: "artifact_evidence_packages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    PackageType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    State = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FinalizedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    FinalizedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_evidence_packages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_packages_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_evidence_requests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestNumber = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionOwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactDefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    RequirementNodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    EvidenceNeeded = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    Description = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: true),
                    FrameworkSnapshot = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RequirementSnapshot = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ExpectedFormat = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CollectionMethod = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecipientOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssignedToUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Priority = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RequestedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Notes = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: true),
                    ResolvedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_evidence_requests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_requests_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_evidence_reviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactOwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewScope = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ReviewState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ReviewedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Notes = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_evidence_reviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_reviews_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_files",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Ordinal = table.Column<int>(type: "integer", nullable: false),
                    FileName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    StorageObjectKey = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    ObjectVersion = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ContentType = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256Hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    StorageState = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_files", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_files_artifact_versions_ArtifactVersionId",
                        column: x => x.ArtifactVersionId,
                        principalTable: "artifact_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_artifact_associations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactOwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactSourceDataInstanceId = table.Column<Guid>(type: "uuid", nullable: true),
                    OwnershipKindSnapshot = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ArtifactNameSnapshot = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    RelationshipType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    LinkReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    LinkedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    LinkedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_artifact_associations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_artifact_associations_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_evidence_package_bindings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactEvidencePackageId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactOwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnershipKindSnapshot = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ArtifactDefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceDataInstanceId = table.Column<Guid>(type: "uuid", nullable: true),
                    AuthorityEpoch = table.Column<long>(type: "bigint", nullable: false),
                    ReplicationSequence = table.Column<long>(type: "bigint", nullable: true),
                    ArtifactNameSnapshot = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ArtifactVersionNumberSnapshot = table.Column<int>(type: "integer", nullable: false),
                    Sha256HashSnapshot = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    StorageObjectKeySnapshot = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    ObjectVersionSnapshot = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    FileNameSnapshot = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ContentTypeSnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FileSizeBytesSnapshot = table.Column<long>(type: "bigint", nullable: false),
                    FilesSnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    CollectionMethodSnapshot = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    SourceTypeSnapshot = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    RelationshipSnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    ReviewSnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_evidence_package_bindings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_package_bindings_artifact_evidence_packag~",
                        column: x => x.ArtifactEvidencePackageId,
                        principalTable: "artifact_evidence_packages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_collections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    EvidenceRequestId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactDefinitionOwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactDefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    OutputArtifactId = table.Column<Guid>(type: "uuid", nullable: true),
                    OutputArtifactOwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CollectionMethod = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    SourceType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    SourceSystem = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    ScheduleExpression = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ArtimationJobId = table.Column<Guid>(type: "uuid", nullable: true),
                    IntegrationConnectionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastRunAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NextRunAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    FailureMessage = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_collections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_collections_artifact_evidence_requests_EvidenceReq~",
                        column: x => x.EvidenceRequestId,
                        principalTable: "artifact_evidence_requests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_collections_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_evidence_request_associations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EvidenceRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArtifactOwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactSourceDataInstanceId = table.Column<Guid>(type: "uuid", nullable: true),
                    OwnershipKindSnapshot = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    LinkedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    LinkedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_evidence_request_associations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_request_associations_artifact_evidence_re~",
                        column: x => x.EvidenceRequestId,
                        principalTable: "artifact_evidence_requests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artifact_evidence_request_objectives",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EvidenceRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveCodeSnapshot = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artifact_evidence_request_objectives", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_request_objectives_artifact_evidence_requ~",
                        column: x => x.EvidenceRequestId,
                        principalTable: "artifact_evidence_requests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artifact_evidence_request_objectives_assessment_framework_n~",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_objective_artifact_associations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentArtifactAssociationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentRequirementNodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    ObjectiveCodeSnapshot = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    RequirementCodeSnapshot = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_objective_artifact_associations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_objective_artifact_associations_assessment_artif~",
                        column: x => x.AssessmentArtifactAssociationId,
                        principalTable: "assessment_artifact_associations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_objective_artifact_associations_assessment_frame~",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_objective_artifact_associations_assessments_Asse~",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artifacts_AccessClassification",
                table: "artifacts",
                column: "AccessClassification");

            migrationBuilder.CreateIndex(
                name: "IX_artifacts_ArtifactDefinitionId",
                table: "artifacts",
                column: "ArtifactDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifacts_ArtifactDefinitionVersionId",
                table: "artifacts",
                column: "ArtifactDefinitionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifacts_OriginOperationId",
                table: "artifacts",
                column: "OriginOperationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifacts_OwnerOrganizationId",
                table: "artifacts",
                column: "OwnerOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_artifacts_OwnerOrganizationId_OriginOperationId",
                table: "artifacts",
                columns: new[] { "OwnerOrganizationId", "OriginOperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifacts_OwnershipKind",
                table: "artifacts",
                column: "OwnershipKind");

            migrationBuilder.CreateIndex(
                name: "IX_artifacts_SourceDataInstanceId",
                table: "artifacts",
                column: "SourceDataInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_versions_SourceDataInstanceId",
                table: "artifact_versions",
                column: "SourceDataInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_versions_SourceDataInstanceId_AuthorityEpoch_Repli~",
                table: "artifact_versions",
                columns: new[] { "SourceDataInstanceId", "AuthorityEpoch", "ReplicationSequence" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_upload_sessions_OrganizationId_ArtifactId_Operatio~",
                table: "artifact_upload_sessions",
                columns: new[] { "OrganizationId", "ArtifactId", "OperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_collections_ArtifactDefinitionId",
                table: "artifact_collections",
                column: "ArtifactDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_collections_AssessmentId",
                table: "artifact_collections",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_collections_EvidenceRequestId",
                table: "artifact_collections",
                column: "EvidenceRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_collections_OperationId",
                table: "artifact_collections",
                column: "OperationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_collections_OutputArtifactId",
                table: "artifact_collections",
                column: "OutputArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_collections_Status_NextRunAtUtc",
                table: "artifact_collections",
                columns: new[] { "Status", "NextRunAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_collections_TargetOrganizationId",
                table: "artifact_collections",
                column: "TargetOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_package_bindings_ArtifactEvidencePackageI~",
                table: "artifact_evidence_package_bindings",
                columns: new[] { "ArtifactEvidencePackageId", "ArtifactId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_package_bindings_ArtifactOwnerOrganizatio~",
                table: "artifact_evidence_package_bindings",
                column: "ArtifactOwnerOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_package_bindings_ArtifactVersionId",
                table: "artifact_evidence_package_bindings",
                column: "ArtifactVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_package_bindings_SourceDataInstanceId",
                table: "artifact_evidence_package_bindings",
                column: "SourceDataInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_packages_AssessmentId_PackageType_Version~",
                table: "artifact_evidence_packages",
                columns: new[] { "AssessmentId", "PackageType", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_packages_AssessmentId_State",
                table: "artifact_evidence_packages",
                columns: new[] { "AssessmentId", "State" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_request_associations_ArtifactVersionId",
                table: "artifact_evidence_request_associations",
                column: "ArtifactVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_request_associations_EvidenceRequestId_Ar~",
                table: "artifact_evidence_request_associations",
                columns: new[] { "EvidenceRequestId", "ArtifactId", "ArtifactOwnerOrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_request_objectives_AssessmentFrameworkNod~",
                table: "artifact_evidence_request_objectives",
                column: "AssessmentFrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_request_objectives_EvidenceRequestId_Asse~",
                table: "artifact_evidence_request_objectives",
                columns: new[] { "EvidenceRequestId", "AssessmentFrameworkNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_requests_ArtifactDefinitionId",
                table: "artifact_evidence_requests",
                column: "ArtifactDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_requests_AssessmentId",
                table: "artifact_evidence_requests",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_requests_AssignedToUserId",
                table: "artifact_evidence_requests",
                column: "AssignedToUserId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_requests_RequestNumber",
                table: "artifact_evidence_requests",
                column: "RequestNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_requests_RequirementNodeId",
                table: "artifact_evidence_requests",
                column: "RequirementNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_requests_Status_DueAtUtc",
                table: "artifact_evidence_requests",
                columns: new[] { "Status", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_requests_TargetOrganizationId",
                table: "artifact_evidence_requests",
                column: "TargetOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_reviews_ArtifactOwnerOrganizationId",
                table: "artifact_evidence_reviews",
                column: "ArtifactOwnerOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_artifact_evidence_reviews_AssessmentId_ArtifactId_ArtifactV~",
                table: "artifact_evidence_reviews",
                columns: new[] { "AssessmentId", "ArtifactId", "ArtifactVersionId", "ReviewScope", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artifact_files_ArtifactVersionId_Ordinal",
                table: "artifact_files",
                columns: new[] { "ArtifactVersionId", "Ordinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artifact_files_ArtifactVersionId_StorageObjectKey",
                table: "artifact_files",
                columns: new[] { "ArtifactVersionId", "StorageObjectKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_associations_ArtifactId",
                table: "assessment_artifact_associations",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_associations_ArtifactOwnerOrganizationId",
                table: "assessment_artifact_associations",
                column: "ArtifactOwnerOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_associations_ArtifactVersionId",
                table: "assessment_artifact_associations",
                column: "ArtifactVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_artifact_associations_AssessmentId_ArtifactId_Ar~",
                table: "assessment_artifact_associations",
                columns: new[] { "AssessmentId", "ArtifactId", "ArtifactOwnerOrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_objective_artifact_associations_AssessmentArtifa~",
                table: "assessment_objective_artifact_associations",
                columns: new[] { "AssessmentArtifactAssociationId", "AssessmentFrameworkNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_objective_artifact_associations_AssessmentFramew~",
                table: "assessment_objective_artifact_associations",
                column: "AssessmentFrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_objective_artifact_associations_AssessmentId_Ass~",
                table: "assessment_objective_artifact_associations",
                columns: new[] { "AssessmentId", "AssessmentFrameworkNodeId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artifact_collections");

            migrationBuilder.DropTable(
                name: "artifact_evidence_package_bindings");

            migrationBuilder.DropTable(
                name: "artifact_evidence_request_associations");

            migrationBuilder.DropTable(
                name: "artifact_evidence_request_objectives");

            migrationBuilder.DropTable(
                name: "artifact_evidence_reviews");

            migrationBuilder.DropTable(
                name: "artifact_files");

            migrationBuilder.DropTable(
                name: "assessment_objective_artifact_associations");

            migrationBuilder.DropTable(
                name: "artifact_evidence_packages");

            migrationBuilder.DropTable(
                name: "artifact_evidence_requests");

            migrationBuilder.DropTable(
                name: "assessment_artifact_associations");

            migrationBuilder.DropIndex(
                name: "IX_artifacts_AccessClassification",
                table: "artifacts");

            migrationBuilder.DropIndex(
                name: "IX_artifacts_ArtifactDefinitionId",
                table: "artifacts");

            migrationBuilder.DropIndex(
                name: "IX_artifacts_ArtifactDefinitionVersionId",
                table: "artifacts");

            migrationBuilder.DropIndex(
                name: "IX_artifacts_OriginOperationId",
                table: "artifacts");

            migrationBuilder.DropIndex(
                name: "IX_artifacts_OwnerOrganizationId",
                table: "artifacts");

            migrationBuilder.DropIndex(
                name: "IX_artifacts_OwnerOrganizationId_OriginOperationId",
                table: "artifacts");

            migrationBuilder.DropIndex(
                name: "IX_artifacts_OwnershipKind",
                table: "artifacts");

            migrationBuilder.DropIndex(
                name: "IX_artifacts_SourceDataInstanceId",
                table: "artifacts");

            migrationBuilder.DropIndex(
                name: "IX_artifact_versions_SourceDataInstanceId",
                table: "artifact_versions");

            migrationBuilder.DropIndex(
                name: "IX_artifact_versions_SourceDataInstanceId_AuthorityEpoch_Repli~",
                table: "artifact_versions");

            migrationBuilder.DropIndex(
                name: "IX_artifact_upload_sessions_OrganizationId_ArtifactId_Operatio~",
                table: "artifact_upload_sessions");

            migrationBuilder.DropColumn(
                name: "AccessClassification",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "ArtifactDefinitionId",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "ArtifactDefinitionVersionId",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "ArtifactType",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "AuthorityEpoch",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "CollectionMethod",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "MetadataJson",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "OriginOperationId",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "OwnerOrganizationId",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "OwnershipKind",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "ProvenanceJson",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "ReplicationSequence",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "SourceDataInstanceId",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "SourceSystem",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "SourceType",
                table: "artifacts");

            migrationBuilder.DropColumn(
                name: "AuthorityEpoch",
                table: "artifact_versions");

            migrationBuilder.DropColumn(
                name: "ObjectVersion",
                table: "artifact_versions");

            migrationBuilder.DropColumn(
                name: "ProvenanceJson",
                table: "artifact_versions");

            migrationBuilder.DropColumn(
                name: "ReplicationSequence",
                table: "artifact_versions");

            migrationBuilder.DropColumn(
                name: "SourceDataInstanceId",
                table: "artifact_versions");

            migrationBuilder.DropColumn(
                name: "OperationId",
                table: "artifact_upload_sessions");

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "artifacts",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "artifact_upload_sessions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "artifact_storage_state_transitions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "artifact_malware_scans",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "artifact_lifecycle_events",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "AssessmentId",
                table: "artifact_evidence_retention_policies",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
