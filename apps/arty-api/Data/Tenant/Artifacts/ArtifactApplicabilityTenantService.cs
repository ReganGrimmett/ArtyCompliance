using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class ArtifactApplicabilityTenantService
{
    private static readonly Regex StableKeyPattern =
        new(
            "^[a-z0-9]+(?:-[a-z0-9]+)*$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private readonly TenantDbContext _db;

    public ArtifactApplicabilityTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<
        ArtifactPublicationApplicabilityPlan>
        ValidatePublicationDraftAsync(
            Guid targetOrganizationId,
            ArtifactDefinitionDraft draft,
            DefinitionActorContext actor,
            CancellationToken cancellationToken = default)
    {
        EnsureTarget(targetOrganizationId);
        ValidateActor(actor);
        ArgumentNullException.ThrowIfNull(draft);

        var mappings =
            draft.FrameworkMappings ??
            Array.Empty<
                ArtifactDefinitionFrameworkMappingInput>();

        if (mappings.Count == 0)
        {
            throw Validation(
                "artifact_applicability.mapping_required",
                "Artifact Definitions must map directly to at least one framework control or requirement.");
        }

        await ValidateControlMappingsAsync(
            mappings,
            cancellationToken);

        var applicability =
            draft.Applicability ??
            ArtifactApplicabilityDraft.Unrestricted();

        ValidateApplicabilityShape(
            applicability);

        var technologyIds =
            DistinctIds(
                applicability
                    .InScopeTechnologyDefinitionIds);

        var serviceAgreementIds =
            DistinctIds(
                applicability
                    .ServiceAgreementDefinitionIds);

        var settings =
            await _db
                .Set<ArtifactApplicabilitySettings>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken);

        if (
            settings?.RequireTechnologyAssociations ==
                true &&
            (
                applicability.TechnologyMode !=
                    ArtifactApplicabilityModes.Restricted ||
                technologyIds.Length == 0
            ))
        {
            throw Validation(
                "artifact_applicability.technology_required",
                "This organization requires Artifact Definitions to contain explicit In-Scope Technology associations.");
        }

        if (
            settings?.RequireServiceAgreementAssociations ==
                true &&
            (
                applicability.ServiceAgreementMode !=
                    ArtifactApplicabilityModes.Restricted ||
                serviceAgreementIds.Length == 0
            ))
        {
            throw Validation(
                "artifact_applicability.service_agreement_required",
                "This organization requires Artifact Definitions to contain explicit Service Agreement associations.");
        }

        await ValidateTechnologyCatalogIdsAsync(
            targetOrganizationId,
            technologyIds,
            cancellationToken);

        await ValidateServiceAgreementCatalogIdsAsync(
            targetOrganizationId,
            serviceAgreementIds,
            cancellationToken);

        return new(
            new ArtifactApplicabilityDraft(
                applicability.TechnologyMode,
                technologyIds,
                applicability.ServiceAgreementMode,
                serviceAgreementIds),
            technologyIds,
            serviceAgreementIds);
    }

    public async Task<ApplicabilityCatalogEntryResult>
        CreateTechnologyAsync(
            CreateApplicabilityCatalogEntryCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        EnsureTarget(command.TargetOrganizationId);
        ValidateActor(command.Actor);

        ValidateCustomCatalogSource(
            command.SourceType,
            command.TargetOrganizationId,
            command.Actor);
        await EnsureBuiltInTechnologiesAsync(
            command.TargetOrganizationId,
            cancellationToken);

        var stableKey =
            NormalizeStableKey(command.StableKey);

        var name =
            NormalizeRequiredName(
                command.Name,
                200);

        var exists =
            await _db
                .Set<InScopeTechnologyDefinition>()
                .AnyAsync(
                    x =>
                        x.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        x.StableKey ==
                            stableKey,
                    cancellationToken);

        if (exists)
        {
            throw Validation(
                "artifact_applicability.technology_key_conflict",
                "An In-Scope Technology with this stable key already exists in the target organization.");
        }

        var ownerOrganizationId =
            ResolveOwnerOrganizationId(
                command.SourceType,
                command.TargetOrganizationId,
                command.Actor);

        var value =
            new InScopeTechnologyDefinition
            {
                StableKey =
                    stableKey,

                Name =
                    name,

                Description =
                    Normalize(command.Description),

                SourceType =
                    command.SourceType,

                TargetOrganizationId =
                    command.TargetOrganizationId,

                OwnerOrganizationId =
                    ownerOrganizationId,

                IsBuiltIn =
                    false,

                IsEnabled =
                    true,

                IsArchived =
                    false,

                CreatedByUserId =
                    command.Actor.UserId,

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        _db.Set<InScopeTechnologyDefinition>()
            .Add(value);

        await SaveAsync(cancellationToken);

        return new(
            value.Id,
            value.StableKey,
            value.Name,
            value.SourceType,
            value.TargetOrganizationId,
            value.OwnerOrganizationId,
            value.ConcurrencyToken);
    }

    public async Task<ApplicabilityCatalogEntryResult>
        CreateServiceAgreementAsync(
            CreateApplicabilityCatalogEntryCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        EnsureTarget(command.TargetOrganizationId);
        ValidateActor(command.Actor);

        ValidateCustomCatalogSource(
            command.SourceType,
            command.TargetOrganizationId,
            command.Actor);

        var stableKey =
            NormalizeStableKey(command.StableKey);

        var name =
            NormalizeRequiredName(
                command.Name,
                250);

        var exists =
            await _db
                .Set<ServiceAgreementDefinition>()
                .AnyAsync(
                    x =>
                        x.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        x.StableKey ==
                            stableKey,
                    cancellationToken);

        if (exists)
        {
            throw Validation(
                "artifact_applicability.service_agreement_key_conflict",
                "A Service Agreement with this stable key already exists in the target organization.");
        }

        var ownerOrganizationId =
            ResolveOwnerOrganizationId(
                command.SourceType,
                command.TargetOrganizationId,
                command.Actor);

        var value =
            new ServiceAgreementDefinition
            {
                StableKey =
                    stableKey,

                Name =
                    name,

                Description =
                    Normalize(command.Description),

                SourceType =
                    command.SourceType,

                TargetOrganizationId =
                    command.TargetOrganizationId,

                OwnerOrganizationId =
                    ownerOrganizationId,

                IsEnabled =
                    true,

                IsArchived =
                    false,

                CreatedByUserId =
                    command.Actor.UserId,

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        _db.Set<ServiceAgreementDefinition>()
            .Add(value);

        await SaveAsync(cancellationToken);

        return new(
            value.Id,
            value.StableKey,
            value.Name,
            value.SourceType,
            value.TargetOrganizationId,
            value.OwnerOrganizationId,
            value.ConcurrencyToken);
    }

    public async Task<ArtifactApplicabilitySettingsResult>
        UpdateSettingsAsync(
            UpdateArtifactApplicabilitySettingsCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        EnsureTarget(command.TargetOrganizationId);
        ValidateActor(command.Actor);

        var settings =
            await _db
                .Set<ArtifactApplicabilitySettings>()
                .SingleOrDefaultAsync(
                    x =>
                        x.TargetOrganizationId ==
                            command.TargetOrganizationId,
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        if (settings is null)
        {
            if (command.ExpectedConcurrencyToken.HasValue)
            {
                throw new ArtifactApplicabilityConcurrencyException(
                    "Artifact applicability settings do not yet exist. Reload before retrying.");
            }

            settings =
                new ArtifactApplicabilitySettings
                {
                    TargetOrganizationId =
                        command.TargetOrganizationId,

                    RequireTechnologyAssociations =
                        command
                            .RequireTechnologyAssociations,

                    RequireServiceAgreementAssociations =
                        command
                            .RequireServiceAgreementAssociations,

                    UpdatedByUserId =
                        command.Actor.UserId,

                    UpdatedAtUtc =
                        now
                };

            _db.Set<ArtifactApplicabilitySettings>()
                .Add(settings);
        }
        else
        {
            if (
                !command.ExpectedConcurrencyToken.HasValue ||
                settings.ConcurrencyToken !=
                    command.ExpectedConcurrencyToken.Value)
            {
                throw new ArtifactApplicabilityConcurrencyException(
                    "Artifact applicability settings changed since they were loaded.");
            }

            settings.RequireTechnologyAssociations =
                command.RequireTechnologyAssociations;

            settings.RequireServiceAgreementAssociations =
                command.RequireServiceAgreementAssociations;

            settings.UpdatedByUserId =
                command.Actor.UserId;

            settings.UpdatedAtUtc =
                now;

            settings.ConcurrencyToken =
                Guid.NewGuid();
        }

        await SaveAsync(cancellationToken);

        return new(
            settings.Id,
            settings.TargetOrganizationId,
            settings.RequireTechnologyAssociations,
            settings.RequireServiceAgreementAssociations,
            settings.ConcurrencyToken);
    }

    public async Task<
        AssessmentApplicabilityMutationResult>
        ReplaceAssessmentTechnologyScopeAsync(
            ReplaceAssessmentTechnologyScopeCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        EnsureTarget(command.TargetOrganizationId);
        ValidateActor(command.Actor);

        var assessment =
            await GetMutableAssessmentAsync(
                command.AssessmentId,
                command.ExpectedAssessmentConcurrencyToken,
                cancellationToken);

        var selections =
            command.Technologies ??
            Array.Empty<
                AssessmentTechnologyScopeSelection>();

        EnsureUniqueIds(
            selections.Select(
                x =>
                    x.InScopeTechnologyDefinitionId),
            "Assessment In-Scope Technology selections contain duplicate IDs.");

        var ids =
            selections
                .Select(
                    x =>
                        x.InScopeTechnologyDefinitionId)
                .ToArray();

        var catalog =
            await LoadTechnologyCatalogAsync(
                command.TargetOrganizationId,
                ids,
                cancellationToken);

        var current =
            await _db
                .Set<AssessmentInScopeTechnology>()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessment.Id)
                .ToListAsync(cancellationToken);

        _db.Set<AssessmentInScopeTechnology>()
            .RemoveRange(current);

        var now =
            DateTime.UtcNow;

        foreach (var selection in selections)
        {

            var definition =
                catalog.Single(
                    x =>
                        x.Id ==
                        selection
                            .InScopeTechnologyDefinitionId);

            _db.Set<AssessmentInScopeTechnology>()
                .Add(
                    new AssessmentInScopeTechnology
                    {
                        AssessmentId =
                            assessment.Id,

                        InScopeTechnologyDefinitionId =
                            definition.Id,

                        StableKeySnapshot =
                            definition.StableKey,

                        NameSnapshot =
                            definition.Name,

                        SourceTypeSnapshot =
                            definition.SourceType,

                        OwnerOrganizationIdSnapshot =
                            definition.OwnerOrganizationId,

                        IsInScope =
                            selection.IsInScope,

                        ScopeReason =
                            Normalize(
                                selection.ScopeReason),

                        AddedByUserId =
                            command.Actor.UserId,

                        ActorOrganizationId =
                            command.Actor
                                .ActorOrganizationId,

                        AccessPath =
                            command.Actor.AccessPath,

                        Designation =
                            command.Actor.Designation,

                        AccessGrantId =
                            command.Actor.AccessGrantId,

                        AddedAtUtc =
                            now
                    });
        }

        AdvanceAssessment(
            assessment,
            RequireActorUserId(command.Actor),
            now);

        AddAssessmentRevision(
            assessment,
            command.TargetOrganizationId,
            command.Actor,
            "ApplicabilityTechnologyScopeReplaced",
            new
            {
                Technologies =
                    selections.Select(
                        x => new
                        {
                            x.InScopeTechnologyDefinitionId,
                            x.IsInScope,
                            x.ScopeReason
                        })
            },
            now);

        await SaveAsync(cancellationToken);

        return Result(assessment);
    }

    public async Task<
        AssessmentApplicabilityMutationResult>
        SetRequirementTechnologyOverrideAsync(
            SetRequirementTechnologyScopeOverrideCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        EnsureTarget(command.TargetOrganizationId);
        ValidateActor(command.Actor);

        var assessment =
            await GetMutableAssessmentAsync(
                command.AssessmentId,
                command.ExpectedAssessmentConcurrencyToken,
                cancellationToken);

        var node =
            await GetAssessableControlOrRequirementAsync(
                assessment,
                command.AssessmentFrameworkNodeId,
                cancellationToken);

        var selections =
            command.Technologies ??
            Array.Empty<
                RequirementTechnologyScopeSelection>();

        EnsureUniqueIds(
            selections.Select(
                x =>
                    x.InScopeTechnologyDefinitionId),
            "Requirement Technology override contains duplicate IDs.");

        var ids =
            selections
                .Select(
                    x =>
                        x.InScopeTechnologyDefinitionId)
                .ToArray();

        var catalog =
            await LoadTechnologyCatalogAsync(
                command.TargetOrganizationId,
                ids,
                cancellationToken);

        var existingRows =
            await _db
                .Set<
                    AssessmentRequirementTechnologyScope>()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessment.Id &&
                        x.AssessmentFrameworkNodeId ==
                            node.Id)
                .ToListAsync(cancellationToken);

        _db
            .Set<AssessmentRequirementTechnologyScope>()
            .RemoveRange(existingRows);

        var rule =
            await _db
                .Set<
                    AssessmentRequirementTechnologyScopeRule>()
                .SingleOrDefaultAsync(
                    x =>
                        x.AssessmentId ==
                            assessment.Id &&
                        x.AssessmentFrameworkNodeId ==
                            node.Id,
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        if (rule is null)
        {
            rule =
                new AssessmentRequirementTechnologyScopeRule
                {
                    AssessmentId =
                        assessment.Id,

                    AssessmentFrameworkNodeId =
                        node.Id,

                    LogicalNodeIdSnapshot =
                        node.LogicalNodeId
                };

            _db
                .Set<
                    AssessmentRequirementTechnologyScopeRule>()
                .Add(rule);
        }

        rule.LogicalNodeIdSnapshot =
            node.LogicalNodeId;

        rule.UpdatedByUserId =
            command.Actor.UserId;

        rule.ActorOrganizationId =
            command.Actor.ActorOrganizationId;

        rule.AccessPath =
            command.Actor.AccessPath;

        rule.Designation =
            command.Actor.Designation;

        rule.AccessGrantId =
            command.Actor.AccessGrantId;

        rule.UpdatedAtUtc =
            now;

        rule.ConcurrencyToken =
            Guid.NewGuid();

        foreach (var selection in selections)
        {
            var definition =
                catalog.Single(
                    x =>
                        x.Id ==
                        selection
                            .InScopeTechnologyDefinitionId);

            _db
                .Set<
                    AssessmentRequirementTechnologyScope>()
                .Add(
                    new AssessmentRequirementTechnologyScope
                    {
                        AssessmentId =
                            assessment.Id,

                        AssessmentFrameworkNodeId =
                            node.Id,

                        LogicalNodeIdSnapshot =
                            node.LogicalNodeId,

                        InScopeTechnologyDefinitionId =
                            definition.Id,

                        StableKeySnapshot =
                            definition.StableKey,

                        NameSnapshot =
                            definition.Name,

                        IsInScope =
                            selection.IsInScope,

                        ScopeReason =
                            Normalize(
                                selection.ScopeReason),

                        UpdatedByUserId =
                            command.Actor.UserId,

                        ActorOrganizationId =
                            command.Actor
                                .ActorOrganizationId,

                        AccessPath =
                            command.Actor.AccessPath,

                        Designation =
                            command.Actor.Designation,

                        AccessGrantId =
                            command.Actor.AccessGrantId,

                        UpdatedAtUtc =
                            now
                    });
        }

        AdvanceAssessment(
            assessment,
            RequireActorUserId(command.Actor),
            now);

        AddAssessmentRevision(
            assessment,
            command.TargetOrganizationId,
            command.Actor,
            "RequirementTechnologyScopeOverrideSet",
            new
            {
                AssessmentFrameworkNodeId =
                    node.Id,

                node.LogicalNodeId,

                Technologies =
                    selections.Select(
                        x => new
                        {
                            x.InScopeTechnologyDefinitionId,
                            x.IsInScope,
                            x.ScopeReason
                        })
            },
            now);

        await SaveAsync(cancellationToken);

        return Result(assessment);
    }

    public async Task<
        AssessmentApplicabilityMutationResult>
        ClearRequirementTechnologyOverrideAsync(
            ClearRequirementTechnologyScopeOverrideCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        EnsureTarget(command.TargetOrganizationId);
        ValidateActor(command.Actor);

        var assessment =
            await GetMutableAssessmentAsync(
                command.AssessmentId,
                command.ExpectedAssessmentConcurrencyToken,
                cancellationToken);

        var node =
            await GetAssessableControlOrRequirementAsync(
                assessment,
                command.AssessmentFrameworkNodeId,
                cancellationToken);

        var rows =
            await _db
                .Set<
                    AssessmentRequirementTechnologyScope>()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessment.Id &&
                        x.AssessmentFrameworkNodeId ==
                            node.Id)
                .ToListAsync(cancellationToken);

        _db
            .Set<AssessmentRequirementTechnologyScope>()
            .RemoveRange(rows);

        var rule =
            await _db
                .Set<
                    AssessmentRequirementTechnologyScopeRule>()
                .SingleOrDefaultAsync(
                    x =>
                        x.AssessmentId ==
                            assessment.Id &&
                        x.AssessmentFrameworkNodeId ==
                            node.Id,
                    cancellationToken);

        if (rule is not null)
        {
            _db
                .Set<
                    AssessmentRequirementTechnologyScopeRule>()
                .Remove(rule);
        }

        var now =
            DateTime.UtcNow;

        AdvanceAssessment(
            assessment,
            RequireActorUserId(command.Actor),
            now);

        AddAssessmentRevision(
            assessment,
            command.TargetOrganizationId,
            command.Actor,
            "RequirementTechnologyScopeOverrideCleared",
            new
            {
                AssessmentFrameworkNodeId =
                    node.Id,

                node.LogicalNodeId
            },
            now);

        await SaveAsync(cancellationToken);

        return Result(assessment);
    }

    public async Task<
        AssessmentApplicabilityMutationResult>
        ReplaceAssessmentServiceAgreementsAsync(
            ReplaceAssessmentServiceAgreementsCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        EnsureTarget(command.TargetOrganizationId);
        ValidateActor(command.Actor);

        var assessment =
            await GetMutableAssessmentAsync(
                command.AssessmentId,
                command.ExpectedAssessmentConcurrencyToken,
                cancellationToken);

        var ids =
            DistinctIds(
                command.ServiceAgreementDefinitionIds);

        if (
            ids.Length !=
            (
                command.ServiceAgreementDefinitionIds?.Count ??
                0
            ))
        {
            throw Validation(
                "artifact_applicability.service_agreement_duplicate",
                "Assessment Service Agreement selections contain duplicate or invalid IDs.");
        }

        var catalog =
            await LoadServiceAgreementCatalogAsync(
                command.TargetOrganizationId,
                ids,
                cancellationToken);

        var current =
            await _db
                .Set<AssessmentServiceAgreement>()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessment.Id)
                .ToListAsync(cancellationToken);

        _db.Set<AssessmentServiceAgreement>()
            .RemoveRange(current);

        var now =
            DateTime.UtcNow;

        foreach (var definition in catalog)
        {
            _db.Set<AssessmentServiceAgreement>()
                .Add(
                    new AssessmentServiceAgreement
                    {
                        AssessmentId =
                            assessment.Id,

                        ServiceAgreementDefinitionId =
                            definition.Id,

                        StableKeySnapshot =
                            definition.StableKey,

                        NameSnapshot =
                            definition.Name,

                        SourceTypeSnapshot =
                            definition.SourceType,

                        OwnerOrganizationIdSnapshot =
                            definition.OwnerOrganizationId,

                        ScopeReason =
                            Normalize(command.ScopeReason),

                        AddedByUserId =
                            command.Actor.UserId,

                        ActorOrganizationId =
                            command.Actor
                                .ActorOrganizationId,

                        AccessPath =
                            command.Actor.AccessPath,

                        Designation =
                            command.Actor.Designation,

                        AccessGrantId =
                            command.Actor.AccessGrantId,

                        AddedAtUtc =
                            now
                    });
        }

        AdvanceAssessment(
            assessment,
            RequireActorUserId(command.Actor),
            now);

        AddAssessmentRevision(
            assessment,
            command.TargetOrganizationId,
            command.Actor,
            "ApplicabilityServiceAgreementsReplaced",
            new
            {
                ServiceAgreementDefinitionIds =
                    ids,

                command.ScopeReason
            },
            now);

        await SaveAsync(cancellationToken);

        return Result(assessment);
    }

    public async Task<
        ArtifactApplicabilityEvaluationResult>
        EvaluateAsync(
            Guid assessmentId,
            Guid assessmentFrameworkNodeId,
            Guid artifactDefinitionVersionId,
            CancellationToken cancellationToken = default)
    {
        if (
            assessmentId == Guid.Empty ||
            assessmentFrameworkNodeId == Guid.Empty ||
            artifactDefinitionVersionId == Guid.Empty)
        {
            return InvalidEvaluation();
        }

        var assessment =
            await _db.Assessments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessmentId,
                    cancellationToken);

        if (
            assessment is null ||
            !assessment.FrameworkId.HasValue ||
            !assessment.FrameworkVersionId.HasValue)
        {
            return InvalidEvaluation();
        }

        var node =
            await _db.AssessmentFrameworkNodes
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessmentFrameworkNodeId &&
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken);

        if (
            node is null ||
            !IsControlOrRequirement(node) ||
            !node.IsAssessable)
        {
            return InvalidEvaluation();
        }

        var mapped =
            await _db
                .Set<ArtifactDefinitionFrameworkMapping>()
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.ArtifactDefinitionVersionId ==
                            artifactDefinitionVersionId &&
                        x.FrameworkId ==
                            assessment.FrameworkId.Value &&
                        x.FrameworkVersionId ==
                            assessment.FrameworkVersionId.Value &&
                        x.LogicalNodeId ==
                            node.LogicalNodeId &&
                        x.MappingScope ==
                            ArtifactDefinitionMappingScopes.Node,
                    cancellationToken);

        if (!mapped)
        {
            return InvalidEvaluation();
        }

        var rule =
            await _db
                .Set<ArtifactDefinitionApplicabilityRule>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.ArtifactDefinitionVersionId ==
                            artifactDefinitionVersionId,
                    cancellationToken);

        /*
         * Legacy versions without an explicit applicability
         * rule fail closed. Step 174C will provide the
         * controlled migration/backfill policy.
         */
        if (rule is null)
        {
            return InvalidEvaluation();
        }

        var baselineTechnologyIds =
            await _db
                .Set<AssessmentInScopeTechnology>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.IsInScope)
                .Select(
                    x =>
                        x.InScopeTechnologyDefinitionId)
                .ToListAsync(cancellationToken);

        var overrideRuleExists =
            await _db
                .Set<
                    AssessmentRequirementTechnologyScopeRule>()
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.AssessmentFrameworkNodeId ==
                            node.Id,
                    cancellationToken);

        var overrideTechnologyIds =
            overrideRuleExists
                ? await _db
                    .Set<
                        AssessmentRequirementTechnologyScope>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.AssessmentId ==
                                assessmentId &&
                            x.AssessmentFrameworkNodeId ==
                                node.Id &&
                            x.IsInScope)
                    .Select(
                        x =>
                            x.InScopeTechnologyDefinitionId)
                    .ToListAsync(cancellationToken)
                : new List<Guid>();

        var effectiveTechnologyIds =
            ArtifactApplicabilityRules
                .ResolveEffectiveTechnologyScope(
                    baselineTechnologyIds,
                    overrideRuleExists,
                    overrideTechnologyIds);

        var allowedTechnologyIds =
            await _db
                .Set<
                    ArtifactDefinitionTechnologyApplicability>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.ArtifactDefinitionVersionId ==
                            artifactDefinitionVersionId)
                .Select(
                    x =>
                        x.InScopeTechnologyDefinitionId)
                .ToListAsync(cancellationToken);

        var assessmentServiceAgreementIds =
            await _db
                .Set<AssessmentServiceAgreement>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId)
                .Select(
                    x =>
                        x.ServiceAgreementDefinitionId)
                .ToListAsync(cancellationToken);

        var allowedServiceAgreementIds =
            await _db
                .Set<
                    ArtifactDefinitionServiceAgreementApplicability>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.ArtifactDefinitionVersionId ==
                            artifactDefinitionVersionId)
                .Select(
                    x =>
                        x.ServiceAgreementDefinitionId)
                .ToListAsync(cancellationToken);

        return ArtifactApplicabilityRules.Evaluate(
            new ArtifactApplicabilityEvaluationInput(
                rule.TechnologyMode,
                allowedTechnologyIds,
                effectiveTechnologyIds,
                rule.ServiceAgreementMode,
                allowedServiceAgreementIds,
                assessmentServiceAgreementIds));
    }

    private async Task ValidateControlMappingsAsync(
        IReadOnlyList<
            ArtifactDefinitionFrameworkMappingInput> mappings,
        CancellationToken cancellationToken)
    {
        foreach (var mapping in mappings)
        {
            if (
                mapping.FrameworkId == Guid.Empty ||
                mapping.FrameworkVersionId == Guid.Empty ||
                !mapping.LogicalNodeId.HasValue ||
                mapping.LogicalNodeId.Value == Guid.Empty ||
                mapping.MappingScope !=
                    ArtifactDefinitionMappingScopes.Node)
            {
                throw Validation(
                    "artifact_applicability.mapping_invalid",
                    "Artifact Definitions may map only to exact control or requirement nodes.");
            }
        }

        var versionIds =
            mappings
                .Select(x => x.FrameworkVersionId)
                .Distinct()
                .ToArray();

        var logicalNodeIds =
            mappings
                .Select(
                    x => x.LogicalNodeId!.Value)
                .Distinct()
                .ToArray();

        var versions =
            await _db.FrameworkVersions
                .AsNoTracking()
                .Where(
                    x =>
                        versionIds.Contains(x.Id))
                .Select(
                    x => new
                    {
                        x.Id,
                        x.FrameworkId
                    })
                .ToListAsync(cancellationToken);

        var nodes =
            await _db.FrameworkNodes
                .AsNoTracking()
                .Where(
                    x =>
                        versionIds.Contains(
                            x.FrameworkVersionId) &&
                        logicalNodeIds.Contains(
                            x.LogicalNodeId))
                .Select(
                    x => new
                    {
                        x.FrameworkVersionId,
                        x.LogicalNodeId,
                        x.CanonicalType,
                        x.IsAssessable
                    })
                .ToListAsync(cancellationToken);

        foreach (var mapping in mappings)
        {
            var versionMatches =
                versions.Any(
                    x =>
                        x.Id ==
                            mapping.FrameworkVersionId &&
                        x.FrameworkId ==
                            mapping.FrameworkId);

            if (!versionMatches)
            {
                throw Validation(
                    "artifact_applicability.framework_version_mismatch",
                    "Artifact Definition mapping references an invalid framework/version combination.");
            }

            var node =
                nodes.SingleOrDefault(
                    x =>
                        x.FrameworkVersionId ==
                            mapping.FrameworkVersionId &&
                        x.LogicalNodeId ==
                            mapping.LogicalNodeId!.Value);

            if (
                node is null ||
                !node.IsAssessable ||
                (
                    node.CanonicalType !=
                        FrameworkNodeTypes.Control &&
                    node.CanonicalType !=
                        FrameworkNodeTypes.Requirement
                ))
            {
                throw Validation(
                    "artifact_applicability.control_required",
                    "Artifact Definition mappings must reference an assessable Control or Requirement. Domains, families, objectives, and other hierarchy nodes are not valid Artifact Definition mapping targets.");
            }
        }
    }

    private static void ValidateApplicabilityShape(
        ArtifactApplicabilityDraft applicability)
    {
        if (
            !ArtifactApplicabilityModes.All.Contains(
                applicability.TechnologyMode))
        {
            throw Validation(
                "artifact_applicability.technology_mode_invalid",
                "Technology applicability mode must be Unrestricted or Restricted.");
        }

        if (
            !ArtifactApplicabilityModes.All.Contains(
                applicability.ServiceAgreementMode))
        {
            throw Validation(
                "artifact_applicability.service_agreement_mode_invalid",
                "Service Agreement applicability mode must be Unrestricted or Restricted.");
        }

        var technologyIds =
            DistinctIds(
                applicability
                    .InScopeTechnologyDefinitionIds);

        var serviceAgreementIds =
            DistinctIds(
                applicability
                    .ServiceAgreementDefinitionIds);

        if (
            applicability.TechnologyMode ==
                ArtifactApplicabilityModes.Unrestricted &&
            technologyIds.Length > 0)
        {
            throw Validation(
                "artifact_applicability.technology_ambiguous",
                "Unrestricted Technology applicability cannot contain explicit Technology associations.");
        }

        if (
            applicability.TechnologyMode ==
                ArtifactApplicabilityModes.Restricted &&
            technologyIds.Length == 0)
        {
            throw Validation(
                "artifact_applicability.technology_association_required",
                "Restricted Technology applicability requires at least one explicit In-Scope Technology association.");
        }

        if (
            applicability.ServiceAgreementMode ==
                ArtifactApplicabilityModes.Unrestricted &&
            serviceAgreementIds.Length > 0)
        {
            throw Validation(
                "artifact_applicability.service_agreement_ambiguous",
                "Unrestricted Service Agreement applicability cannot contain explicit Service Agreement associations.");
        }

        if (
            applicability.ServiceAgreementMode ==
                ArtifactApplicabilityModes.Restricted &&
            serviceAgreementIds.Length == 0)
        {
            throw Validation(
                "artifact_applicability.service_agreement_association_required",
                "Restricted Service Agreement applicability requires at least one explicit Service Agreement association.");
        }
    }

    private async Task ValidateTechnologyCatalogIdsAsync(
        Guid targetOrganizationId,
        Guid[] ids,
        CancellationToken cancellationToken)
    {
        if (ids.Length == 0)
        {
            return;
        }

        await LoadTechnologyCatalogAsync(
            targetOrganizationId,
            ids,
            cancellationToken);
    }

    private async Task
        ValidateServiceAgreementCatalogIdsAsync(
            Guid targetOrganizationId,
            Guid[] ids,
            CancellationToken cancellationToken)
    {
        if (ids.Length == 0)
        {
            return;
        }

        await LoadServiceAgreementCatalogAsync(
            targetOrganizationId,
            ids,
            cancellationToken);
    }

    private async Task<
        IReadOnlyList<InScopeTechnologyDefinition>>
        LoadTechnologyCatalogAsync(
            Guid targetOrganizationId,
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken)
    {
        await EnsureBuiltInTechnologiesAsync(
            targetOrganizationId,
            cancellationToken);
        if (ids.Count == 0)
        {
            return Array.Empty<
                InScopeTechnologyDefinition>();
        }

        if (ids.Any(x => x == Guid.Empty))
        {
            throw Validation(
                "artifact_applicability.technology_id_invalid",
                "In-Scope Technology IDs cannot be empty.");
        }

        var idArray =
            ids.Distinct().ToArray();

        var values =
            await _db
                .Set<InScopeTechnologyDefinition>()
                .AsNoTracking()
                .Where(
                    x =>
                        idArray.Contains(x.Id) &&
                        x.TargetOrganizationId ==
                            targetOrganizationId &&
                        x.IsEnabled &&
                        !x.IsArchived)
                .ToListAsync(cancellationToken);

        if (values.Count != idArray.Length)
        {
            throw Validation(
                "artifact_applicability.technology_not_found",
                "One or more In-Scope Technology selections are missing, disabled, archived, or outside the target tenant.");
        }

        foreach (var value in values)
        {
            var validArty =
                value.SourceType ==
                    ApplicabilityDefinitionSourceTypes.Arty &&
                value.IsBuiltIn &&
                !value.OwnerOrganizationId.HasValue;

            var validCustom =
                (
                    value.SourceType ==
                        ApplicabilityDefinitionSourceTypes.Provider ||
                    value.SourceType ==
                        ApplicabilityDefinitionSourceTypes.Organization
                ) &&
                !value.IsBuiltIn &&
                value.OwnerOrganizationId.HasValue;

            if (!validArty && !validCustom)
            {
                throw Validation(
                    "artifact_applicability.technology_ownership_invalid",
                    "In-Scope Technology ownership metadata is inconsistent.");
            }
        }

        return values;
    }

    private async Task<
        IReadOnlyList<ServiceAgreementDefinition>>
        LoadServiceAgreementCatalogAsync(
            Guid targetOrganizationId,
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return Array.Empty<
                ServiceAgreementDefinition>();
        }

        if (ids.Any(x => x == Guid.Empty))
        {
            throw Validation(
                "artifact_applicability.service_agreement_id_invalid",
                "Service Agreement IDs cannot be empty.");
        }

        var idArray =
            ids.Distinct().ToArray();

        var values =
            await _db
                .Set<ServiceAgreementDefinition>()
                .AsNoTracking()
                .Where(
                    x =>
                        idArray.Contains(x.Id) &&
                        x.TargetOrganizationId ==
                            targetOrganizationId &&
                        x.IsEnabled &&
                        !x.IsArchived)
                .ToListAsync(cancellationToken);

        if (values.Count != idArray.Length)
        {
            throw Validation(
                "artifact_applicability.service_agreement_not_found",
                "One or more Service Agreement selections are missing, disabled, archived, or outside the target tenant.");
        }

        if (
            values.Any(
                x =>
                    x.SourceType ==
                        ApplicabilityDefinitionSourceTypes.Arty ||
                    x.OwnerOrganizationId == Guid.Empty ||
                    (
                        x.SourceType !=
                            ApplicabilityDefinitionSourceTypes.Provider &&
                        x.SourceType !=
                            ApplicabilityDefinitionSourceTypes.Organization
                    )))
        {
            throw Validation(
                "artifact_applicability.service_agreement_ownership_invalid",
                "Service Agreement ownership metadata is inconsistent. Arty built-in Service Agreements are not permitted.");
        }

        return values;
    }

    private async Task<Assessment>
        GetMutableAssessmentAsync(
            Guid assessmentId,
            Guid expectedConcurrencyToken,
            CancellationToken cancellationToken)
    {
        if (assessmentId == Guid.Empty)
        {
            throw Validation(
                "artifact_applicability.assessment_required",
                "Assessment ID is required.");
        }

        var assessment =
            await _db.Assessments
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessmentId,
                    cancellationToken)
            ??
            throw Validation(
                "artifact_applicability.assessment_not_found",
                "Assessment was not found in the target tenant.");

        if (assessment.IsFinalized)
        {
            throw Validation(
                "artifact_applicability.assessment_reopen_required",
                "Finalized assessments must be reopened before applicability scope can change.");
        }

        if (
            assessment.ConcurrencyToken !=
                expectedConcurrencyToken)
        {
            throw new ArtifactApplicabilityConcurrencyException(
                "Assessment applicability changed since it was loaded. Reload before retrying.");
        }

        return assessment;
    }

    private async Task<AssessmentFrameworkNode>
        GetAssessableControlOrRequirementAsync(
            Assessment assessment,
            Guid assessmentFrameworkNodeId,
            CancellationToken cancellationToken)
    {
        var node =
            await _db.AssessmentFrameworkNodes
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessmentFrameworkNodeId &&
                        x.AssessmentId ==
                            assessment.Id,
                    cancellationToken)
            ??
            throw Validation(
                "artifact_applicability.requirement_not_found",
                "Assessment control or requirement was not found.");

        if (
            !node.IsAssessable ||
            !IsControlOrRequirement(node))
        {
            throw Validation(
                "artifact_applicability.requirement_invalid",
                "Technology scope overrides may be applied only to assessable Controls or Requirements.");
        }

        return node;
    }

    private static bool IsControlOrRequirement(
        AssessmentFrameworkNode node)
    {
        return
            node.CanonicalType ==
                FrameworkNodeTypes.Control ||
            node.CanonicalType ==
                FrameworkNodeTypes.Requirement;
    }

    private static void ValidateCustomCatalogSource(
        string sourceType,
        Guid targetOrganizationId,
        DefinitionActorContext actor)
    {
        if (
            sourceType !=
                ApplicabilityDefinitionSourceTypes.Provider &&
            sourceType !=
                ApplicabilityDefinitionSourceTypes.Organization)
        {
            throw Validation(
                "artifact_applicability.catalog_source_invalid",
                "Custom applicability definitions must be Provider or Organization sourced.");
        }

        if (
            sourceType ==
                ApplicabilityDefinitionSourceTypes.Provider)
        {
            if (
                !actor.ActorOrganizationId.HasValue ||
                actor.ActorOrganizationId.Value ==
                    targetOrganizationId ||
                !string.Equals(
                    actor.AccessPath,
                    "ProviderDelegated",
                    StringComparison.Ordinal))
            {
                throw Validation(
                    "artifact_applicability.provider_context_required",
                    "Provider-owned applicability definitions require an explicit provider-delegated actor context.");
            }
        }
    }

    private static Guid ResolveOwnerOrganizationId(
        string sourceType,
        Guid targetOrganizationId,
        DefinitionActorContext actor)
    {
        if (
            sourceType ==
                ApplicabilityDefinitionSourceTypes.Provider)
        {
            return
                actor.ActorOrganizationId ??
                throw Validation(
                    "artifact_applicability.provider_owner_required",
                    "Provider-owned applicability definitions require an actor organization.");
        }

        return targetOrganizationId;
    }

    private static string NormalizeStableKey(
        string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Validation(
                "artifact_applicability.stable_key_required",
                "Stable key is required.");
        }

        var normalized =
            value.Trim();

        if (
            normalized.Length > 100 ||
            !StableKeyPattern.IsMatch(normalized))
        {
            throw Validation(
                "artifact_applicability.stable_key_invalid",
                "Stable key must contain lowercase letters, numbers, and single hyphen-separated segments.");
        }

        return normalized;
    }

    private static string NormalizeRequiredName(
        string value,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Validation(
                "artifact_applicability.name_required",
                "Name is required.");
        }

        var normalized =
            value.Trim();

        if (normalized.Length > maximumLength)
        {
            throw Validation(
                "artifact_applicability.name_too_long",
                $"Name cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static void EnsureUniqueIds(
        IEnumerable<Guid> values,
        string message)
    {
        var ids =
            values.ToArray();

        if (
            ids.Any(x => x == Guid.Empty) ||
            ids.Distinct().Count() != ids.Length)
        {
            throw Validation(
                "artifact_applicability.duplicate_or_invalid_id",
                message);
        }
    }

    private static Guid[] DistinctIds(
        IReadOnlyCollection<Guid>? values)
    {
        return
            values is null
                ? Array.Empty<Guid>()
                : values
                    .Where(x => x != Guid.Empty)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToArray();
    }

    private static void AdvanceAssessment(
        Assessment assessment,
        Guid userId,
        DateTime now)
    {
        assessment.VersionNumber =
            checked(
                assessment.VersionNumber + 1);

        assessment.ConcurrencyToken =
            Guid.NewGuid();

        assessment.UpdatedByUserId =
            userId;

        assessment.UpdatedAtUtc =
            now;
    }

    private void AddAssessmentRevision(
        Assessment assessment,
        Guid targetOrganizationId,
        DefinitionActorContext actor,
        string eventType,
        object details,
        DateTime now)
    {
        _db.AssessmentRevisions.Add(
            new AssessmentRevision
            {
                AssessmentId =
                    assessment.Id,

                VersionNumber =
                    assessment.VersionNumber,

                EventType =
                    eventType,

                SnapshotJson =
                    JsonSerializer.Serialize(
                        new
                        {
                            assessment.Id,
                            assessment.FrameworkId,
                            assessment.FrameworkVersionId,
                            assessment.VersionNumber,
                            Details =
                                details
                        }),

                ChangedByUserId =
                    RequireActorUserId(actor),

                TargetOrganizationId =
                    targetOrganizationId,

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

    private async Task SaveAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ArtifactApplicabilityConcurrencyException(
                "Applicability data changed during the operation.");
        }
        catch (DbUpdateException exception)
        {
            throw new ArtifactApplicabilityValidationException(
                "artifact_applicability.persistence_conflict",
                $"Applicability data could not be persisted safely: {exception.GetBaseException().Message}");
        }
    }

    private static void EnsureTarget(
        Guid targetOrganizationId)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw Validation(
                "artifact_applicability.target_required",
                "A valid target organization is required.");
        }
    }

    private static Guid RequireActorUserId(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (
            !actor.UserId.HasValue ||
            actor.UserId.Value == Guid.Empty)
        {
            throw Validation(
                "artifact_applicability.actor_invalid",
                "Applicability operations require an attributed user identity.");
        }

        return actor.UserId.Value;
    }
    private static void ValidateActor(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (
            !actor.UserId.HasValue ||
            actor.UserId.Value == Guid.Empty ||
            string.IsNullOrWhiteSpace(
                actor.AccessPath))
        {
            throw Validation(
                "artifact_applicability.actor_invalid",
                "Applicability operations require an attributed security context.");
        }
    }

    private static string? Normalize(
        string? value)
    {
        return
            string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
    }

    private static ArtifactApplicabilityValidationException
        Validation(
            string code,
            string message)
    {
        return new ArtifactApplicabilityValidationException(
            code,
            message);
    }

    private static AssessmentApplicabilityMutationResult
        Result(
            Assessment assessment)
    {
        return new(
            assessment.Id,
            assessment.VersionNumber,
            assessment.ConcurrencyToken);
    }

    private static ArtifactApplicabilityEvaluationResult
        InvalidEvaluation()
    {
        return new(
            false,
            false,
            false,
            ArtifactApplicabilityDecisionReasons
                .InvalidConfiguration);
    }
}