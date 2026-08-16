using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed record ApplicabilityTechnologyView(
    Guid Id,
    string StableKey,
    string Name,
    string? Description,
    string SourceType,
    Guid TargetOrganizationId,
    Guid? OwnerOrganizationId,
    bool IsBuiltIn,
    bool IsEnabled,
    bool IsArchived,
    Guid ConcurrencyToken);

public sealed record ServiceAgreementView(
    Guid Id,
    string StableKey,
    string Name,
    string? Description,
    string SourceType,
    Guid TargetOrganizationId,
    Guid OwnerOrganizationId,
    bool IsEnabled,
    bool IsArchived,
    Guid ConcurrencyToken);

public sealed record ArtifactApplicabilitySettingsView(
    Guid? Id,
    Guid TargetOrganizationId,
    bool RequireTechnologyAssociations,
    bool RequireServiceAgreementAssociations,
    Guid? ConcurrencyToken);

public sealed record AssessmentTechnologyScopeView(
    Guid Id,
    Guid AssessmentId,
    Guid InScopeTechnologyDefinitionId,
    string StableKey,
    string Name,
    string SourceType,
    Guid? OwnerOrganizationId,
    bool IsInScope,
    string? ScopeReason,
    Guid ConcurrencyToken);

public sealed record RequirementTechnologyOverrideView(
    Guid AssessmentId,
    Guid AssessmentFrameworkNodeId,
    Guid LogicalNodeId,
    bool OverrideExists,
    IReadOnlyList<
        RequirementTechnologyScopeItemView> Technologies);

public sealed record RequirementTechnologyScopeItemView(
    Guid Id,
    Guid InScopeTechnologyDefinitionId,
    string StableKey,
    string Name,
    bool IsInScope,
    string? ScopeReason,
    Guid ConcurrencyToken);

public sealed record AssessmentServiceAgreementView(
    Guid Id,
    Guid AssessmentId,
    Guid ServiceAgreementDefinitionId,
    string StableKey,
    string Name,
    string SourceType,
    Guid OwnerOrganizationId,
    string? ScopeReason,
    Guid ConcurrencyToken);

public sealed partial class ArtifactApplicabilityTenantService
{
    public async Task<
        IReadOnlyList<ApplicabilityTechnologyView>>
        ListTechnologiesAsync(
            Guid targetOrganizationId,
            CancellationToken cancellationToken = default)
    {
        EnsureTarget(targetOrganizationId);


        return await _db
            .Set<InScopeTechnologyDefinition>()
            .AsNoTracking()
            .Where(
                x =>
                    x.TargetOrganizationId ==
                        targetOrganizationId)
            .OrderByDescending(x => x.IsBuiltIn)
            .ThenBy(x => x.Name)
            .Select(
                x =>
                    new ApplicabilityTechnologyView(
                        x.Id,
                        x.StableKey,
                        x.Name,
                        x.Description,
                        x.SourceType,
                        x.TargetOrganizationId,
                        x.OwnerOrganizationId,
                        x.IsBuiltIn,
                        x.IsEnabled,
                        x.IsArchived,
                        x.ConcurrencyToken))
            .ToListAsync(
                cancellationToken);
    }

    public async Task<
        IReadOnlyList<ServiceAgreementView>>
        ListServiceAgreementsAsync(
            Guid targetOrganizationId,
            CancellationToken cancellationToken = default)
    {
        EnsureTarget(targetOrganizationId);

        return await _db
            .Set<ServiceAgreementDefinition>()
            .AsNoTracking()
            .Where(
                x =>
                    x.TargetOrganizationId ==
                        targetOrganizationId)
            .OrderBy(x => x.Name)
            .Select(
                x =>
                    new ServiceAgreementView(
                        x.Id,
                        x.StableKey,
                        x.Name,
                        x.Description,
                        x.SourceType,
                        x.TargetOrganizationId,
                        x.OwnerOrganizationId,
                        x.IsEnabled,
                        x.IsArchived,
                        x.ConcurrencyToken))
            .ToListAsync(
                cancellationToken);
    }

    public async Task<ArtifactApplicabilitySettingsView>
        GetSettingsAsync(
            Guid targetOrganizationId,
            CancellationToken cancellationToken = default)
    {
        EnsureTarget(targetOrganizationId);

        var value =
            await _db
                .Set<ArtifactApplicabilitySettings>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken);

