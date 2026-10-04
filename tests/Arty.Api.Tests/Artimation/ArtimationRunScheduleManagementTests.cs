using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Xunit;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunScheduleManagementTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task GenuinePublicationCreatesOnlyScheduleIntentWithExactPinsAndRestartHistory(bool provider, bool delegated)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync(provider);
        var current = delegated ? f.Current with { AccessPath = AccessPath.ProviderDelegated, ActorOrganizationId = Guid.NewGuid(),
            AccessGrantId = Guid.NewGuid(), Designation = AccessDesignation.Consultant } : f.Current;
        var created = await f.CreateScheduleAsync(current: current);
        await using var restart = f.Manual.Source.Open();
        var loaded = await f.Service.GetAsync(restart, f.Target, created.Id, current);
        Assert.Equal(created, loaded); Assert.Equal(f.Manual.Artifact.VersionId, loaded.Version.ArtifactDefinitionVersionId);
        Assert.Equal(f.Manual.Recipe.Fingerprint, loaded.Version.RecipeFingerprint);
        Assert.Equal(f.Manual.Connection.Fingerprint, loaded.Version.ConnectionFingerprint); Assert.Equal("Active", loaded.Status);
        Assert.Equal(DateTimeKind.Utc, loaded.Version.Recurrence.AnchorUtc.Kind);
        var audit = Assert.Single((await f.Service.AuditAsync(restart, f.Target, created.Id, current)).Items);
        Assert.Equal("Created", audit.EventType); Assert.Equal(current.ActorOrganizationId, audit.ActorOrganizationId);
        Assert.Equal(f.Target, audit.TargetOrganizationId); Assert.Equal(current.AccessGrantId, audit.AccessGrantId);
        if (provider) Assert.Equal(new[] { f.Manual.Owner }, f.OwnerScopes);
        Assert.Empty(restart.ArtimationJobs); Assert.Empty(restart.ArtimationExecutionBindings); Assert.Empty(restart.ArtimationRunAdmissions);
        var json = JsonSerializer.Serialize(loaded);
        Assert.DoesNotContain(ArtimationApprovedSourceFixture.Credential, json); Assert.DoesNotContain("MetadataJson", json);
        Assert.DoesNotContain("InitialVariablesJson", json); Assert.DoesNotContain("SourceAdmission", json);
    }
    [Fact]
    public async Task MisfireGraceRoundTripsThroughPublicDtoAndChangesImmutablePublicationSeal()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        var request = new Arty.Api.Endpoints.ArtimationRunScheduleEndpoints.RecurrenceRequest(f.Draft.Recurrence.AnchorUtc,
            "UTC", "FREQ=DAILY", MisfirePolicy: "SkipMissed", MisfireGraceSeconds: 300);
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var restored = JsonSerializer.Deserialize<Arty.Api.Endpoints.ArtimationRunScheduleEndpoints.RecurrenceRequest>(JsonSerializer.Serialize(request, options), options)!;
        Assert.Equal(300, restored.MisfireGraceSeconds);
        var first = await f.CreateScheduleAsync(draft: f.Draft with { Recurrence = f.Draft.Recurrence with { MisfirePolicy = "SkipMissed" } });
        var changed = await f.Service.PublishVersionAsync(f.Db, f.Target, new(first.Id, first.ConcurrencyToken,
            f.Draft with { Recurrence = f.Draft.Recurrence with { MisfirePolicy = "SkipMissed", MisfireGraceSeconds = 0 } }), f.Current);
        Assert.NotEqual(first.Version.Fingerprint, changed.Version.Fingerprint);
        await using var restart = f.Manual.Source.Open();
        Assert.Equal(0, (await f.Service.GetAsync(restart, f.Target, first.Id, f.Current)).Version.Recurrence.MisfireGraceSeconds);
        Assert.Equal(300, (await f.Service.GetVersionAsync(restart, f.Target, first.Id, first.Version.Id, f.Current)).Recurrence.MisfireGraceSeconds);
        Assert.Empty(restart.ArtimationJobs);
    }
    [Theory]
    [InlineData(-1)]
    [InlineData(86401)]
    public async Task PreviewRejectsUnboundedGraceBeforeAnyTenantWrite(int grace)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        var exception = await Assert.ThrowsAsync<ArtimationRunScheduleException>(() => f.Service.PreviewAsync(f.Db, f.Target,
            f.Draft with { Recurrence = f.Draft.Recurrence with { MisfireGraceSeconds = grace } }, f.Current, f.Draft.Recurrence.AnchorUtc));
        Assert.Equal(400, exception.StatusCode); Assert.Equal("artimation.schedule.request.invalid", exception.Code);
        Assert.Empty(f.Db.ArtimationRunSchedules); Assert.Empty(f.Db.ArtimationRunScheduleAudits); Assert.Empty(f.Db.ArtimationJobs);
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }
    [Fact]
    public async Task PreviewUsesRealLivePublicationAndNeverWritesIntentOrExecution()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync(true);
        var before = await f.Db.ArtimationAuditEvents.CountAsync();
        var first = await f.Service.PreviewAsync(f.Db, f.Target, f.Draft, f.Current, f.Draft.Recurrence.AnchorUtc, 3);
        var again = await f.Service.PreviewAsync(f.Db, f.Target, f.Draft with { Recurrence = f.Draft.Recurrence with
            { RecurrenceRule = "interval=1;freq=daily", TimeZoneId = "utc" } }, f.Current, f.Draft.Recurrence.AnchorUtc, 3);
        Assert.Equal(first.Fingerprint, again.Fingerprint); Assert.Equal(first.OccurrencesUtc, again.OccurrencesUtc);
        Assert.Equal(3, first.OccurrencesUtc.Count); Assert.Equal("ConnectivityNotTested", first.ConnectivityStatus);
        Assert.Empty(f.Db.ArtimationRunSchedules); Assert.Empty(f.Db.ArtimationRunScheduleVersions); Assert.Empty(f.Db.ArtimationRunScheduleAudits);
        Assert.Empty(f.Db.ArtimationJobs); Assert.Empty(f.Db.ArtimationExecutionBindings); Assert.Empty(f.Db.ArtimationRunAdmissions);
        Assert.Equal(before, await f.Db.ArtimationAuditEvents.CountAsync()); Assert.False(f.Db.ChangeTracker.HasChanges());
    }
    [Fact]
    public async Task PublishKeepsPausedStatusAndImmutableHistoryWhilePolicyChangesSeal()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        var created = await f.CreateScheduleAsync();
        var paused = await f.Service.PauseAsync(f.Db, f.Target, new(created.Id, created.ConcurrencyToken), f.Current);
        var draft = f.Draft with { Name = "Bounded catch-up evidence", Recurrence = f.Draft.Recurrence with
            { MisfirePolicy = "CatchUpBounded", MaximumCatchUpOccurrences = 3, OverlapPolicy = "AllowBounded", MaximumConcurrentRuns = 2 } };
        var changed = await f.Service.PublishVersionAsync(f.Db, f.Target, new(created.Id, paused.ConcurrencyToken, draft), f.Current);
        Assert.Equal("Paused", changed.Status); Assert.Equal(2, changed.CurrentVersionNumber); Assert.NotEqual(created.Version.Fingerprint, changed.Version.Fingerprint);
        var original = await f.Service.GetVersionAsync(f.Db, f.Target, created.Id, created.Version.Id, f.Current);
        Assert.Equal(created.Version, original);
        var history = await f.Service.HistoryAsync(f.Db, f.Target, created.Id, f.Current);
        Assert.Equal(new[] { 2, 1 }, history.Items.Select(value => value.VersionNumber));
        var resumed = await f.Service.ResumeAsync(f.Db, f.Target, new(changed.Id, changed.ConcurrencyToken), f.Current);
        Assert.Equal("Active", resumed.Status); Assert.Equal(changed.Version.Fingerprint, resumed.Version.Fingerprint);
        var retired = await f.Service.RetireAsync(f.Db, f.Target, new(resumed.Id, resumed.ConcurrencyToken), f.Current);
        Assert.Equal("Retired", retired.Status); Assert.Equal(5, (await f.Service.AuditAsync(f.Db, f.Target, retired.Id, f.Current)).TotalCount);
        Assert.Empty(f.Db.ArtimationJobs);
    }
    [Fact]
    public async Task PauseAndRetireRemainAvailableAfterApprovalRevocationButResumeDeniesWithoutWrites()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        var created = await f.CreateScheduleAsync();
        await using (var central = f.Manual.Source.OpenControl())
        {
            var source = await central.ApplicationUserSyncSources.SingleAsync(value => value.Id == f.Manual.Source.SourceId);
            source.ConcurrencyToken = Guid.NewGuid(); await central.SaveChangesAsync();
        }
        var stop = f.Current with { Permissions = new HashSet<string>([P.Automation.View, P.Schedule.Pause, P.Schedule.Manage], StringComparer.Ordinal) };
        var paused = await f.Service.PauseAsync(f.Db, f.Target, new(created.Id, created.ConcurrencyToken), stop);
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.Service.ResumeAsync(f.Db, f.Target, new(paused.Id, paused.ConcurrencyToken), f.Current));
        Assert.Equal("Paused", (await f.Service.GetAsync(f.Db, f.Target, created.Id, f.Current)).Status);
        Assert.Equal(2, await f.Db.ArtimationRunScheduleAudits.CountAsync());
        var retired = await f.Service.RetireAsync(f.Db, f.Target, new(paused.Id, paused.ConcurrencyToken), stop);
        Assert.Equal("Retired", retired.Status); Assert.Equal(3, await f.Db.ArtimationRunScheduleAudits.CountAsync()); Assert.Empty(f.Db.ArtimationJobs);
    }
    [Theory]
    [InlineData("pause")]
    [InlineData("publish")]
    [InlineData("retire")]
    public async Task StaleTokenCannotChangePolicyLifecycleOrAudit(string operation)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        var created = await f.CreateScheduleAsync(); var stale = Guid.NewGuid();
        var exception = await Assert.ThrowsAsync<ArtimationRunScheduleException>(() => operation switch
        {
            "pause" => f.Service.PauseAsync(f.Db, f.Target, new(created.Id, stale), f.Current),
            "publish" => f.Service.PublishVersionAsync(f.Db, f.Target, new(created.Id, stale, f.Draft), f.Current),
            _ => f.Service.RetireAsync(f.Db, f.Target, new(created.Id, stale), f.Current)
        });
        Assert.Equal(409, exception.StatusCode); Assert.Equal("artimation.schedule.concurrency_conflict", exception.Code);
        Assert.Equal(created, await f.Service.GetAsync(f.Db, f.Target, created.Id, f.Current));
        Assert.Single(f.Db.ArtimationRunScheduleVersions); Assert.Single(f.Db.ArtimationRunScheduleAudits); Assert.False(f.Db.ChangeTracker.HasChanges());
    }
    [Fact]
    public async Task SameTargetKeyConflictLeavesOriginalIntentAndAuditUntouched()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync(); var first = await f.CreateScheduleAsync();
        var exception = await Assert.ThrowsAsync<ArtimationRunScheduleException>(() => f.CreateScheduleAsync(" DAILY-EVIDENCE ", f.Draft with { Name = "Other name" }));
        Assert.Equal("artimation.schedule.key_conflict", exception.Code); Assert.Equal(first, await f.Service.GetAsync(f.Db, f.Target, first.Id, f.Current));
        Assert.Single(f.Db.ArtimationRunSchedules); Assert.Single(f.Db.ArtimationRunScheduleVersions); Assert.Single(f.Db.ArtimationRunScheduleAudits);
    }
    [Fact]
    public async Task ListFilteringAndPaginationUseStableKeyOrderAndTargetAssessmentScope()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        await f.CreateScheduleAsync("zeta"); var alpha = await f.CreateScheduleAsync("alpha"); await f.CreateScheduleAsync("beta");
        var assessment = await f.Manual.AddAssessmentAsync();
        var assessed = await f.CreateScheduleAsync("assessment", f.Draft with { Selection = f.Draft.Selection with { AssessmentId = assessment } });
        var page = await f.Service.ListAsync(f.Db, f.Target, f.Current, 1, 1);
        Assert.Equal(4, page.TotalCount); Assert.Equal(assessed.Id, Assert.Single(page.Items).Id);
        var filtered = await f.Service.ListAsync(f.Db, f.Target, f.Current, query: " ALPHA ", status: "Active");
        Assert.Equal(alpha.Id, Assert.Single(filtered.Items).Id);
        var scoped = f.Current with { AssessmentId = assessment };
        Assert.Equal(assessed.Id, Assert.Single((await f.Service.ListAsync(f.Db, f.Target, scoped)).Items).Id);
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => f.Service.GetAsync(f.Db, f.Target, alpha.Id, scoped));
        var foreign = f.Current with { TargetOrganizationId = f.Manual.Source.ForeignTarget, ActorOrganizationId = f.Manual.Source.ForeignTarget };
        Assert.Empty((await f.Service.ListAsync(f.Db, foreign.TargetOrganizationId, foreign)).Items);
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => f.Service.GetAsync(f.Db, foreign.TargetOrganizationId, alpha.Id, foreign));
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => f.Service.GetVersionAsync(f.Db, f.Target, alpha.Id, assessed.Version.Id, f.Current));
    }
    [Theory]
    [InlineData("artifact")]
    [InlineData("artifact-version")]
    [InlineData("connection")]
    [InlineData("connection-version")]
    public async Task ExactMissingSelectionsCannotCreateIntentOrExecute(string invalid)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync(); var selection = f.Draft.Selection;
        selection = invalid switch
        {
            "artifact" => selection with { ArtifactDefinitionId = Guid.NewGuid() },
            "artifact-version" => selection with { ArtifactDefinitionVersionId = Guid.NewGuid() },
            "connection" => selection with { ConnectionId = Guid.NewGuid() },
            _ => selection with { ConnectionVersionId = Guid.NewGuid() }
        };
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => f.CreateScheduleAsync(draft: f.Draft with { Selection = selection }));
        Assert.Empty(f.Db.ArtimationRunSchedules); Assert.Empty(f.Db.ArtimationRunScheduleVersions); Assert.Empty(f.Db.ArtimationRunScheduleAudits);
        Assert.Empty(f.Db.ArtimationJobs); Assert.False(f.Db.ChangeTracker.HasChanges());
    }
    [Theory]
    [InlineData("finalized")]
    [InlineData("artifact-version")]
    [InlineData("recipe-version")]
    public async Task AssessmentMustBeMutableAndPinExactPublication(string invalid)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync(); var assessment = await f.Manual.AddAssessmentAsync(invalid);
        await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.CreateScheduleAsync(draft: f.Draft with
            { Selection = f.Draft.Selection with { AssessmentId = assessment } }));
        Assert.Empty(f.Db.ArtimationRunSchedules); Assert.Empty(f.Db.ArtimationRunScheduleAudits); Assert.Empty(f.Db.ArtimationJobs);
    }
    [Fact]
    public async Task DirtyCallerWorkIsPreservedAndPreviewDoesNotClearIt()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        var caller = new Assessment { Name = "Caller-owned unfinished work" }; f.Db.Assessments.Add(caller);
        var exception = await Assert.ThrowsAsync<ArtimationRunScheduleException>(() => f.Service.PreviewAsync(f.Db, f.Target, f.Draft, f.Current, f.Draft.Recurrence.AnchorUtc));
        Assert.Equal("artimation.schedule.unit_of_work_dirty", exception.Code); Assert.Equal(EntityState.Added, f.Db.Entry(caller).State);
        Assert.Empty(f.Db.ArtimationRunSchedules);
    }
    [Fact]
    public async Task UnavailableSentinelCannotCreateOrPreviewSourceAdmittedIntent()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        var sentinel = new ArtimationRunScheduleService(ArtimationConnectionExecutionAuthorityUnavailable.Instance,
            new ArtimationPublishedRecipeAdmissionResolver(f.Manual.Source.Control, new ArtimationRunScheduleManagementFixture.Scopes(f)), f.Time);
        await Assert.ThrowsAsync<ArtimationConnectionAuthorityUnavailableException>(() => sentinel.CreateAsync(f.Db, f.Target, new("unavailable", f.Draft), f.Current));
        await Assert.ThrowsAsync<ArtimationConnectionAuthorityUnavailableException>(() => sentinel.PreviewAsync(f.Db, f.Target, f.Draft, f.Current, f.Draft.Recurrence.AnchorUtc));
        Assert.Empty(f.Db.ArtimationRunSchedules); Assert.Empty(f.Db.ArtimationRunScheduleAudits); Assert.Empty(f.Db.ArtimationJobs);
    }
    [Fact]
    public async Task PublishedHistoryRemainsReadableAfterSourceAndRecipeRevocation()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync(); var first = await f.CreateScheduleAsync();
        var definition = await f.Manual.RecipeDb.ArtimationDefinitions.SingleAsync(value => value.Id == f.Manual.Recipe.ArtimationDefinitionId);
        await new ArtimationRecipeTenantService(f.Manual.RecipeDb).RetireAsync(new(definition.Id, definition.ConcurrencyToken, f.Manual.RecipeActor));
        f.Db.ChangeTracker.Clear();
        Assert.Equal(first.Version, await f.Service.GetVersionAsync(f.Db, f.Target, first.Id, first.Version.Id, f.Current));
        var paused = await f.Service.PauseAsync(f.Db, f.Target, new(first.Id, first.ConcurrencyToken), f.Current);
        await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service.ResumeAsync(f.Db, f.Target, new(paused.Id, paused.ConcurrencyToken), f.Current));
        Assert.Equal("Paused", (await f.Service.GetAsync(f.Db, f.Target, first.Id, f.Current)).Status);
    }
    [Theory]
    [InlineData("version")]
    [InlineData("authorizer-scope")]
    [InlineData("audit")]
    [InlineData("root")]
    public async Task PersistedIntentHistoryCannotBeEditedOrDeleted(string part)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync(); var first = await f.CreateScheduleAsync(); f.Db.ChangeTracker.Clear();
        if (part == "version") (await f.Db.ArtimationRunScheduleVersions.SingleAsync()).Name = "Edited history";
        if (part == "authorizer-scope") (await f.Db.ArtimationRunScheduleVersions.SingleAsync()).AuthorizerAssessmentId = Guid.NewGuid();
        if (part == "audit") f.Db.ArtimationRunScheduleAudits.Remove(await f.Db.ArtimationRunScheduleAudits.SingleAsync());
        if (part == "root") f.Db.ArtimationRunSchedules.Remove(await f.Db.ArtimationRunSchedules.SingleAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Db.SaveChangesAsync()); f.Db.ChangeTracker.Clear();
        Assert.Equal(first, await f.Service.GetAsync(f.Db, f.Target, first.Id, f.Current));
    }
}