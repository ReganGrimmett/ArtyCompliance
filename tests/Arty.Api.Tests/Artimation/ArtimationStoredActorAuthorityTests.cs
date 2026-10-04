using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationStoredActorAuthorityTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task RealCurrentRecordsAuthorizeExactUserActorTargetAndCanonicalProviderWithoutWrites(bool delegated, bool provider)
    {
        await using var f = await ArtimationStoredActorAuthorityFixture.CreateAsync(delegated, provider);
        await using var held = await f.OpenHeldAsync(); var lease = await held.AcquireAsync();
        Assert.Equal(f.Current.UserId, lease.Context.UserId); Assert.Equal(f.Current.ActorOrganizationId, lease.Context.ActorOrganizationId);
        Assert.Equal(f.Source.Target, lease.Context.TargetOrganizationId); Assert.Equal(f.Current.AccessGrantId, lease.Context.AccessGrantId);
        Assert.True(lease.Context.HasPermission(P.Collection.Collect)); Assert.False(lease.Context.HasPermission("*"));
        await lease.RequireForCommitAsync(); await f.AssertNoRunAsync();
        Assert.True(held.Publication.HoldsOrganizationFence(f.Source.Target));
        if (provider) Assert.True(held.Publication.HoldsOrganizationFence(f.Management.Manual.Owner));
    }
    [Theory]
    [InlineData(P.Schedule.Manage)]
    [InlineData(P.Collection.Collect)]
    [InlineData(P.Automation.View)]
    [InlineData(P.Connection.View)]
    [InlineData(ArtyPermissions.Artifact.View)]
    [InlineData(ArtyPermissions.Assessment.View)]
    public async Task SavedAuthorPermissionsCannotReplaceRemovedCurrentRolePermission(string permission)
    {
        await using var f = await ArtimationStoredActorAuthorityFixture.CreateAsync(selectedAssessment: true);
        Assert.True(f.Current.HasPermission(permission));
        await using var held = await f.OpenHeldAsync(); await f.RemovePermissionAsync(permission);
        var denied = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => held.AcquireAsync());
        Assert.Equal(409, denied.StatusCode); Assert.Equal("artimation.schedule.actor.denied", denied.Code); await f.AssertNoRunAsync();
    }
    [Theory]
    [InlineData("user")]
    [InlineData("target")]
    [InlineData("actor")]
    [InlineData("membership")]
    [InlineData("role-remap")]
    [InlineData("grant-removed")]
    [InlineData("grant-inactive")]
    [InlineData("grant-revoked")]
    [InlineData("grant-future")]
    [InlineData("grant-expired")]
    [InlineData("grant-user")]
    [InlineData("grant-target")]
    [InlineData("grant-actor")]
    [InlineData("grant-path")]
    [InlineData("grant-designation")]
    [InlineData("grant-scope")]
    [InlineData("relationship-removed")]
    [InlineData("relationship-inactive")]
    [InlineData("relationship-revoked")]
    [InlineData("relationship-future")]
    [InlineData("relationship-expired")]
    [InlineData("relationship-direction")]
    public async Task ExactCurrentProviderGrantMembershipAndRelationshipFailuresDenyStoredAuthority(string change)
    {
        await using var f = await ArtimationStoredActorAuthorityFixture.CreateAsync(true, true);
        await using var held = await f.OpenHeldAsync(); await f.MutateAsync(change);
        var denied = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => held.AcquireAsync());
        Assert.Equal(409, denied.StatusCode); Assert.Equal("artimation.schedule.actor.denied", denied.Code); await f.AssertNoRunAsync();
    }
    [Theory]
    [InlineData("user")]
    [InlineData("membership")]
    [InlineData("role-remap")]
    public async Task DirectMemberRequiresFreshActiveMembershipInsteadOfStoredContext(string change)
    {
        await using var f = await ArtimationStoredActorAuthorityFixture.CreateAsync();
        await using var held = await f.OpenHeldAsync(); await f.MutateAsync(change);
        var denied = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => held.AcquireAsync());
        Assert.Equal(409, denied.StatusCode); await f.AssertNoRunAsync();
    }
    [Theory]
    [InlineData("grant-revoked")]
    [InlineData("relationship-revoked")]
    [InlineData("role-remap")]
    public async Task FinalBeforeCommitValidationRejectsRevocationAfterInitialAuthorityWasReturned(string change)
    {
        await using var f = await ArtimationStoredActorAuthorityFixture.CreateAsync(true);
        await using var held = await f.OpenHeldAsync(); var lease = await held.AcquireAsync(); await f.MutateAsync(change);
        Assert.True(lease.Context.HasPermission(P.Collection.Collect));
        var denied = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => lease.RequireForCommitAsync());
        Assert.Equal(409, denied.StatusCode); await f.AssertNoRunAsync();
    }
    [Fact]
    public async Task FinalValidationRejectsPermissionMappingDeletionAndClockExpiryWithoutAnyNewRun()
    {
        await using var f = await ArtimationStoredActorAuthorityFixture.CreateAsync(true);
        await using var held = await f.OpenHeldAsync(); var lease = await held.AcquireAsync();
        f.Time.Now = f.Time.Now.AddDays(1);
        var expired = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => lease.RequireForCommitAsync()); Assert.Equal(409, expired.StatusCode);
        f.Time.Now = f.Time.Now.AddDays(-1); await f.RemovePermissionAsync(P.Collection.Collect);
        var removed = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => lease.RequireForCommitAsync()); Assert.Equal(409, removed.StatusCode);
        await f.AssertNoRunAsync();
    }
    [Fact]
    public async Task AddedPermissionCannotAugmentPreviouslyReturnedImmutableContext()
    {
        await using var f = await ArtimationStoredActorAuthorityFixture.CreateAsync(); await using var held = await f.OpenHeldAsync();
        var lease = await held.AcquireAsync(); Assert.False(lease.Context.HasPermission(ArtyPermissions.Calendar.View));
        await using (var db = f.Source.OpenControl())
        {
            var permission = new Permission { Name = ArtyPermissions.Calendar.View, Module = "Calendar", Description = "Added after capture" };
            db.Permissions.Add(permission); db.RolePermissions.Add(new RolePermission { RoleId = f.RoleId, PermissionId = permission.Id }); await db.SaveChangesAsync();
        }
        await lease.RequireForCommitAsync(); Assert.False(lease.Context.HasPermission(ArtyPermissions.Calendar.View)); await f.AssertNoRunAsync();
    }
    [Fact]
    public async Task OriginalOrganizationWideGrantNarrowingToTheSameSelectedAssessmentStillDeniesFutureTimerAuthority()
    {
        await using var f = await ArtimationStoredActorAuthorityFixture.CreateAsync(true, selectedAssessment: true);
        var stored = await f.Management.Db.ArtimationRunScheduleVersions.AsNoTracking().SingleAsync();
        Assert.Equal(f.Assessment, stored.AssessmentId); Assert.Null(stored.AuthorizerAssessmentId);
        await using var held = await f.OpenHeldAsync(); await held.AcquireAsync();
        await using (var db = f.Source.OpenControl())
        {
            (await db.ThirdPartyAccessGrants.SingleAsync(value => value.Id == f.Current.AccessGrantId)).AssessmentId = f.Assessment;
            await db.SaveChangesAsync();
            // Current scope still permits this selected assessment for a new foreground operation.
            var current = await ArtimationPersistedActorAuthorityReader.ReadAtAsync(db,
                new(f.Current.UserId, f.Current.ActorOrganizationId!.Value, f.Source.Target, f.Assessment,
                    f.Current.AccessPath.ToString(), f.Current.Designation?.ToString(), f.Current.AccessGrantId), f.Time.Now.UtcDateTime);
            Assert.NotNull(current); Assert.Equal(f.Assessment, current.AssessmentId);
        }
        var denied = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => held.Actor!.RequireForCommitAsync());
        Assert.Equal(409, denied.StatusCode); await f.AssertNoRunAsync();
    }
    [Fact]
    public async Task ScopedCreatorProvenanceSurvivesResumeByAnotherAuthorizedActorAndRemainsTheTimerAuthorizer()
    {
        await using var f = await ArtimationStoredActorAuthorityFixture.CreateAsync(true, selectedAssessment: true, scopedGrant: true);
        var initial = await f.Management.Db.ArtimationRunScheduleVersions.AsNoTracking().SingleAsync();
        Assert.Equal(f.Assessment, initial.AuthorizerAssessmentId); Assert.Equal(f.Assessment, initial.AssessmentId);
        var paused = await f.Management.Service.PauseAsync(f.Management.Db, f.Source.Target,
            new(f.Schedule.Id, f.Schedule.ConcurrencyToken), f.Current);
        var resumed = await f.Management.Service.ResumeAsync(f.Management.Db, f.Source.Target,
            new(paused.Id, paused.ConcurrencyToken), f.Management.Current);
        Assert.Equal(f.Schedule.Version, resumed.Version);
        await using var held = await f.OpenHeldAsync(); var lease = await held.AcquireAsync();
        Assert.Equal(f.Current.ActorOrganizationId, lease.Context.ActorOrganizationId);
        Assert.Equal(f.Current.AccessGrantId, lease.Context.AccessGrantId); Assert.Equal(f.Assessment, lease.Context.AssessmentId);
        await lease.RequireForCommitAsync(); Assert.Empty(await held.Db.ArtimationJobs.ToArrayAsync());
        Assert.Equal(initial.AuthorizerAssessmentId, (await held.Db.ArtimationRunScheduleVersions.AsNoTracking().SingleAsync()).AuthorizerAssessmentId);
    }
    [Theory]
    [InlineData("connection")]
    [InlineData("publication")]
    [InlineData("actor")]
    public async Task DisposedProofCannotAuthorizeOrBeReusedForCommit(string proof)
    {
        await using var f = await ArtimationStoredActorAuthorityFixture.CreateAsync(); await using var held = await f.OpenHeldAsync();
        ArtimationStoredActorAuthorityException denied;
        if (proof == "actor")
        {
            var lease = await held.AcquireAsync(); await lease.DisposeAsync();
            denied = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => lease.RequireForCommitAsync());
        }
        else
        {
            if (proof == "connection") await held.Connection.DisposeAsync(); else await held.Publication.DisposeAsync();
            denied = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => held.AcquireAsync());
        }
        Assert.Equal(503, denied.StatusCode); await f.AssertNoRunAsync();
    }
    [Fact]
    public async Task UnavailableSentinelAndUnavailableCentralScopeDenyWithoutHumanTokenOrPersistence()
    {
        await using var f = await ArtimationStoredActorAuthorityFixture.CreateAsync(); await using var held = await f.OpenHeldAsync();
        var sentinel = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => held.AcquireAsync(ArtimationStoredActorAuthorityUnavailable.Instance));
        Assert.Equal(503, sentinel.StatusCode);
        var outage = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => held.AcquireAsync(new ArtimationStoredActorAuthority(new Outage(), f.Time)));
        Assert.Equal(503, outage.StatusCode); Assert.Equal("artimation.schedule.actor.authority_unavailable", outage.Code); await f.AssertNoRunAsync();
    }
    [Theory]
    [InlineData("wrong-target", 503)]
    [InlineData("wrong-version", 409)]
    [InlineData("wrong-seal", 409)]
    public async Task ExactPersistedScheduleSelectionCannotBeReplacedByArbitraryIdentity(string changed, int status)
    {
        await using var f = await ArtimationStoredActorAuthorityFixture.CreateAsync(); await using var held = await f.OpenHeldAsync();
        var error = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => f.Authority.AcquireAsync(held.Db,
            changed == "wrong-target" ? f.Source.ForeignTarget : f.Source.Target, f.Schedule.Id,
            changed == "wrong-version" ? Guid.NewGuid() : f.Schedule.Version.Id,
            changed == "wrong-seal" ? new string('a', 64) : f.Schedule.Version.Fingerprint, held.Connection, held.Publication));
        Assert.Equal(status, error.StatusCode); await f.AssertNoRunAsync();
    }
    [Fact]
    public async Task CanceledSelectionDoesNotReturnAuthorityOrWriteAnyExecution()
    {
        await using var f = await ArtimationStoredActorAuthorityFixture.CreateAsync(); await using var held = await f.OpenHeldAsync();
        using var canceled = new CancellationTokenSource(); canceled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Authority.AcquireAsync(held.Db, f.Source.Target,
            f.Schedule.Id, f.Schedule.Version.Id, f.Schedule.Version.Fingerprint, held.Connection, held.Publication, canceled.Token));
        await f.AssertNoRunAsync();
    }
    [Theory]
    [InlineData(P.Script.Execute)]
    [InlineData(P.Script.View)]
    public async Task GenuinePublishedScriptPlanRequiresCurrentConditionalExecuteAndViewBeforeAnyNewWork(string removed)
    {
        await using var script = await ArtimationProviderScriptRuntimeFixture.CreateAsync();
        var source = script.Manual.Source; var permissions = new HashSet<string>(script.Manual.Current.Permissions, StringComparer.Ordinal)
            { P.Schedule.Manage, P.Script.Execute, P.Script.View };
        var current = script.Manual.Current with { Permissions = permissions };
        var roleId = Guid.NewGuid();
        await ArtimationStoredActorAuthorityFixture.SeedHumanAsync(source, current, roleId, Guid.NewGuid(), Guid.NewGuid(), script.Clock.Now.UtcDateTime);
        var binding = await script.Db.ArtimationExecutionBindings.AsNoTracking().SingleAsync();
        var selection = new ArtimationRunScheduleSelection(binding.ArtifactDefinitionId, binding.ArtifactDefinitionVersionId,
            script.Connection.ConnectionId, script.Connection.ConnectionVersionId, InitialVariablesJson: """{"tenant":"synthetic-data"}""");
        var draft = new ArtimationRunScheduleDraft("Governed script timer intent", selection,
            new(script.Clock.Now.UtcDateTime.AddDays(1), "UTC", "FREQ=DAILY"));
        var service = new ArtimationRunScheduleService(source.Authority, new ArtimationPublishedRecipeAdmissionResolver(source.Control, script.Tenants), script.Clock);
        var schedule = await service.CreateAsync(script.Db, script.Target, new("script-authorizer", draft), current);
        var jobs = await script.Db.ArtimationJobs.CountAsync(); var admissions = await script.Db.ArtimationRunAdmissions.CountAsync();
        await using var db = source.Open();
        await using var connection = await source.Authority.AcquireAsync(db, script.Target, schedule.Version.ConnectionId,
            schedule.Version.ConnectionVersionId, schedule.Version.ConnectionFingerprint);
        await using var publication = await new ArtimationPublishedRecipeAdmissionResolver(source.Control, script.Tenants)
            .AcquireAsync(db, script.Target, selection.ArtifactDefinitionId, selection.ArtifactDefinitionVersionId, connection);
        await using (var central = source.OpenControl())
        {
            central.RolePermissions.Remove(await central.RolePermissions.Include(value => value.Permission)
                .SingleAsync(value => value.RoleId == roleId && value.Permission.Name == removed)); await central.SaveChangesAsync();
        }
        var denied = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => new ArtimationStoredActorAuthority(source.Control, script.Clock)
            .AcquireAsync(db, script.Target, schedule.Id, schedule.Version.Id, schedule.Version.Fingerprint, connection, publication));
        Assert.Equal(409, denied.StatusCode); Assert.Equal(jobs, await script.Db.ArtimationJobs.CountAsync());
        Assert.Equal(admissions, await script.Db.ArtimationRunAdmissions.CountAsync()); Assert.Single(await db.ArtimationRunScheduleAudits.ToArrayAsync());
    }
    private sealed class Outage : IArtimationConnectionControlPlaneScopeFactory
    {
        public Task<ArtimationConnectionControlPlaneScope> OpenAsync(CancellationToken cancellationToken = default) =>
            throw new ArtimationConnectionAuthorityUnavailableException();
    }
}
