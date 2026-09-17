using System.Text.Json;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.ComplianceOperations;using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Findings;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Findings;

public sealed class FindingTenantService
{
    private readonly ICurrentSecurityContext
        _securityContext;

    public FindingTenantService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext;
    }

    public async Task<IReadOnlyList<AssessmentFinding>>
        ListAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            bool includeArchived = false,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        await RequireAssessmentAsync(
            db,
            assessmentId,
            requireMutable: false,
            cancellationToken);

        var query =
            db.Set<AssessmentFinding>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId);

        if (!includeArchived)
        {
            query =
                query.Where(
                    x => !x.IsArchived);
        }

        return await query
            .OrderBy(x => x.ReferenceCode)
            .ThenBy(x => x.CreatedAtUtc)
            .ToListAsync(
                cancellationToken);
    }

    public async Task<AssessmentFinding?>
        GetAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid findingId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        return await db
            .Set<AssessmentFinding>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == findingId,
                cancellationToken);
    }

    public async Task<AssessmentFindingResult>
        CreateAsync(
            TenantDbContext db,
            Guid organizationId,
            CreateAssessmentFindingRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            request.AssessmentId,
            requireMutable: true,
            cancellationToken);

        string? determinationSnapshot =
            null;

        if (request.AssessmentFrameworkNodeId
                .HasValue)
        {
            var node =
                await db
                    .Set<AssessmentFrameworkNode>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id ==
                                request
                                    .AssessmentFrameworkNodeId
                                    .Value &&
                            x.AssessmentId ==
                                request.AssessmentId,
                        cancellationToken);

            if (node is null)
            {
                throw NotFound(
                    "The assessment framework node was not found in the requested assessment.");
            }

            determinationSnapshot =
                node.Determination;
        }

        var referenceCode =
            NormalizeReferenceCode(
                request.ReferenceCode);

        if (referenceCode is null)
        {
            referenceCode =
                await TargetFriendlyNumberAllocator
                    .AllocateAsync(
                        db,
                        TargetFriendlyNumberPrefixes.Finding,
                        cancellationToken);
        }

        var duplicateExists =
            await db
                .Set<AssessmentFinding>()
                .AnyAsync(
                    x =>
                        x.ReferenceCode ==
                            referenceCode,
                    cancellationToken);

        if (duplicateExists)
        {
            throw Conflict(
                $"Finding reference '{referenceCode}' already exists for this target.");
        }

        var now =
            DateTime.UtcNow;

        var finding =
            new AssessmentFinding
            {
                AssessmentId =
                    request.AssessmentId,

                AssessmentFrameworkNodeId =
                    request.AssessmentFrameworkNodeId,

                ReferenceCode =
                    referenceCode,

                FindingTypeKey =
                    RequireText(
                        request.FindingTypeKey,
                        nameof(
                            request.FindingTypeKey),
                        100),

                Title =
                    RequireText(
                        request.Title,
                        nameof(request.Title),
                        500),

                Statement =
                    RequireText(
                        request.Statement,
                        nameof(request.Statement),
                        8000),

                Impact =
                    OptionalText(
                        request.Impact,
                        4000),

                Recommendation =
                    OptionalText(
                        request.Recommendation,
                        4000),

                SeverityKey =
                    OptionalText(
                        request.SeverityKey,
                        100),

                LifecycleState =
                    FindingLifecycleStates.Open,

                DeterminationSnapshot =
                    determinationSnapshot,

                SourceType =
                    RequireText(
                        request.SourceType,
                        nameof(request.SourceType),
                        100),

                SourceReference =
                    OptionalText(
                        request.SourceReference,
                        500),

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<AssessmentFinding>()
            .Add(finding);

        AddHistory(
            db,
            finding,
            current,
            organizationId,
            action: "Created",
            fromState: null,
            toState:
                FindingLifecycleStates.Open,
            detail:
                new
                {
                    finding.AssessmentId,
                    finding.AssessmentFrameworkNodeId,
                    finding.ReferenceCode
                });

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(
            finding);
    }

    public async Task<AssessmentFindingResult>
        UpdateAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid findingId,
            UpdateAssessmentFindingRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var finding =
            await RequireFindingAsync(
                db,
                findingId,
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            finding.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireExpectedConcurrency(
            finding,
            request.ExpectedConcurrencyToken);

        RequireContentMutable(
            finding);

        var before =
            Snapshot(
                finding);

        finding.FindingTypeKey =
            RequireText(
                request.FindingTypeKey,
                nameof(request.FindingTypeKey),
                100);

        finding.Title =
            RequireText(
                request.Title,
                nameof(request.Title),
                500);

        finding.Statement =
            RequireText(
                request.Statement,
                nameof(request.Statement),
                8000);

        finding.Impact =
            OptionalText(
                request.Impact,
                4000);

        finding.Recommendation =
            OptionalText(
                request.Recommendation,
                4000);

        finding.SeverityKey =
            OptionalText(
                request.SeverityKey,
                100);

        finding.UpdatedByUserId =
            current.UserId;

        finding.UpdatedAtUtc =
            DateTime.UtcNow;

        finding.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            finding,
            current,
            organizationId,
            action: "Updated",
            fromState:
                finding.LifecycleState,
            toState:
                finding.LifecycleState,
            detail:
                new
                {
                    Before = before
                });

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(
            finding);
    }

    public async Task<AssessmentFindingResult>
        TransitionAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid findingId,
            TransitionAssessmentFindingRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var finding =
            await RequireFindingAsync(
                db,
                findingId,
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            finding.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireExpectedConcurrency(
            finding,
            request.ExpectedConcurrencyToken);

        if (finding.IsArchived)
        {
            throw Conflict(
                "Archived findings cannot transition lifecycle state.");
        }

        var toState =
            RequireText(
                request.ToState,
                nameof(request.ToState),
                50);

        if (!FindingLifecycleStates.IsDefined(
                toState))
        {
            throw Validation(
                $"Unknown finding lifecycle state '{toState}'.");
        }

        var fromState =
            finding.LifecycleState;

        if (!FindingRules.CanTransition(
                fromState,
                toState))
        {
            throw Conflict(
                $"Finding cannot transition from '{fromState}' to '{toState}'.");
        }

        var now =
            DateTime.UtcNow;

        finding.LifecycleState =
            toState;

        finding.UpdatedByUserId =
            current.UserId;

        finding.UpdatedAtUtc =
            now;

        if (toState ==
            FindingLifecycleStates.Resolved)
        {
            finding.ResolvedByUserId =
                current.UserId;

            finding.ResolvedAtUtc =
                now;

            finding.ClosedByUserId =
                null;

            finding.ClosedAtUtc =
                null;
        }
        else if (toState ==
                 FindingLifecycleStates.Closed)
        {
            finding.ClosedByUserId =
                current.UserId;

            finding.ClosedAtUtc =
                now;
        }
        else if (toState ==
                 FindingLifecycleStates.Open)
        {
            finding.ResolvedByUserId =
                null;

            finding.ResolvedAtUtc =
                null;

            finding.ClosedByUserId =
                null;

            finding.ClosedAtUtc =
                null;
        }

        finding.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            finding,
            current,
            organizationId,
            action: "LifecycleTransition",
            fromState:
                fromState,
            toState:
                toState,
            detail:
                new
                {
                    Comment =
                        OptionalText(
                            request.Comment,
                            2000)
                });

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(
            finding);
    }

    public async Task<AssessmentFindingResult>
        ArchiveAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid findingId,
            ArchiveAssessmentFindingRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var finding =
            await RequireFindingAsync(
                db,
                findingId,
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            finding.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireExpectedConcurrency(
            finding,
            request.ExpectedConcurrencyToken);

        if (finding.IsArchived)
        {
            throw Conflict(
                "Finding is already archived.");
        }

        finding.IsArchived =
            true;

        finding.ArchivedByUserId =
            current.UserId;

        finding.ArchivedAtUtc =
            DateTime.UtcNow;

        finding.UpdatedByUserId =
            current.UserId;

        finding.UpdatedAtUtc =
            finding.ArchivedAtUtc;

        finding.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            finding,
            current,
            organizationId,
            action: "Archived",
            fromState:
                finding.LifecycleState,
            toState:
                finding.LifecycleState,
            detail: null);

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(
            finding);
    }

    public async Task<AssessmentFindingResult>
        RestoreAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid findingId,
            ArchiveAssessmentFindingRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var finding =
            await RequireFindingAsync(
                db,
                findingId,
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            finding.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireExpectedConcurrency(
            finding,
            request.ExpectedConcurrencyToken);

        if (!finding.IsArchived)
        {
            throw Conflict(
                "Finding is not archived.");
        }

        finding.IsArchived =
            false;

        finding.ArchivedByUserId =
            null;

        finding.ArchivedAtUtc =
            null;

        finding.UpdatedByUserId =
            current.UserId;

        finding.UpdatedAtUtc =
            DateTime.UtcNow;

        finding.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            finding,
            current,
            organizationId,
            action: "Restored",
            fromState:
                finding.LifecycleState,
            toState:
                finding.LifecycleState,
            detail: null);

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(
            finding);
    }

    public async Task<AssessmentFindingLink>
        AddLinkAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid findingId,
            CreateAssessmentFindingLinkRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var finding =
            await RequireFindingAsync(
                db,
                findingId,
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            finding.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireExpectedConcurrency(
            finding,
            request.ExpectedConcurrencyToken);

        RequireContentMutable(
            finding);

        if (!FindingLinkTypes.IsDefined(
                request.LinkType))
        {
            throw Validation(
                $"Unknown finding link type '{request.LinkType}'.");
        }

        if (request.TargetId ==
            Guid.Empty)
        {
            throw Validation(
                "Finding link target ID is required.");
        }

        await ValidateLinkTargetAsync(
            db,
            finding,
            request,
            cancellationToken);

        var duplicate =
            await db
                .Set<AssessmentFindingLink>()
                .AnyAsync(
                    x =>
                        x.FindingId ==
                            finding.Id &&
                        x.LinkType ==
                            request.LinkType &&
                        x.TargetId ==
                            request.TargetId &&
                        x.TargetVersionId ==
                            request.TargetVersionId &&
                        x.RelationshipType ==
                            request.RelationshipType,
                    cancellationToken);

        if (duplicate)
        {
            throw Conflict(
                "The requested finding link already exists.");
        }

        var link =
            new AssessmentFindingLink
            {
                FindingId =
                    finding.Id,

                LinkType =
                    request.LinkType,

                TargetId =
                    request.TargetId,

                TargetVersionId =
                    request.TargetVersionId,

                TargetStableKey =
                    OptionalText(
                        request.TargetStableKey,
                        250),

                RelationshipType =
                    RequireText(
                        request.RelationshipType,
                        nameof(
                            request.RelationshipType),
                        100),

                Notes =
                    OptionalText(
                        request.Notes,
                        2000),

                SortOrder =
                    request.SortOrder,

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        db.Set<AssessmentFindingLink>()
            .Add(link);

        finding.UpdatedByUserId =
            current.UserId;

        finding.UpdatedAtUtc =
            DateTime.UtcNow;

        finding.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            finding,
            current,
            organizationId,
            action: "LinkAdded",
            fromState:
                finding.LifecycleState,
            toState:
                finding.LifecycleState,
            detail:
                new
                {
                    link.LinkType,
                    link.TargetId,
                    link.TargetVersionId,
                    link.RelationshipType
                });

        await SaveAsync(
            db,
            cancellationToken);

        return link;
    }

    public async Task RemoveLinkAsync(
        TenantDbContext db,
        Guid organizationId,
        Guid findingId,
        Guid linkId,
        Guid expectedConcurrencyToken,
        CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var finding =
            await RequireFindingAsync(
                db,
                findingId,
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            finding.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireExpectedConcurrency(
            finding,
            expectedConcurrencyToken);

        RequireContentMutable(
            finding);

        var link =
            await db
                .Set<AssessmentFindingLink>()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == linkId &&
                        x.FindingId ==
                            finding.Id,
                    cancellationToken);

        if (link is null)
        {
            throw NotFound(
                "Finding link was not found.");
        }

        db.Set<AssessmentFindingLink>()
            .Remove(link);

        finding.UpdatedByUserId =
            current.UserId;

        finding.UpdatedAtUtc =
            DateTime.UtcNow;

        finding.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            finding,
            current,
            organizationId,
            action: "LinkRemoved",
            fromState:
                finding.LifecycleState,
            toState:
                finding.LifecycleState,
            detail:
                new
                {
                    link.LinkType,
                    link.TargetId,
                    link.TargetVersionId,
                    link.RelationshipType
                });

        await SaveAsync(
            db,
            cancellationToken);
    }

    public async Task<IReadOnlyList<AssessmentFindingHistory>>
        GetHistoryAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid findingId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        var exists =
            await db
                .Set<AssessmentFinding>()
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == findingId,
                    cancellationToken);

        if (!exists)
        {
            throw NotFound(
                "Finding was not found.");
        }

        return await db
            .Set<AssessmentFindingHistory>()
            .AsNoTracking()
            .Where(
                x => x.FindingId == findingId)
            .OrderBy(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .ToListAsync(
                cancellationToken);
    }

    private async Task ValidateLinkTargetAsync(
        TenantDbContext db,
        AssessmentFinding finding,
        CreateAssessmentFindingLinkRequest request,
        CancellationToken cancellationToken)
    {
        switch (request.LinkType)
        {
            case FindingLinkTypes.AssessmentNode:
            {
                var exists =
                    await db
                        .Set<AssessmentFrameworkNode>()
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.Id ==
                                    request.TargetId &&
                                x.AssessmentId ==
                                    finding.AssessmentId,
                            cancellationToken);

                if (!exists)
                {
                    throw NotFound(
                        "Assessment node link target was not found in the finding assessment.");
                }

                break;
            }

            case FindingLinkTypes.Artifact:
            {
                var exists =
                    await db
                        .Set<Artifact>()
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.Id ==
                                    request.TargetId &&
                                x.AssessmentId ==
                                    finding.AssessmentId &&
                                !x.IsDeleted,
                            cancellationToken);

                if (!exists)
                {
                    throw NotFound(
                        "Artifact link target was not found in the finding assessment.");
                }

                break;
            }

            case FindingLinkTypes.ArtifactVersion:
            {
                if (!request.TargetVersionId
                        .HasValue)
                {
                    throw Validation(
                        "ArtifactVersion links require TargetVersionId.");
                }

                var exists =
                    await db
                        .Set<ArtifactVersion>()
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.Id ==
                                    request
                                        .TargetVersionId
                                        .Value &&
                                x.ArtifactId ==
                                    request.TargetId &&
                                x.Artifact.AssessmentId ==
                                    finding.AssessmentId &&
                                !x.Artifact.IsDeleted,
                            cancellationToken);

                if (!exists)
                {
                    throw NotFound(
                        "Artifact version link target was not found in the finding assessment.");
                }

                break;
            }

            case FindingLinkTypes.ManagedDocument:
            {
                var document =
                    await db
                        .Set<ManagedDocument>()
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            x =>
                                x.Id ==
                                    request.TargetId,
                            cancellationToken);

                if (document is null ||
                    (document.AssessmentId.HasValue &&
                     document.AssessmentId.Value !=
                        finding.AssessmentId))
                {
                    throw NotFound(
                        "Managed document link target was not found for the finding assessment.");
                }

                break;
            }

            case FindingLinkTypes.ManagedDocumentVersion:
            {
                if (!request.TargetVersionId
                        .HasValue)
                {
                    throw Validation(
                        "ManagedDocumentVersion links require TargetVersionId.");
                }

                var document =
                    await db
                        .Set<ManagedDocument>()
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            x =>
                                x.Id ==
                                    request.TargetId,
                            cancellationToken);

                if (document is null ||
                    (document.AssessmentId.HasValue &&
                     document.AssessmentId.Value !=
                        finding.AssessmentId))
                {
                    throw NotFound(
                        "Managed document link target was not found for the finding assessment.");
                }

                var versionExists =
                    await db
                        .Set<ManagedDocumentVersion>()
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.Id ==
                                    request
                                        .TargetVersionId
                                        .Value &&
                                x.ManagedDocumentId ==
                                    request.TargetId,
                            cancellationToken);

                if (!versionExists)
                {
                    throw NotFound(
                        "Managed document version link target was not found.");
                }

                break;
            }

            case FindingLinkTypes.ExternalReference:
            {
                if (string.IsNullOrWhiteSpace(
                        request.TargetStableKey))
                {
                    throw Validation(
                        "ExternalReference links require TargetStableKey.");
                }

                break;
            }

            case FindingLinkTypes.Technology:
            {
                /*
                 * Technology is tenant-resident and
                 * therefore already bounded by the
                 * resolved dedicated tenant database.
                 * The registry remains independently
                 * versioned, so TargetStableKey is
                 * required until the later unified
                 * typed-reference resolver is added.
                 */
                if (string.IsNullOrWhiteSpace(
                        request.TargetStableKey))
                {
                    throw Validation(
                        "Technology links require TargetStableKey.");
                }

                break;
            }

            default:
                throw Validation(
                    $"Unsupported finding link type '{request.LinkType}'.");
        }
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (current is null)
        {
            throw Unauthorized(
                "An active security context is required.");
        }

        if (current.TargetOrganizationId !=
            organizationId)
        {
            throw Forbidden(
                "The requested organization does not match the active target organization.");
        }

        return current;
    }

    private static async Task<Assessment>
        RequireAssessmentAsync(
            TenantDbContext db,
            Guid? assessmentId,
            bool requireMutable,
            CancellationToken cancellationToken)
    {
        if (
            !assessmentId.HasValue ||
            assessmentId.Value == Guid.Empty)
        {
            throw Conflict(
                "Target-scoped Findings cannot be mutated through assessment-scoped Finding operations.");
        }
        var assessment =
            await db
                .Set<Assessment>()
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

        if (assessment is null)
        {
            throw NotFound(
                "Assessment was not found.");
        }

        if (requireMutable &&
            assessment.IsFinalized)
        {
            throw Conflict(
                "Finalized assessments are immutable. Reopen the assessment before modifying findings.");
        }

        return assessment;
    }

    private static async Task<AssessmentFinding>
        RequireFindingAsync(
            TenantDbContext db,
            Guid findingId,
            CancellationToken cancellationToken)
    {
        var finding =
            await db
                .Set<AssessmentFinding>()
                .SingleOrDefaultAsync(
                    x => x.Id == findingId,
                    cancellationToken);

        return finding ??
            throw NotFound(
                "Finding was not found.");
    }

    private static void RequireExpectedConcurrency(
        AssessmentFinding finding,
        Guid expectedConcurrencyToken)
    {
        if (expectedConcurrencyToken ==
                Guid.Empty ||
            finding.ConcurrencyToken !=
                expectedConcurrencyToken)
        {
            throw Conflict(
                "The finding has changed since it was loaded.");
        }
    }

    private static void RequireContentMutable(
        AssessmentFinding finding)
    {
        if (finding.IsArchived)
        {
            throw Conflict(
                "Archived findings are immutable.");
        }

        if (!FindingRules.IsContentMutable(
                finding.LifecycleState))
        {
            throw Conflict(
                "Closed findings are immutable. Reopen the finding before modifying content.");
        }
    }

    private static void AddHistory(
        TenantDbContext db,
        AssessmentFinding finding,
        ActiveSecurityContext current,
        Guid targetOrganizationId,
        string action,
        string? fromState,
        string? toState,
        object? detail)
    {
        db.Set<AssessmentFindingHistory>()
            .Add(
                new AssessmentFindingHistory
                {
                    FindingId =
                        finding.Id,

                    Action =
                        action,

                    FromState =
                        fromState,

                    ToState =
                        toState,

                    SnapshotJson =
                        JsonSerializer.Serialize(
                            Snapshot(
                                finding)),

                    DetailJson =
                        detail is null
                            ? null
                            : JsonSerializer.Serialize(
                                detail),

                    ActorUserId =
                        current.UserId,

                    ActorOrganizationId =
                        current.ActorOrganizationId,

                    TargetOrganizationId =
                        targetOrganizationId,

                    AccessPath =
                        current.AccessPath
                            .ToString(),

                    Designation =
                        current.Designation?
                            .ToString(),

                    AccessGrantId =
                        current.AccessGrantId,

                    CreatedAtUtc =
                        DateTime.UtcNow
                });
    }

    private static object Snapshot(
        AssessmentFinding finding) =>
        new
        {
            finding.Id,
            finding.AssessmentId,
            finding.AssessmentFrameworkNodeId,
            finding.ReferenceCode,
            finding.FindingTypeKey,
            finding.Title,
            finding.Statement,
            finding.Impact,
            finding.Recommendation,
            finding.SeverityKey,
            finding.LifecycleState,
            finding.DeterminationSnapshot,
            finding.SourceType,
            finding.SourceReference,
            finding.IsArchived,
            finding.ConcurrencyToken
        };

    private static AssessmentFindingResult
        ToResult(
            AssessmentFinding finding) =>
        new(
            finding.Id,
            finding.AssessmentId,
            finding.AssessmentFrameworkNodeId,
            finding.ReferenceCode,
            finding.FindingTypeKey,
            finding.LifecycleState,
            finding.DeterminationSnapshot,
            finding.IsArchived,
            finding.ConcurrencyToken);

    private static async Task SaveAsync(
        TenantDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new FindingTenantException(
                StatusCodes.Status409Conflict,
                "The finding changed concurrently.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            throw new FindingTenantException(
                StatusCodes.Status409Conflict,
                "The finding operation violated a persistence constraint.",
                exception);
        }
    }

    private static string RequireText(
        string? value,
        string fieldName,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(
                value))
        {
            throw Validation(
                $"{fieldName} is required.");
        }

        var normalized =
            value.Trim();

        if (normalized.Length >
            maximumLength)
        {
            throw Validation(
                $"{fieldName} cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static string? OptionalText(
        string? value,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(
                value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (normalized.Length >
            maximumLength)
        {
            throw Validation(
                $"Value cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static string? NormalizeReferenceCode(
        string? value)
    {
        var normalized =
            OptionalText(
                value,
                100);

        return normalized?
            .ToUpperInvariant();
    }

    private static FindingTenantException Unauthorized(
        string message) =>
        new(
            StatusCodes.Status401Unauthorized,
            message);

    private static FindingTenantException Forbidden(
        string message) =>
        new(
            StatusCodes.Status403Forbidden,
            message);

    private static FindingTenantException NotFound(
        string message) =>
        new(
            StatusCodes.Status404NotFound,
            message);

    private static FindingTenantException Conflict(
        string message) =>
        new(
            StatusCodes.Status409Conflict,
            message);

    private static FindingTenantException Validation(
        string message) =>
        new(
            StatusCodes.Status400BadRequest,
            message);
}

public sealed class FindingTenantException
    : Exception
{
    public FindingTenantException(
        int statusCode,
        string message)
        : base(message)
    {
        StatusCode =
            statusCode;
    }

    public FindingTenantException(
        int statusCode,
        string message,
        Exception innerException)
        : base(
            message,
            innerException)
    {
        StatusCode =
            statusCode;
    }

    public int StatusCode { get; }
}