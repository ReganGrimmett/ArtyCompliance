using System.Data.Common;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scheduling;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private sealed class OccurrenceClock : TimeProvider
    {
        public DateTime Now { get; set; } = ArtimationRunScheduleRules.Microseconds(DateTime.UtcNow);
        public override DateTimeOffset GetUtcNow() => new(Now);
    }
    private static Task RunOccurrenceAsync(Func<Fixture, ActorSubject, OccurrenceClock, CancellationToken, Task> test,
        bool direct = false) => RunActorReaderAsync((f, subject, ct) => test(f, subject, new(), ct), direct);
    private static async Task RunOccurrenceOwnerAsync(Func<Fixture, ActorSubject, OccurrenceClock, TemporaryDatabase, CancellationToken, Task> test)
    {
        if (!Required) return;
        using var setup = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await using var fixture = await Fixture.CreateAsync(setup.Token);
        var subject = await fixture.CreateActorSubjectAsync(false, setup.Token);
        await using var owner = await TemporaryDatabase.CreateAsync("arty_241g_occ_owner_", setup.Token);
        await using (var db = new TenantDbContext(owner.Options<TenantDbContext>())) await db.Database.MigrateAsync(setup.Token);
        using var body = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        await test(fixture, subject, new(), owner, body.Token);
    }
    private static ActiveSecurityContext OccurrenceCurrent(ActorSubject subject) => subject.Current with
    {
        Permissions = new HashSet<string>(subject.Current.Permissions.Concat(new[]
        { P.Schedule.Manage, P.Schedule.Pause, P.Schedule.Resume }), StringComparer.Ordinal)
    };
    private static ArtimationRunAdmissionService OccurrenceService(Fixture f, OccurrenceClock clock,
        IArtimationPublishedRecipeAdmissionResolver? publications = null, IArtimationStoredActorAuthority? actors = null) => new(f.Authority,
            publications ?? new ArtimationPublishedRecipeAdmissionResolver(f.ControlPlanes, f.RuntimeTenants),
            new ArtimationJobTenantService(f.Authority), actors ?? new ArtimationStoredActorAuthority(f.ControlPlanes, clock), clock);
    private static ArtimationRunScheduleService OccurrenceManagement(Fixture f, OccurrenceClock clock,
        IArtimationPublishedRecipeAdmissionResolver? publications = null) => new(f.Authority,
            publications ?? new ArtimationPublishedRecipeAdmissionResolver(f.ControlPlanes, f.RuntimeTenants), clock);
    private static async Task<ArtimationRunScheduleState> CreateOccurrenceScheduleAsync(Fixture f, ActorSubject subject,
        OccurrenceClock clock, CancellationToken ct, bool legacy = false, ArtimationRunScheduleSelection? selection = null,
        Func<ArtimationRunRecurrence, ArtimationRunRecurrence>? recurrence = null,
        IArtimationPublishedRecipeAdmissionResolver? publications = null)
    {
        var draft = ScheduleDraft(f, legacy) with { Recurrence = ScheduleDraft(f).Recurrence with { AnchorUtc = clock.Now } };
        if (selection is not null) draft = draft with { Selection = selection };
        if (recurrence is not null) draft = draft with { Recurrence = recurrence(draft.Recurrence) };
        await using var db = f.OpenTenant();
        return await OccurrenceManagement(f, clock, publications).CreateAsync(db, f.Target,
            new("occurrence." + Guid.NewGuid().ToString("N"), draft), OccurrenceCurrent(subject), ct);
    }
    private static AdmitScheduledArtimationRunCommand OccurrenceCommand(ArtimationRunScheduleState schedule) => new(schedule.Id,
        schedule.Version.Id, schedule.Version.Fingerprint,
        ArtimationRunOccurrenceRules.FirstAtOrAfter(schedule.Version.Recurrence, schedule.Version.Recurrence.AnchorUtc)!.Value);
    private static async Task AssertOccurrenceRowsAsync(TenantDbContext db, int occurrences, int runs, CancellationToken ct, int additionalTransitions = 0)
    {
        Assert.Equal(occurrences, await db.ArtimationRunScheduleOccurrences.CountAsync(ct));
        await AssertAtomicCountsAsync(db, runs, ct, additionalTransitions);
    }
    private static async Task<(ArtimationScheduledRunAdmissionResult? Value, Exception? Error)> ObserveOccurrenceAsync(
        Func<Task<ArtimationScheduledRunAdmissionResult>> operation)
    {
        try { return (await operation(), null); }
        catch (Exception exception) { return (null, exception); }
    }
    private static async Task<(string Migration, string Previous, string Latest)> OccurrenceMigrationAsync(TenantDbContext db, CancellationToken ct)
    {
        Assert.False(db.Database.HasPendingModelChanges());
        var assembly = db.GetService<IMigrationsAssembly>(); var ordered = db.Database.GetMigrations().ToArray();
        var migration = Assert.Single(assembly.Migrations, item => assembly.CreateMigration(item.Value, db.Database.ProviderName!)
            .UpOperations.OfType<CreateTableOperation>().Any(value => value.Name == "artimation_run_schedule_occurrences"));
        Assert.EndsWith("_Step241GRunScheduleOccurrences", migration.Key);
        Assert.Single(assembly.CreateMigration(migration.Value, db.Database.ProviderName!).UpOperations.OfType<CreateTableOperation>());
        Assert.Contains(migration.Key, await db.Database.GetAppliedMigrationsAsync(ct));
        var index = Array.IndexOf(ordered, migration.Key); Assert.True(index > 0);
        return (migration.Key, ordered[index - 1], ordered[^1]);
    }
    private sealed class OccurrenceSaveGate : SaveChangesInterceptor
    {
        private int _saves;
        private readonly TaskCompletionSource<bool> _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Entered => _entered.Task;
        public void Release() => _release.TrySetResult(true);
        public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result,
            CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _saves) == 1)
            { _entered.TrySetResult(true); await _release.Task.WaitAsync(cancellationToken); }
            return result;
        }
    }
    private sealed class OccurrenceActorAcquireGate(IArtimationStoredActorAuthority production) : IArtimationStoredActorAuthority
    {
        private readonly TaskCompletionSource<bool> _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Entered => _entered.Task;
        public void Release() => _release.TrySetResult(true);
        public async Task<ArtimationStoredActorAuthorityLease> AcquireAsync(TenantDbContext targetDb, Guid target,
            Guid scheduleId, Guid versionId, string fingerprint, ArtimationConnectionAuthorityLease connection,
            ArtimationPublishedRecipeAdmissionLease publication, CancellationToken cancellationToken = default)
        {
            Assert.True(publication.UsesConnectionProof(connection));
            Assert.True(publication.HoldsOrganizationFence(target));
            _entered.TrySetResult(true); await _release.Task.WaitAsync(cancellationToken);
            return await production.AcquireAsync(targetDb, target, scheduleId, versionId, fingerprint, connection, publication, cancellationToken);
        }
    }
    private static async Task<Guid> SeedOccurrenceAssessmentAsync(Fixture f, CancellationToken ct)
    {
        await using var db = f.OpenTenant(); var assessment = new Assessment { Name = "Canonical scheduled assessment" };
        db.AddRange(assessment, new AssessmentArtifactRequirement
        {
            AssessmentId = assessment.Id, ArtifactDefinitionId = f.ArtifactId, ArtifactDefinitionVersionId = f.ArtifactVersionId,
            ArtimationDefinitionId = f.RecipeId, ArtimationVersionId = f.RecipeVersionId, DefinitionKey = "manual-admission-artifact",
            Name = "Current evidence requirement", ArtifactType = "evidence", RequirementLevel = "Required", CollectionMethod = "Automatic"
        });
        await db.SaveChangesAsync(ct); return assessment.Id;
    }
    private static async Task<ActorSubject> AddOccurrenceAssessmentPermissionAsync(Fixture f, ActorSubject subject, CancellationToken ct)
    {
        await using var db = f.OpenActorControl();
        var permission = new Permission { Name = ArtyPermissions.Assessment.View, Module = "Assessment", Description = "Current assessment read authority" };
        db.AddRange(permission, new RolePermission { RoleId = subject.RoleId, PermissionId = permission.Id });
        await db.SaveChangesAsync(ct);
        return subject with { Current = subject.Current with { Permissions = new HashSet<string>(subject.Current.Permissions.Append(permission.Name), StringComparer.Ordinal) } };
    }
}