using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Scheduling;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

internal sealed class ArtimationRunScheduleManagementFixture : IAsyncDisposable
{
    internal ArtimationManualAdmissionFixture Manual { get; }
    internal TenantDbContext Db => Manual.Db;
    internal Guid Target => Manual.Target;
    internal ActiveSecurityContext Current { get; }
    internal List<Guid> OwnerScopes { get; } = new();
    internal Clock Time { get; } = new();
    internal ArtimationRunScheduleService Service { get; }
    internal ArtimationRunScheduleDraft Draft => new("Daily governed evidence", new(Manual.Artifact.ArtifactDefinitionId,
        Manual.Artifact.VersionId, Manual.Connection.ConnectionId, Manual.Connection.ConnectionVersionId),
        new(new DateTime(2026, 10, 5, 12, 0, 0, DateTimeKind.Utc), "UTC", "FREQ=DAILY"));
    private ArtimationRunScheduleManagementFixture(ArtimationManualAdmissionFixture manual)
    {
        Manual = manual;
        Current = manual.Current with { Permissions = new HashSet<string>(manual.Current.Permissions.Concat(
            new[] { P.Schedule.Manage, P.Schedule.Pause, P.Schedule.Resume }), StringComparer.Ordinal) };
        Service = new(manual.Source.Authority, new ArtimationPublishedRecipeAdmissionResolver(manual.Source.Control, new Scopes(this)), Time);
    }
    internal static async Task<ArtimationRunScheduleManagementFixture> CreateAsync(bool provider = false) =>
        new(await ArtimationManualAdmissionFixture.CreateAsync(provider));
    internal Task<ArtimationRunScheduleState> CreateScheduleAsync(string key = "daily-evidence", ArtimationRunScheduleDraft? draft = null,
        ActiveSecurityContext? current = null) => Service.CreateAsync(Db, Target, new(key, draft ?? Draft), current ?? Current);
    internal sealed class Clock : TimeProvider
    {
        internal DateTimeOffset Now { get; set; } = new(2026, 10, 4, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }
    internal sealed class Scopes(ArtimationRunScheduleManagementFixture fixture) : IArtimationConnectionRuntimeTenantScopeFactory
    {
        public Task<ArtimationConnectionRuntimeTenantScope> OpenAsync(Guid target, CancellationToken cancellationToken = default)
        {
            fixture.OwnerScopes.Add(target); cancellationToken.ThrowIfCancellationRequested();
            if (target != fixture.Manual.Owner) throw new InvalidOperationException("Unexpected canonical Recipe owner.");
            var db = new TenantDbContext((DbContextOptions<TenantDbContext>)fixture.Manual.RecipeDb.GetService<IDbContextOptions>());
            return Task.FromResult(new ArtimationConnectionRuntimeTenantScope(db, db));
        }
    }
    public ValueTask DisposeAsync() => Manual.DisposeAsync();
}