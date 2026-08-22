using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class Step181ProviderOperationsAuthorityTransitions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "organization_data_instances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RegistrationIdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    LegacyTenantDatabaseId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProviderOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    HostingModel = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Purpose = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    LifecycleState = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ServerHost = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    DatabaseName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    StorageBindingKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SourceInstanceId = table.Column<Guid>(type: "uuid", nullable: true),
                    RegisteredByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    RegisteredByActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    RegisteredAccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RegisteredAccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_data_instances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_data_instances_organization_data_instances_Sou~",
                        column: x => x.SourceInstanceId,
                        principalTable: "organization_data_instances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_data_instances_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_data_instances_organizations_ProviderOrganizat~",
                        column: x => x.ProviderOrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_data_instances_tenant_databases_LegacyTenantDa~",
                        column: x => x.LegacyTenantDatabaseId,
                        principalTable: "tenant_databases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_authority_states",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrentInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorityEpoch = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    PendingTransitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    EstablishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_authority_states", x => x.OrganizationId);
                    table.ForeignKey(
                        name: "FK_organization_authority_states_organization_data_instances_C~",
                        column: x => x.CurrentInstanceId,
                        principalTable: "organization_data_instances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_authority_states_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_authority_transitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    BeginIdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    ValidateIdempotencyKey = table.Column<Guid>(type: "uuid", nullable: true),
                    CommitIdempotencyKey = table.Column<Guid>(type: "uuid", nullable: true),
                    CancelIdempotencyKey = table.Column<Guid>(type: "uuid", nullable: true),
                    ReconcileIdempotencyKey = table.Column<Guid>(type: "uuid", nullable: true),
                    FromInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExpectedAuthorityEpoch = table.Column<long>(type: "bigint", nullable: false),
                    TransitionEpoch = table.Column<long>(type: "bigint", nullable: false),
                    State = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    ReconciliationAction = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    RequestedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ValidatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReconciledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CommittedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_authority_transitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_authority_transitions_organization_data_instan~",
                        column: x => x.FromInstanceId,
                        principalTable: "organization_data_instances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_authority_transitions_organization_data_insta~1",
                        column: x => x.ToInstanceId,
                        principalTable: "organization_data_instances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_authority_transitions_organizations_Organizati~",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_replica_checkpoints",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceAuthorityInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReplicaInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorityEpoch = table.Column<long>(type: "bigint", nullable: false),
                    SourceSequence = table.Column<long>(type: "bigint", nullable: false),
                    ReplicaSequence = table.Column<long>(type: "bigint", nullable: false),
                    SourceFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ReplicaFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ReportedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_replica_checkpoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_replica_checkpoints_organization_data_instance~",
                        column: x => x.ReplicaInstanceId,
                        principalTable: "organization_data_instances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_replica_checkpoints_organization_data_instanc~1",
                        column: x => x.SourceAuthorityInstanceId,
                        principalTable: "organization_data_instances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_replica_checkpoints_organizations_Organization~",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_authority_transition_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TransitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    AuthorityEpoch = table.Column<long>(type: "bigint", nullable: false),
                    FromInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_authority_transition_events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_authority_transition_events_organization_autho~",
                        column: x => x.TransitionId,
                        principalTable: "organization_authority_transitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_authority_transition_events_organizations_Orga~",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_organization_authority_states_CurrentInstanceId",
                table: "organization_authority_states",
                column: "CurrentInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_authority_transition_events_OrganizationId_Occ~",
                table: "organization_authority_transition_events",
                columns: new[] { "OrganizationId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_authority_transition_events_TransitionId",
                table: "organization_authority_transition_events",
                column: "TransitionId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_authority_transitions_FromInstanceId",
                table: "organization_authority_transitions",
                column: "FromInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_authority_transitions_OrganizationId_BeginIdem~",
                table: "organization_authority_transitions",
                columns: new[] { "OrganizationId", "BeginIdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_authority_transitions_OrganizationId_State_Req~",
                table: "organization_authority_transitions",
                columns: new[] { "OrganizationId", "State", "RequestedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_authority_transitions_ToInstanceId",
                table: "organization_authority_transitions",
                column: "ToInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_data_instances_LegacyTenantDatabaseId",
                table: "organization_data_instances",
                column: "LegacyTenantDatabaseId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_data_instances_OrganizationId_Purpose_Lifecycl~",
                table: "organization_data_instances",
                columns: new[] { "OrganizationId", "Purpose", "LifecycleState" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_data_instances_OrganizationId_RegistrationIdem~",
                table: "organization_data_instances",
                columns: new[] { "OrganizationId", "RegistrationIdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_data_instances_OrganizationId_ServerHost_Datab~",
                table: "organization_data_instances",
                columns: new[] { "OrganizationId", "ServerHost", "DatabaseName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_data_instances_ProviderOrganizationId",
                table: "organization_data_instances",
                column: "ProviderOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_data_instances_SourceInstanceId",
                table: "organization_data_instances",
                column: "SourceInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_replica_checkpoints_OrganizationId_ReplicaIns~1",
                table: "organization_replica_checkpoints",
                columns: new[] { "OrganizationId", "ReplicaInstanceId", "ObservedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_replica_checkpoints_OrganizationId_ReplicaInst~",
                table: "organization_replica_checkpoints",
                columns: new[] { "OrganizationId", "ReplicaInstanceId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_replica_checkpoints_ReplicaInstanceId",
                table: "organization_replica_checkpoints",
                column: "ReplicaInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_replica_checkpoints_SourceAuthorityInstanceId",
                table: "organization_replica_checkpoints",
                column: "SourceAuthorityInstanceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "organization_authority_states");

            migrationBuilder.DropTable(
                name: "organization_authority_transition_events");

            migrationBuilder.DropTable(
                name: "organization_replica_checkpoints");

            migrationBuilder.DropTable(
                name: "organization_authority_transitions");

            migrationBuilder.DropTable(
                name: "organization_data_instances");
        }
    }
}
