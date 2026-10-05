using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtimationActionInvocation> ArtimationActionInvocations =>
        Set<ArtimationActionInvocation>();

    public DbSet<ArtimationInvocationEvent> ArtimationInvocationEvents =>
        Set<ArtimationInvocationEvent>();

    private void EnforceArtimationInvocationHistoryInvariants()
    {
        if (ChangeTracker.Entries<ArtimationInvocationEvent>().Any(entry =>
                entry.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Artimation invocation events are append only.");

        var events = ChangeTracker.Entries<ArtimationInvocationEvent>()
            .Where(entry => entry.State == EntityState.Added).Select(entry => entry.Entity).ToArray();
        var invocations = ChangeTracker.Entries<ArtimationActionInvocation>().ToArray();

        foreach (var item in events)
        {
            var owner = invocations.SingleOrDefault(entry => entry.Entity.Id == item.InvocationId);
            if (owner is null ||
                (item.SequenceNumber == 1
                    ? owner.State != EntityState.Added || item.State != ArtimationInvocationStates.Running
                    : item.SequenceNumber != 2 || owner.State != EntityState.Modified ||
                        !ArtimationInvocationStates.IsTerminal(item.State)) ||
                item.State != owner.Entity.State ||
                item.OutcomeFingerprint != owner.Entity.OutcomeFingerprint)
                throw new InvalidOperationException("Invocation events require their matching state transition.");
        }

        foreach (var entry in invocations)
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.State != ArtimationInvocationStates.Running ||
                    entry.Entity.CompletedAtUtc.HasValue || entry.Entity.OutputsJson is not null ||
                    entry.Entity.AdmittedNotAfterUtc.HasValue && (entry.Entity.AdmittedNotAfterUtc.Value.Kind != DateTimeKind.Utc || entry.Entity.AdmittedNotAfterUtc <= entry.Entity.StartedAtUtc) ||
                    entry.Entity.OutcomeFingerprint is not null ||
                    events.Count(item => item.InvocationId == entry.Entity.Id && item.SequenceNumber == 1) != 1)
                    throw new InvalidOperationException("A new invocation requires exactly one start event.");
                continue;
            }

            if (entry.State == EntityState.Deleted)
                throw new InvalidOperationException("Artimation action invocations cannot be deleted.");

            if (entry.State != EntityState.Modified)
                continue;

            var originalState = entry.Property(value => value.State).OriginalValue;
            if (ArtimationInvocationStates.IsTerminal(originalState))
                throw new InvalidOperationException("Terminal invocation outcomes are immutable.");

            if (originalState != ArtimationInvocationStates.Running ||
                !ArtimationInvocationStates.IsTerminal(entry.Entity.State))
                throw new InvalidOperationException("Invocation state transition is not permitted.");

            foreach (var property in new[]
            {
                nameof(ArtimationActionInvocation.JobId),
                nameof(ArtimationActionInvocation.AttemptId),
                nameof(ArtimationActionInvocation.InvocationKey),
                nameof(ArtimationActionInvocation.FramePath),
                nameof(ArtimationActionInvocation.NodeId),
                nameof(ArtimationActionInvocation.ActionType),
                nameof(ArtimationActionInvocation.ActionVersion),
                nameof(ArtimationActionInvocation.PlanFingerprint),
                nameof(ArtimationActionInvocation.InputFingerprint),
                nameof(ArtimationActionInvocation.InputsJson),
                nameof(ArtimationActionInvocation.StartedAtUtc),
                nameof(ArtimationActionInvocation.AdmittedNotAfterUtc)
            })
            {
                if (entry.Property(property).IsModified)
                    throw new InvalidOperationException("Invocation identity is immutable.");
            }

            if (!entry.Entity.CompletedAtUtc.HasValue ||
                entry.Entity.CompletedAtUtc < entry.Entity.StartedAtUtc ||
                events.Count(item => item.InvocationId == entry.Entity.Id && item.SequenceNumber == 2) != 1)
                throw new InvalidOperationException("A terminal invocation requires one matching outcome event and a valid time.");
        }
    }
}
