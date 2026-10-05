using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtimationRecordingSession> ArtimationRecordingSessions => Set<ArtimationRecordingSession>();

    private void EnforceArtimationRecordingHistoryInvariants()
    {
        EnforceLiveRecordingHistory();
        foreach (var entry in ChangeTracker.Entries<ArtimationRecordingSession>())
        {
            if (entry.State == EntityState.Deleted) throw RecordingHistoryInvalid();
            if (entry.State != EntityState.Modified) continue;
            var old = (ArtimationRecordingSession)entry.OriginalValues.ToObject();
            var current = entry.Entity;
            var mutable = new HashSet<string>(StringComparer.Ordinal)
            {
                nameof(current.SnapshotJson), nameof(current.SnapshotFingerprint), nameof(current.ConcurrencyToken),
                nameof(current.State), nameof(current.CompiledRecipeJson), nameof(current.UpdatedAtUtc), nameof(current.LiveRequested)
            };
            if (entry.Properties.Any(property => property.IsModified && !mutable.Contains(property.Metadata.Name)) ||
                old.State != "Recording" || current.State is not ("Recording" or "Completed" or "Cancelled") ||
                current.ConcurrencyToken == old.ConcurrencyToken || current.UpdatedAtUtc < old.UpdatedAtUtc)
                throw RecordingHistoryInvalid();
            var before = JsonSerializer.Deserialize<ArtimationRecordingSnapshot>(old.SnapshotJson) ?? throw RecordingHistoryInvalid();
            var after = JsonSerializer.Deserialize<ArtimationRecordingSnapshot>(current.SnapshotJson) ?? throw RecordingHistoryInvalid();
            if (entry.Property(nameof(current.LiveRequested)).IsModified &&
                (old.LiveRequested || !current.LiveRequested || before.Entries.Count != 0 || after.Entries.Count != 0 || current.State != "Recording")) throw RecordingHistoryInvalid();
            if (ArtimationFingerprint.ComputeObject(before.Context) != ArtimationFingerprint.ComputeObject(after.Context) ||
                before.Entries.Count > after.Entries.Count || after.Entries.Count > before.Entries.Count + 1 ||
                before.Entries.Where((value, index) => ArtimationFingerprint.ComputeObject(value) !=
                    ArtimationFingerprint.ComputeObject(after.Entries[index])).Any() ||
                after.ConcurrencyToken != current.ConcurrencyToken ||
                ArtimationFingerprint.ComputeObject(after) != current.SnapshotFingerprint ||
                after.Stopped != (current.State != "Recording") ||
                (current.State == "Completed" ? current.CompiledRecipeJson is null ||
                    after.CompiledRecipeFingerprint != ArtimationFingerprint.ComputeObject(
                        JsonSerializer.Deserialize<JsonElement>(current.CompiledRecipeJson)) :
                    current.CompiledRecipeJson is not null || after.CompiledRecipeFingerprint is not null))
                throw RecordingHistoryInvalid();
        }
    }

    private static InvalidOperationException RecordingHistoryInvalid() =>
        new("Recorder ownership/context/history is immutable; only bounded append or terminal transition is permitted.");
}