using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scheduling;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed partial class ArtimationRunScheduleService
{
    public async Task<ArtimationRunScheduleListResult> ListAsync(TenantDbContext db, Guid target, ActiveSecurityContext current,
        int skip = 0, int take = 25, string? query = null, string? status = null, CancellationToken cancellationToken = default, Guid? artifactId = null)
    {
        ArtimationRunScheduleAuthority.Require(current, target, current.AssessmentId, "Read"); RequirePage(skip, take);
        query = query?.Trim().ToLowerInvariant(); status = string.IsNullOrWhiteSpace(status) ? null : status.Trim();
        if (query is { Length: > 256 } || status is not (null or "Active" or "Paused" or "Retired")) throw InvalidRequest();
        var roots = db.ArtimationRunSchedules.AsNoTracking().Where(value => value.TargetOrganizationId == target);
        if (artifactId.HasValue)
        {
            await RequireArtifactScopeAsync(db, target, artifactId.Value, current, cancellationToken);
            roots = roots.Where(value => db.ArtimationRunScheduleVersions.Any(version => version.ScheduleId == value.Id &&
                version.TargetOrganizationId == target && version.VersionNumber == value.CurrentVersionNumber &&
                db.Set<ArtifactArtimationOrigin>().Any(origin => origin.TargetOrganizationId == target && origin.ArtifactId == artifactId &&
                    origin.ArtifactDefinitionId == version.ArtifactDefinitionId)));
        }
        if (status is not null) roots = roots.Where(value => value.Status == status);
        if (!string.IsNullOrEmpty(query)) roots = roots.Where(value => value.Key.Contains(query) || db.ArtimationRunScheduleVersions.Any(version =>
            version.ScheduleId == value.Id && version.TargetOrganizationId == target && version.VersionNumber == value.CurrentVersionNumber && version.Name.ToLower().Contains(query)));
        if (current.AssessmentId.HasValue) roots = roots.Where(value => db.ArtimationRunScheduleVersions.Any(version =>
            version.TargetOrganizationId == target && version.ScheduleId == value.Id && version.VersionNumber == value.CurrentVersionNumber && version.AssessmentId == current.AssessmentId));
        var count = await roots.CountAsync(cancellationToken);
        var selected = await roots.OrderBy(value => value.Key).ThenBy(value => value.Id).Skip(skip).Take(take).ToListAsync(cancellationToken);
        var states = new List<ArtimationRunScheduleState>(selected.Count);
        foreach (var root in selected) states.Add(State(root, await ReadCurrentVersionAsync(db, root, current, "Read", cancellationToken)) with { OriginArtifactId = artifactId });
        if (!artifactId.HasValue && current.HasPermission(ArtyPermissions.Artifact.View))
        {
            var definitions = states.Select(value => value.Version.ArtifactDefinitionId).ToArray();
            var origins = await db.Set<ArtifactArtimationOrigin>().AsNoTracking().Where(value => value.TargetOrganizationId == target && definitions.Contains(value.ArtifactDefinitionId))
                .ToDictionaryAsync(value => value.ArtifactDefinitionId, value => value.ArtifactId, cancellationToken);
            states = states.Select(value => value with { OriginArtifactId = origins.TryGetValue(value.Version.ArtifactDefinitionId, out var origin) ? origin : null }).ToList();
        }
        return new(skip, take, count, states) { ArtifactId = artifactId };
    }
    public async Task<ArtimationRunScheduleState> GetAsync(TenantDbContext db, Guid target, Guid scheduleId,
        ActiveSecurityContext current, CancellationToken cancellationToken = default, Guid? artifactId = null)
    {
        ArtimationRunScheduleAuthority.Require(current, target, current.AssessmentId, "Read");
        if (artifactId.HasValue) await RequireArtifactScopeAsync(db, target, artifactId.Value, current, cancellationToken);
        var root = await ReadRootAsync(db, target, scheduleId, cancellationToken);
        var version = await ReadCurrentVersionAsync(db, root, current, "Read", cancellationToken);
        if (artifactId.HasValue && !await db.Set<ArtifactArtimationOrigin>().AsNoTracking().AnyAsync(origin =>
            origin.TargetOrganizationId == target && origin.ArtifactId == artifactId && origin.ArtifactDefinitionId == version.ArtifactDefinitionId, cancellationToken)) throw NotFound();
        var originId = artifactId;
        if (!originId.HasValue && current.HasPermission(ArtyPermissions.Artifact.View))
            originId = await db.Set<ArtifactArtimationOrigin>().AsNoTracking().Where(value => value.TargetOrganizationId == target && value.ArtifactDefinitionId == version.ArtifactDefinitionId)
                .Select(value => (Guid?)value.ArtifactId).SingleOrDefaultAsync(cancellationToken);
        return State(root, version) with { OriginArtifactId = originId };
    }
    private static async Task RequireArtifactScopeAsync(TenantDbContext db, Guid target, Guid artifact, ActiveSecurityContext current, CancellationToken token)
    {
        if (!current.HasPermission(ArtyPermissions.Artifact.View)) throw new UnauthorizedAccessException();
        if (artifact == Guid.Empty || !await db.Artifacts.AsNoTracking().AnyAsync(value => value.Id == artifact &&
            value.OwnerOrganizationId == target && value.OwnershipKind == "Organization" && !value.IsDeleted && value.CollectionMethod == "Automatic", token)) throw NotFound();
    }
    public async Task<ArtimationRunScheduleVersionDescriptor> GetVersionAsync(TenantDbContext db, Guid target, Guid scheduleId,
        Guid versionId, ActiveSecurityContext current, CancellationToken cancellationToken = default)
    {
        ArtimationRunScheduleAuthority.Require(current, target, current.AssessmentId, "Read");
        var root = await ReadRootAsync(db, target, scheduleId, cancellationToken);
        await ReadCurrentVersionAsync(db, root, current, "Read", cancellationToken);
        var version = await db.ArtimationRunScheduleVersions.AsNoTracking().SingleOrDefaultAsync(value => value.TargetOrganizationId == target &&
            value.ScheduleId == scheduleId && value.Id == versionId, cancellationToken) ?? throw NotFound();
        RequireVersion(version, root); RequireVisibleAssessment(current, version.AssessmentId);
        return Descriptor(version);
    }
    public async Task<ArtimationRunScheduleVersionListResult> HistoryAsync(TenantDbContext db, Guid target, Guid scheduleId,
        ActiveSecurityContext current, int skip = 0, int take = 25, CancellationToken cancellationToken = default, Guid? artifactId = null)
    {
        ArtimationRunScheduleAuthority.Require(current, target, current.AssessmentId, "Read"); RequirePage(skip, take);
        var root = await ReadRootAsync(db, target, scheduleId, cancellationToken);
        await ReadCurrentVersionAsync(db, root, current, "Read", cancellationToken);
        var versions = db.ArtimationRunScheduleVersions.AsNoTracking().Where(value => value.TargetOrganizationId == target && value.ScheduleId == scheduleId);
        if (artifactId.HasValue)
        {
            await GetAsync(db, target, scheduleId, current, cancellationToken, artifactId);
            versions = versions.Where(version => db.Set<ArtifactArtimationOrigin>().Any(origin => origin.TargetOrganizationId == target &&
                origin.ArtifactId == artifactId && origin.ArtifactDefinitionId == version.ArtifactDefinitionId));
        }
        if (current.AssessmentId.HasValue) versions = versions.Where(value => value.AssessmentId == current.AssessmentId);
        var count = await versions.CountAsync(cancellationToken);
        var items = await versions.OrderByDescending(value => value.VersionNumber).ThenBy(value => value.Id).Skip(skip).Take(take).ToListAsync(cancellationToken);
        foreach (var item in items) RequireVersion(item, root);
        return new(scheduleId, skip, take, count, items.Select(Descriptor).ToArray()) { ArtifactId = artifactId };
    }
    public async Task<ArtimationRunScheduleAuditListResult> AuditAsync(TenantDbContext db, Guid target, Guid scheduleId,
        ActiveSecurityContext current, int skip = 0, int take = 25, CancellationToken cancellationToken = default)
    {
        ArtimationRunScheduleAuthority.Require(current, target, current.AssessmentId, "Read"); RequirePage(skip, take);
        var root = await ReadRootAsync(db, target, scheduleId, cancellationToken);
        await ReadCurrentVersionAsync(db, root, current, "Read", cancellationToken);
        var audits = db.ArtimationRunScheduleAudits.AsNoTracking().Where(value => value.TargetOrganizationId == target && value.ScheduleId == scheduleId);
        if (current.AssessmentId.HasValue) audits = audits.Where(value => db.ArtimationRunScheduleVersions.Any(version =>
            version.Id == value.ScheduleVersionId && version.AssessmentId == current.AssessmentId && version.TargetOrganizationId == target && version.ScheduleId == scheduleId));
        var count = await audits.CountAsync(cancellationToken);
        var items = await audits.OrderByDescending(value => value.OccurredAtUtc).ThenBy(value => value.Id).Skip(skip).Take(take).ToListAsync(cancellationToken);
        foreach (var audit in items)
        {
            var version = await db.ArtimationRunScheduleVersions.AsNoTracking().SingleOrDefaultAsync(value => value.Id == audit.ScheduleVersionId &&
                value.TargetOrganizationId == target && value.ScheduleId == scheduleId, cancellationToken) ?? throw InvalidPersisted();
            RequireVersion(version, root);
            if (audit.Fingerprint != version.Fingerprint || audit.EventType is not ("Created" or "VersionPublished" or "Paused" or "Resumed" or "Retired"))
                throw InvalidPersisted();
        }
        return new(scheduleId, skip, take, count, items.Select(value => new ArtimationRunScheduleAuditDescriptor(value.Id,
            value.EventType, value.ScheduleVersionId, value.UserId, value.ActorOrganizationId, value.TargetOrganizationId,
            value.AccessPath, value.Designation, value.AccessGrantId, value.OccurredAtUtc, value.Fingerprint)).ToArray());
    }

    private static async Task<ArtimationRunSchedule> ReadRootAsync(TenantDbContext db, Guid target, Guid id, CancellationToken token)
    {
        var root = await db.ArtimationRunSchedules.AsNoTracking().SingleOrDefaultAsync(value => value.TargetOrganizationId == target && value.Id == id, token) ?? throw NotFound();
        if (root.Status is not ("Active" or "Paused" or "Retired") || root.CurrentVersionNumber < 1 || root.ConcurrencyToken == Guid.Empty) throw InvalidPersisted();
        return root;
    }
    private static async Task<ArtimationRunSchedule> LockRootAsync(TenantDbContext db, Guid target, Guid id, CancellationToken token)
    {
        if (db.Database.IsRelational())
        {
            // Fixed known table and parameterized target/ID. UPDATE serializes version and lifecycle changes in one target transaction.
            await db.Database.ExecuteSqlRawAsync("SELECT 1 FROM artimation_run_schedules WHERE \"TargetOrganizationId\" = {0} AND \"Id\" = {1} FOR UPDATE",
                new object[] { target, id }, token);
        }
        var fresh = await ReadRootAsync(db, target, id, token);
        var tracked = db.ArtimationRunSchedules.Local.SingleOrDefault(value => value.Id == fresh.Id);
        if (tracked is null) { db.ArtimationRunSchedules.Attach(fresh); return fresh; }
        db.Entry(tracked).CurrentValues.SetValues(fresh); db.Entry(tracked).OriginalValues.SetValues(fresh); return tracked;
    }
    private static async Task<ArtimationRunScheduleVersion> ReadCurrentVersionAsync(TenantDbContext db, ArtimationRunSchedule root,
        ActiveSecurityContext current, string operation, CancellationToken token)
    {
        var version = await db.ArtimationRunScheduleVersions.AsNoTracking().SingleOrDefaultAsync(value => value.TargetOrganizationId == root.TargetOrganizationId &&
            value.ScheduleId == root.Id && value.VersionNumber == root.CurrentVersionNumber, token) ?? throw InvalidPersisted();
        RequireVersion(version, root); RequireVisibleAssessment(current, version.AssessmentId);
        ArtimationRunScheduleAuthority.Require(current, root.TargetOrganizationId, version.AssessmentId, operation); return version;
    }
    private static void RequireVersion(ArtimationRunScheduleVersion version, ArtimationRunSchedule root)
    {
        try
        {
            if (version.TargetOrganizationId != root.TargetOrganizationId || version.ScheduleId != root.Id || version.SchemaVersion != 1 ||
                version.VersionNumber < 1 || version.VersionNumber > root.CurrentVersionNumber || version.ArtifactDefinitionId == Guid.Empty ||
                version.ArtifactDefinitionVersionId == Guid.Empty || version.ArtimationDefinitionId == Guid.Empty || version.ArtimationVersionId == Guid.Empty ||
                version.ConnectionId == Guid.Empty || version.ConnectionVersionId == Guid.Empty || version.RequestedByUserId == Guid.Empty ||
                version.ActorOrganizationId == Guid.Empty || string.IsNullOrWhiteSpace(version.Name) || version.Name.Length > 250 ||
                version.CreatedAtUtc.Kind != DateTimeKind.Utc || version.MaxAttempts is < 1 or > 5 || version.RetryBaseDelaySeconds is < 5 or > 300 ||
                version.TimeoutSeconds is < 5 or > 600 || !ArtimationRunnerTypes.All.Contains(version.RunnerType) ||
                !ArtimationRecipeSourceTypes.All.Contains(version.RecipeSourceType) ||
                ((version.RecipeSourceType == ArtimationRecipeSourceTypes.Arty) != (version.RecipeOwnerOrganizationId is null)) ||
                version.RecipeOwnerOrganizationId == Guid.Empty || version.AssessmentId == Guid.Empty || version.AuthorizerAssessmentId == Guid.Empty ||
                (version.AuthorizerAssessmentId.HasValue && version.AuthorizerAssessmentId != version.AssessmentId) ||
                (version.RecipeSourceType == ArtimationRecipeSourceTypes.Organization && version.RecipeOwnerOrganizationId != root.TargetOrganizationId) ||
                version.Name != version.Name.Trim() || version.ServiceType != ArtimationGovernanceRules.NormalizeServiceType(version.ServiceType) ||
                version.AccessPath is not ("DirectMember" or "ProviderDelegated") ||
                (version.AccessPath == "DirectMember" && (version.ActorOrganizationId != root.TargetOrganizationId || version.AccessGrantId.HasValue)) ||
                (version.AccessPath == "ProviderDelegated" && (version.ActorOrganizationId == root.TargetOrganizationId || !version.AccessGrantId.HasValue || version.AccessGrantId == Guid.Empty)) ||
                new[] { version.Fingerprint, version.ArtifactFingerprint, version.RecipeFingerprint, version.ExecutablePlanFingerprint, version.ConnectionFingerprint }
                    .Any(hash => hash is null || !System.Text.RegularExpressions.Regex.IsMatch(hash, "^[a-f0-9]{64}$", System.Text.RegularExpressions.RegexOptions.CultureInvariant)) ||
                (version.RuntimeContextFingerprint is not null && !System.Text.RegularExpressions.Regex.IsMatch(version.RuntimeContextFingerprint, "^[a-f0-9]{64}$", System.Text.RegularExpressions.RegexOptions.CultureInvariant)) ||
                Recurrence(version) != ArtimationRunScheduleRules.Normalize(Recurrence(version)) ||
                ArtimationRunScheduleFingerprint.Compute(version) != version.Fingerprint) throw InvalidPersisted();
        }
        catch (Exception exception) when (exception is ArgumentException or JsonException or NullReferenceException or ArtimationValidationException) { throw InvalidPersisted(); }
    }
    private static void RequireVisibleAssessment(ActiveSecurityContext current, Guid? assessmentId)
    {
        if (current.AssessmentId.HasValue && current.AssessmentId != assessmentId) throw NotFound();
    }
    private static ArtimationRunScheduleSelection Selection(ArtimationRunScheduleVersion version) => new(version.ArtifactDefinitionId,
        version.ArtifactDefinitionVersionId, version.ConnectionId, version.ConnectionVersionId, version.AssessmentId,
        version.MaxAttempts, version.RetryBaseDelaySeconds, version.TimeoutSeconds, version.InitialVariablesJson,
        version.SchedulingLimitsJson is null ? null : JsonSerializer.Deserialize<ArtimationSchedulingLimits>(version.SchedulingLimitsJson, JsonOptions));
    private static ArtimationRunRecurrence Recurrence(ArtimationRunScheduleVersion version) => new(version.AnchorUtc, version.TimeZoneId,
        version.RecurrenceRule, version.EndsAtUtc, version.MisfirePolicy, version.MaximumCatchUpOccurrences, version.OverlapPolicy, version.MaximumConcurrentRuns, version.MisfireGraceSeconds);
    private static ArtimationRunScheduleDraft Draft(ArtimationRunScheduleVersion version) => new(version.Name, Selection(version), Recurrence(version));
    private static ArtimationRunScheduleVersionDescriptor Descriptor(ArtimationRunScheduleVersion value) => new(value.Id, value.ScheduleId,
        value.VersionNumber, value.Name, value.Fingerprint, value.ArtifactDefinitionId, value.ArtifactDefinitionVersionId, value.ArtifactFingerprint,
        value.ArtimationDefinitionId, value.ArtimationVersionId, value.RecipeSourceType, value.RecipeOwnerOrganizationId, value.RecipeFingerprint,
        value.RunnerType, value.ServiceType, value.ExecutablePlanFingerprint, value.ConnectionId, value.ConnectionVersionId, value.ConnectionFingerprint, value.AssessmentId,
        value.MaxAttempts, value.RetryBaseDelaySeconds, value.TimeoutSeconds, value.RuntimeContextFingerprint, Recurrence(value), value.CreatedAtUtc);
    private static ArtimationRunScheduleState State(ArtimationRunSchedule root, ArtimationRunScheduleVersion version) => new(root.Id,
        root.TargetOrganizationId, root.Key, root.Status, root.CurrentVersionNumber, root.ConcurrencyToken, root.CreatedAtUtc, root.UpdatedAtUtc, Descriptor(version))
        { CursorInitialized = root.CursorInitialized && root.CursorVersionNumber == root.CurrentVersionNumber,
          NextOccurrenceUtc = root.Status == "Active" && root.CursorInitialized && root.CursorVersionNumber == root.CurrentVersionNumber && root.NextEvaluationAtUtc.HasValue ? root.NextOccurrenceUtc : null };
    private static void RequirePage(int skip, int take) { if (skip < 0 || take is < 1 or > 100) throw InvalidRequest(); }
    private static ArtimationNotFoundException NotFound() => new("The schedule publication was not found in this authorized Target scope.");
}