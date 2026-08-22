using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Documents;

public sealed class
    AssessmentDocumentWorkspaceTenantService
{
    private readonly ICurrentSecurityContext
        _currentSecurityContext;

    public AssessmentDocumentWorkspaceTenantService(
        ICurrentSecurityContext currentSecurityContext)
    {
        _currentSecurityContext =
            currentSecurityContext ??
            throw new ArgumentNullException(
                nameof(currentSecurityContext));
    }

    public async Task<AssessmentDocumentWorkspaceResult>
        GetWorkspaceAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var assessment =
            await db.Assessments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken)
                ?? throw NotFound(
                    "Assessment was not found.");

        var documents =
            await db.ManagedDocuments
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsArchived)
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Title)
                .ThenBy(x => x.Id)
                .ToArrayAsync(
                    cancellationToken);

        var versionIds =
            documents
                .Where(
                    x => x.CurrentVersionId.HasValue)
                .Select(
                    x => x.CurrentVersionId!.Value)
                .Distinct()
                .ToArray();

        var versions =
            versionIds.Length == 0
                ? Array.Empty<ManagedDocumentVersion>()
                : await db.ManagedDocumentVersions
                    .AsNoTracking()
                    .Where(
                        x =>
                            versionIds.Contains(x.Id))
                    .ToArrayAsync(
                        cancellationToken);

        var versionsById =
            versions.ToDictionary(
                x => x.Id);

        var revisionIds =
            documents
                .Where(
                    x =>
                        x.CurrentContentRevisionId
                            .HasValue)
                .Select(
                    x =>
                        x.CurrentContentRevisionId!
                            .Value)
                .Distinct()
                .ToArray();

        var revisions =
            revisionIds.Length == 0
                ? Array.Empty<
                    ManagedDocumentContentRevision>()
                : await db.ManagedDocumentContentRevisions
                    .AsNoTracking()
                    .Where(
                        x =>
                            revisionIds.Contains(x.Id))
                    .ToArrayAsync(
                        cancellationToken);

        var revisionsById =
            revisions.ToDictionary(
                x => x.Id);

        var documentIds =
            documents
                .Select(x => x.Id)
                .ToArray();

        var now =
            DateTime.UtcNow;

        var activeLeases =
            documentIds.Length == 0
                ? Array.Empty<
                    ManagedDocumentEditLease>()
                : await db.ManagedDocumentEditLeases
                    .AsNoTracking()
                    .Where(
                        x =>
                            documentIds.Contains(
                                x.ManagedDocumentId) &&
                            !x.ReleasedAtUtc.HasValue &&
                            x.ExpiresAtUtc > now)
                    .ToArrayAsync(
                        cancellationToken);

        var duplicateLease =
            activeLeases
                .GroupBy(
                    x => x.ManagedDocumentId)
                .FirstOrDefault(
                    x => x.Count() > 1);

        if (duplicateLease is not null)
        {
            throw Conflict(
                "An assessment document has an invalid concurrent edit lease state.");
        }

        var leasesByDocumentId =
            activeLeases.ToDictionary(
                x => x.ManagedDocumentId);

        var result =
            new List<
                AssessmentDocumentWorkspaceItem>(
                    documents.Length);

        foreach (var document in documents)
        {
            ManagedDocumentVersion?
                version =
                    null;

            if (document.CurrentVersionId.HasValue)
            {
                if (
                    !versionsById.TryGetValue(
                        document.CurrentVersionId.Value,
                        out version) ||
                    version.ManagedDocumentId !=
                        document.Id)
                {
                    throw Conflict(
                        "An assessment document has an invalid current file version pointer.");
                }
            }

            ManagedDocumentContentRevision?
                revision =
                    null;

            if (
                document.CurrentContentRevisionId
                    .HasValue)
            {
                if (
                    !revisionsById.TryGetValue(
                        document
                            .CurrentContentRevisionId
                            .Value,
                        out revision) ||
                    revision.ManagedDocumentId !=
                        document.Id)
                {
                    throw Conflict(
                        "An assessment document has an invalid current content revision pointer.");
                }
            }

            leasesByDocumentId.TryGetValue(
                document.Id,
                out var lease);

            result.Add(
                new AssessmentDocumentWorkspaceItem(
                    document.Id,
                    document.ManagedDocumentDefinitionVersionId,
                    document.CategoryId,
                    document.Title,
                    document.SortOrder,
                    document.BindingMode,
                    document.SourceManagedDocumentId,
                    document.PinnedSourceDocumentVersionId,
                    document.CarryForwardFromDocumentId,
                    document.WorkflowState,
                    document.IsFinalized,
                    document.ConcurrencyToken,
                    version?.Id,
                    version?.VersionNumber,
                    version?.FileName,
                    version?.ContentType,
                    version?.FileSizeBytes,
                    version?.Sha256Hash,
                    version?.SecurityState,
                    revision?.Id,
                    revision?.RevisionNumber,
                    revision?.ContentSchemaVersion,
                    revision?.ContentLengthBytes,
                    revision?.ContentSha256Hash,
                    lease is null
                        ? null
                        : new AssessmentDocumentWorkspaceLeaseResult(
                            lease.Id,
                            lease.HolderUserId,
                            lease.ActorOrganizationId,
                            lease.AccessPath,
                            lease.AcquiredAtUtc,
                            lease.LastHeartbeatAtUtc,
                            lease.ExpiresAtUtc,
                            LeaseMatchesContext(
                                lease,
                                context,
                                organizationId))));
        }

        return new AssessmentDocumentWorkspaceResult(
            assessment.Id,
            assessment.ConcurrencyToken,
            assessment.VersionNumber,
            result);
    }

    public async Task<AssessmentDocumentCaptureResult>
        CaptureAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CreateAssessmentDocumentCaptureRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var purpose =
            NormalizePurpose(
                request.Purpose);

        var notes =
            NormalizeNotes(
                request.Notes);

        var assessment =
            await db.Assessments
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken)
                ?? throw NotFound(
                    "Assessment was not found.");

        RequireConcurrency(
            assessment.ConcurrencyToken,
            request.ExpectedAssessmentConcurrencyToken);

        var documents =
            await db.ManagedDocuments
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsArchived)
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Title)
                .ThenBy(x => x.Id)
                .ToArrayAsync(
                    cancellationToken);

        var documentIds =
            documents
                .Select(x => x.Id)
                .ToArray();

        if (documentIds.Length > 0)
        {
            var now =
                DateTime.UtcNow;

            var activeLeaseExists =
                await db.ManagedDocumentEditLeases
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            documentIds.Contains(
                                x.ManagedDocumentId) &&
                            !x.ReleasedAtUtc.HasValue &&
                            x.ExpiresAtUtc > now,
                        cancellationToken);

            if (activeLeaseExists)
            {
                throw Conflict(
                    "Release all active document edit leases before capturing assessment document history.");
            }
        }

        var versionIds =
            documents
                .Where(
                    x => x.CurrentVersionId.HasValue)
                .Select(
                    x => x.CurrentVersionId!.Value)
                .Distinct()
                .ToArray();

        var versions =
            versionIds.Length == 0
                ? Array.Empty<ManagedDocumentVersion>()
                : await db.ManagedDocumentVersions
                    .AsNoTracking()
                    .Where(
                        x =>
                            versionIds.Contains(x.Id))
                    .ToArrayAsync(
                        cancellationToken);

        var versionsById =
            versions.ToDictionary(
                x => x.Id);

        var revisionIds =
            documents
                .Where(
                    x =>
                        x.CurrentContentRevisionId
                            .HasValue)
                .Select(
                    x =>
                        x.CurrentContentRevisionId!
                            .Value)
                .Distinct()
                .ToArray();

        var revisions =
            revisionIds.Length == 0
                ? Array.Empty<
                    ManagedDocumentContentRevision>()
                : await db.ManagedDocumentContentRevisions
                    .AsNoTracking()
                    .Where(
                        x =>
                            revisionIds.Contains(x.Id))
                    .ToArrayAsync(
                        cancellationToken);

        var revisionsById =
            revisions.ToDictionary(
                x => x.Id);

        var captureNumber =
            (
                await db.AssessmentDocumentCaptures
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.AssessmentId ==
                                assessmentId &&
                            x.Purpose ==
                                purpose)
                    .Select(
                        x =>
                            (int?)x.CaptureNumber)
                    .MaxAsync(
                        cancellationToken)
            ) ?? 0;

        captureNumber++;

        var sourceAssessmentToken =
            assessment.ConcurrencyToken;

        var resultingAssessmentToken =
            Guid.NewGuid();

        var createdAtUtc =
            DateTime.UtcNow;

        var capture =
            new AssessmentDocumentCapture
            {
                AssessmentId =
                    assessment.Id,
                Purpose =
                    purpose,
                CaptureNumber =
                    captureNumber,
                AssessmentVersionNumber =
                    assessment.VersionNumber,
                SourceAssessmentConcurrencyToken =
                    sourceAssessmentToken,
                ResultingAssessmentConcurrencyToken =
                    resultingAssessmentToken,
                Notes =
                    notes,
                CreatedByUserId =
                    context.UserId,
                ActorOrganizationId =
                    context.ActorOrganizationId,
                TargetOrganizationId =
                    organizationId,
                AccessPath =
                    context.AccessPath.ToString(),
                AccessGrantId =
                    context.AccessGrantId,
                CreatedAtUtc =
                    createdAtUtc
            };

        var captureItems =
            new List<
                AssessmentDocumentCaptureItem>(
                    documents.Length);

        foreach (var document in documents)
        {
            ManagedDocumentVersion?
                version =
                    null;

            if (document.CurrentVersionId.HasValue)
            {
                if (
                    !versionsById.TryGetValue(
                        document.CurrentVersionId.Value,
                        out version) ||
                    version.ManagedDocumentId !=
                        document.Id)
                {
                    throw Conflict(
                        "An assessment document has an invalid current file version pointer.");
                }

                if (
                    version.SecurityState !=
                        ManagedDocumentSecurityStates.Clean)
                {
                    throw Conflict(
                        $"Document '{document.Title}' has a current file version that has not passed quarantine processing.");
                }
            }

            ManagedDocumentContentRevision?
                revision =
                    null;

            if (
                document.CurrentContentRevisionId
                    .HasValue)
            {
                if (
                    !revisionsById.TryGetValue(
                        document
                            .CurrentContentRevisionId
                            .Value,
                        out revision) ||
                    revision.ManagedDocumentId !=
                        document.Id)
                {
                    throw Conflict(
                        "An assessment document has an invalid current content revision pointer.");
                }
            }

            captureItems.Add(
                new AssessmentDocumentCaptureItem
                {
                    AssessmentDocumentCaptureId =
                        capture.Id,
                    ManagedDocumentId =
                        document.Id,
                    ManagedDocumentDefinitionVersionId =
                        document
                            .ManagedDocumentDefinitionVersionId,
                    CategoryId =
                        document.CategoryId,
                    Title =
                        document.Title,
                    SortOrder =
                        document.SortOrder,
                    BindingMode =
                        document.BindingMode,
                    SourceManagedDocumentId =
                        document.SourceManagedDocumentId,
                    PinnedSourceDocumentVersionId =
                        document
                            .PinnedSourceDocumentVersionId,
                    CarryForwardFromDocumentId =
                        document
                            .CarryForwardFromDocumentId,
                    WorkflowState =
                        document.WorkflowState,
                    IsFinalized =
                        document.IsFinalized,
                    DocumentConcurrencyToken =
                        document.ConcurrencyToken,
                    ManagedDocumentVersionId =
                        version?.Id,
                    ManagedDocumentVersionNumber =
                        version?.VersionNumber,
                    FileName =
                        version?.FileName,
                    ContentType =
                        version?.ContentType,
                    FileSizeBytes =
                        version?.FileSizeBytes,
                    FileSha256Hash =
                        version?.Sha256Hash,
                    ManagedDocumentContentRevisionId =
                        revision?.Id,
                    ContentRevisionNumber =
                        revision?.RevisionNumber,
                    ContentSchemaVersion =
                        revision?.ContentSchemaVersion,
                    ContentLengthBytes =
                        revision?.ContentLengthBytes,
                    ContentSha256Hash =
                        revision?.ContentSha256Hash
                });
        }

        capture.ItemCount =
            captureItems.Count;

        capture.SnapshotSha256Hash =
            ComputeSnapshotHash(
                capture,
                captureItems);

        assessment.ConcurrencyToken =
            resultingAssessmentToken;

        db.AssessmentDocumentCaptures.Add(
            capture);

        db.AssessmentDocumentCaptureItems.AddRange(
            captureItems);

        AddAudit(
            db,
            context,
            organizationId,
            capture,
            detail: new
            {
                capture.Purpose,
                capture.CaptureNumber,
                capture.AssessmentVersionNumber,
                capture.ItemCount,
                capture.SnapshotSha256Hash
            });

        await SaveAsync(
            db,
            cancellationToken);

        return ToCaptureResult(
            capture,
            captureItems);
    }

    public async Task<
        IReadOnlyList<
            AssessmentDocumentCaptureDescriptor>>
        ListCapturesAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        var assessmentExists =
            await db.Assessments
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

        if (!assessmentExists)
        {
            throw NotFound(
                "Assessment was not found.");
        }

        return await db.AssessmentDocumentCaptures
            .AsNoTracking()
            .Where(
                x =>
                    x.AssessmentId ==
                        assessmentId)
            .OrderBy(x => x.Purpose)
            .ThenByDescending(
                x => x.CaptureNumber)
            .Select(
                x =>
                    new AssessmentDocumentCaptureDescriptor(
                        x.Id,
                        x.AssessmentId,
                        x.Purpose,
                        x.CaptureNumber,
                        x.AssessmentVersionNumber,
                        x.ItemCount,
                        x.SnapshotSha256Hash,
                        x.Notes,
                        x.CreatedByUserId,
                        x.ActorOrganizationId,
                        x.TargetOrganizationId,
                        x.AccessPath,
                        x.AccessGrantId,
                        x.CreatedAtUtc))
            .ToListAsync(
                cancellationToken);
    }

    public async Task<AssessmentDocumentCaptureResult>
        GetCaptureAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid captureId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        var capture =
            await db.AssessmentDocumentCaptures
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == captureId &&
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken)
                ?? throw NotFound(
                    "Assessment document capture was not found.");

        var items =
            await db.AssessmentDocumentCaptureItems
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentDocumentCaptureId ==
                            capture.Id)
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Title)
                .ThenBy(x => x.ManagedDocumentId)
                .ToArrayAsync(
                    cancellationToken);

        if (items.Length != capture.ItemCount)
        {
            throw Conflict(
                "The assessment document capture item count does not match its immutable header.");
        }

        var fingerprint =
            ComputeSnapshotHash(
                capture,
                items);

        if (
            !string.Equals(
                fingerprint,
                capture.SnapshotSha256Hash,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "The assessment document capture fingerprint is invalid.");
        }

        return ToCaptureResult(
            capture,
            items);
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var context =
            await _currentSecurityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (context is null)
        {
            throw Forbidden(
                "An active security context is required.");
        }

        if (
            context.TargetOrganizationId !=
                organizationId)
        {
            throw Forbidden(
                "The requested organization does not match the active target organization.");
        }

        return context;
    }

    private static string NormalizePurpose(
        string value)
    {
        if (
            string.Equals(
                value,
                AssessmentDocumentCapturePurposes
                    .PreparationPackage,
                StringComparison.OrdinalIgnoreCase))
        {
            return
                AssessmentDocumentCapturePurposes
                    .PreparationPackage;
        }

        if (
            string.Equals(
                value,
                AssessmentDocumentCapturePurposes
                    .ClosureSnapshot,
                StringComparison.OrdinalIgnoreCase))
        {
            return
                AssessmentDocumentCapturePurposes
                    .ClosureSnapshot;
        }

        throw BadRequest(
            "Assessment document capture purpose must be PreparationPackage or ClosureSnapshot.");
    }

    private static string? NormalizeNotes(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (normalized.Length > 2000)
        {
            throw BadRequest(
                "Assessment document capture notes cannot exceed 2000 characters.");
        }

        return normalized;
    }

    private static void RequireConcurrency(
        Guid actual,
        Guid expected)
    {
        if (
            expected == Guid.Empty ||
            actual != expected)
        {
            throw Conflict(
                "The assessment changed after it was loaded. Refresh and retry.");
        }
    }

    private static bool LeaseMatchesContext(
        ManagedDocumentEditLease lease,
        ActiveSecurityContext context,
        Guid organizationId) =>
        lease.HolderUserId ==
            context.UserId &&
        lease.TargetOrganizationId ==
            organizationId &&
        lease.ActorOrganizationId ==
            context.ActorOrganizationId &&
        string.Equals(
            lease.AccessPath,
            context.AccessPath.ToString(),
            StringComparison.Ordinal) &&
        lease.AccessGrantId ==
            context.AccessGrantId;

    private static string ComputeSnapshotHash(
        AssessmentDocumentCapture capture,
        IEnumerable<AssessmentDocumentCaptureItem>
            items)
    {
        var canonicalItems =
            items
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Title)
                .ThenBy(x => x.ManagedDocumentId)
                .Select(
                    x => new
                    {
                        x.ManagedDocumentId,
                        x.ManagedDocumentDefinitionVersionId,
                        x.CategoryId,
                        x.Title,
                        x.SortOrder,
                        x.BindingMode,
                        x.SourceManagedDocumentId,
                        x.PinnedSourceDocumentVersionId,
                        x.CarryForwardFromDocumentId,
                        x.WorkflowState,
                        x.IsFinalized,
                        x.DocumentConcurrencyToken,
                        x.ManagedDocumentVersionId,
                        x.ManagedDocumentVersionNumber,
                        x.FileName,
                        x.ContentType,
                        x.FileSizeBytes,
                        x.FileSha256Hash,
                        x.ManagedDocumentContentRevisionId,
                        x.ContentRevisionNumber,
                        x.ContentSchemaVersion,
                        x.ContentLengthBytes,
                        x.ContentSha256Hash
                    })
                .ToArray();

        var canonical =
            JsonSerializer.Serialize(
                new
                {
                    capture.AssessmentId,
                    capture.Purpose,
                    capture.CaptureNumber,
                    capture.AssessmentVersionNumber,
                    capture.SourceAssessmentConcurrencyToken,
                    capture.ItemCount,
                    Items = canonicalItems
                });

        return Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        canonical)))
            .ToLowerInvariant();
    }

    private static AssessmentDocumentCaptureResult
        ToCaptureResult(
            AssessmentDocumentCapture capture,
            IEnumerable<AssessmentDocumentCaptureItem>
                items) =>
        new(
            capture.Id,
            capture.AssessmentId,
            capture.Purpose,
            capture.CaptureNumber,
            capture.AssessmentVersionNumber,
            capture.ItemCount,
            capture.SnapshotSha256Hash,
            capture.Notes,
            capture.CreatedByUserId,
            capture.ActorOrganizationId,
            capture.TargetOrganizationId,
            capture.AccessPath,
            capture.AccessGrantId,
            capture.CreatedAtUtc,
            capture.SourceAssessmentConcurrencyToken,
            capture.ResultingAssessmentConcurrencyToken,
            items
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Title)
                .ThenBy(x => x.ManagedDocumentId)
                .Select(
                    x =>
                        new AssessmentDocumentCaptureItemResult(
                            x.ManagedDocumentId,
                            x.ManagedDocumentDefinitionVersionId,
                            x.CategoryId,
                            x.Title,
                            x.SortOrder,
                            x.BindingMode,
                            x.SourceManagedDocumentId,
                            x.PinnedSourceDocumentVersionId,
                            x.CarryForwardFromDocumentId,
                            x.WorkflowState,
                            x.IsFinalized,
                            x.DocumentConcurrencyToken,
                            x.ManagedDocumentVersionId,
                            x.ManagedDocumentVersionNumber,
                            x.FileName,
                            x.ContentType,
                            x.FileSizeBytes,
                            x.FileSha256Hash,
                            x.ManagedDocumentContentRevisionId,
                            x.ContentRevisionNumber,
                            x.ContentSchemaVersion,
                            x.ContentLengthBytes,
                            x.ContentSha256Hash))
                .ToArray());

    private static void AddAudit(
        TenantDbContext db,
        ActiveSecurityContext context,
        Guid organizationId,
        AssessmentDocumentCapture capture,
        object detail)
    {
        db.ManagedDocumentRegistryAuditEvents.Add(
            new ManagedDocumentRegistryAuditEvent
            {
                EntityType =
                    "AssessmentDocumentCapture",
                EntityId =
                    capture.Id,
                Action =
                    "Captured",
                DetailJson =
                    JsonSerializer.Serialize(
                        detail),
                ActorUserId =
                    context.UserId,
                ActorOrganizationId =
                    context.ActorOrganizationId,
                TargetOrganizationId =
                    organizationId,
                AccessPath =
                    context.AccessPath.ToString(),
                AccessGrantId =
                    context.AccessGrantId
            });
    }

    private static async Task SaveAsync(
        TenantDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Conflict(
                "The assessment or document state changed concurrently. Refresh and retry the capture.");
        }
        catch (DbUpdateException)
        {
            throw Conflict(
                "The assessment document capture conflicts with existing persisted history.");
        }
    }

    private static ManagedDocumentRegistryException
        BadRequest(
            string message) =>
        new(400, message);

    private static ManagedDocumentRegistryException
        Forbidden(
            string message) =>
        new(403, message);

    private static ManagedDocumentRegistryException
        NotFound(
            string message) =>
        new(404, message);

    private static ManagedDocumentRegistryException
        Conflict(
            string message) =>
        new(409, message);
}