        return value is null
            ? new ArtifactApplicabilitySettingsView(
                null,
                targetOrganizationId,
                false,
                false,
                null)
            : new ArtifactApplicabilitySettingsView(
                value.Id,
                value.TargetOrganizationId,
                value.RequireTechnologyAssociations,
                value.RequireServiceAgreementAssociations,
                value.ConcurrencyToken);
    }

    public async Task<
        IReadOnlyList<AssessmentTechnologyScopeView>>
        ListAssessmentTechnologyScopeAsync(
            Guid assessmentId,
            CancellationToken cancellationToken = default)
    {
        await RequireAssessmentAsync(
            assessmentId,
            cancellationToken);

        return await _db
            .Set<AssessmentInScopeTechnology>()
            .AsNoTracking()
            .Where(
                x =>
                    x.AssessmentId ==
                        assessmentId)
            .OrderBy(x => x.NameSnapshot)
            .Select(
                x =>
                    new AssessmentTechnologyScopeView(
                        x.Id,
                        x.AssessmentId,
                        x.InScopeTechnologyDefinitionId,
                        x.StableKeySnapshot,
                        x.NameSnapshot,
                        x.SourceTypeSnapshot,
                        x.OwnerOrganizationIdSnapshot,
                        x.IsInScope,
                        x.ScopeReason,
                        x.ConcurrencyToken))
            .ToListAsync(
                cancellationToken);
    }

    public async Task<
        RequirementTechnologyOverrideView>
        GetRequirementTechnologyOverrideAsync(
            Guid assessmentId,
            Guid assessmentFrameworkNodeId,
            CancellationToken cancellationToken = default)
    {
        await RequireAssessmentAsync(
            assessmentId,
            cancellationToken);

        var node =
            await _db.AssessmentFrameworkNodes
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessmentFrameworkNodeId &&
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken)
            ??
            throw Validation(
                "artifact_applicability.requirement_not_found",
                "Assessment control or requirement was not found.");

        var rule =
            await _db
                .Set<
                    AssessmentRequirementTechnologyScopeRule>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.AssessmentFrameworkNodeId ==
                            assessmentFrameworkNodeId,
                    cancellationToken);

        if (rule is null)
        {
            return new RequirementTechnologyOverrideView(
                assessmentId,
                assessmentFrameworkNodeId,
                node.LogicalNodeId,
                false,
                Array.Empty<
                    RequirementTechnologyScopeItemView>());
        }

        var values =
            await _db
                .Set<
                    AssessmentRequirementTechnologyScope>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.AssessmentFrameworkNodeId ==
                            assessmentFrameworkNodeId)
                .OrderBy(x => x.NameSnapshot)
                .Select(
                    x =>
                        new RequirementTechnologyScopeItemView(
                            x.Id,
                            x.InScopeTechnologyDefinitionId,
                            x.StableKeySnapshot,
                            x.NameSnapshot,
                            x.IsInScope,
                            x.ScopeReason,
                            x.ConcurrencyToken))
                .ToListAsync(
                    cancellationToken);

        return new RequirementTechnologyOverrideView(
            assessmentId,
            assessmentFrameworkNodeId,
            rule.LogicalNodeIdSnapshot,
            true,
            values);
    }

    public async Task<
        IReadOnlyList<AssessmentServiceAgreementView>>
        ListAssessmentServiceAgreementsAsync(
            Guid assessmentId,
            CancellationToken cancellationToken = default)
    {
        await RequireAssessmentAsync(
            assessmentId,
            cancellationToken);

        return await _db
            .Set<AssessmentServiceAgreement>()
            .AsNoTracking()
            .Where(
                x =>
                    x.AssessmentId ==
                        assessmentId)
            .OrderBy(x => x.NameSnapshot)
            .Select(
                x =>
                    new AssessmentServiceAgreementView(
                        x.Id,
                        x.AssessmentId,
                        x.ServiceAgreementDefinitionId,
                        x.StableKeySnapshot,
                        x.NameSnapshot,
                        x.SourceTypeSnapshot,
                        x.OwnerOrganizationIdSnapshot,
                        x.ScopeReason,
                        x.ConcurrencyToken))
            .ToListAsync(
                cancellationToken);
    }

    private async Task EnsureBuiltInTechnologiesAsync(
        Guid targetOrganizationId,
        CancellationToken cancellationToken)
    {
        await BuiltInInScopeTechnologySynchronizer
            .SynchronizeAsync(
                _db,
                targetOrganizationId,
                cancellationToken);
    }

    private async Task RequireAssessmentAsync(
        Guid assessmentId,
        CancellationToken cancellationToken)
    {
        if (assessmentId == Guid.Empty)
        {
            throw Validation(
                "artifact_applicability.assessment_required",
                "Assessment ID is required.");
        }

        var exists =
            await _db.Assessments
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id ==
                            assessmentId,
                    cancellationToken);

        if (!exists)
        {
            throw Validation(
                "artifact_applicability.assessment_not_found",
                "Assessment was not found in the target tenant.");
        }
    }
}