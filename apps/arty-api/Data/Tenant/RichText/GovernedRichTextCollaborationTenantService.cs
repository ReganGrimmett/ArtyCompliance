using System.Text.Json;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.RichText;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.RichText;

public sealed class
    GovernedRichTextCollaborationTenantService
{
    private const string ThreadCreatedEvent =
        "rich_text.comment.thread_created";

    private const string ReplyAddedEvent =
        "rich_text.comment.reply_added";

    private const string ThreadResolvedEvent =
        "rich_text.comment.thread_resolved";

    private const string ThreadReopenedEvent =
        "rich_text.comment.thread_reopened";

    private const string OrganizationOwnershipKind =
        "Organization";

    private readonly TenantDbContext
        _db;

    public
        GovernedRichTextCollaborationTenantService(
            TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<
        IReadOnlyList<
            GovernedRichTextCommentThreadResult>>
        ListAsync(
            Guid organizationId,
            string resourceType,
            Guid resourceId,
            Guid? assessmentId,
            string fieldKey,
            CancellationToken cancellationToken =
                default)
    {
        var identity =
            GovernedRichTextCollaborationRules
                .ValidateIdentity(
                    organizationId,
                    resourceType,
                    resourceId,
                    assessmentId,
                    fieldKey);

        await EnsureResourceExistsAsync(
            identity,
            requireWritable:
                false,
            cancellationToken);

        var threads =
            await _db
                .GovernedRichTextCommentThreads
                .AsNoTracking()
                .Where(
                    thread =>
                        thread.OrganizationId ==
                            identity.OrganizationId &&
                        thread.ResourceType ==
                            identity.ResourceType &&
                        thread.ResourceId ==
                            identity.ResourceId &&
                        thread.AssessmentId ==
                            identity.AssessmentId &&
                        thread.FieldKey ==
                            identity.FieldKey)
                .OrderBy(
                    thread =>
                        thread.CreatedAtUtc)
                .ThenBy(
                    thread =>
                        thread.Id)
                .ToArrayAsync(
                    cancellationToken);

        if (
            threads.Length >
                GovernedRichTextCollaborationRules
                    .MaximumThreadsPerField)
        {
            throw Conflict(
                "rich_text.comments.thread_limit_exceeded",
                "The governed rich-text field exceeds its supported collaboration thread limit.");
        }

        if (
            threads.Length ==
                0)
        {
            return Array.Empty<
                GovernedRichTextCommentThreadResult>();
        }

        var threadIds =
            threads
                .Select(
                    thread =>
                        thread.Id)
                .ToArray();

        var comments =
            await _db
                .GovernedRichTextComments
                .AsNoTracking()
                .Where(
                    comment =>
                        threadIds.Contains(
                            comment.ThreadId) &&
                        comment.OrganizationId ==
                            identity.OrganizationId)
                .OrderBy(
                    comment =>
                        comment.CreatedAtUtc)
                .ThenBy(
                    comment =>
                        comment.Id)
                .ToArrayAsync(
                    cancellationToken);

        var commentsByThread =
            comments
                .GroupBy(
                    comment =>
                        comment.ThreadId)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group.ToArray());

        if (
            commentsByThread.Values.Any(
                group =>
                    group.Length >
                    GovernedRichTextCollaborationRules
                        .MaximumCommentsPerThread))
        {
            throw Conflict(
                "rich_text.comments.comment_limit_exceeded",
                "A governed collaboration thread exceeds its supported comment limit.");
        }

        return threads
            .Select(
                thread =>
                    Result(
                        thread,
                        commentsByThread.TryGetValue(
                            thread.Id,
                            out var values)
                            ? values
                            : Array.Empty<
                                GovernedRichTextComment>()))
            .ToArray();
    }

    public async Task<
        GovernedRichTextCommentThreadResult>
        GetAsync(
            Guid organizationId,
            string resourceType,
            Guid resourceId,
            Guid? assessmentId,
            string fieldKey,
            Guid threadId,
            CancellationToken cancellationToken =
                default)
    {
        var identity =
            GovernedRichTextCollaborationRules
                .ValidateIdentity(
                    organizationId,
                    resourceType,
                    resourceId,
                    assessmentId,
                    fieldKey);

        await EnsureResourceExistsAsync(
            identity,
            requireWritable:
                false,
            cancellationToken);

        var thread =
            await LoadThreadAsync(
                identity,
                threadId,
                tracking:
                    false,
                cancellationToken);

        var comments =
            await LoadCommentsAsync(
                identity.OrganizationId,
                thread.Id,
                cancellationToken);

        return Result(
            thread,
            comments);
    }

    public async Task<
        GovernedRichTextCommentThreadResult>
        CreateThreadAsync(
            CreateGovernedRichTextCommentThreadCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        if (
            command.ThreadId ==
                Guid.Empty ||
            command.InitialCommentId ==
                Guid.Empty)
        {
            throw Validation(
                "rich_text.comments.operation_identity_required",
                "Comment thread and initial comment identifiers are required.");
        }

        var identity =
            GovernedRichTextCollaborationRules
                .ValidateIdentity(
                    command.OrganizationId,
                    command.ResourceType,
                    command.ResourceId,
                    command.AssessmentId,
                    command.FieldKey);

        var anchorText =
            NormalizeAnchorText(
                command.AnchorTextSnapshot);

        var body =
            NormalizeCommentBody(
                command.InitialCommentBody);

        /*
         * Confirm the resource still exists, but do not require it
         * writable until after an idempotent retry has been ruled out.
         */
        await EnsureResourceExistsAsync(
            identity,
            requireWritable:
                false,
            cancellationToken);

        var existing =
            await _db
                .GovernedRichTextCommentThreads
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    thread =>
                        thread.Id ==
                            command.ThreadId,
                    cancellationToken);

        if (
            existing is not null)
        {
            EnsureThreadScope(
                existing,
                identity);

            var existingInitial =
                await _db
                    .GovernedRichTextComments
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        comment =>
                            comment.Id ==
                                command.InitialCommentId &&
                            comment.ThreadId ==
                                existing.Id &&
                            comment.OrganizationId ==
                                identity.OrganizationId,
                        cancellationToken);

            if (
                existingInitial is null ||
                !string.Equals(
                    existing.AnchorTextSnapshot,
                    anchorText,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existingInitial.Body,
                    body,
                    StringComparison.Ordinal) ||
                existing.CreatedByUserId !=
                    command.Actor.UserId!.Value ||
                existingInitial.CreatedByUserId !=
                    command.Actor.UserId.Value)
            {
                throw Conflict(
                    "rich_text.comments.operation_reused",
                    "The comment thread identifier was already used for a different collaboration intent.");
            }

            var existingComments =
                await LoadCommentsAsync(
                    identity.OrganizationId,
                    existing.Id,
                    cancellationToken);

            return Result(
                existing,
                existingComments);
        }

        await EnsureResourceExistsAsync(
            identity,
            requireWritable:
                true,
            cancellationToken);

        var currentThreadCount =
            await _db
                .GovernedRichTextCommentThreads
                .AsNoTracking()
                .CountAsync(
                    thread =>
                        thread.OrganizationId ==
                            identity.OrganizationId &&
                        thread.ResourceType ==
                            identity.ResourceType &&
                        thread.ResourceId ==
                            identity.ResourceId &&
                        thread.AssessmentId ==
                            identity.AssessmentId &&
                        thread.FieldKey ==
                            identity.FieldKey,
                    cancellationToken);

        if (
            currentThreadCount >=
                GovernedRichTextCollaborationRules
                    .MaximumThreadsPerField)
        {
            throw Conflict(
                "rich_text.comments.thread_limit_reached",
                "This governed rich-text field has reached its collaboration thread limit.");
        }

        var now =
            DateTime.UtcNow;

        var thread =
            new GovernedRichTextCommentThread
            {
                Id =
                    command.ThreadId,

                OrganizationId =
                    identity.OrganizationId,

                ResourceType =
                    identity.ResourceType,

                ResourceId =
                    identity.ResourceId,

                AssessmentId =
                    identity.AssessmentId,

                FieldKey =
                    identity.FieldKey,

                AnchorTextSnapshot =
                    anchorText,

                Status =
                    GovernedRichTextCommentThreadStatuses
                        .Open,

                CreatedByUserId =
                    command.Actor.UserId!.Value,

                ActorOrganizationId =
                    command.Actor.ActorOrganizationId,

                AccessPath =
                    command.Actor.AccessPath!,

                Designation =
                    command.Actor.Designation,

                AccessGrantId =
                    command.Actor.AccessGrantId,

                CreatedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var comment =
            CreateComment(
                command.InitialCommentId,
                thread.Id,
                identity.OrganizationId,
                body,
                command.Actor,
                now);

        _db
            .GovernedRichTextCommentThreads
            .Add(
                thread);

        _db
            .GovernedRichTextComments
            .Add(
                comment);

        AddAudit(
            thread,
            comment.Id,
            ThreadCreatedEvent,
            command.Actor,
            new
            {
                AnchorTextLength =
                    anchorText.Length
            },
            now);

        await SaveAsync(
            cancellationToken);

        return Result(
            thread,
            new[]
            {
                comment
            });
    }

    public async Task<
        GovernedRichTextCommentThreadResult>
        AddReplyAsync(
            AddGovernedRichTextCommentReplyCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        if (
            command.CommentId ==
                Guid.Empty ||
            command.ThreadId ==
                Guid.Empty)
        {
            throw Validation(
                "rich_text.comments.operation_identity_required",
                "Comment and thread identifiers are required.");
        }

        var identity =
            GovernedRichTextCollaborationRules
                .ValidateIdentity(
                    command.OrganizationId,
                    command.ResourceType,
                    command.ResourceId,
                    command.AssessmentId,
                    command.FieldKey);

        var body =
            NormalizeCommentBody(
                command.Body);

        await EnsureResourceExistsAsync(
            identity,
            requireWritable:
                false,
            cancellationToken);

        var thread =
            await LoadThreadAsync(
                identity,
                command.ThreadId,
                tracking:
                    true,
                cancellationToken);

        /*
         * Idempotent committed retry is checked before lifecycle
         * writability and before the now-advanced concurrency token.
         */
        var existingComment =
            await _db
                .GovernedRichTextComments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    comment =>
                        comment.Id ==
                            command.CommentId,
                    cancellationToken);

        if (
            existingComment is not null)
        {
            if (
                existingComment.ThreadId !=
                    thread.Id ||
                existingComment.OrganizationId !=
                    identity.OrganizationId ||
                existingComment.CreatedByUserId !=
                    command.Actor.UserId!.Value ||
                !string.Equals(
                    existingComment.Body,
                    body,
                    StringComparison.Ordinal))
            {
                throw Conflict(
                    "rich_text.comments.comment_id_reused",
                    "The comment identifier was already used for a different collaboration intent.");
            }

            var retryComments =
                await LoadCommentsAsync(
                    identity.OrganizationId,
                    thread.Id,
                    cancellationToken);

            return Result(
                thread,
                retryComments);
        }

        await EnsureResourceExistsAsync(
            identity,
            requireWritable:
                true,
            cancellationToken);

        RequireOpenThread(
            thread);

        EnsureConcurrency(
            thread,
            command.ExpectedConcurrencyToken);

        var commentCount =
            await _db
                .GovernedRichTextComments
                .AsNoTracking()
                .CountAsync(
                    comment =>
                        comment.ThreadId ==
                            thread.Id &&
                        comment.OrganizationId ==
                            identity.OrganizationId,
                    cancellationToken);

        if (
            commentCount >=
                GovernedRichTextCollaborationRules
                    .MaximumCommentsPerThread)
        {
            throw Conflict(
                "rich_text.comments.comment_limit_reached",
                "This governed collaboration thread has reached its comment limit.");
        }

        var now =
            DateTime.UtcNow;

        var comment =
            CreateComment(
                command.CommentId,
                thread.Id,
                identity.OrganizationId,
                body,
                command.Actor,
                now);

        _db
            .GovernedRichTextComments
            .Add(
                comment);

        thread.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            thread,
            comment.Id,
            ReplyAddedEvent,
            command.Actor,
            new
            {
                CommentCount =
                    commentCount +
                    1
            },
            now);

        await SaveAsync(
            cancellationToken);

        var comments =
            await LoadCommentsAsync(
                identity.OrganizationId,
                thread.Id,
                cancellationToken);

        return Result(
            thread,
            comments);
    }

    public Task<
        GovernedRichTextCommentThreadResult>
        ResolveAsync(
            ChangeGovernedRichTextCommentThreadStatusCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        return ChangeStatusAsync(
            command,
            GovernedRichTextCommentThreadStatuses
                .Resolved,
            ThreadResolvedEvent,
            cancellationToken);
    }

    public Task<
        GovernedRichTextCommentThreadResult>
        ReopenAsync(
            ChangeGovernedRichTextCommentThreadStatusCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        return ChangeStatusAsync(
            command,
            GovernedRichTextCommentThreadStatuses
                .Open,
            ThreadReopenedEvent,
            cancellationToken);
    }

    private async Task<
        GovernedRichTextCommentThreadResult>
        ChangeStatusAsync(
            ChangeGovernedRichTextCommentThreadStatusCommand
                command,
            string targetStatus,
            string eventType,
            CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        var identity =
            GovernedRichTextCollaborationRules
                .ValidateIdentity(
                    command.OrganizationId,
                    command.ResourceType,
                    command.ResourceId,
                    command.AssessmentId,
                    command.FieldKey);

        await EnsureResourceExistsAsync(
            identity,
            requireWritable:
                false,
            cancellationToken);

        var thread =
            await LoadThreadAsync(
                identity,
                command.ThreadId,
                tracking:
                    true,
                cancellationToken);

        /*
         * A committed retry of the requested terminal state remains
         * idempotent even if lifecycle closure happened afterward.
         */
        if (
            string.Equals(
                thread.Status,
                targetStatus,
                StringComparison.Ordinal))
        {
            var existingComments =
                await LoadCommentsAsync(
                    identity.OrganizationId,
                    thread.Id,
                    cancellationToken);

            return Result(
                thread,
                existingComments);
        }

        await EnsureResourceExistsAsync(
            identity,
            requireWritable:
                true,
            cancellationToken);

        EnsureConcurrency(
            thread,
            command.ExpectedConcurrencyToken);

        var previousStatus =
            thread.Status;

        var now =
            DateTime.UtcNow;

        thread.Status =
            targetStatus;

        if (
            string.Equals(
                targetStatus,
                GovernedRichTextCommentThreadStatuses
                    .Resolved,
                StringComparison.Ordinal))
        {
            thread.ResolvedByUserId =
                command.Actor.UserId!.Value;

            thread.ResolvedAtUtc =
                now;
        }
        else
        {
            thread.ResolvedByUserId =
                null;

            thread.ResolvedAtUtc =
                null;
        }

        thread.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            thread,
            commentId:
                null,
            eventType,
            command.Actor,
            new
            {
                FromStatus =
                    previousStatus,

                ToStatus =
                    targetStatus
            },
            now);

        await SaveAsync(
            cancellationToken);

        var comments =
            await LoadCommentsAsync(
                identity.OrganizationId,
                thread.Id,
                cancellationToken);

        return Result(
            thread,
            comments);
    }

    private async Task EnsureResourceExistsAsync(
        GovernedRichTextCollaborationResourceIdentity
            identity,
        bool requireWritable,
        CancellationToken cancellationToken)
    {
        if (
            string.Equals(
                identity.ResourceType,
                GovernedRichTextCollaborationResourceTypes
                    .ArtifactNarrative,
                StringComparison.Ordinal))
        {
            var artifact =
                await _db
                    .Artifacts
                    .AsNoTracking()
                    .Where(
                        candidate =>
                            candidate.Id ==
                                identity.ResourceId &&
                            candidate.OwnerOrganizationId ==
                                identity.OrganizationId &&
                            candidate.OwnershipKind ==
                                OrganizationOwnershipKind)
                    .Select(
                        candidate =>
                            new
                            {
                                candidate.Id,
                                candidate.IsArchived,
                                candidate.IsDeleted
                            })
                    .SingleOrDefaultAsync(
                        cancellationToken);

            if (
                artifact is null)
            {
                throw NotFound(
                    "rich_text.comments.artifact_not_found",
                    "The governed Organization Artifact collaboration resource was not found.");
            }

            if (
                requireWritable &&
                (
                    artifact.IsArchived ||
                    artifact.IsDeleted
                ))
            {
                throw Conflict(
                    "rich_text.comments.artifact_not_writable",
                    "Archived or deleted Artifacts cannot be modified through rich-text collaboration.");
            }

            return;
        }

        var assessmentId =
            identity.AssessmentId!.Value;

        /*
         * TenantDbContext has already been routed to the target
         * Organization database. Assessment itself therefore does
         * not carry a second mutable Organization identity.
         */
        var assessment =
            await _db
                .Assessments
                .AsNoTracking()
                .Where(
                    candidate =>
                        candidate.Id ==
                            assessmentId)
                .Select(
                    candidate =>
                        new
                        {
                            candidate.Id,
                            candidate.IsFinalized
                        })
                .SingleOrDefaultAsync(
                    cancellationToken);

        if (
            assessment is null)
        {
            throw NotFound(
                "rich_text.comments.assessment_not_found",
                "The governed Assessment collaboration resource was not found.");
        }

        var objectiveExists =
            await _db
                .AssessmentFrameworkNodes
                .AsNoTracking()
                .AnyAsync(
                    node =>
                        node.Id ==
                            identity.ResourceId &&
                        node.AssessmentId ==
                            assessmentId &&
                        node.IsAssessable,
                    cancellationToken);

        if (
            !objectiveExists)
        {
            throw NotFound(
                "rich_text.comments.objective_not_found",
                "The governed Assessment Objective collaboration resource was not found.");
        }

        if (
            requireWritable &&
            assessment.IsFinalized)
        {
            throw Conflict(
                "rich_text.comments.assessment_finalized",
                "Finalized Assessments cannot be modified through rich-text collaboration.");
        }
    }

    private async Task<
        GovernedRichTextCommentThread>
        LoadThreadAsync(
            GovernedRichTextCollaborationResourceIdentity
                identity,
            Guid threadId,
            bool tracking,
            CancellationToken cancellationToken)
    {
        if (
            threadId ==
                Guid.Empty)
        {
            throw Validation(
                "rich_text.comments.thread_required",
                "Comment thread identifier is required.");
        }

        IQueryable<
            GovernedRichTextCommentThread>
            query =
                _db
                    .GovernedRichTextCommentThreads;

        if (
            !tracking)
        {
            query =
                query.AsNoTracking();
        }

        var thread =
            await query
                .SingleOrDefaultAsync(
                    candidate =>
                        candidate.Id ==
                            threadId &&
                        candidate.OrganizationId ==
                            identity.OrganizationId &&
                        candidate.ResourceType ==
                            identity.ResourceType &&
                        candidate.ResourceId ==
                            identity.ResourceId &&
                        candidate.AssessmentId ==
                            identity.AssessmentId &&
                        candidate.FieldKey ==
                            identity.FieldKey,
                    cancellationToken);

        return thread
            ??
            throw NotFound(
                "rich_text.comments.thread_not_found",
                "The governed comment thread was not found in this resource and field.");
    }

    private async Task<
        GovernedRichTextComment[]>
        LoadCommentsAsync(
            Guid organizationId,
            Guid threadId,
            CancellationToken cancellationToken)
    {
        var comments =
            await _db
                .GovernedRichTextComments
                .AsNoTracking()
                .Where(
                    comment =>
                        comment.OrganizationId ==
                            organizationId &&
                        comment.ThreadId ==
                            threadId)
                .OrderBy(
                    comment =>
                        comment.CreatedAtUtc)
                .ThenBy(
                    comment =>
                        comment.Id)
                .ToArrayAsync(
                    cancellationToken);

        if (
            comments.Length >
                GovernedRichTextCollaborationRules
                    .MaximumCommentsPerThread)
        {
            throw Conflict(
                "rich_text.comments.comment_limit_exceeded",
                "The governed collaboration thread exceeds its supported comment limit.");
        }

        return comments;
    }

    private static void EnsureThreadScope(
        GovernedRichTextCommentThread thread,
        GovernedRichTextCollaborationResourceIdentity
            identity)
    {
        if (
            thread.OrganizationId !=
                identity.OrganizationId ||
            !string.Equals(
                thread.ResourceType,
                identity.ResourceType,
                StringComparison.Ordinal) ||
            thread.ResourceId !=
                identity.ResourceId ||
            thread.AssessmentId !=
                identity.AssessmentId ||
            !string.Equals(
                thread.FieldKey,
                identity.FieldKey,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "rich_text.comments.thread_id_reused",
                "The comment thread identifier was already used for a different governed collaboration scope.");
        }
    }

    private static void RequireOpenThread(
        GovernedRichTextCommentThread thread)
    {
        if (
            !string.Equals(
                thread.Status,
                GovernedRichTextCommentThreadStatuses
                    .Open,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "rich_text.comments.thread_resolved",
                "Resolved collaboration threads must be reopened before adding replies.");
        }
    }

    private static
        GovernedRichTextComment
        CreateComment(
            Guid commentId,
            Guid threadId,
            Guid organizationId,
            string body,
            DefinitionActorContext actor,
            DateTime now)
    {
        return new
            GovernedRichTextComment
            {
                Id =
                    commentId,

                ThreadId =
                    threadId,

                OrganizationId =
                    organizationId,

                Body =
                    body,

                CreatedByUserId =
                    actor.UserId!.Value,

                ActorOrganizationId =
                    actor.ActorOrganizationId,

                AccessPath =
                    actor.AccessPath!,

                Designation =
                    actor.Designation,

                AccessGrantId =
                    actor.AccessGrantId,

                CreatedAtUtc =
                    now
            };
    }

    private void AddAudit(
        GovernedRichTextCommentThread thread,
        Guid? commentId,
        string eventType,
        DefinitionActorContext actor,
        object metadata,
        DateTime now)
    {
        var metadataJson =
            JsonSerializer.Serialize(
                metadata);

        if (
            metadataJson.Length >
                GovernedRichTextCollaborationLimits
                    .MaximumAuditMetadataLength)
        {
            throw Validation(
                "rich_text.comments.audit_metadata_too_long",
                "Collaboration audit metadata exceeds its governed length.");
        }

        _db
            .GovernedRichTextCommentAuditEvents
            .Add(
                new
                    GovernedRichTextCommentAuditEvent
                    {
                        ThreadId =
                            thread.Id,

                        CommentId =
                            commentId,

                        OrganizationId =
                            thread.OrganizationId,

                        ResourceType =
                            thread.ResourceType,

                        ResourceId =
                            thread.ResourceId,

                        AssessmentId =
                            thread.AssessmentId,

                        FieldKey =
                            thread.FieldKey,

                        EventType =
                            eventType,

                        MetadataJson =
                            metadataJson,

                        ActorUserId =
                            actor.UserId!.Value,

                        ActorOrganizationId =
                            actor.ActorOrganizationId,

                        AccessPath =
                            actor.AccessPath!,

                        Designation =
                            actor.Designation,

                        AccessGrantId =
                            actor.AccessGrantId,

                        OccurredAtUtc =
                            now
                    });
    }

    private static
        GovernedRichTextCommentThreadResult
        Result(
            GovernedRichTextCommentThread thread,
            IReadOnlyList<
                GovernedRichTextComment>
                comments)
    {
        var anchorTextSnapshot =
            thread.AnchorTextSnapshot;

        if (
            anchorTextSnapshot is null ||
            string.IsNullOrWhiteSpace(
                anchorTextSnapshot))
        {
            throw Conflict(
                "rich_text.comments.persisted_anchor_invalid",
                "The governed comment thread contains an invalid persisted anchor snapshot.");
        }

        return new
            GovernedRichTextCommentThreadResult(
                thread.Id,
                thread.OrganizationId,
                thread.ResourceType,
                thread.ResourceId,
                thread.AssessmentId,
                thread.FieldKey,
                anchorTextSnapshot,
                thread.Status,
                thread.CreatedByUserId,
                thread.ActorOrganizationId,
                thread.AccessPath,
                thread.Designation,
                thread.AccessGrantId,
                thread.CreatedAtUtc,
                thread.ResolvedByUserId,
                thread.ResolvedAtUtc,
                thread.ConcurrencyToken,
                comments
                    .Select(
                        comment =>
                            new
                                GovernedRichTextCommentResult(
                                    comment.Id,
                                    comment.ThreadId,
                                    comment.Body,
                                    comment.CreatedByUserId,
                                    comment.ActorOrganizationId,
                                    comment.AccessPath,
                                    comment.Designation,
                                    comment.AccessGrantId,
                                    comment.CreatedAtUtc))
                    .ToArray());
    }

    private static string NormalizeAnchorText(
        string value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            throw Validation(
                "rich_text.comments.anchor_text_required",
                "A non-empty text selection is required to create a governed comment thread.");
        }

        var normalized =
            value.Trim();

        if (
            normalized.Length >
                GovernedRichTextCollaborationLimits
                    .MaximumAnchorTextSnapshotLength)
        {
            throw Validation(
                "rich_text.comments.anchor_text_too_long",
                "The selected comment anchor text exceeds its governed length.");
        }

        return normalized;
    }

    private static string NormalizeCommentBody(
        string value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            throw Validation(
                "rich_text.comments.body_required",
                "Comment body is required.");
        }

        var normalized =
            value.Trim();

        if (
            normalized.Length >
                GovernedRichTextCollaborationLimits
                    .MaximumCommentBodyLength)
        {
            throw Validation(
                "rich_text.comments.body_too_long",
                "Comment body exceeds its governed length.");
        }

        return normalized;
    }

    private static void ValidateActor(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(
            actor);

        if (
            !actor.UserId.HasValue ||
            actor.UserId.Value ==
                Guid.Empty ||
            !actor.ActorOrganizationId.HasValue ||
            actor.ActorOrganizationId.Value ==
                Guid.Empty ||
            string.IsNullOrWhiteSpace(
                actor.AccessPath))
        {
            throw Forbidden(
                "rich_text.comments.actor_invalid",
                "Governed rich-text collaboration requires a fully attributed actor security context.");
        }
    }

    private static void EnsureConcurrency(
        GovernedRichTextCommentThread thread,
        Guid expectedConcurrencyToken)
    {
        if (
            expectedConcurrencyToken ==
                Guid.Empty ||
            thread.ConcurrencyToken !=
                expectedConcurrencyToken)
        {
            throw Conflict(
                "rich_text.comments.concurrency_conflict",
                "The governed comment thread changed concurrently. Reload it before retrying.");
        }
    }

    private async Task SaveAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (
            DbUpdateConcurrencyException
                exception)
        {
            throw new
                GovernedRichTextCollaborationTenantException(
                    StatusCodes.Status409Conflict,
                    "rich_text.comments.persistence_concurrency",
                    "Governed rich-text collaboration changed concurrently.",
                    exception);
        }
        catch (
            DbUpdateException
                exception)
        {
            throw new
                GovernedRichTextCollaborationTenantException(
                    StatusCodes.Status409Conflict,
                    "rich_text.comments.persistence_conflict",
                    "Governed rich-text collaboration violated a persistence constraint.",
                    exception);
        }
    }

    private static
        GovernedRichTextCollaborationTenantException
        Validation(
            string code,
            string message)
    {
        return new(
            StatusCodes.Status400BadRequest,
            code,
            message);
    }

    private static
        GovernedRichTextCollaborationTenantException
        Forbidden(
            string code,
            string message)
    {
        return new(
            StatusCodes.Status403Forbidden,
            code,
            message);
    }

    private static
        GovernedRichTextCollaborationTenantException
        NotFound(
            string code,
            string message)
    {
        return new(
            StatusCodes.Status404NotFound,
            code,
            message);
    }

    private static
        GovernedRichTextCollaborationTenantException
        Conflict(
            string code,
            string message)
    {
        return new(
            StatusCodes.Status409Conflict,
            code,
            message);
    }
}
