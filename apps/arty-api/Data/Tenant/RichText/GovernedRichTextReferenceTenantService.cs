using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.Frameworks;
using Arty.Application.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.RichText;

public sealed class
    GovernedRichTextReferenceTenantService
{
    private const int MaximumSearchLength =
        200;

    private const int MaximumTake =
        50;

    private readonly ICurrentSecurityContext
        _securityContext;

    public GovernedRichTextReferenceTenantService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    public async Task<
        IReadOnlyList<
            GovernedRichTextReferenceTargetResult>>
        SearchAsync(
            TenantDbContext db,
            Guid organizationId,
            GovernedRichTextReferenceSearchRequest request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var search =
            NormalizeSearch(
                request.Search);

        var targetTypes =
            NormalizeTargetTypes(
                request.TargetTypes);

        var take =
            NormalizeTake(
                request.Take);

        var focusAssessmentId =
            ResolveFocusAssessmentId(
                current,
                request.CurrentAssessmentId);

        /*
         * This is a security scope, not merely a UI filter.
         * Assessment-scoped delegated/external contexts may not
         * discover objects from another assessment through this
         * organization-level catalog route.
         */
        var securityAssessmentId =
            current.AssessmentId;

        var perDomainTake =
            Math.Min(
                MaximumTake,
                Math.Max(
                    take,
                    take * 2));

        var candidates =
            new List<ReferenceCandidate>();

        if (
            Includes(
                targetTypes,
                GovernedRichTextReferenceTargetTypes
                    .Document) &&
            CanView(
                current,
                GovernedRichTextReferenceTargetTypes
                    .Document)
        )
        {
            await AddDocumentCandidatesAsync(
                db,
                candidates,
                search,
                securityAssessmentId,
                perDomainTake,
                cancellationToken);
        }

        /*
         * DocumentSection deliberately has no catalog source yet.
         * ManagedDocumentMapping.SectionAnchor is relationship
         * metadata, not a canonical authored-section identity.
         */

        if (
            Includes(
                targetTypes,
                GovernedRichTextReferenceTargetTypes
                    .Artifact) &&
            CanView(
                current,
                GovernedRichTextReferenceTargetTypes
                    .Artifact)
        )
        {
            await AddArtifactCandidatesAsync(
                db,
                candidates,
                organizationId,
                search,
                securityAssessmentId,
                perDomainTake,
                cancellationToken);
        }

        if (
            Includes(
                targetTypes,
                GovernedRichTextReferenceTargetTypes
                    .ArtifactVersion) &&
            CanView(
                current,
                GovernedRichTextReferenceTargetTypes
                    .ArtifactVersion)
        )
        {
            await AddArtifactVersionCandidatesAsync(
                db,
                candidates,
                organizationId,
                search,
                securityAssessmentId,
                perDomainTake,
                cancellationToken);
        }

        if (
            Includes(
                targetTypes,
                GovernedRichTextReferenceTargetTypes
                    .Evidence) &&
            CanView(
                current,
                GovernedRichTextReferenceTargetTypes
                    .Evidence)
        )
        {
            await AddEvidenceCandidatesAsync(
                db,
                candidates,
                organizationId,
                search,
                securityAssessmentId,
                perDomainTake,
                cancellationToken);
        }

        if (
            Includes(
                targetTypes,
                GovernedRichTextReferenceTargetTypes
                    .FrameworkRequirement) &&
            CanView(
                current,
                GovernedRichTextReferenceTargetTypes
                    .FrameworkRequirement)
        )
        {
            await AddFrameworkRequirementCandidatesAsync(
                db,
                candidates,
                search,
                securityAssessmentId,
                perDomainTake,
                cancellationToken);
        }

        if (
            Includes(
                targetTypes,
                GovernedRichTextReferenceTargetTypes
                    .Objective) &&
            CanView(
                current,
                GovernedRichTextReferenceTargetTypes
                    .Objective)
        )
        {
            await AddObjectiveCandidatesAsync(
                db,
                candidates,
                search,
                securityAssessmentId,
                perDomainTake,
                cancellationToken);
        }

        if (
            Includes(
                targetTypes,
                GovernedRichTextReferenceTargetTypes
                    .Assessment) &&
            CanView(
                current,
                GovernedRichTextReferenceTargetTypes
                    .Assessment)
        )
        {
            await AddAssessmentCandidatesAsync(
                db,
                candidates,
                search,
                securityAssessmentId,
                perDomainTake,
                cancellationToken);
        }

        if (
            Includes(
                targetTypes,
                GovernedRichTextReferenceTargetTypes
                    .Finding) &&
            CanView(
                current,
                GovernedRichTextReferenceTargetTypes
                    .Finding)
        )
        {
            await AddFindingCandidatesAsync(
                db,
                candidates,
                search,
                securityAssessmentId,
                perDomainTake,
                cancellationToken);
        }

        if (
            Includes(
                targetTypes,
                GovernedRichTextReferenceTargetTypes
                    .Poam) &&
            CanView(
                current,
                GovernedRichTextReferenceTargetTypes
                    .Poam)
        )
        {
            await AddPoamCandidatesAsync(
                db,
                candidates,
                search,
                securityAssessmentId,
                perDomainTake,
                cancellationToken);
        }

        if (
            Includes(
                targetTypes,
                GovernedRichTextReferenceTargetTypes
                    .Task) &&
            CanView(
                current,
                GovernedRichTextReferenceTargetTypes
                    .Task)
        )
        {
            await AddTaskCandidatesAsync(
                db,
                candidates,
                search,
                securityAssessmentId,
                perDomainTake,
                cancellationToken);
        }

        return candidates
            .GroupBy(
                candidate =>
                    (
                        candidate.TargetObjectType,
                        candidate.TargetObjectId,
                        candidate.TargetVersionId,
                        candidate.TargetSectionId
                    ))
            .Select(
                group =>
                    group
                        .OrderByDescending(
                            candidate =>
                                candidate.UpdatedAtUtc ??
                                DateTime.MinValue)
                        .First())
            .OrderBy(
                candidate =>
                    ScopeRank(
                        candidate,
                        focusAssessmentId))
            .ThenBy(
                candidate =>
                    MatchRank(
                        candidate,
                        search))
            .ThenByDescending(
                candidate =>
                    candidate.UpdatedAtUtc ??
                    DateTime.MinValue)
            .ThenBy(
                candidate =>
                    candidate.DisplayLabel,
                StringComparer.OrdinalIgnoreCase)
            .Take(take)
            .Select(ToResult)
            .ToArray();
    }

    public async Task<
        GovernedRichTextReferenceTargetResult>
        ResolveAsync(
            TenantDbContext db,
            Guid organizationId,
            GovernedRichTextReferenceResolveRequest request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        _ =
            ResolveFocusAssessmentId(
                current,
                request.CurrentAssessmentId);

        if (
            request.TargetObjectId ==
                Guid.Empty)
        {
            throw Validation(
                "rich_text.reference.identity_invalid",
                "Arty reference target identity cannot be empty.");
        }

        var targetType =
            NormalizeTargetType(
                request.TargetObjectType);

        if (
            !CanView(
                current,
                targetType)
        )
        {
            /*
             * Existence is intentionally not revealed when the
             * caller lacks the canonical domain permission.
             */
            throw NotFound();
        }

        return targetType switch
        {
            GovernedRichTextReferenceTargetTypes
                .Document =>
                await ResolveDocumentAsync(
                    db,
                    request,
                    current.AssessmentId,
                    cancellationToken),

            GovernedRichTextReferenceTargetTypes
                .DocumentSection =>
                throw new
                    GovernedRichTextReferenceTenantException(
                        StatusCodes.Status404NotFound,
                        "rich_text.reference.document_section_unavailable",
                        "The referenced Arty object was not found."),

            GovernedRichTextReferenceTargetTypes
                .Artifact =>
                await ResolveArtifactAsync(
                    db,
                    organizationId,
                    request,
                    current.AssessmentId,
                    cancellationToken),

            GovernedRichTextReferenceTargetTypes
                .ArtifactVersion =>
                await ResolveArtifactVersionAsync(
                    db,
                    organizationId,
                    request,
                    current.AssessmentId,
                    cancellationToken),

            GovernedRichTextReferenceTargetTypes
                .Evidence =>
                await ResolveEvidenceAsync(
                    db,
                    organizationId,
                    request,
                    current.AssessmentId,
                    cancellationToken),

            GovernedRichTextReferenceTargetTypes
                .FrameworkRequirement =>
                await ResolveFrameworkRequirementAsync(
                    db,
                    request,
                    current.AssessmentId,
                    cancellationToken),

            GovernedRichTextReferenceTargetTypes
                .Objective =>
                await ResolveObjectiveAsync(
                    db,
                    request,
                    current.AssessmentId,
                    cancellationToken),

            GovernedRichTextReferenceTargetTypes
                .Assessment =>
                await ResolveAssessmentAsync(
                    db,
                    request,
                    current.AssessmentId,
                    cancellationToken),

            GovernedRichTextReferenceTargetTypes
                .Finding =>
                await ResolveFindingAsync(
                    db,
                    request,
                    current.AssessmentId,
                    cancellationToken),

            GovernedRichTextReferenceTargetTypes
                .Poam =>
                await ResolvePoamAsync(
                    db,
                    request,
                    current.AssessmentId,
                    cancellationToken),

            GovernedRichTextReferenceTargetTypes
                .Task =>
                await ResolveTaskAsync(
                    db,
                    request,
                    current.AssessmentId,
                    cancellationToken),

            _ =>
                throw Validation(
                    "rich_text.reference.target_type_invalid",
                    "Arty reference target type is invalid.")
        };
    }

    private static async Task
        AddDocumentCandidatesAsync(
            TenantDbContext db,
            ICollection<ReferenceCandidate> destination,
            string? search,
            Guid? securityAssessmentId,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            db.ManagedDocuments
                .AsNoTracking()
                .Where(
                    document =>
                        !document.IsArchived);

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    document =>
                        document.AssessmentId ==
                            scope);
        }

        if (search is not null)
        {
            var normalized =
                search.ToLowerInvariant();

            query =
                query.Where(
                    document =>
                        document.Title
                            .ToLower()
                            .Contains(
                                normalized));
        }

        var rows =
            await query
                .OrderByDescending(
                    document =>
                        document.UpdatedAtUtc ??
                        document.CreatedAtUtc)
                .Take(take)
                .ToListAsync(
                    cancellationToken);

        foreach (var document in rows)
        {
            destination.Add(
                new ReferenceCandidate(
                    GovernedRichTextReferenceTargetTypes
                        .Document,
                    document.Id,
                    null,
                    null,
                    SafeLabel(
                        document.Title,
                        "Untitled document"),
                    SafeSecondary(
                        document.WorkflowState),
                    document.AssessmentId,
                    document.WorkflowState,
                    document.UpdatedAtUtc ??
                        document.CreatedAtUtc));
        }
    }
    private static async Task
        AddArtifactCandidatesAsync(
            TenantDbContext db,
            ICollection<ReferenceCandidate> destination,
            Guid organizationId,
            string? search,
            Guid? securityAssessmentId,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            BuildOrganizationArtifactQuery(
                db,
                organizationId,
                securityAssessmentId);

        if (search is not null)
        {
            var normalized =
                search.ToLowerInvariant();

            query =
                query.Where(
                    artifact =>
                        artifact.Name
                            .ToLower()
                            .Contains(
                                normalized) ||
                        artifact.ArtifactType
                            .ToLower()
                            .Contains(
                                normalized));
        }

        var rows =
            await query
                .OrderByDescending(
                    artifact =>
                        artifact.CreatedAtUtc)
                .Take(take)
                .ToListAsync(
                    cancellationToken);

        foreach (var artifact in rows)
        {
            destination.Add(
                new ReferenceCandidate(
                    GovernedRichTextReferenceTargetTypes
                        .Artifact,
                    artifact.Id,
                    null,
                    null,
                    SafeLabel(
                        artifact.Name,
                        "Untitled artifact"),
                    SafeSecondary(
                        artifact.ArtifactType),
                    securityAssessmentId,
                    artifact.Status,
                    artifact.CreatedAtUtc));
        }
    }

    private static async Task
        AddArtifactVersionCandidatesAsync(
            TenantDbContext db,
            ICollection<ReferenceCandidate> destination,
            Guid organizationId,
            string? search,
            Guid? securityAssessmentId,
            int take,
            CancellationToken cancellationToken)
    {
        var artifacts =
            BuildOrganizationArtifactQuery(
                db,
                organizationId,
                securityAssessmentId);

        var query =
            from version
                in db.ArtifactVersions
                    .AsNoTracking()
            join artifact
                in artifacts
                on version.ArtifactId
                equals artifact.Id
            select new
            {
                Artifact =
                    artifact,
                Version =
                    version
            };

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    row =>
                        db.AssessmentArtifactAssociations
                            .Any(
                                association =>
                                    association.AssessmentId ==
                                        scope &&
                                    association.ArtifactId ==
                                        row.Artifact.Id &&
                                    association
                                        .ArtifactOwnerOrganizationId ==
                                        organizationId &&
                                    association.IsActive &&
                                    (
                                        !association
                                            .ArtifactVersionId
                                            .HasValue ||
                                        association
                                            .ArtifactVersionId ==
                                            row.Version.Id
                                    )));
        }

        if (search is not null)
        {
            var normalized =
                search.ToLowerInvariant();

            query =
                query.Where(
                    row =>
                        row.Artifact.Name
                            .ToLower()
                            .Contains(
                                normalized) ||
                        row.Version.FileName
                            .ToLower()
                            .Contains(
                                normalized));
        }

        var rows =
            await query
                .OrderByDescending(
                    row =>
                        row.Version.CreatedAtUtc)
                .Take(take)
                .ToListAsync(
                    cancellationToken);

        foreach (var row in rows)
        {
            destination.Add(
                new ReferenceCandidate(
                    GovernedRichTextReferenceTargetTypes
                        .ArtifactVersion,
                    row.Artifact.Id,
                    row.Version.Id,
                    null,
                    SafeLabel(
                        row.Artifact.Name,
                        "Untitled artifact"),
                    SafeSecondary(
                        $"v{row.Version.VersionNumber} · {row.Version.FileName}"),
                    securityAssessmentId,
                    row.Version.LifecycleState,
                    row.Version.CreatedAtUtc));
        }
    }

    private static async Task
        AddEvidenceCandidatesAsync(
            TenantDbContext db,
            ICollection<ReferenceCandidate> destination,
            Guid organizationId,
            string? search,
            Guid? securityAssessmentId,
            int take,
            CancellationToken cancellationToken)
    {
        var artifacts =
            BuildOrganizationArtifactQuery(
                db,
                organizationId,
                securityAssessmentId)
                .Where(
                    artifact =>
                        artifact
                            .CurrentFinalizedVersionId
                            .HasValue);

        var query =
            from artifact
                in artifacts
            join version
                in db.ArtifactVersions
                    .AsNoTracking()
                on artifact
                    .CurrentFinalizedVersionId
                equals version.Id
            select new
            {
                Artifact =
                    artifact,
                Version =
                    version
            };

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    row =>
                        db.AssessmentArtifactAssociations
                            .Any(
                                association =>
                                    association.AssessmentId ==
                                        scope &&
                                    association.ArtifactId ==
                                        row.Artifact.Id &&
                                    association
                                        .ArtifactOwnerOrganizationId ==
                                        organizationId &&
                                    association.IsActive &&
                                    (
                                        !association
                                            .ArtifactVersionId
                                            .HasValue ||
                                        association
                                            .ArtifactVersionId ==
                                            row.Version.Id
                                    )));
        }

        if (search is not null)
        {
            var normalized =
                search.ToLowerInvariant();

            query =
                query.Where(
                    row =>
                        row.Artifact.Name
                            .ToLower()
                            .Contains(
                                normalized) ||
                        row.Version.FileName
                            .ToLower()
                            .Contains(
                                normalized));
        }

        var rows =
            await query
                .OrderByDescending(
                    row =>
                        row.Version.CreatedAtUtc)
                .Take(take)
                .ToListAsync(
                    cancellationToken);

        foreach (var row in rows)
        {
            destination.Add(
                new ReferenceCandidate(
                    GovernedRichTextReferenceTargetTypes
                        .Evidence,
                    row.Artifact.Id,
                    row.Version.Id,
                    null,
                    SafeLabel(
                        row.Artifact.Name,
                        "Untitled evidence"),
                    SafeSecondary(
                        $"Finalized evidence · v{row.Version.VersionNumber} · {row.Version.FileName}"),
                    securityAssessmentId,
                    row.Version.LifecycleState,
                    row.Version.CreatedAtUtc));
        }
    }

    private static async Task
        AddFrameworkRequirementCandidatesAsync(
            TenantDbContext db,
            ICollection<ReferenceCandidate> destination,
            string? search,
            Guid? securityAssessmentId,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            db.FrameworkNodes
                .AsNoTracking()
                .Where(
                    node =>
                        node.IsAssessable &&
                        (
                            node.CanonicalType ==
                                FrameworkNodeTypes
                                    .Control ||
                            node.CanonicalType ==
                                FrameworkNodeTypes
                                    .Requirement
                        ));

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    node =>
                        db.Assessments.Any(
                            assessment =>
                                assessment.Id ==
                                    scope &&
                                assessment
                                    .FrameworkVersionId ==
                                    node.FrameworkVersionId));
        }

        if (search is not null)
        {
            var normalized =
                search.ToLowerInvariant();

            query =
                query.Where(
                    node =>
                        node.Code
                            .ToLower()
                            .Contains(
                                normalized) ||
                        node.Title
                            .ToLower()
                            .Contains(
                                normalized) ||
                        node.Key
                            .ToLower()
                            .Contains(
                                normalized));
        }

        var rows =
            await query
                .OrderBy(node => node.Code)
                .ThenBy(node => node.Title)
                .Take(take)
                .ToListAsync(
                    cancellationToken);

        foreach (var node in rows)
        {
            destination.Add(
                new ReferenceCandidate(
                    GovernedRichTextReferenceTargetTypes
                        .FrameworkRequirement,
                    node.LogicalNodeId,
                    node.FrameworkVersionId,
                    null,
                    SafeLabel(
                        $"{node.Code} — {node.Title}",
                        node.Code),
                    SafeSecondary(
                        node.DisplayType),
                    securityAssessmentId,
                    null,
                    null));
        }
    }

    private static async Task
        AddObjectiveCandidatesAsync(
            TenantDbContext db,
            ICollection<ReferenceCandidate> destination,
            string? search,
            Guid? securityAssessmentId,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            from node
                in db.AssessmentFrameworkNodes
                    .AsNoTracking()
            join assessment
                in db.Assessments
                    .AsNoTracking()
                on node.AssessmentId
                equals assessment.Id
            where
                node.IsAssessable &&
                node.CanonicalType ==
                    FrameworkNodeTypes.Objective
            select new
            {
                Node =
                    node,
                Assessment =
                    assessment
            };

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    row =>
                        row.Node.AssessmentId ==
                            scope);
        }

        if (search is not null)
        {
            var normalized =
                search.ToLowerInvariant();

            query =
                query.Where(
                    row =>
                        row.Node.Code
                            .ToLower()
                            .Contains(
                                normalized) ||
                        row.Node.Title
                            .ToLower()
                            .Contains(
                                normalized) ||
                        row.Node.NodeKey
                            .ToLower()
                            .Contains(
                                normalized) ||
                        row.Assessment.Name
                            .ToLower()
                            .Contains(
                                normalized));
        }

        var rows =
            await query
                .OrderByDescending(
                    row =>
                        row.Node.UpdatedAtUtc ??
                        row.Node.CreatedAtUtc)
                .Take(take)
                .ToListAsync(
                    cancellationToken);

        foreach (var row in rows)
        {
            destination.Add(
                new ReferenceCandidate(
                    GovernedRichTextReferenceTargetTypes
                        .Objective,
                    row.Node.Id,
                    row.Node.FrameworkVersionId,
                    null,
                    SafeLabel(
                        $"{row.Node.Code} — {row.Node.Title}",
                        row.Node.Code),
                    SafeSecondary(
                        row.Assessment.Name),
                    row.Node.AssessmentId,
                    row.Node.WorkflowState,
                    row.Node.UpdatedAtUtc ??
                        row.Node.CreatedAtUtc));
        }
    }

    private static async Task
        AddAssessmentCandidatesAsync(
            TenantDbContext db,
            ICollection<ReferenceCandidate> destination,
            string? search,
            Guid? securityAssessmentId,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            db.Assessments
                .AsNoTracking();

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    assessment =>
                        assessment.Id ==
                            scope);
        }

        if (search is not null)
        {
            var normalized =
                search.ToLowerInvariant();

            query =
                query.Where(
                    assessment =>
                        assessment.Name
                            .ToLower()
                            .Contains(
                                normalized) ||
                        assessment.Framework
                            .ToLower()
                            .Contains(
                                normalized) ||
                        assessment.AssessmentType
                            .ToLower()
                            .Contains(
                                normalized) ||
                        assessment.Status
                            .ToLower()
                            .Contains(
                                normalized));
        }

        var rows =
            await query
                .OrderByDescending(
                    assessment =>
                        assessment.UpdatedAtUtc ??
                        assessment.CreatedAtUtc)
                .Take(take)
                .ToListAsync(
                    cancellationToken);

        foreach (var assessment in rows)
        {
            destination.Add(
                new ReferenceCandidate(
                    GovernedRichTextReferenceTargetTypes
                        .Assessment,
                    assessment.Id,
                    null,
                    null,
                    SafeLabel(
                        assessment.Name,
                        "Untitled assessment"),
                    SafeSecondary(
                        assessment.Framework),
                    assessment.Id,
                    assessment.Status,
                    assessment.UpdatedAtUtc ??
                        assessment.CreatedAtUtc));
        }
    }

    private static async Task
        AddFindingCandidatesAsync(
            TenantDbContext db,
            ICollection<ReferenceCandidate> destination,
            string? search,
            Guid? securityAssessmentId,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            db.Set<AssessmentFinding>()
                .AsNoTracking()
                .Where(
                    finding =>
                        !finding.IsArchived);

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    finding =>
                        finding.AssessmentId ==
                            scope);
        }

        if (search is not null)
        {
            var normalized =
                search.ToLowerInvariant();

            query =
                query.Where(
                    finding =>
                        finding.ReferenceCode
                            .ToLower()
                            .Contains(
                                normalized) ||
                        finding.Title
                            .ToLower()
                            .Contains(
                                normalized) ||
                        finding.Statement
                            .ToLower()
                            .Contains(
                                normalized));
        }

        var rows =
            await query
                .OrderByDescending(
                    finding =>
                        finding.UpdatedAtUtc ??
                        finding.CreatedAtUtc)
                .Take(take)
                .ToListAsync(
                    cancellationToken);

        foreach (var finding in rows)
        {
            destination.Add(
                new ReferenceCandidate(
                    GovernedRichTextReferenceTargetTypes
                        .Finding,
                    finding.Id,
                    null,
                    null,
                    SafeLabel(
                        string.IsNullOrWhiteSpace(
                            finding.ReferenceCode)
                            ? finding.Title
                            : $"{finding.ReferenceCode} — {finding.Title}",
                        "Finding"),
                    SafeSecondary(
                        finding.FindingTypeKey),
                    finding.AssessmentId,
                    finding.LifecycleState,
                    finding.UpdatedAtUtc ??
                        finding.CreatedAtUtc));
        }
    }

    private static async Task
        AddPoamCandidatesAsync(
            TenantDbContext db,
            ICollection<ReferenceCandidate> destination,
            string? search,
            Guid? securityAssessmentId,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            db.Set<AssessmentPoamPlan>()
                .AsNoTracking()
                .Where(
                    plan =>
                        !plan.IsArchived);

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    plan =>
                        plan.AssessmentId ==
                            scope);
        }

        if (search is not null)
        {
            var normalized =
                search.ToLowerInvariant();

            query =
                query.Where(
                    plan =>
                        plan.PlanKey
                            .ToLower()
                            .Contains(
                                normalized) ||
                        plan.Title
                            .ToLower()
                            .Contains(
                                normalized));
        }

        var rows =
            await query
                .OrderByDescending(
                    plan =>
                        plan.UpdatedAtUtc ??
                        plan.CreatedAtUtc)
                .Take(take)
                .ToListAsync(
                    cancellationToken);

        foreach (var plan in rows)
        {
            destination.Add(
                new ReferenceCandidate(
                    GovernedRichTextReferenceTargetTypes
                        .Poam,
                    plan.Id,
                    null,
                    null,
                    SafeLabel(
                        string.IsNullOrWhiteSpace(
                            plan.PlanKey)
                            ? plan.Title
                            : $"{plan.PlanKey} — {plan.Title}",
                        "POA&M"),
                    SafeSecondary(
                        plan.PurposeKey),
                    plan.AssessmentId,
                    plan.Status,
                    plan.UpdatedAtUtc ??
                        plan.CreatedAtUtc));
        }
    }

    private static async Task
        AddTaskCandidatesAsync(
            TenantDbContext db,
            ICollection<ReferenceCandidate> destination,
            string? search,
            Guid? securityAssessmentId,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            db.Set<AssessmentWorkItem>()
                .AsNoTracking()
                .Where(
                    workItem =>
                        !workItem.IsArchived);

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    workItem =>
                        workItem.AssessmentId ==
                            scope);
        }

        if (search is not null)
        {
            var normalized =
                search.ToLowerInvariant();

            query =
                query.Where(
                    workItem =>
                        workItem.WorkItemKey
                            .ToLower()
                            .Contains(
                                normalized) ||
                        workItem.Title
                            .ToLower()
                            .Contains(
                                normalized) ||
                        (
                            workItem.Description !=
                                null &&
                            workItem.Description
                                .ToLower()
                                .Contains(
                                    normalized)
                        ));
        }

        var rows =
            await query
                .OrderByDescending(
                    workItem =>
                        workItem.UpdatedAtUtc ??
                        workItem.CreatedAtUtc)
                .Take(take)
                .ToListAsync(
                    cancellationToken);

        foreach (var workItem in rows)
        {
            destination.Add(
                new ReferenceCandidate(
                    GovernedRichTextReferenceTargetTypes
                        .Task,
                    workItem.Id,
                    null,
                    null,
                    SafeLabel(
                        string.IsNullOrWhiteSpace(
                            workItem.WorkItemKey)
                            ? workItem.Title
                            : $"{workItem.WorkItemKey} — {workItem.Title}",
                        "Task"),
                    SafeSecondary(
                        workItem.Priority),
                    workItem.AssessmentId,
                    workItem.Status,
                    workItem.UpdatedAtUtc ??
                        workItem.CreatedAtUtc));
        }
    }

    private static IQueryable<Artifact>
        BuildOrganizationArtifactQuery(
            TenantDbContext db,
            Guid organizationId,
            Guid? securityAssessmentId)
    {
        var query =
            db.Artifacts
                .AsNoTracking()
                .Where(
                    artifact =>
                        artifact.AssessmentId ==
                            null &&
                        artifact.OwnerOrganizationId ==
                            organizationId &&
                        !artifact.IsDeleted &&
                        !artifact.IsArchived);

        if (!securityAssessmentId.HasValue)
        {
            return query;
        }

        var scope =
            securityAssessmentId.Value;

        return query.Where(
            artifact =>
                db.AssessmentArtifactAssociations
                    .Any(
                        association =>
                            association.AssessmentId ==
                                scope &&
                            association.ArtifactId ==
                                artifact.Id &&
                            association
                                .ArtifactOwnerOrganizationId ==
                                organizationId &&
                            association.IsActive));
    }

    private static async Task<
        GovernedRichTextReferenceTargetResult>
        ResolveDocumentAsync(
            TenantDbContext db,
            GovernedRichTextReferenceResolveRequest request,
            Guid? securityAssessmentId,
            CancellationToken cancellationToken)
    {
        RequireNoSection(
            request);

        var query =
            db.ManagedDocuments
                .AsNoTracking()
                .Where(
                    document =>
                        document.Id ==
                            request.TargetObjectId &&
                        !document.IsArchived);

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    document =>
                        document.AssessmentId ==
                            scope);
        }

        var document =
            await query.SingleOrDefaultAsync(
                cancellationToken)
            ?? throw NotFound();

        if (
            request.TargetVersionId.HasValue &&
            !await db.ManagedDocumentVersions
                .AsNoTracking()
                .AnyAsync(
                    version =>
                        version.Id ==
                            request.TargetVersionId.Value &&
                        version.ManagedDocumentId ==
                            document.Id,
                    cancellationToken)
        )
        {
            throw NotFound();
        }

        return new(
            GovernedRichTextReferenceTargetTypes
                .Document,
            document.Id,
            request.TargetVersionId,
            null,
            SafeLabel(
                document.Title,
                "Untitled document"),
            SafeSecondary(
                document.WorkflowState),
            document.AssessmentId,
            document.WorkflowState,
            document.UpdatedAtUtc ??
                document.CreatedAtUtc);
    }

    private static async Task<
        GovernedRichTextReferenceTargetResult>
        ResolveArtifactAsync(
            TenantDbContext db,
            Guid organizationId,
            GovernedRichTextReferenceResolveRequest request,
            Guid? securityAssessmentId,
            CancellationToken cancellationToken)
    {
        RequireNoSection(
            request);

        var artifact =
            await BuildOrganizationArtifactQuery(
                    db,
                    organizationId,
                    securityAssessmentId)
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            request.TargetObjectId,
                    cancellationToken)
            ?? throw NotFound();

        if (request.TargetVersionId.HasValue)
        {
            var versionId =
                request.TargetVersionId.Value;

            var versionExists =
                await db.ArtifactVersions
                    .AsNoTracking()
                    .AnyAsync(
                        version =>
                            version.Id ==
                                versionId &&
                            version.ArtifactId ==
                                artifact.Id,
                        cancellationToken);

            if (!versionExists)
            {
                throw NotFound();
            }

            await RequireScopedArtifactVersionAsync(
                db,
                organizationId,
                artifact.Id,
                versionId,
                securityAssessmentId,
                cancellationToken);
        }

        return new(
            GovernedRichTextReferenceTargetTypes
                .Artifact,
            artifact.Id,
            request.TargetVersionId,
            null,
            SafeLabel(
                artifact.Name,
                "Untitled artifact"),
            SafeSecondary(
                artifact.ArtifactType),
            securityAssessmentId,
            artifact.Status,
            artifact.CreatedAtUtc);
    }

    private static async Task<
        GovernedRichTextReferenceTargetResult>
        ResolveArtifactVersionAsync(
            TenantDbContext db,
            Guid organizationId,
            GovernedRichTextReferenceResolveRequest request,
            Guid? securityAssessmentId,
            CancellationToken cancellationToken)
    {
        RequireNoSection(
            request);

        var versionId =
            RequireVersion(
                request);

        var artifacts =
            BuildOrganizationArtifactQuery(
                db,
                organizationId,
                securityAssessmentId);

        var row =
            await (
                from version
                    in db.ArtifactVersions
                        .AsNoTracking()
                join artifact
                    in artifacts
                    on version.ArtifactId
                    equals artifact.Id
                where
                    artifact.Id ==
                        request.TargetObjectId &&
                    version.Id ==
                        versionId
                select new
                {
                    Artifact =
                        artifact,
                    Version =
                        version
                }
            )
            .SingleOrDefaultAsync(
                cancellationToken)
            ?? throw NotFound();

        await RequireScopedArtifactVersionAsync(
            db,
            organizationId,
            row.Artifact.Id,
            row.Version.Id,
            securityAssessmentId,
            cancellationToken);

        return new(
            GovernedRichTextReferenceTargetTypes
                .ArtifactVersion,
            row.Artifact.Id,
            row.Version.Id,
            null,
            SafeLabel(
                row.Artifact.Name,
                "Untitled artifact"),
            SafeSecondary(
                $"v{row.Version.VersionNumber} · {row.Version.FileName}"),
            securityAssessmentId,
            row.Version.LifecycleState,
            row.Version.CreatedAtUtc);
    }

    private static async Task<
        GovernedRichTextReferenceTargetResult>
        ResolveEvidenceAsync(
            TenantDbContext db,
            Guid organizationId,
            GovernedRichTextReferenceResolveRequest request,
            Guid? securityAssessmentId,
            CancellationToken cancellationToken)
    {
        RequireNoSection(
            request);

        var versionId =
            RequireVersion(
                request);

        var artifacts =
            BuildOrganizationArtifactQuery(
                db,
                organizationId,
                securityAssessmentId);

        /*
         * Evidence references are immutable historical identities.
         *
         * Discovery may offer the current finalized evidence
         * version, but a persisted reference remains pinned to the
         * exact finalized/released ArtifactVersion selected when
         * the reference was created.
         */
        var row =
            await (
                from version
                    in db.ArtifactVersions
                        .AsNoTracking()
                join artifact
                    in artifacts
                    on version.ArtifactId
                    equals artifact.Id
                where
                    artifact.Id ==
                        request.TargetObjectId &&
                    version.Id ==
                        versionId &&
                    version.LifecycleState ==
                        "Finalized" &&
                    version.StorageState ==
                        "Released"
                select new
                {
                    Artifact =
                        artifact,
                    Version =
                        version
                }
            )
            .SingleOrDefaultAsync(
                cancellationToken)
            ?? throw NotFound();

        await RequireScopedArtifactVersionAsync(
            db,
            organizationId,
            row.Artifact.Id,
            row.Version.Id,
            securityAssessmentId,
            cancellationToken);

        return new(
            GovernedRichTextReferenceTargetTypes
                .Evidence,
            row.Artifact.Id,
            row.Version.Id,
            null,
            SafeLabel(
                row.Artifact.Name,
                "Untitled evidence"),
            SafeSecondary(
                $"Finalized evidence · v{row.Version.VersionNumber} · {row.Version.FileName}"),
            securityAssessmentId,
            row.Version.LifecycleState,
            row.Version.CreatedAtUtc);
    }

    private static async Task
        RequireScopedArtifactVersionAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid artifactId,
            Guid versionId,
            Guid? securityAssessmentId,
            CancellationToken cancellationToken)
    {
        if (!securityAssessmentId.HasValue)
        {
            return;
        }

        var scope =
            securityAssessmentId.Value;

        var visible =
            await db.AssessmentArtifactAssociations
                .AsNoTracking()
                .AnyAsync(
                    association =>
                        association.AssessmentId ==
                            scope &&
                        association.ArtifactId ==
                            artifactId &&
                        association
                            .ArtifactOwnerOrganizationId ==
                            organizationId &&
                        association.IsActive &&
                        (
                            !association
                                .ArtifactVersionId
                                .HasValue ||
                            association.ArtifactVersionId ==
                                versionId
                        ),
                    cancellationToken);

        if (!visible)
        {
            throw NotFound();
        }
    }

    private static async Task<
        GovernedRichTextReferenceTargetResult>
        ResolveFrameworkRequirementAsync(
            TenantDbContext db,
            GovernedRichTextReferenceResolveRequest request,
            Guid? securityAssessmentId,
            CancellationToken cancellationToken)
    {
        RequireNoSection(
            request);

        var frameworkVersionId =
            RequireVersion(
                request);

        var query =
            db.FrameworkNodes
                .AsNoTracking()
                .Where(
                    node =>
                        node.LogicalNodeId ==
                            request.TargetObjectId &&
                        node.FrameworkVersionId ==
                            frameworkVersionId &&
                        node.IsAssessable &&
                        (
                            node.CanonicalType ==
                                FrameworkNodeTypes
                                    .Control ||
                            node.CanonicalType ==
                                FrameworkNodeTypes
                                    .Requirement
                        ));

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    node =>
                        db.Assessments.Any(
                            assessment =>
                                assessment.Id ==
                                    scope &&
                                assessment
                                    .FrameworkVersionId ==
                                    node.FrameworkVersionId));
        }

        var node =
            await query.SingleOrDefaultAsync(
                cancellationToken)
            ?? throw NotFound();

        return new(
            GovernedRichTextReferenceTargetTypes
                .FrameworkRequirement,
            node.LogicalNodeId,
            node.FrameworkVersionId,
            null,
            SafeLabel(
                $"{node.Code} — {node.Title}",
                node.Code),
            SafeSecondary(
                node.DisplayType),
            securityAssessmentId,
            null,
            null);
    }

    private static async Task<
        GovernedRichTextReferenceTargetResult>
        ResolveObjectiveAsync(
            TenantDbContext db,
            GovernedRichTextReferenceResolveRequest request,
            Guid? securityAssessmentId,
            CancellationToken cancellationToken)
    {
        RequireNoSection(
            request);

        var frameworkVersionId =
            RequireVersion(
                request);

        var query =
            from node
                in db.AssessmentFrameworkNodes
                    .AsNoTracking()
            join assessment
                in db.Assessments
                    .AsNoTracking()
                on node.AssessmentId
                equals assessment.Id
            where
                node.Id ==
                    request.TargetObjectId &&
                node.FrameworkVersionId ==
                    frameworkVersionId &&
                node.IsAssessable &&
                node.CanonicalType ==
                    FrameworkNodeTypes.Objective
            select new
            {
                Node =
                    node,
                Assessment =
                    assessment
            };

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    row =>
                        row.Node.AssessmentId ==
                            scope);
        }

        var row =
            await query.SingleOrDefaultAsync(
                cancellationToken)
            ?? throw NotFound();

        return new(
            GovernedRichTextReferenceTargetTypes
                .Objective,
            row.Node.Id,
            row.Node.FrameworkVersionId,
            null,
            SafeLabel(
                $"{row.Node.Code} — {row.Node.Title}",
                row.Node.Code),
            SafeSecondary(
                row.Assessment.Name),
            row.Node.AssessmentId,
            row.Node.WorkflowState,
            row.Node.UpdatedAtUtc ??
                row.Node.CreatedAtUtc);
    }

    private static async Task<
        GovernedRichTextReferenceTargetResult>
        ResolveAssessmentAsync(
            TenantDbContext db,
            GovernedRichTextReferenceResolveRequest request,
            Guid? securityAssessmentId,
            CancellationToken cancellationToken)
    {
        RequireUnversioned(
            request);

        var query =
            db.Assessments
                .AsNoTracking()
                .Where(
                    assessment =>
                        assessment.Id ==
                            request.TargetObjectId);

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    assessment =>
                        assessment.Id ==
                            scope);
        }

        var assessment =
            await query.SingleOrDefaultAsync(
                cancellationToken)
            ?? throw NotFound();

        return new(
            GovernedRichTextReferenceTargetTypes
                .Assessment,
            assessment.Id,
            null,
            null,
            SafeLabel(
                assessment.Name,
                "Untitled assessment"),
            SafeSecondary(
                assessment.Framework),
            assessment.Id,
            assessment.Status,
            assessment.UpdatedAtUtc ??
                assessment.CreatedAtUtc);
    }

    private static async Task<
        GovernedRichTextReferenceTargetResult>
        ResolveFindingAsync(
            TenantDbContext db,
            GovernedRichTextReferenceResolveRequest request,
            Guid? securityAssessmentId,
            CancellationToken cancellationToken)
    {
        RequireUnversioned(
            request);

        var query =
            db.Set<AssessmentFinding>()
                .AsNoTracking()
                .Where(
                    finding =>
                        finding.Id ==
                            request.TargetObjectId &&
                        !finding.IsArchived);

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    finding =>
                        finding.AssessmentId ==
                            scope);
        }

        var finding =
            await query.SingleOrDefaultAsync(
                cancellationToken)
            ?? throw NotFound();

        return new(
            GovernedRichTextReferenceTargetTypes
                .Finding,
            finding.Id,
            null,
            null,
            SafeLabel(
                string.IsNullOrWhiteSpace(
                    finding.ReferenceCode)
                    ? finding.Title
                    : $"{finding.ReferenceCode} — {finding.Title}",
                "Finding"),
            SafeSecondary(
                finding.FindingTypeKey),
            finding.AssessmentId,
            finding.LifecycleState,
            finding.UpdatedAtUtc ??
                finding.CreatedAtUtc);
    }

    private static async Task<
        GovernedRichTextReferenceTargetResult>
        ResolvePoamAsync(
            TenantDbContext db,
            GovernedRichTextReferenceResolveRequest request,
            Guid? securityAssessmentId,
            CancellationToken cancellationToken)
    {
        RequireUnversioned(
            request);

        var query =
            db.Set<AssessmentPoamPlan>()
                .AsNoTracking()
                .Where(
                    plan =>
                        plan.Id ==
                            request.TargetObjectId &&
                        !plan.IsArchived);

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    plan =>
                        plan.AssessmentId ==
                            scope);
        }

        var plan =
            await query.SingleOrDefaultAsync(
                cancellationToken)
            ?? throw NotFound();

        return new(
            GovernedRichTextReferenceTargetTypes
                .Poam,
            plan.Id,
            null,
            null,
            SafeLabel(
                string.IsNullOrWhiteSpace(
                    plan.PlanKey)
                    ? plan.Title
                    : $"{plan.PlanKey} — {plan.Title}",
                "POA&M"),
            SafeSecondary(
                plan.PurposeKey),
            plan.AssessmentId,
            plan.Status,
            plan.UpdatedAtUtc ??
                plan.CreatedAtUtc);
    }

    private static async Task<
        GovernedRichTextReferenceTargetResult>
        ResolveTaskAsync(
            TenantDbContext db,
            GovernedRichTextReferenceResolveRequest request,
            Guid? securityAssessmentId,
            CancellationToken cancellationToken)
    {
        RequireUnversioned(
            request);

        var query =
            db.Set<AssessmentWorkItem>()
                .AsNoTracking()
                .Where(
                    workItem =>
                        workItem.Id ==
                            request.TargetObjectId &&
                        !workItem.IsArchived);

        if (securityAssessmentId.HasValue)
        {
            var scope =
                securityAssessmentId.Value;

            query =
                query.Where(
                    workItem =>
                        workItem.AssessmentId ==
                            scope);
        }

        var workItem =
            await query.SingleOrDefaultAsync(
                cancellationToken)
            ?? throw NotFound();

        return new(
            GovernedRichTextReferenceTargetTypes
                .Task,
            workItem.Id,
            null,
            null,
            SafeLabel(
                string.IsNullOrWhiteSpace(
                    workItem.WorkItemKey)
                    ? workItem.Title
                    : $"{workItem.WorkItemKey} — {workItem.Title}",
                "Task"),
            SafeSecondary(
                workItem.Priority),
            workItem.AssessmentId,
            workItem.Status,
            workItem.UpdatedAtUtc ??
                workItem.CreatedAtUtc);
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken)
            ?? throw Forbidden(
                "rich_text.reference.context_required",
                "An active security context is required.");

        if (
            current.TargetOrganizationId !=
                organizationId)
        {
            throw Forbidden(
                "rich_text.reference.target_organization_mismatch",
                "The requested Organization does not match the active target Organization.");
        }

        return current;
    }

    private static Guid?
        ResolveFocusAssessmentId(
            ActiveSecurityContext current,
            Guid? requestedAssessmentId)
    {
        if (
            requestedAssessmentId.HasValue &&
            requestedAssessmentId.Value ==
                Guid.Empty)
        {
            throw Validation(
                "rich_text.reference.assessment_scope_invalid",
                "Current Assessment identity cannot be empty.");
        }

        if (
            current.AssessmentId.HasValue &&
            requestedAssessmentId.HasValue &&
            current.AssessmentId.Value !=
                requestedAssessmentId.Value)
        {
            throw Forbidden(
                "rich_text.reference.assessment_scope_mismatch",
                "The active security context is scoped to a different Assessment.");
        }

        return
            current.AssessmentId ??
            requestedAssessmentId;
    }

    private static bool CanView(
        ActiveSecurityContext current,
        string targetType)
    {
        return targetType switch
        {
            GovernedRichTextReferenceTargetTypes
                .Document or
            GovernedRichTextReferenceTargetTypes
                .DocumentSection =>
                current.HasPermission(
                    ArtyPermissions.Document.View),

            GovernedRichTextReferenceTargetTypes
                .Artifact or
            GovernedRichTextReferenceTargetTypes
                .ArtifactVersion or
            GovernedRichTextReferenceTargetTypes
                .Evidence =>
                current.HasPermission(
                    ArtyPermissions.Artifact.View),

            GovernedRichTextReferenceTargetTypes
                .FrameworkRequirement =>
                current.HasPermission(
                    ArtyPermissions.Framework.View),

            GovernedRichTextReferenceTargetTypes
                .Objective =>
                current.HasPermission(
                    ArtyPermissions.Assessment.View) &&
                current.HasPermission(
                    ArtyPermissions
                        .AssessmentObjective
                        .View),

            GovernedRichTextReferenceTargetTypes
                .Assessment =>
                current.HasPermission(
                    ArtyPermissions.Assessment.View),

            GovernedRichTextReferenceTargetTypes
                .Finding =>
                current.HasPermission(
                    ArtyPermissions.Finding.View),

            GovernedRichTextReferenceTargetTypes
                .Poam =>
                current.HasPermission(
                    ArtyPermissions.Poam.View),

            GovernedRichTextReferenceTargetTypes
                .Task =>
                current.HasPermission(
                    ArtyPermissions.Work.View),

            _ =>
                false
        };
    }

    private static IReadOnlySet<string>
        NormalizeTargetTypes(
            IReadOnlyList<string>? values)
    {
        if (
            values is null ||
            values.Count == 0)
        {
            return new HashSet<string>(
                GovernedRichTextReferenceTargetTypes
                    .Ordered,
                StringComparer.Ordinal);
        }

        var normalized =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (var value in values)
        {
            normalized.Add(
                NormalizeTargetType(
                    value));
        }

        return normalized;
    }

    private static string
        NormalizeTargetType(
            string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Validation(
                "rich_text.reference.target_type_invalid",
                "Arty reference target type is required.");
        }

        var canonical =
            GovernedRichTextReferenceTargetTypes
                .Ordered
                .SingleOrDefault(
                    candidate =>
                        string.Equals(
                            candidate,
                            value.Trim(),
                            StringComparison.OrdinalIgnoreCase));

        return canonical ??
            throw Validation(
                "rich_text.reference.target_type_invalid",
                "Arty reference target type is invalid.");
    }

    private static string?
        NormalizeSearch(
            string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (
            normalized.Length >
                MaximumSearchLength)
        {
            throw Validation(
                "rich_text.reference.search_invalid",
                $"Reference search cannot exceed {MaximumSearchLength} characters.");
        }

        return normalized;
    }

    private static int NormalizeTake(
        int value)
    {
        if (
            value < 1 ||
            value > MaximumTake)
        {
            throw Validation(
                "rich_text.reference.take_invalid",
                $"Reference result count must be between 1 and {MaximumTake}.");
        }

        return value;
    }

    private static bool Includes(
        IReadOnlySet<string> targetTypes,
        string targetType) =>
        targetTypes.Contains(
            targetType);

    private static Guid RequireVersion(
        GovernedRichTextReferenceResolveRequest
            request)
    {
        if (
            !request.TargetVersionId.HasValue ||
            request.TargetVersionId.Value ==
                Guid.Empty)
        {
            throw Validation(
                "rich_text.reference.version_required",
                "This Arty reference target requires an exact version identity.");
        }

        return request.TargetVersionId.Value;
    }

    private static void RequireNoSection(
        GovernedRichTextReferenceResolveRequest
            request)
    {
        if (
            !string.IsNullOrWhiteSpace(
                request.TargetSectionId))
        {
            throw Validation(
                "rich_text.reference.section_invalid",
                "This Arty reference target does not accept a section identity.");
        }
    }

    private static void RequireUnversioned(
        GovernedRichTextReferenceResolveRequest
            request)
    {
        RequireNoSection(
            request);

        if (request.TargetVersionId.HasValue)
        {
            throw Validation(
                "rich_text.reference.version_invalid",
                "This Arty reference target does not accept a version identity.");
        }
    }

    private static int ScopeRank(
        ReferenceCandidate candidate,
        Guid? focusAssessmentId)
    {
        if (!focusAssessmentId.HasValue)
        {
            return 0;
        }

        return
            candidate.AssessmentId ==
                focusAssessmentId.Value
                ? 0
                : 1;
    }

    private static int MatchRank(
        ReferenceCandidate candidate,
        string? search)
    {
        if (search is null)
        {
            return 0;
        }

        if (
            candidate.DisplayLabel
                .StartsWith(
                    search,
                    StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        if (
            candidate.SecondaryLabel is not null &&
            candidate.SecondaryLabel
                .StartsWith(
                    search,
                    StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        return 2;
    }

    private static string SafeLabel(
        string? value,
        string fallback)
    {
        var normalized =
            StripControlCharacters(
                value)
                ?.Trim();

        if (string.IsNullOrWhiteSpace(normalized))
        {
            normalized =
                fallback;
        }

        return normalized.Length <= 300
            ? normalized
            : normalized[..300];
    }

    private static string? SafeSecondary(
        string? value)
    {
        var normalized =
            StripControlCharacters(
                value)
                ?.Trim();

        if (string.IsNullOrWhiteSpace(normalized))
        {
            return null;
        }

        return normalized.Length <= 500
            ? normalized
            : normalized[..500];
    }

    private static string? StripControlCharacters(
        string? value)
    {
        if (value is null)
        {
            return null;
        }

        return string.Concat(
            value.Where(
                character =>
                    !char.IsControl(
                        character)));
    }

    private static
        GovernedRichTextReferenceTargetResult
        ToResult(
            ReferenceCandidate candidate) =>
        new(
            candidate.TargetObjectType,
            candidate.TargetObjectId,
            candidate.TargetVersionId,
            candidate.TargetSectionId,
            candidate.DisplayLabel,
            candidate.SecondaryLabel,
            candidate.AssessmentId,
            candidate.Status,
            candidate.UpdatedAtUtc);

    private static
        GovernedRichTextReferenceTenantException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            code,
            message);

    private static
        GovernedRichTextReferenceTenantException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static
        GovernedRichTextReferenceTenantException
        NotFound() =>
        new(
            StatusCodes.Status404NotFound,
            "rich_text.reference.not_found",
            "The referenced Arty object was not found.");

    private sealed record ReferenceCandidate(
        string TargetObjectType,
        Guid TargetObjectId,
        Guid? TargetVersionId,
        string? TargetSectionId,
        string DisplayLabel,
        string? SecondaryLabel,
        Guid? AssessmentId,
        string? Status,
        DateTime? UpdatedAtUtc);
}
