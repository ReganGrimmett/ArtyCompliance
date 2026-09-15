using System.Reflection;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceMicrosoftSnapshotReplayRuntimeTests
{
    [Fact]
    public async Task
        Repeated_snapshot_duplicate_is_seen_and_does_not_tombstone_unchanged_device()
    {
        await using var db =
            CreateDb();

        var ingestion =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var target =
            Guid.NewGuid();

        var directoryTenantId =
            Guid.NewGuid();

        var connectionId =
            Guid.NewGuid();

        var connectionVersionId =
            Guid.NewGuid();

        var authority =
            directoryTenantId.ToString(
                "D");

        var connection =
            Connection(
                target,
                directoryTenantId,
                connectionId,
                connectionVersionId);

        var managedDeviceId =
            Guid.NewGuid();

        var payload =
            JsonSerializer.Serialize(
                new ComplianceDeviceObservationPayload
                {
                    DisplayName =
                        "Snapshot Device",

                    HostName =
                        "SNAPSHOT-DEVICE",

                    OperatingSystem =
                        "Windows",

                    OperatingSystemVersion =
                        "11",

                    ComplianceState =
                        "compliant",

                    EncryptionState =
                        "Encrypted",

                    Identifiers =
                    [
                        new()
                        {
                            Kind =
                                ComplianceOperationsDeviceIdentifierKinds
                                    .IntuneManagedDeviceId,

                            Value =
                                managedDeviceId
                                    .ToString(
                                        "D")
                        }
                    ]
                });

        /*
         * The collector's content-addressed observation key is
         * intentionally identical on both successful snapshots.
         * The second observation is therefore an ingestion Duplicate.
         */
        var envelope =
            new ComplianceMicrosoftObservationEnvelope(
                ComplianceOperationsSourceObjectKinds
                    .Device,
                managedDeviceId.ToString(
                    "D"),
                "intune:unchanged-snapshot-device",
                payload,
                """
                {
                  "graphResource":
                    "deviceManagement.managedDevices",
                  "collectionMode":
                    "SuccessfulSnapshot"
                }
                """,
                SourceEventId:
                    null,
                SourceVersion:
                    null,
                SourceModifiedAtUtc:
                    null,
                ObservedAtUtc:
                    new DateTime(
                        2026,
                        9,
                        15,
                        12,
                        0,
                        0,
                        DateTimeKind.Utc),
                IsDeleted:
                    false);

        var firstRun =
            await ingestion.StartSyncRunAsync(
                new StartComplianceSourceSyncRunCommand(
                    target,
                    ComplianceOperationsSourceKeys
                        .Intune,
                    authority,
                    ComplianceOperationsSyncScopes
                        .Devices,
                    ComplianceOperationsSyncModes
                        .Full,
                    "snapshot-run-1",
                    ConnectionId:
                        connectionId,
                    ConnectionVersionId:
                        connectionVersionId));

        var firstSink =
            CreateObservationSink(
                ingestion,
                target,
                authority,
                connectionId,
                connectionVersionId,
                firstRun.SyncRunId);

        await AcceptAsync(
            firstSink,
            envelope);

        await ingestion.CompleteSyncRunAsync(
            new CompleteComplianceSourceSyncRunCommand(
                target,
                firstRun.SyncRunId));

        var deviceAfterFirstSnapshot =
            Assert.Single(
                await db
                    .Set<ComplianceDevice>()
                    .ToArrayAsync());

        Assert.False(
            deviceAfterFirstSnapshot
                .IsDeleted);

        var canonicalDeviceId =
            deviceAfterFirstSnapshot
                .Id;

        var binding =
            Assert.Single(
                await db
                    .Set<ComplianceSourceBinding>()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                target &&
                            value.SourceKey ==
                                ComplianceOperationsSourceKeys
                                    .Intune &&
                            value.ObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .Device)
                    .ToArrayAsync());

        Assert.Equal(
            canonicalDeviceId,
            binding.CanonicalObjectId);

        var firstObservationCount =
            await db
                .Set<ComplianceSourceObservation>()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            target &&
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Intune &&
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .Device);

        var secondRun =
            await ingestion.StartSyncRunAsync(
                new StartComplianceSourceSyncRunCommand(
                    target,
                    ComplianceOperationsSourceKeys
                        .Intune,
                    authority,
                    ComplianceOperationsSyncScopes
                        .Devices,
                    ComplianceOperationsSyncModes
                        .Full,
                    "snapshot-run-2",
                    ConnectionId:
                        connectionId,
                    ConnectionVersionId:
                        connectionVersionId));

        /*
         * This is a fresh sink for the second sync run. Therefore the
         * observed-binding state cannot be inherited from run one.
         */
        var secondSink =
            CreateObservationSink(
                ingestion,
                target,
                authority,
                connectionId,
                connectionVersionId,
                secondRun.SyncRunId);

        await AcceptAsync(
            secondSink,
            envelope);

        var secondObservationCount =
            await db
                .Set<ComplianceSourceObservation>()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            target &&
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Intune &&
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .Device);

        /*
         * The canonical observation was unchanged, so ingestion must
         * treat the second event as a duplicate rather than append a
         * second immutable observation row.
         */
        Assert.Equal(
            firstObservationCount,
            secondObservationCount);

        var observedBindingIds =
            ReadObservedBindingIds(
                secondSink);

        var observedBindingId =
            Assert.Single(
                observedBindingIds);

        Assert.Equal(
            binding.Id,
            observedBindingId);

        /*
         * Invoke the production reconciliation helper using exactly the
         * binding set collected by the second-run production sink.
         */
        await ReconcileSnapshotAsync(
            db,
            ingestion,
            new ComplianceMicrosoftSyncCommand(
                target,
                ComplianceOperationsSourceKeys
                    .Intune,
                ComplianceOperationsSyncModes
                    .Full,
                "snapshot-run-2"),
            connection,
            authority,
            secondRun.SyncRunId,
            observedBindingIds,
            [
                ComplianceOperationsSourceObjectKinds
                    .Device
            ]);

        var deviceAfterSecondSnapshot =
            Assert.Single(
                await db
                    .Set<ComplianceDevice>()
                    .ToArrayAsync());

        Assert.Equal(
            canonicalDeviceId,
            deviceAfterSecondSnapshot.Id);

        Assert.False(
            deviceAfterSecondSnapshot
                .IsDeleted);

        var deletionObservations =
            await db
                .Set<ComplianceSourceObservation>()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            target &&
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Intune &&
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .Device &&
                        value.IsDeleted);

        Assert.Equal(
            0,
            deletionObservations);

        await ingestion.CompleteSyncRunAsync(
            new CompleteComplianceSourceSyncRunCommand(
                target,
                secondRun.SyncRunId));
    }

    private static object CreateObservationSink(
        ComplianceOperationsInventoryIngestionTenantService ingestion,
        Guid target,
        string authority,
        Guid connectionId,
        Guid connectionVersionId,
        Guid syncRunId)
    {
        var type =
            typeof(
                ComplianceMicrosoftInventoryOrchestratorTenantService)
                .GetNestedType(
                    "ObservationSink",
                    BindingFlags.NonPublic)
            ??
            throw new InvalidOperationException(
                "Production Microsoft ObservationSink was not found.");

        return Activator.CreateInstance(
                   type,
                   BindingFlags.Instance |
                   BindingFlags.Public |
                   BindingFlags.NonPublic,
                   binder:
                       null,
                   args:
                   [
                       ingestion,
                       target,
                       ComplianceOperationsSourceKeys
                           .Intune,
                       authority,
                       connectionId,
                       connectionVersionId,
                       syncRunId
                   ],
                   culture:
                       null)
               ??
               throw new InvalidOperationException(
                   "Production Microsoft ObservationSink could not be instantiated.");
    }

    private static async Task AcceptAsync(
        object sink,
        ComplianceMicrosoftObservationEnvelope envelope)
    {
        var method =
            sink
                .GetType()
                .GetMethod(
                    "AcceptAsync",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic)
            ??
            throw new InvalidOperationException(
                "Production Microsoft ObservationSink.AcceptAsync was not found.");

        var task =
            method.Invoke(
                sink,
                [
                    envelope,
                    CancellationToken.None
                ]) as Task
            ??
            throw new InvalidOperationException(
                "Production Microsoft ObservationSink.AcceptAsync did not return a Task.");

        await task;
    }

    private static IReadOnlyCollection<Guid>
        ReadObservedBindingIds(
            object sink)
    {
        var property =
            sink
                .GetType()
                .GetProperty(
                    "ObservedBindingIds",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic)
            ??
            throw new InvalidOperationException(
                "Production Microsoft ObservationSink.ObservedBindingIds was not found.");

        return property.GetValue(
                   sink)
                   as IReadOnlyCollection<Guid>
               ??
               throw new InvalidOperationException(
                   "Production Microsoft ObservationSink.ObservedBindingIds had an invalid value.");
    }

    private static async Task
        ReconcileSnapshotAsync(
            TenantDbContext db,
            ComplianceOperationsInventoryIngestionTenantService ingestion,
            ComplianceMicrosoftSyncCommand command,
            ComplianceMicrosoftResolvedConnection connection,
            string authority,
            Guid syncRunId,
            IReadOnlyCollection<Guid> observedBindingIds,
            IReadOnlyCollection<string> objectKinds)
    {
        var method =
            typeof(
                ComplianceMicrosoftInventoryOrchestratorTenantService)
                .GetMethod(
                    "ReconcileMissingSnapshotBindingsAsync",
                    BindingFlags.Static |
                    BindingFlags.NonPublic)
            ??
            throw new InvalidOperationException(
                "Production snapshot reconciliation helper was not found.");

        var task =
            method.Invoke(
                null,
                [
                    db,
                    ingestion,
                    command,
                    connection,
                    authority,
                    syncRunId,
                    observedBindingIds,
                    objectKinds,
                    CancellationToken.None
                ]) as Task
            ??
            throw new InvalidOperationException(
                "Production snapshot reconciliation helper did not return a Task.");

        await task;
    }

    private static ComplianceMicrosoftResolvedConnection
        Connection(
            Guid target,
            Guid directoryTenantId,
            Guid connectionId,
            Guid connectionVersionId)
    {
        return new(
            connectionId,
            connectionVersionId,
            target,
            1,
            "Commercial",
            "ApplicationOAuth",
            new string(
                'a',
                64),
            new Uri(
                "https://graph.microsoft.com"),
            new Uri(
                "https://login.microsoftonline.com"),
            directoryTenantId,
            Guid.NewGuid(),
            "secretref:test",
            [
                "graph.microsoft.com",
                "login.microsoftonline.com"
            ],
            [
                "DeviceManagementManagedDevices.Read.All"
            ]);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240dg4-snapshot-replay-" +
                    Guid.NewGuid()
                        .ToString(
                            "N"))
                .Options;

        return new TenantDbContext(
            options);
    }
}