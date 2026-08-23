using Arty.Api.Data.Tenant.Closure;
using Arty.Api.Services;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Arty.Api.Data.Tenant.Services;

public sealed class AssessmentClosureSnapshotService
{
    private readonly TenantDbContextResolver _resolver;

    public AssessmentClosureSnapshotService(
        TenantDbContextResolver resolver)
    {
        _resolver = resolver;
    }

    public async Task<AssessmentClosureSnapshot> CreateAsync(
        Guid organizationId,
        Guid assessmentId,
        string outcome,
        decimal score,
        object requirementState,
        object evidenceReferences,
        object configuration,
        string assessorNotes,
        string providerNotes,
        CancellationToken cancellationToken = default)
    {
        await using var db =
            await _resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var payload =
            JsonSerializer.Serialize(
                new
                {
                    assessmentId,
                    outcome,
                    score,
                    requirementState,
                    evidenceReferences,
                    configuration
                });

        var hash =
            Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(payload)));

        var snapshot =
            new AssessmentClosureSnapshot
            {
                AssessmentId = assessmentId,
                Outcome = outcome,
                FinalScore = score,
                RequirementStateSnapshot =
                    JsonSerializer.Serialize(requirementState),
                EvidenceReferenceSnapshot =
                    JsonSerializer.Serialize(evidenceReferences),
                ConfigurationSnapshot =
                    JsonSerializer.Serialize(configuration),
                AssessorNotes = assessorNotes,
                ProviderNotes = providerNotes,
                SnapshotHash = hash
            };

        db.AssessmentClosureSnapshots.Add(snapshot);

        await db.SaveChangesAsync(
            cancellationToken);

        return snapshot;
    }


    public async Task<AssessmentClosureSnapshot?>
        GetAsync(
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken = default)
    {
        await using var db =
            await _resolver.CreateAsync(
                organizationId,
                cancellationToken);

        return await db.AssessmentClosureSnapshots
            .AsNoTracking()
            .Where(
                x =>
                    x.AssessmentId ==
                    assessmentId)
            .OrderByDescending(
                x =>
                    x.CreatedAtUtc)
            .FirstOrDefaultAsync(
                cancellationToken);
    }


    public async Task<List<AssessmentClosureSnapshot>>
        GetHistoryAsync(
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken = default)
    {
        await using var db =
            await _resolver.CreateAsync(
                organizationId,
                cancellationToken);

        return await db.AssessmentClosureSnapshots
            .AsNoTracking()
            .Where(
                x =>
                    x.AssessmentId ==
                    assessmentId)
            .OrderByDescending(
                x =>
                    x.CreatedAtUtc)
            .ToListAsync(
                cancellationToken);
    }
}
