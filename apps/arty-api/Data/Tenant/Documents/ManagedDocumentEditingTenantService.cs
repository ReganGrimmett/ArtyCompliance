using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Documents;

public sealed class ManagedDocumentEditingTenantService
{
    private const int MaxContentBytes =
        4 * 1024 * 1024;

    private static readonly TimeSpan LeaseDuration =
        TimeSpan.FromSeconds(90);

    private readonly ICurrentSecurityContext
        _currentSecurityContext;

    public ManagedDocumentEditingTenantService(
        ICurrentSecurityContext currentSecurityContext)
    {
        _currentSecurityContext =
            currentSecurityContext ??
            throw new ArgumentNullException(
                nameof(currentSecurityContext));
    }

    public async Task<ManagedDocumentEditingStateResult>
        GetStateAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var document =
            await RequireDocumentAsync(
                db,
                documentId,
                tracking: false,
                cancellationToken);

        ManagedDocumentContentRevision?
            currentRevision =
                null;

        if (document.CurrentContentRevisionId.HasValue)
        {
            currentRevision =
                await db.ManagedDocumentContentRevisions
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id ==
                                document
                                    .CurrentContentRevisionId
                                    .Value &&
                            x.ManagedDocumentId ==
                                document.Id,
                        cancellationToken)
                    ?? throw Conflict(
                        "The document current content revision pointer is invalid.");
        }

        var now =
            DateTime.UtcNow;

        var activeLeases =
            await db.ManagedDocumentEditLeases
                .AsNoTracking()
                .Where(
                    x =>
                        x.ManagedDocumentId ==
                            document.Id &&
                        !x.ReleasedAtUtc.HasValue &&
                        x.ExpiresAtUtc > now)
                .OrderByDescending(
                    x => x.AcquiredAtUtc)
                .Take(2)
                .ToArrayAsync(
                    cancellationToken);

        if (activeLeases.Length > 1)
        {
            throw Conflict(
                "The document has an invalid concurrent edit lease state.");
        }

        var activeLease =
            activeLeases.SingleOrDefault();

        return new ManagedDocumentEditingStateResult(
            document.Id,
            document.WorkflowState,
            document.IsFinalized,
            document.IsArchived,
            document.ConcurrencyToken,
            document.CurrentVersionId,
            document.CurrentContentRevisionId,
            document.NextContentRevisionNumber,
            document.ReviewDocumentVersionId,
            document.ReviewContentRevisionId,
            document.FinalizedDocumentVersionId,
            document.FinalizedContentRevisionId,
            currentRevision is null
                ? null
                : ToContentResult(
                    currentRevision),
            activeLease is null
                ? null
                : ToLeaseView(
                    activeLease,
                    context),
            CanEdit(document));
    }

    public async Task<ManagedDocumentEditLeaseResult>
        AcquireLeaseAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            AcquireManagedDocumentEditLeaseRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        if (request.ClientInstanceId == Guid.Empty)
        {
            throw BadRequest(
                "Client instance id is required.");
        }

        var document =
            await RequireDocumentAsync(
                db,
                documentId,
                tracking: true,
                cancellationToken);

        RequireEditableDocument(document);

        var now =
            DateTime.UtcNow;

        var leases =
            await db.ManagedDocumentEditLeases
                .Where(
                    x =>
                        x.ManagedDocumentId ==
                            document.Id &&
                        !x.ReleasedAtUtc.HasValue)
                .OrderByDescending(
                    x => x.AcquiredAtUtc)
                .Take(2)
                .ToArrayAsync(
                    cancellationToken);

        if (leases.Length > 1)
        {
            throw Conflict(
                "The document has an invalid concurrent edit lease state.");
        }

        var existing =
            leases.SingleOrDefault();

        if (existing is not null)
        {
            if (existing.ExpiresAtUtc <= now)
            {
                ReleaseLease(
                    existing,
                    now,
                    ManagedDocumentEditLeaseReleaseReasons
                        .Expired);
            }
            else if (
                LeaseMatchesContext(
                    existing,
                    context,
                    organizationId) &&
                existing.ClientInstanceId ==
                    request.ClientInstanceId)
            {
                existing.LastHeartbeatAtUtc =
                    now;

                existing.ExpiresAtUtc =
                    now.Add(
                        LeaseDuration);

                existing.ConcurrencyToken =
                    Guid.NewGuid();

                await SaveAsync(
                    db,
                    cancellationToken);

                return ToLeaseResult(
                    existing,
                    document.ConcurrencyToken,
                    resumed: true);
            }
            else
            {
                throw Conflict(
                    "The document is currently being edited by another active editor.");
            }
        }

        RequireConcurrency(
            document.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        var lease =
            new ManagedDocumentEditLease
            {
                ManagedDocumentId =
                    document.Id,
                ClientInstanceId =
                    request.ClientInstanceId,
                HolderUserId =
                    context.UserId,
                ActorOrganizationId =
                    context.ActorOrganizationId,
                TargetOrganizationId =
                    organizationId,
                AccessPath =
                    context.AccessPath.ToString(),
                AccessGrantId =
                    context.AccessGrantId,
                AcquiredAtUtc =
                    now,
                LastHeartbeatAtUtc =
                    now,
                ExpiresAtUtc =
                    now.Add(
                        LeaseDuration),
                ConcurrencyToken =
                    Guid.NewGuid()
            };

        document.UpdatedAtUtc =
            now;

        document.ConcurrencyToken =
            Guid.NewGuid();

        db.ManagedDocumentEditLeases.Add(
            lease);

        AddAudit(
            db,
            context,
            organizationId,
            "ManagedDocumentEditLease",
            lease.Id,
            "EditLeaseAcquired",
            document.Id,
            detail: new
            {
                lease.ClientInstanceId,
                lease.ExpiresAtUtc
            });

        await SaveAsync(
            db,
            cancellationToken);

        return ToLeaseResult(
            lease,
            document.ConcurrencyToken,
            resumed: false);
    }

    public async Task<ManagedDocumentEditLeaseResult>
        HeartbeatAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            ManagedDocumentEditHeartbeatRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var document =
            await RequireDocumentAsync(
                db,
                documentId,
                tracking: true,
                cancellationToken);

        RequireEditableDocument(document);

        var lease =
            await db.ManagedDocumentEditLeases
                .SingleOrDefaultAsync(
                    x =>
                        x.ManagedDocumentId ==
                            document.Id &&
                        x.LeaseToken ==
                            request.LeaseToken,
                    cancellationToken)
                ?? throw Conflict(
                    "The document edit lease is no longer available.");

        RequireLeaseOwnership(
            lease,
            context,
            organizationId);

        if (lease.ReleasedAtUtc.HasValue)
        {
            throw Conflict(
                "The document edit lease has already been released.");
        }

        var now =
            DateTime.UtcNow;

        if (lease.ExpiresAtUtc <= now)
        {
            ReleaseLease(
                lease,
                now,
                ManagedDocumentEditLeaseReleaseReasons
                    .Expired);

            document.UpdatedAtUtc =
                now;

            document.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                db,
                cancellationToken);

            throw Conflict(
                "The document edit lease expired. Acquire a new lease before continuing.");
        }

        lease.LastHeartbeatAtUtc =
            now;

        lease.ExpiresAtUtc =
            now.Add(
                LeaseDuration);

        lease.ConcurrencyToken =
            Guid.NewGuid();

        await SaveAsync(
            db,
            cancellationToken);

        return ToLeaseResult(
            lease,
            document.ConcurrencyToken,
            resumed: true);
    }

    public async Task<ManagedDocumentContentRevisionResult>
        AutosaveAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            ManagedDocumentAutosaveRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        if (request.LeaseToken == Guid.Empty)
        {
            throw BadRequest(
                "Edit lease token is required.");
        }

        if (request.ClientSaveId == Guid.Empty)
        {
            throw BadRequest(
                "Client save id is required.");
        }

        var normalizedContent =
            NormalizeContentJson(
                request.ContentJson);

        var contentBytes =
            Encoding.UTF8.GetBytes(
                normalizedContent);

        var contentHash =
            Convert.ToHexString(
                    SHA256.HashData(
                        contentBytes))
                .ToLowerInvariant();

        var schemaVersion =
            NormalizeSchemaVersion(
                request.ContentSchemaVersion);

        var changeSummary =
            NormalizeChangeSummary(
                request.ChangeSummary);

        var document =
            await RequireDocumentAsync(
                db,
                documentId,
                tracking: true,
                cancellationToken);

        /*
         * A successfully persisted client save id is an
         * idempotency boundary. Return it even if the caller
         * retries after the document token has advanced.
         */
        var replay =
            await db.ManagedDocumentContentRevisions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.ManagedDocumentId ==
                            document.Id &&
                        x.ClientSaveId ==
                            request.ClientSaveId,
                    cancellationToken);

        if (replay is not null)
        {
            var replayLease =
                await db.ManagedDocumentEditLeases
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id ==
                                replay.EditLeaseId,
                        cancellationToken)
                    ?? throw Conflict(
                        "The persisted autosave references an invalid edit lease.");

            RequireLeaseOwnership(
                replayLease,
                context,
                organizationId);

            if (replayLease.LeaseToken !=
                request.LeaseToken)
            {
                throw Forbidden(
                    "The autosave id belongs to a different edit lease.");
            }

            if (!string.Equals(
                    replay.ContentSha256Hash,
                    contentHash,
                    StringComparison.Ordinal))
            {
                throw Conflict(
                    "The client save id was already used for different document content.");
            }

            return ToContentResult(
                replay);
        }

        RequireEditableDocument(document);

        RequireConcurrency(
            document.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        if (
            document.CurrentContentRevisionId !=
                request.ExpectedCurrentRevisionId)
        {
            throw Conflict(
                "The document content changed after it was loaded. Refresh before saving.");
        }

        var lease =
            await db.ManagedDocumentEditLeases
                .SingleOrDefaultAsync(
                    x =>
                        x.ManagedDocumentId ==
                            document.Id &&
                        x.LeaseToken ==
                            request.LeaseToken,
                    cancellationToken)
                ?? throw Conflict(
                    "The document edit lease is no longer available.");

        RequireLeaseOwnership(
            lease,
            context,
            organizationId);

        if (lease.ReleasedAtUtc.HasValue)
        {
            throw Conflict(
                "The document edit lease has already been released.");
        }

        var now =
            DateTime.UtcNow;

        if (lease.ExpiresAtUtc <= now)
        {
            ReleaseLease(
                lease,
                now,
                ManagedDocumentEditLeaseReleaseReasons
                    .Expired);

            document.UpdatedAtUtc =
                now;

            document.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                db,
                cancellationToken);

            throw Conflict(
                "The document edit lease expired before autosave.");
        }

        var nextDocumentToken =
            Guid.NewGuid();

        var revision =
            new ManagedDocumentContentRevision
            {
                ManagedDocumentId =
                    document.Id,
                RevisionNumber =
                    document.NextContentRevisionNumber,
                ParentRevisionId =
                    document.CurrentContentRevisionId,
                EditLeaseId =
                    lease.Id,
                ClientSaveId =
                    request.ClientSaveId,
                ContentFormat =
                    ManagedDocumentContentFormats
                        .StructuredJson,
                ContentSchemaVersion =
                    schemaVersion,
                ContentJson =
                    normalizedContent,
                ContentLengthBytes =
                    contentBytes.LongLength,
                ContentSha256Hash =
                    contentHash,
                ChangeSummary =
                    changeSummary,
                ResultingDocumentConcurrencyToken =
                    nextDocumentToken,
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
                    now
            };

        document.CurrentContentRevisionId =
            revision.Id;

        document.NextContentRevisionNumber++;

        document.UpdatedAtUtc =
            now;

        document.ConcurrencyToken =
            nextDocumentToken;

        lease.LastHeartbeatAtUtc =
            now;

        lease.ExpiresAtUtc =
            now.Add(
                LeaseDuration);

        lease.ConcurrencyToken =
            Guid.NewGuid();

        db.ManagedDocumentContentRevisions.Add(
            revision);

        AddAudit(
            db,
            context,
            organizationId,
            "ManagedDocumentContentRevision",
            revision.Id,
            "ContentAutosaved",
            document.Id,
            detail: new
            {
                revision.RevisionNumber,
                revision.ParentRevisionId,
                revision.ClientSaveId,
                revision.ContentLengthBytes,
                revision.ContentSha256Hash,
                revision.ContentSchemaVersion
            });

        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Conflict(
                "The document changed concurrently. Refresh before saving.");
        }
        catch (DbUpdateException)
        {
            /*
             * A concurrent retry may have successfully
             * persisted the same client save id.
             */
            db.ChangeTracker.Clear();

            var persisted =
                await db.ManagedDocumentContentRevisions
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.ManagedDocumentId ==
                                documentId &&
                            x.ClientSaveId ==
                                request.ClientSaveId,
                        cancellationToken);

            if (
                persisted is not null &&
                string.Equals(
                    persisted.ContentSha256Hash,
                    contentHash,
                    StringComparison.Ordinal))
            {
                var persistedLease =
                    await db.ManagedDocumentEditLeases
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            x =>
                                x.Id ==
                                    persisted.EditLeaseId,
                            cancellationToken);

                if (
                    persistedLease is not null &&
                    persistedLease.LeaseToken ==
                        request.LeaseToken)
                {
                    RequireLeaseOwnership(
                        persistedLease,
                        context,
                        organizationId);

                    return ToContentResult(
                        persisted);
                }
            }

            throw Conflict(
                "The autosave conflicts with existing persisted document state.");
        }

        return ToContentResult(
            revision);
    }

    public async Task<ManagedDocumentEditLeaseResult>
        ReleaseLeaseAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            ReleaseManagedDocumentEditLeaseRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var document =
            await RequireDocumentAsync(
                db,
                documentId,
                tracking: true,
                cancellationToken);

        var lease =
            await db.ManagedDocumentEditLeases
                .SingleOrDefaultAsync(
                    x =>
                        x.ManagedDocumentId ==
                            document.Id &&
                        x.LeaseToken ==
                            request.LeaseToken,
                    cancellationToken)
                ?? throw Conflict(
                    "The document edit lease was not found.");

        RequireLeaseOwnership(
            lease,
            context,
            organizationId);

        if (!lease.ReleasedAtUtc.HasValue)
        {
            var now =
                DateTime.UtcNow;

            ReleaseLease(
                lease,
                now,
                ManagedDocumentEditLeaseReleaseReasons
                    .ClientReleased);

            document.UpdatedAtUtc =
                now;

            document.ConcurrencyToken =
                Guid.NewGuid();

            AddAudit(
                db,
                context,
                organizationId,
                "ManagedDocumentEditLease",
                lease.Id,
                "EditLeaseReleased",
                document.Id);

            await SaveAsync(
                db,
                cancellationToken);
        }

        return ToLeaseResult(
            lease,
            document.ConcurrencyToken,
            resumed: false);
    }

    public async Task<
        IReadOnlyList<
            ManagedDocumentContentRevisionDescriptor>>
        ListRevisionsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            int take,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        await RequireDocumentAsync(
            db,
            documentId,
            tracking: false,
            cancellationToken);

        var boundedTake =
            Math.Clamp(
                take,
                1,
                200);

        return await db.ManagedDocumentContentRevisions
            .AsNoTracking()
            .Where(
                x =>
                    x.ManagedDocumentId ==
                        documentId)
            .OrderByDescending(
                x => x.RevisionNumber)
            .Take(boundedTake)
            .Select(
                x =>
                    new ManagedDocumentContentRevisionDescriptor(
                        x.Id,
                        x.RevisionNumber,
                        x.ParentRevisionId,
                        x.ClientSaveId,
                        x.ContentFormat,
                        x.ContentSchemaVersion,
                        x.ContentLengthBytes,
                        x.ContentSha256Hash,
                        x.ChangeSummary,
                        x.CreatedByUserId,
                        x.ActorOrganizationId,
                        x.TargetOrganizationId,
                        x.AccessPath,
                        x.AccessGrantId,
                        x.CreatedAtUtc))
            .ToListAsync(
                cancellationToken);
    }

    public async Task<ManagedDocumentContentRevisionResult>
        GetRevisionAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            Guid revisionId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        await RequireDocumentAsync(
            db,
            documentId,
            tracking: false,
            cancellationToken);

        var revision =
            await db.ManagedDocumentContentRevisions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == revisionId &&
                        x.ManagedDocumentId ==
                            documentId,
                    cancellationToken)
                ?? throw NotFound(
                    "Document content revision was not found.");

        return ToContentResult(
            revision);
    }

    private static bool CanEdit(
        ManagedDocument document) =>
        !document.IsArchived &&
        !document.IsFinalized &&
        (
            document.WorkflowState ==
                ManagedDocumentWorkflowStates.Draft ||
            document.WorkflowState ==
                ManagedDocumentWorkflowStates.Rejected
        );

    private static void RequireEditableDocument(
        ManagedDocument document)
    {
        if (document.IsArchived)
        {
            throw Conflict(
                "Archived documents cannot be edited.");
        }

        if (document.IsFinalized)
        {
            throw Conflict(
                "Finalized documents are immutable.");
        }

        if (
            document.WorkflowState !=
                ManagedDocumentWorkflowStates.Draft &&
            document.WorkflowState !=
                ManagedDocumentWorkflowStates.Rejected)
        {
            throw Conflict(
                "Document content may only be edited while the document is Draft or Rejected.");
        }
    }

    private static async Task<ManagedDocument>
        RequireDocumentAsync(
            TenantDbContext db,
            Guid documentId,
            bool tracking,
            CancellationToken cancellationToken)
    {
        IQueryable<ManagedDocument> query =
            db.ManagedDocuments;

        if (!tracking)
        {
            query =
                query.AsNoTracking();
        }

        return
            await query.SingleOrDefaultAsync(
                x => x.Id == documentId,
                cancellationToken)
            ?? throw NotFound(
                "Managed document was not found.");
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

    private static void RequireLeaseOwnership(
        ManagedDocumentEditLease lease,
        ActiveSecurityContext context,
        Guid organizationId)
    {
        if (
            lease.HolderUserId !=
                context.UserId ||
            lease.TargetOrganizationId !=
                organizationId ||
            lease.ActorOrganizationId !=
                context.ActorOrganizationId ||
            !string.Equals(
                lease.AccessPath,
                context.AccessPath.ToString(),
                StringComparison.Ordinal) ||
            lease.AccessGrantId !=
                context.AccessGrantId)
        {
            throw Forbidden(
                "The document edit lease does not belong to the active security context.");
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

    private static void ReleaseLease(
        ManagedDocumentEditLease lease,
        DateTime nowUtc,
        string reason)
    {
        lease.ReleasedAtUtc =
            nowUtc;

        lease.ReleaseReason =
            reason;

        lease.ConcurrencyToken =
            Guid.NewGuid();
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
                "The document changed after it was loaded. Refresh and retry.");
        }
    }

    private static string NormalizeSchemaVersion(
        string? value)
    {
        var normalized =
            string.IsNullOrWhiteSpace(value)
                ? ManagedDocumentContentSchemaVersions.V1
                : value.Trim();

        if (normalized.Length > 50)
        {
            throw BadRequest(
                "Document content schema version cannot exceed 50 characters.");
        }

        return normalized;
    }

    private static string? NormalizeChangeSummary(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (normalized.Length > 1000)
        {
            throw BadRequest(
                "Document change summary cannot exceed 1000 characters.");
        }

        return normalized;
    }

    private static string NormalizeContentJson(
        string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw BadRequest(
                "Document content is required.");
        }

        if (
            Encoding.UTF8.GetByteCount(value) >
                MaxContentBytes)
        {
            throw BadRequest(
                "Document editor content exceeds the 4 MB limit.");
        }

        try
        {
            using var parsed =
                JsonDocument.Parse(
                    value,
                    new JsonDocumentOptions
                    {
                        AllowTrailingCommas = false,
                        CommentHandling =
                            JsonCommentHandling.Disallow,
                        MaxDepth = 128
                    });

            if (
                parsed.RootElement.ValueKind !=
                    JsonValueKind.Object)
            {
                throw BadRequest(
                    "Document editor content must be a JSON object.");
            }

            using var stream =
                new MemoryStream();

            using (
                var writer =
                    new Utf8JsonWriter(
                        stream,
                        new JsonWriterOptions
                        {
                            Indented = false
                        }))
            {
                WriteCanonicalJson(
                    writer,
                    parsed.RootElement);

                writer.Flush();
            }

            var canonical =
                Encoding.UTF8.GetString(
                    stream.ToArray());

            if (
                Encoding.UTF8.GetByteCount(
                    canonical) >
                MaxContentBytes)
            {
                throw BadRequest(
                    "Document editor content exceeds the 4 MB limit.");
            }

            return canonical;
        }
        catch (
            ManagedDocumentRegistryException)
        {
            throw;
        }
        catch (JsonException)
        {
            throw BadRequest(
                "Document editor content must contain valid JSON.");
        }
    }

    private static void WriteCanonicalJson(
        Utf8JsonWriter writer,
        JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();

                foreach (
                    var property in
                    element.EnumerateObject()
                        .OrderBy(
                            x => x.Name,
                            StringComparer.Ordinal))
                {
                    writer.WritePropertyName(
                        property.Name);

                    WriteCanonicalJson(
                        writer,
                        property.Value);
                }

                writer.WriteEndObject();

                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();

                foreach (
                    var item in
                    element.EnumerateArray())
                {
                    WriteCanonicalJson(
                        writer,
                        item);
                }

                writer.WriteEndArray();

                break;

            case JsonValueKind.String:
                writer.WriteStringValue(
                    element.GetString());

                break;

            case JsonValueKind.Number:
            case JsonValueKind.True:
            case JsonValueKind.False:
            case JsonValueKind.Null:
                element.WriteTo(writer);

                break;

            default:
                throw BadRequest(
                    "Document editor content contains an unsupported JSON value.");
        }
    }

    private static ManagedDocumentEditLeaseResult
        ToLeaseResult(
            ManagedDocumentEditLease lease,
            Guid documentConcurrencyToken,
            bool resumed) =>
        new(
            lease.Id,
            lease.LeaseToken,
            lease.ClientInstanceId,
            lease.HolderUserId,
            lease.ActorOrganizationId,
            lease.TargetOrganizationId,
            lease.AccessPath,
            lease.AccessGrantId,
            lease.AcquiredAtUtc,
            lease.LastHeartbeatAtUtc,
            lease.ExpiresAtUtc,
            lease.ReleasedAtUtc,
            lease.ReleaseReason,
            documentConcurrencyToken,
            resumed);

    private static ManagedDocumentEditLeaseViewResult
        ToLeaseView(
            ManagedDocumentEditLease lease,
            ActiveSecurityContext context) =>
        new(
            lease.Id,
            lease.ClientInstanceId,
            lease.HolderUserId,
            lease.ActorOrganizationId,
            lease.AccessPath,
            lease.AcquiredAtUtc,
            lease.LastHeartbeatAtUtc,
            lease.ExpiresAtUtc,
            lease.HolderUserId ==
                context.UserId &&
            lease.ActorOrganizationId ==
                context.ActorOrganizationId &&
            lease.AccessGrantId ==
                context.AccessGrantId);

    private static ManagedDocumentContentRevisionResult
        ToContentResult(
            ManagedDocumentContentRevision revision) =>
        new(
            revision.Id,
            revision.ManagedDocumentId,
            revision.RevisionNumber,
            revision.ParentRevisionId,
            revision.ClientSaveId,
            revision.ContentFormat,
            revision.ContentSchemaVersion,
            revision.ContentJson,
            revision.ContentLengthBytes,
            revision.ContentSha256Hash,
            revision.ChangeSummary,
            revision.CreatedByUserId,
            revision.ActorOrganizationId,
            revision.TargetOrganizationId,
            revision.AccessPath,
            revision.AccessGrantId,
            revision.CreatedAtUtc,
            revision.ResultingDocumentConcurrencyToken);

    private static void AddAudit(
        TenantDbContext db,
        ActiveSecurityContext context,
        Guid organizationId,
        string entityType,
        Guid entityId,
        string action,
        Guid managedDocumentId,
        object? detail = null)
    {
        db.ManagedDocumentRegistryAuditEvents.Add(
            new ManagedDocumentRegistryAuditEvent
            {
                EntityType =
                    entityType,
                EntityId =
                    entityId,
                ManagedDocumentId =
                    managedDocumentId,
                Action =
                    action,
                DetailJson =
                    detail is null
                        ? null
                        : JsonSerializer.Serialize(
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
                "The document changed concurrently. Refresh and retry.");
        }
        catch (DbUpdateException)
        {
            throw Conflict(
                "The document editing operation conflicts with existing persisted state.");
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