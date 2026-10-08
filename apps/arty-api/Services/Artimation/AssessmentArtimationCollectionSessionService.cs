using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed record AssessmentCollectionSessionItemState(int Ordinal, Guid ArtifactId, Guid? AdmissionId,
    Guid? JobId, string? FailureCode);
public sealed record AssessmentCollectionSessionState(Guid Id, Guid TargetOrganizationId, Guid AssessmentId,
    string State, DateTime ExpiresAtUtc, bool AuthenticationReuseEnabled,
    IReadOnlyList<AssessmentCollectionSessionItemState> Items);

public sealed class AssessmentArtimationCollectionSessionService(TenantDbContext db)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    public async Task<AssessmentCollectionSessionState> BeginAsync(Guid target, Guid assessment, string key,
        IReadOnlyList<Guid> artifactIds, ActiveSecurityContext current, CancellationToken ct = default)
    {
        ArtimationRunAdmissionAuthority.Require(current, target, assessment);
        var normalized = ArtimationOrchestrationRules.NormalizeIdempotencyKey(key);
        var ids = artifactIds?.ToArray() ?? [];
        if (ids.Length is < 2 or > 100 || ids.Any(x => x == Guid.Empty) || ids.Distinct().Count() != ids.Length)
            throw new ArtimationRunAdmissionException(400, "artimation.collection.session.invalid", "A multi-Artifact collection requires distinct selected Artifacts.");
        var ordered = ids.OrderBy(x => x).ToArray();
        var fingerprint = ArtimationFingerprint.ComputeObject(new
        {
            SchemaVersion = 1, TargetOrganizationId = target, AssessmentId = assessment,
            RequestedByUserId = current.UserId, current.ActorOrganizationId, current.AccessPath,
            current.Designation, current.AccessGrantId, ArtifactIds = ordered
        });
        var existing = await db.ArtimationAssessmentCollectionSessions.Include(x => x.Items).AsNoTracking()
            .SingleOrDefaultAsync(x => x.TargetOrganizationId == target && x.AssessmentId == assessment &&
                x.IdempotencyKey == normalized, ct);
        if (existing is not null) return Require(existing, fingerprint, ordered);

        var now = DateTime.UtcNow;
        var session = new ArtimationAssessmentCollectionSession
        {
            TargetOrganizationId = target, AssessmentId = assessment, RequestedByUserId = current.UserId,
            ActorOrganizationId = current.ActorOrganizationId!.Value, AccessPath = current.AccessPath.ToString(),
            Designation = current.Designation?.ToString(), AccessGrantId = current.AccessGrantId,
            IdempotencyKey = normalized, RequestFingerprint = fingerprint, ItemCount = ordered.Length,
            CreatedAtUtc = now, ExpiresAtUtc = now.Add(Lifetime)
        };
        for (var ordinal = 0; ordinal < ordered.Length; ordinal++)
            session.Items.Add(new ArtimationAssessmentCollectionSessionItem
            {
                SessionId = session.Id, TargetOrganizationId = target, Ordinal = ordinal,
                ArtifactId = ordered[ordinal], CreatedAtUtc = now
            });
        db.ArtimationAssessmentCollectionSessions.Add(session);
        await db.SaveChangesAsync(ct);
        return State(session);
    }

    public async Task RecordAsync(Guid target, Guid sessionId, Guid artifactId,
        ArtimationRunAdmissionResult? admission, string? failureCode, CancellationToken ct = default)
    {
        var session = await db.ArtimationAssessmentCollectionSessions.SingleOrDefaultAsync(x =>
            x.Id == sessionId && x.TargetOrganizationId == target, ct) ?? throw InvalidHistory();
        if (session.State != ArtimationAssessmentCollectionSessionStates.Preparing || session.ExpiresAtUtc <= DateTime.UtcNow)
            throw InvalidHistory();
        var item = await db.ArtimationAssessmentCollectionSessionItems.SingleOrDefaultAsync(x =>
            x.SessionId == sessionId && x.TargetOrganizationId == target && x.ArtifactId == artifactId, ct) ?? throw InvalidHistory();
        if (admission is not null)
        {
            if (failureCode is not null) throw InvalidHistory();
            if (item.AdmissionId.HasValue || item.JobId.HasValue || item.FailureCode is not null)
            {
                if (item.AdmissionId != admission.AdmissionId || item.JobId != admission.Job.Id) throw InvalidHistory();
                return;
            }
            item.AdmissionId = admission.AdmissionId;
            item.JobId = admission.Job.Id;
        }
        else
        {
            var normalized = string.IsNullOrWhiteSpace(failureCode) ? "artimation.collection.admission_failed" : failureCode.Trim();
            if (normalized.Length > 160) normalized = normalized[..160];
            if (item.AdmissionId.HasValue || item.JobId.HasValue || item.FailureCode is not null)
            {
                if (item.FailureCode != normalized) throw InvalidHistory();
                return;
            }
            item.FailureCode = normalized;
        }
        item.ConcurrencyToken = Guid.NewGuid();
        await db.SaveChangesAsync(ct);
    }

    public async Task<AssessmentCollectionSessionState> SealAsync(Guid target, Guid sessionId,
        ActiveSecurityContext current, CancellationToken ct = default)
    {
        var session = await db.ArtimationAssessmentCollectionSessions.Include(x => x.Items).SingleOrDefaultAsync(x =>
            x.Id == sessionId && x.TargetOrganizationId == target, ct) ?? throw InvalidHistory();
        ArtimationRunAdmissionAuthority.Require(current, target, session.AssessmentId);
        if (session.RequestedByUserId != current.UserId || session.ActorOrganizationId != current.ActorOrganizationId ||
            session.AccessPath != current.AccessPath.ToString() || session.Designation != current.Designation?.ToString() ||
            session.AccessGrantId != current.AccessGrantId) throw InvalidHistory();
        if (session.State == ArtimationAssessmentCollectionSessionStates.Ready) return State(session);
        if (session.ExpiresAtUtc <= DateTime.UtcNow || session.Items.Count != session.ItemCount ||
            session.Items.Any(x => !x.JobId.HasValue && x.FailureCode is null)) throw InvalidHistory();

        var jobIds = session.Items.Where(x => x.JobId.HasValue).Select(x => x.JobId!.Value).ToArray();
        string? reusePolicy = null;
        Guid? connectionId = null;
        Guid? connectionVersionId = null;
        if (jobIds.Length > 1)
        {
            var bindings = await (from job in db.ArtimationJobs.AsNoTracking()
                join binding in db.ArtimationExecutionBindings.AsNoTracking() on job.ExecutionBindingId equals binding.Id
                join version in db.ArtimationConnectionVersions.AsNoTracking() on binding.ConnectionVersionId equals version.Id
                where jobIds.Contains(job.Id)
                select new { Job = job, Binding = binding, Version = version }).ToArrayAsync(ct);
            if (bindings.Length == jobIds.Length && bindings.All(x =>
                x.Job.CorrelationId == session.Id && x.Job.AssessmentId == session.AssessmentId &&
                x.Binding.TargetOrganizationId == target && x.Binding.AssessmentId == session.AssessmentId &&
                x.Binding.RequestedByUserId == session.RequestedByUserId && x.Binding.ActorOrganizationId == session.ActorOrganizationId &&
                x.Binding.AccessPath == session.AccessPath && x.Binding.Designation == session.Designation &&
                x.Binding.AccessGrantId == session.AccessGrantId && x.Binding.RunnerType == ArtimationRunnerTypes.Web))
            {
                var first = bindings[0];
                ArtimationMicrosoftDirectoryAdmission? directory = null;
                try { directory = ArtimationMicrosoftDirectoryMetadata.Read(first.Version.MetadataJson); }
                catch (Exception exception) when (exception is JsonException or ArtimationPolicyException) { }
                if (directory is not null && bindings.All(x =>
                    x.Binding.ConnectionId == first.Binding.ConnectionId &&
                    x.Binding.ConnectionVersionId == first.Binding.ConnectionVersionId &&
                    x.Binding.ConnectionFingerprint == first.Binding.ConnectionFingerprint &&
                    x.Version.MetadataJson == first.Version.MetadataJson))
                {
                    var candidate = new WebBrowserCollectionSessionBinding(session.Id, Guid.Empty,
                        session.RequestedByUserId, session.ActorOrganizationId, target, session.AssessmentId,
                        first.Binding.ConnectionId, first.Binding.ConnectionVersionId, first.Binding.ConnectionFingerprint,
                        directory.IdentityProviderId, directory.DirectoryTenantId, directory.CloudEnvironment, 0, false,
                        session.ExpiresAtUtc, string.Empty, string.Empty, string.Empty);
                    reusePolicy = WebBrowserCollectionSessionRules.ComputePolicyFingerprint(candidate);
                    connectionId = first.Binding.ConnectionId;
                    connectionVersionId = first.Binding.ConnectionVersionId;
                }
            }
        }
        session.ReusePolicyFingerprint = reusePolicy;
        session.State = ArtimationAssessmentCollectionSessionStates.Ready;
        session.ReadyAtUtc = DateTime.UtcNow;
        session.ConcurrencyToken = Guid.NewGuid();
        db.ArtimationAuditEvents.Add(new ArtimationAuditEvent
        {
            EventType = "artimation.assessment_collection_session.ready", AssessmentId = session.AssessmentId,
            UserId = session.RequestedByUserId, ActorOrganizationId = session.ActorOrganizationId,
            TargetOrganizationId = target, AccessPath = session.AccessPath, Designation = session.Designation,
            AccessGrantId = session.AccessGrantId, ConnectionId = connectionId, ConnectionVersionId = connectionVersionId,
            OccurredAtUtc = session.ReadyAtUtc.Value,
            MetadataJson = JsonSerializer.Serialize(new { sessionId = session.Id, session.ItemCount,
                admittedCount = jobIds.Length, authenticationReuseEnabled = reusePolicy is not null, session.ExpiresAtUtc })
        });
        await db.SaveChangesAsync(ct);
        return State(session);
    }

    public async Task<AssessmentCollectionSessionState> ReadAsync(Guid target, Guid assessment, string key,
        ActiveSecurityContext current, CancellationToken ct = default)
    {
        ArtimationRunAdmissionAuthority.Require(current, target, assessment);
        var normalized = ArtimationOrchestrationRules.NormalizeIdempotencyKey(key);
        var session = await db.ArtimationAssessmentCollectionSessions.Include(x => x.Items).AsNoTracking().SingleOrDefaultAsync(x =>
            x.TargetOrganizationId == target && x.AssessmentId == assessment && x.IdempotencyKey == normalized, ct)
            ?? throw InvalidHistory();
        if (session.RequestedByUserId != current.UserId || session.ActorOrganizationId != current.ActorOrganizationId ||
            session.AccessPath != current.AccessPath.ToString() || session.Designation != current.Designation?.ToString() ||
            session.AccessGrantId != current.AccessGrantId) throw InvalidHistory();
        return State(session);
    }

    private static AssessmentCollectionSessionState Require(ArtimationAssessmentCollectionSession session,
        string fingerprint, IReadOnlyList<Guid> ordered)
    {
        if (session.RequestFingerprint != fingerprint || session.ItemCount != ordered.Count ||
            session.Items.OrderBy(x => x.Ordinal).Select(x => x.ArtifactId).SequenceEqual(ordered) is false)
            throw new ArtimationRunAdmissionException(409, "artimation.collection.session.idempotency_conflict",
                "The collection key identifies a different immutable Artifact selection.");
        return State(session);
    }

    private static AssessmentCollectionSessionState State(ArtimationAssessmentCollectionSession session) =>
        new(session.Id, session.TargetOrganizationId, session.AssessmentId, session.State, session.ExpiresAtUtc,
            session.ReusePolicyFingerprint is not null,
            session.Items.OrderBy(x => x.Ordinal).Select(x => new AssessmentCollectionSessionItemState(
                x.Ordinal, x.ArtifactId, x.AdmissionId, x.JobId, x.FailureCode)).ToArray());

    private static ArtimationRunAdmissionException InvalidHistory() => new(409,
        "artimation.collection.session.invalid_history", "The bounded Assessment collection session could not be established safely.");
}