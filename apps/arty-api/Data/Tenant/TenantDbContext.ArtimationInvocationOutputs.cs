using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtimationInvocationOutputStage> ArtimationInvocationOutputStages => Set<ArtimationInvocationOutputStage>();
    public DbSet<ArtimationInvocationOutputPart> ArtimationInvocationOutputParts => Set<ArtimationInvocationOutputPart>();
    public DbSet<ArtimationInvocationOutputStageReceipt> ArtimationInvocationOutputStageReceipts => Set<ArtimationInvocationOutputStageReceipt>();

    private void EnforceArtimationInvocationOutputHistory()
    {
        var stageEntries = ChangeTracker.Entries<ArtimationInvocationOutputStage>().ToArray();
        var partEntries = ChangeTracker.Entries<ArtimationInvocationOutputPart>().ToArray();
        var receiptEntries = ChangeTracker.Entries<ArtimationInvocationOutputStageReceipt>().ToArray();
        var verifiedParents = new HashSet<Guid>();
        var persistedPartStages = new Dictionary<Guid, ArtimationInvocationOutputStage>();
        void RequireParent(ArtimationInvocationOutputStage stage)
        {
            if (verifiedParents.Add(stage.Id)) ArtimationInvocationOutputStageReader.RequireNewPersistedParent(this, stage);
        }
        if (stageEntries.Any(value => value.State == EntityState.Deleted) ||
            partEntries.Any(value => value.State is EntityState.Modified or EntityState.Deleted) ||
            receiptEntries.Any(value => value.State is EntityState.Modified or EntityState.Deleted))
            throw InvalidOutputHistory();

        foreach (var entry in stageEntries.Where(value => value.State is EntityState.Added or EntityState.Modified))
        {
            var stage = entry.Entity;
            if (entry.State == EntityState.Modified)
            {
                if (ArtimationInvocationOutputStageStates.IsTerminal(entry.Property(value => value.State).OriginalValue))
                    throw InvalidOutputHistory();
                foreach (var property in entry.Properties.Where(value => value.IsModified))
                    if (property.Metadata.Name is not (nameof(ArtimationInvocationOutputStage.State) or
                        nameof(ArtimationInvocationOutputStage.ProviderSessionId) or nameof(ArtimationInvocationOutputStage.UpdatedAtUtc) or
                        nameof(ArtimationInvocationOutputStage.CompletedAtUtc) or nameof(ArtimationInvocationOutputStage.ConcurrencyToken)))
                        throw InvalidOutputHistory();
            }
            _ = ArtimationInvocationOutputStageReader.ReadStage(stage);
            if (stage.ConcurrencyToken == Guid.Empty || !ArtimationInvocationOutputStageStates.IsKnown(stage.State) ||
                (stage.ProviderSessionId is { } session && (string.IsNullOrWhiteSpace(session) || session.Length > 512 ||
                    session.Any(char.IsControl) || Uri.TryCreate(session, UriKind.Absolute, out _))))
                throw InvalidOutputHistory();
            if (entry.State == EntityState.Added)
            {
                if (stage.State != ArtimationInvocationOutputStageStates.Created || stage.ProviderSessionId is not null ||
                    stage.UpdatedAtUtc.HasValue || stage.CompletedAtUtc.HasValue)
                    throw InvalidOutputHistory();
                RequireParent(stage);
                continue;
            }
            var before = entry.Property(value => value.State).OriginalValue;

            if (before != stage.State && !ArtimationInvocationOutputStageStates.CanTransition(before, stage.State) ||
                before == stage.State && before is not (ArtimationInvocationOutputStageStates.Uploading or ArtimationInvocationOutputStageStates.Completing) ||
                !stage.UpdatedAtUtc.HasValue || stage.UpdatedAtUtc != ArtimationInvocationOutputRules.Microseconds(stage.UpdatedAtUtc.Value) ||
                stage.UpdatedAtUtc < stage.AdmittedAtUtc ||
                entry.Property(value => value.UpdatedAtUtc).OriginalValue is { } previous && stage.UpdatedAtUtc < previous ||
                !ArtimationInvocationOutputStageStates.IsTerminal(stage.State) && stage.UpdatedAtUtc >= stage.ExpiresAtUtc ||
                stage.State == ArtimationInvocationOutputStageStates.Expired && stage.UpdatedAtUtc < stage.ExpiresAtUtc ||
                stage.ConcurrencyToken == entry.Property(value => value.ConcurrencyToken).OriginalValue)
                throw InvalidOutputHistory();
            if (entry.Property(value => value.ProviderSessionId).IsModified &&
                !(before == ArtimationInvocationOutputStageStates.Created && stage.State == ArtimationInvocationOutputStageStates.Uploading &&
                  entry.Property(value => value.ProviderSessionId).OriginalValue is null && stage.ProviderSessionId is not null))
                throw InvalidOutputHistory();
            if (stage.State is ArtimationInvocationOutputStageStates.Uploading or ArtimationInvocationOutputStageStates.Completing or
                    ArtimationInvocationOutputStageStates.Quarantined && stage.ProviderSessionId is null)
                throw InvalidOutputHistory();
            if (ArtimationInvocationOutputStageStates.IsTerminal(stage.State))
            {
                if (!stage.CompletedAtUtc.HasValue || stage.CompletedAtUtc != stage.UpdatedAtUtc) throw InvalidOutputHistory();
            }
            else if (stage.CompletedAtUtc.HasValue) throw InvalidOutputHistory();
            if (stage.State == ArtimationInvocationOutputStageStates.Quarantined &&
                receiptEntries.Count(value => value.State == EntityState.Added && value.Entity.StageId == stage.Id) != 1)
                throw InvalidOutputHistory();
        }

        foreach (var entry in partEntries.Where(value => value.State == EntityState.Added))
        {
            var part = entry.Entity;
            if (part.Id == Guid.Empty) throw InvalidOutputHistory();

            if (!persistedPartStages.TryGetValue(part.StageId, out var stage))
            {
                stage = ArtimationInvocationOutputStages.AsNoTracking().SingleOrDefault(value => value.Id == part.StageId)
                    ?? throw InvalidOutputHistory();
                persistedPartStages.Add(part.StageId, stage);
            }
            _ = ArtimationInvocationOutputStageReader.ReadStage(stage);
            ArtimationInvocationOutputRules.ValidatePart(stage.PartSizeBytes, part.PartNumber, part.FileSizeBytes, part.Sha256Hex, part.ProviderETag);
            var pending = stageEntries.SingleOrDefault(value => value.Entity.Id == part.StageId);
            if (part.TargetOrganizationId != stage.TargetOrganizationId || stage.State != ArtimationInvocationOutputStageStates.Uploading ||
                pending is not null && pending.Entity.State != ArtimationInvocationOutputStageStates.Uploading ||
                part.RecordedAtUtc != ArtimationInvocationOutputRules.Microseconds(part.RecordedAtUtc) ||
                part.RecordedAtUtc < stage.AdmittedAtUtc || part.RecordedAtUtc >= stage.ExpiresAtUtc)
                throw InvalidOutputHistory();
            RequireParent(stage);
            var remaining = stage.ExpectedBytes - (part.PartNumber - 1L) * stage.PartSizeBytes;
            if (remaining <= 0 || part.FileSizeBytes != Math.Min(remaining, stage.PartSizeBytes))
                throw InvalidOutputHistory();
        }

        foreach (var entry in receiptEntries.Where(value => value.State == EntityState.Added))
        {
            var receipt = entry.Entity;
            var stageEntry = stageEntries.SingleOrDefault(value => value.Entity.Id == receipt.StageId);
            if (stageEntry is null || stageEntry.State != EntityState.Modified ||
                stageEntry.Property(value => value.State).OriginalValue != ArtimationInvocationOutputStageStates.Completing ||
                stageEntry.Entity.State != ArtimationInvocationOutputStageStates.Quarantined)
                throw InvalidOutputHistory();
            RequireParent(stageEntry.Entity);
            _ = ArtimationInvocationOutputStageReader.ValidateReceipt(stageEntry.Entity, receipt);
            _storageAdmissionScope?.RequireStageCompletion(stageEntry.Entity, receipt);
            var parts = ArtimationInvocationOutputParts.AsNoTracking().Where(value => value.StageId == receipt.StageId)
                .OrderBy(value => value.PartNumber).ToArray();
            var count = stageEntry.Entity.PartCount;
            ArtimationInvocationOutputStageReader.ValidatePartCoverage(stageEntry.Entity, parts, receipt.VerifiedAtUtc);
            if (receipt.PartsFingerprint != ArtimationInvocationOutputStageReader.ComputePartsFingerprint(stageEntry.Entity, parts))
                throw InvalidOutputHistory();
            if (parts.Length != count || parts.Select(value => value.PartNumber).Where((number, index) => number != index + 1).Any() ||
                parts.Sum(value => value.FileSizeBytes) != stageEntry.Entity.ExpectedBytes ||
                parts.Any(value => value.RecordedAtUtc > receipt.VerifiedAtUtc))
                throw InvalidOutputHistory();
        }
    }

    private static InvalidOperationException InvalidOutputHistory() =>
        new("Artimation invocation output admission, parts and verified receipts require immutable matching provenance and monotonic transfer history.");
}