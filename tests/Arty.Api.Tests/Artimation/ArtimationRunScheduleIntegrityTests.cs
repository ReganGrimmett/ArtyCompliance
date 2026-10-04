using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scheduling;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Xunit;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunScheduleIntegrityTests
{
    [Theory]
    [InlineData("name")]
    [InlineData("policy")]
    [InlineData("zone")]
    [InlineData("anchor")]
    [InlineData("end")]
    [InlineData("variables")]
    [InlineData("authorizer-scope")]
    [InlineData("misfire")]
    [InlineData("overlap")]
    [InlineData("recipe-hash")]
    [InlineData("owner")]
    public async Task NewlyImportedVersionWithChangedWholePolicyAndStaleSealFailsClosed(string field)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync(); var original = await f.CreateScheduleAsync();
        f.Db.ChangeTracker.Clear();
        var root = await f.Db.ArtimationRunSchedules.SingleAsync();
        var stored = await f.Db.ArtimationRunScheduleVersions.AsNoTracking().SingleAsync();
        // Import a new immutable row; existing history is never mutated. Seal the unmodified version2 before corrupting its policy.
        var imported = JsonSerializer.Deserialize<ArtimationRunScheduleVersion>(JsonSerializer.Serialize(stored))!;
        imported.Id = Guid.NewGuid(); imported.VersionNumber = 2; imported.Schedule = root;
        imported.Fingerprint = ArtimationRunScheduleFingerprint.Compute(imported);
        switch (field)
        {
            case "authorizer-scope": imported.AuthorizerAssessmentId = Guid.NewGuid(); break;
            case "name": imported.Name = "Different approved intent"; break;
            case "policy": imported.MaxAttempts = 5; break;
            case "zone": imported.TimeZoneId = "America/New_York"; break;
            case "anchor": imported.AnchorUtc = imported.AnchorUtc.AddHours(1); break;
            case "end": imported.EndsAtUtc = imported.AnchorUtc.AddDays(3); break;
            case "variables": imported.InitialVariablesJson = "{\"untrusted\":\"different-data\"}"; break;
            case "misfire": imported.MisfirePolicy = "CatchUpBounded"; imported.MaximumCatchUpOccurrences = 2; break;
            case "overlap": imported.OverlapPolicy = "AllowBounded"; imported.MaximumConcurrentRuns = 2; break;
            case "recipe-hash": imported.RecipeFingerprint = new string('f', 64); break;
            case "owner": imported.RecipeOwnerOrganizationId = Guid.NewGuid(); break;
        }
        root.CurrentVersionNumber = 2; root.ConcurrencyToken = Guid.NewGuid(); root.UpdatedAtUtc = f.Time.Now.UtcDateTime;
        // The unsupported immutable import still needs the current model's coherent version cursor.
        root.CursorVersionNumber = imported.VersionNumber; root.CursorInitialized = true;
        root.NextOccurrenceUtc = ArtimationRunOccurrenceRules.FirstAtOrAfter(ArtimationRunScheduleService.OccurrenceRecurrence(imported), imported.AnchorUtc);
        root.NextEvaluationAtUtc = root.NextOccurrenceUtc;
        f.Db.ArtimationRunScheduleVersions.Add(imported); f.Db.ArtimationRunScheduleAudits.Add(new()
        {
            ScheduleId = root.Id, Schedule = root, TargetOrganizationId = f.Target, ScheduleVersionId = imported.Id,
            EventType = "VersionPublished", UserId = f.Current.UserId, ActorOrganizationId = f.Target, AccessPath = "DirectMember",
            Fingerprint = imported.Fingerprint, OccurredAtUtc = f.Time.Now.UtcDateTime
        });
        await f.Db.SaveChangesAsync(); f.Db.ChangeTracker.Clear();
        var exception = await Assert.ThrowsAsync<ArtimationRunScheduleException>(() => f.Service.GetAsync(f.Db, f.Target, root.Id, f.Current));
        Assert.Equal("artimation.schedule.immutable_policy_invalid", exception.Code);
        Assert.Equal(original.Version.Fingerprint, (await f.Db.ArtimationRunScheduleVersions.AsNoTracking().SingleAsync(value => value.Id == original.Version.Id)).Fingerprint);
        Assert.Empty(f.Db.ArtimationJobs); Assert.Empty(f.Db.ArtimationRunAdmissions);
    }
    [Theory]
    [InlineData("source")]
    [InlineData("idp")]
    [InlineData("owner")]
    [InlineData("target")]
    public async Task RevokedSourceIdpOrCanonicalOrganizationCannotPublishFutureIntent(string revoked)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync(true);
        await using (var central = f.Manual.Source.OpenControl())
        {
            if (revoked == "source") (await central.ApplicationUserSyncSources.SingleAsync(value => value.Id == f.Manual.Source.SourceId)).ConcurrencyToken = Guid.NewGuid();
            if (revoked == "idp") (await central.OrganizationIdentityProviders.SingleAsync(value => value.Id == f.Manual.Source.IdentityProvider)).IsEnabled = false;
            if (revoked == "owner") (await central.Organizations.SingleAsync(value => value.Id == f.Manual.Owner)).IsActive = false;
            if (revoked == "target") (await central.Organizations.SingleAsync(value => value.Id == f.Target)).IsActive = false;
            await central.SaveChangesAsync();
        }
        var exception = await Record.ExceptionAsync(() => f.CreateScheduleAsync());
        Assert.True(exception is ArtimationPolicyException or ArtimationRunAdmissionException);
        Assert.Empty(f.Db.ArtimationRunSchedules); Assert.Empty(f.Db.ArtimationRunScheduleAudits); Assert.Empty(f.Db.ArtimationJobs);
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }
    [Theory]
    [InlineData("service")]
    [InlineData("cloud")]
    [InlineData("destination")]
    public async Task ValidLegacyConnectionStillMustAuthorizeExactRecipeServiceCloudAndDestinations(string mismatch)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        var connections = f.Manual.Source.Connections();
        var root = await connections.CreateAsync(new(f.Target, "mismatched-calendar", mismatch == "service" ? "other.service" : "microsoft.graph", f.Manual.Source.Actor));
        var version = await connections.PublishVersionAsync(new(root.Id, root.ConcurrencyToken,
            new(mismatch == "cloud" ? "GCC" : "Commercial", "None", null,
                mismatch == "destination" ? new[] { "example.com" } : new[] { "graph.microsoft.com" }, [], [], [], "{}"), f.Manual.Source.Actor));
        f.Db.ChangeTracker.Clear();
        var draft = f.Draft with { Selection = f.Draft.Selection with { ConnectionId = version.ConnectionId, ConnectionVersionId = version.ConnectionVersionId } };
        var exception = await Assert.ThrowsAsync<ArtimationRunScheduleException>(() => f.CreateScheduleAsync(draft: draft));
        Assert.Equal("artimation.schedule.connection_mismatch", exception.Code);
        Assert.Empty(f.Db.ArtimationRunSchedules); Assert.Empty(f.Db.ArtimationJobs); Assert.False(f.Db.ChangeTracker.HasChanges());
    }
    [Theory]
    [InlineData(false, P.Script.Execute)]
    [InlineData(false, P.Script.View)]
    [InlineData(true, P.Script.Execute)]
    [InlineData(true, P.Script.View)]
    public async Task GenuineGovernedScriptPlanNeedsConditionalPermissionBeforeAnyScheduleWrite(bool provider, string permission)
    {
        await using var script = await ArtimationProviderScriptRuntimeFixture.CreateAsync(provider);
        var source = script.Manual.Source;
        var binding = await script.Db.ArtimationExecutionBindings.AsNoTracking().SingleAsync();
        var selection = new ArtimationRunScheduleSelection(binding.ArtifactDefinitionId, binding.ArtifactDefinitionVersionId,
            script.Connection.ConnectionId, script.Connection.ConnectionVersionId);
        var draft = new ArtimationRunScheduleDraft("Governed script schedule", selection,
            new(new DateTime(2026, 10, 5, 12, 0, 0, DateTimeKind.Utc), "UTC", "FREQ=DAILY"));
        var permissions = new HashSet<string>(script.Manual.Current.Permissions, StringComparer.Ordinal)
            { P.Schedule.Manage, P.Automation.View, P.Script.Execute, P.Script.View };
        permissions.Remove(permission);
        var current = script.Manual.Current with { Permissions = permissions };
        var service = new ArtimationRunScheduleService(source.Authority, new ArtimationPublishedRecipeAdmissionResolver(source.Control, script.Tenants), script.Clock);
        var existingJobs = await script.Db.ArtimationJobs.CountAsync(); var existingAudits = await script.Db.ArtimationAuditEvents.CountAsync();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CreateAsync(script.Db, script.Target, new("governed-script", draft), current));
        Assert.Empty(script.Db.ArtimationRunSchedules); Assert.Empty(script.Db.ArtimationRunScheduleVersions); Assert.Empty(script.Db.ArtimationRunScheduleAudits);
        Assert.Equal(existingJobs, await script.Db.ArtimationJobs.CountAsync()); Assert.Equal(existingAudits, await script.Db.ArtimationAuditEvents.CountAsync());
        Assert.False(script.Db.ChangeTracker.HasChanges());
    }
    [Theory]
    [InlineData("bad-json")]
    [InlineData("legacy-variables")]
    [InlineData("timeout")]
    [InlineData("attempts")]
    [InlineData("retry-delay")]
    public async Task InvalidExecutionInputsDoNotBecomeSavedScheduleAuthority(string invalid)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync(); var selection = f.Draft.Selection;
        selection = invalid switch
        {
            "bad-json" => selection with { InitialVariablesJson = "{" },
            "legacy-variables" => selection with { InitialVariablesJson = "{\"callerTenant\":\"data\"}" },
            "timeout" => selection with { TimeoutSeconds = 601 },
            "attempts" => selection with { MaxAttempts = 6 },
            _ => selection with { RetryBaseDelaySeconds = 4 }
        };
        var exception = await Record.ExceptionAsync(() => f.CreateScheduleAsync(draft: f.Draft with { Selection = selection }));
        Assert.True(exception is ArtimationRunScheduleException { StatusCode: 400 } or ArtimationJobTenantException { StatusCode: 400 });
        Assert.Empty(f.Db.ArtimationRunSchedules); Assert.Empty(f.Db.ArtimationRunScheduleAudits); Assert.Empty(f.Db.ArtimationJobs);
    }
}