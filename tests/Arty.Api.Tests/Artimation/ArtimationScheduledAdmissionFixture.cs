using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

internal sealed class ArtimationScheduledAdmissionFixture : IAsyncDisposable
{
    internal ArtimationStoredActorAuthorityFixture Creator { get; }
    internal ArtimationApprovedSourceFixture Source => Creator.Source;
    internal ArtimationRunScheduleState Schedule { get; private set; } = null!;
    internal ArtimationStoredActorAuthorityFixture.Clock Clock => Creator.Time;
    internal IArtimationPublishedRecipeAdmissionResolver Publications => new ArtimationPublishedRecipeAdmissionResolver(Source.Control,
        new ArtimationRunScheduleManagementFixture.Scopes(Creator.Management));
    internal ArtimationRunAdmissionService Service => new(Source.Authority, Publications, new ArtimationJobTenantService(Source.Authority), Creator.Authority, Clock);
    internal AdmitScheduledArtimationRunCommand Command => new(Schedule.Id, Schedule.Version.Id, Schedule.Version.Fingerprint, Schedule.Version.Recurrence.AnchorUtc);
    private ArtimationScheduledAdmissionFixture(ArtimationStoredActorAuthorityFixture creator) => Creator = creator;
    internal static async Task<ArtimationScheduledAdmissionFixture> CreateAsync(bool delegated = false, bool provider = false,
        bool legacy = false, Func<ArtimationRunRecurrence, ArtimationRunRecurrence>? recurrence = null)
    {
        var f = new ArtimationScheduledAdmissionFixture(await ArtimationStoredActorAuthorityFixture.CreateAsync(delegated, provider));
        try
        {
            var draft = f.Creator.Management.Draft;
            if (legacy)
            {
                var service = f.Source.Connections();
                var root = await service.CreateAsync(new(f.Source.Target, "scheduled-none", "microsoft.graph", f.Source.Actor));
                var version = await service.PublishPublicVersionAsync(f.Source.Target, new(root.Id, root.ConcurrencyToken,
                    new("Commercial", "None", null, ["graph.microsoft.com"], [], [], [], "{}"), f.Source.Actor));
                draft = draft with { Selection = draft.Selection with { ConnectionId = root.Id, ConnectionVersionId = version.ConnectionVersionId } };
            }
            draft = draft with { Recurrence = recurrence?.Invoke(draft.Recurrence with { AnchorUtc = f.Clock.Now.UtcDateTime }) ??
                (draft.Recurrence with { AnchorUtc = f.Clock.Now.UtcDateTime }) };
            f.Schedule = await f.Creator.Management.Service.PublishVersionAsync(f.Creator.Management.Db, f.Source.Target,
                new(f.Creator.Schedule.Id, f.Creator.Schedule.ConcurrencyToken, draft), f.Creator.Current);
            if (delegated)
            {
                await using var central = f.Source.OpenControl();
                (await central.ThirdPartyAccessGrants.SingleAsync(value => value.Id == f.Creator.Current.AccessGrantId)).ExpiresAtUtc = f.Clock.Now.UtcDateTime.AddYears(1);
                (await central.OrganizationRelationships.SingleAsync(value => value.Id == f.Creator.RelationshipId)).ExpiresAtUtc = f.Clock.Now.UtcDateTime.AddYears(1);
                await central.SaveChangesAsync();
            }
            return f;
        }
        catch { await f.DisposeAsync(); throw; }
    }
    internal async Task<ArtimationScheduledRunAdmissionResult> AdmitAsync(AdmitScheduledArtimationRunCommand? command = null,
        ArtimationRunAdmissionService? service = null)
    {
        await using var db = Source.Open(); return await (service ?? Service).AdmitScheduledAsync(db, Source.Target, command ?? Command);
    }
    internal async Task AssertCountsAsync(int occurrences, int runs, int additionalScheduleAudits = 0)
    {
        await using var db = Source.Open();
        Assert.Equal(occurrences, await db.ArtimationRunScheduleOccurrences.CountAsync()); Assert.Equal(runs, await db.ArtimationJobs.CountAsync());
        Assert.Equal(runs, await db.ArtimationExecutionBindings.CountAsync()); Assert.Equal(runs, await db.ArtimationRunAdmissions.CountAsync());
        Assert.Equal(runs, await db.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.run.admitted"));
        Assert.Equal(2, await db.ArtimationRunScheduleVersions.CountAsync()); Assert.Equal(2 + additionalScheduleAudits, await db.ArtimationRunScheduleAudits.CountAsync());
    }
    public ValueTask DisposeAsync() => Creator.DisposeAsync();
}