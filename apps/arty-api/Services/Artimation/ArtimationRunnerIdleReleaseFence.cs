using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Services.Artimation;

internal static class ArtimationRunnerIdleReleaseFence
{
    internal static async Task<ArtimationRunnerRegistration> RequireAsync(ArtyDbContext db,Guid instance,CancellationToken ct)
    {
        if (instance==Guid.Empty || db.Database.IsRelational() && db.Database.CurrentTransaction is null)
            throw Denied("release_transaction_required");
        var runner=db.Database.IsRelational()?await db.ArtimationRunnerRegistrations.FromSqlInterpolated(
            $"SELECT * FROM artimation_runner_registrations WHERE \"RunnerInstanceId\"={instance} FOR UPDATE").SingleOrDefaultAsync(ct):
            await db.ArtimationRunnerRegistrations.SingleOrDefaultAsync(value=>value.RunnerInstanceId==instance,ct);
        if(runner is null || !runner.IsEnabled)throw Denied("release_registration_unavailable");
        // Expiry is not proof that native work stopped. Retain this fence for every unreleased purpose.
        if(await db.ArtimationRunnerCapacityLeases.AsNoTracking().AnyAsync(value=>value.RunnerInstanceId==instance && value.ReleasedAtUtc==null,ct))
            throw Denied("release_capacity_pending");
        return runner;
    }
    private static ArtimationRunnerWorkloadException Denied(string code)=>new(409,"artimation.deployment."+code,"Runner release requires exclusive idle capacity authority.");
}