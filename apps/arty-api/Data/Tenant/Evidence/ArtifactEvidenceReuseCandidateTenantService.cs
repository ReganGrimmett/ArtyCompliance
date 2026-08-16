using Arty.Api.Data.Tenant.Artifacts;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Evidence;

public sealed class
    ArtifactEvidenceReuseCandidateTenantService
{
    private const int MaxSourceCandidates = 200;
    private const int MaxReturnedPairs = 500;

    private readonly TenantDbContext _db;

    public ArtifactEvidenceReuseCandidateTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<
        IReadOnlyList<
            ArtifactEvidenceReuseCandidateResult>>
        ListAsync(
            Guid targetOrganizationId,
            Guid targetAssessmentId,
            DateTime nowUtc,
            CancellationToken cancellationToken = default)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw Validation(
                "artifact.evidence.target_required",
                "Target organization identifier is required.");
        }

        if (targetAssessmentId == Guid.Empty)
        {
            throw Validation(
                "artifact.evidence.assessment_required",
                "Target assessment identifier is required.");
        }

        if (nowUtc.Kind != DateTimeKind.Utc)
        {
            throw Validation(
                "artifact.evidence.timestamp_invalid",
                "Reuse candidate evaluation requires a UTC timestamp.");
        }

        var assessmentExists =
            await _db.Assessments
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id ==
                            targetAssessmentId,
                    cancellationToken);

        if (!assessmentExists)
        {
            throw Validation(
                "artifact.evidence.assessment_not_found",
                "Target assessment was not found.");
        }

        var targets =
            await _db
                .AssessmentArtifactRequirements
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            targetAssessmentId &&
                        !x.ArtifactId.HasValue)
                .OrderBy(
                    x => x.Name)
                .Select(
                    x =>
                        new TargetRequirement(
                            x.Id,
                            x.ArtifactDefinitionVersionId,
                            x.DefinitionKey,
                            x.Name))
                .ToListAsync(
                    cancellationToken);

        if (targets.Count == 0)
        {
            return Array.Empty<
                ArtifactEvidenceReuseCandidateResult>();
        }

        var sourceRows =
            await (
                from sourceRequirement in
                    _db.AssessmentArtifactRequirements
                        .AsNoTracking()

                where
                    sourceRequirement.AssessmentId !=
                        targetAssessmentId &&
                    sourceRequirement.ArtifactId.HasValue

                join sourceArtifact in
                    _db.Artifacts.AsNoTracking()
                    on
                        sourceRequirement.ArtifactId.GetValueOrDefault()
                    equals
                        sourceArtifact.Id

                join sourceVersion in
                    _db.ArtifactVersions.AsNoTracking()
                    on
                        sourceArtifact
                            .CurrentFinalizedVersionId
                    equals
                        (Guid?)sourceVersion.Id

                join sourceAssessment in
                    _db.Assessments.AsNoTracking()
                    on
                        sourceRequirement.AssessmentId
                    equals
                        sourceAssessment.Id

                where
                    sourceArtifact.Status ==
                        ArtifactLifecycleStates.Finalized &&
                    sourceVersion.LifecycleState ==
                        ArtifactVersionLifecycleStates.Finalized &&
                    _db.AssessmentArtifactRequirements
                        .Count(
                            x =>
                                x.ArtifactId ==
                                    sourceArtifact.Id) ==
                        1

                orderby
                    sourceAssessment.Name,
                    sourceArtifact.Name,
                    sourceVersion.VersionNumber descending

                select new SourceEvidence(
                    sourceRequirement
                        .ArtifactDefinitionVersionId,
                    sourceAssessment.Id,
                    sourceAssessment.Name,
                    sourceArtifact.Id,
                    sourceArtifact.Name,
                    sourceVersion.Id,
                    sourceVersion.VersionNumber,
                    sourceVersion.FileName,
                    sourceVersion.ContentType,
                    sourceVersion.FileSizeBytes,
                    sourceVersion.Sha256Hash)
            )
            .Take(
                MaxSourceCandidates)
            .ToListAsync(
                cancellationToken);

        if (sourceRows.Count == 0)
        {
            return Array.Empty<
                ArtifactEvidenceReuseCandidateResult>();
        }

        var governance =
            new ArtifactEvidenceGovernanceTenantService(
                _db);

        var eligibility =
            new Dictionary<Guid, bool>();

        foreach (var source in sourceRows)
        {
            if (
                eligibility.ContainsKey(
                    source.SourceArtifactVersionId)
            )
            {
                continue;
            }

            var decision =
                await governance.EvaluateReuseAsync(
                    targetOrganizationId,
                    source.SourceAssessmentId,
                    source.SourceArtifactId,
                    source.SourceArtifactVersionId,
                    targetAssessmentId,
                    nowUtc,
                    cancellationToken);

            eligibility[
                source.SourceArtifactVersionId] =
                    decision.Allowed;
        }

        var result =
            new List<
                ArtifactEvidenceReuseCandidateResult>();

        foreach (var target in targets)
        {
            foreach (
                var source in sourceRows
            )
            {
                if (
                    result.Count >=
                        MaxReturnedPairs
                )
                {
                    return result;
                }

                if (
                    target.ArtifactDefinitionVersionId !=
                        source.ArtifactDefinitionVersionId ||
                    !eligibility[
                        source.SourceArtifactVersionId]
                )
                {
                    continue;
                }

                result.Add(
                    new
                        ArtifactEvidenceReuseCandidateResult(
                            target.Id,
                            target.DefinitionKey,
                            target.Name,
                            target.ArtifactDefinitionVersionId,
                            source.SourceAssessmentId,
                            source.SourceAssessmentName,
                            source.SourceArtifactId,
                            source.SourceArtifactName,
                            source.SourceArtifactVersionId,
                            source.SourceVersionNumber,
                            source.SourceFileName,
                            source.SourceContentType,
                            source.SourceFileSizeBytes,
                            source.SourceSha256Hash));
            }
        }

        return result;
    }

    private static
        ArtifactEvidenceReuseCandidateValidationException
        Validation(
            string code,
            string message)
    {
        return new(
            code,
            message);
    }

    private sealed record TargetRequirement(
        Guid Id,
        Guid ArtifactDefinitionVersionId,
        string DefinitionKey,
        string Name);

    private sealed record SourceEvidence(
        Guid ArtifactDefinitionVersionId,
        Guid SourceAssessmentId,
        string SourceAssessmentName,
        Guid SourceArtifactId,
        string SourceArtifactName,
        Guid SourceArtifactVersionId,
        int SourceVersionNumber,
        string SourceFileName,
        string SourceContentType,
        long SourceFileSizeBytes,
        string SourceSha256Hash);
}
