using System.Text.Json;
using Arty.Api.Data.Tenant.Findings;
using Arty.Application.Findings;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

/*
 * STEP240GB_CANONICAL_TARGET_FINDING_BRIDGE
 *
 * This is an internal trusted-maintenance persistence bridge.
 *
 * It intentionally writes the existing canonical AssessmentFinding
 * entity with AssessmentId = null rather than creating a second
 * Compliance Operations Finding type or synthesizing an Assessment.
 *
 * Human assessment-scoped mutations continue through
 * FindingTenantService and its normal authorization boundary.
 */
public sealed class
    ComplianceOperationsAutomationFindingService
{
    private readonly Func<
        TenantDbContext,
        CancellationToken,
        Task<string>> _friendlyNumberAllocator;

    public ComplianceOperationsAutomationFindingService(
        Func<
            TenantDbContext,
            CancellationToken,
            Task<string>>? friendlyNumberAllocator = null)
    {
        _friendlyNumberAllocator =
            friendlyNumberAllocator ??
            (
                (db, cancellationToken) =>
                    TargetFriendlyNumberAllocator
                        .AllocateAsync(
                            db,
                            TargetFriendlyNumberPrefixes.Finding,
                            cancellationToken)
            );
    }

    public async Task<AssessmentFinding>
        EnsureFindingAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ComplianceAutomationCondition condition,
            string title,
            string statement,
            string? impact,
            string? recommendation,
            string? severityKey,
            DateTime nowUtc,
            CancellationToken cancellationToken = default)
    {
        var alreadyLinked =
            condition.FindingId.HasValue;

        var finding =
            await PrepareFindingAsync(
                db,
                targetOrganizationId,
                condition,
                title,
                statement,
                impact,
                recommendation,
                severityKey,
                nowUtc,
                cancellationToken);

        if (!alreadyLinked)
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }

        return finding;
    }
    internal async Task<AssessmentFinding>
        PrepareFindingAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ComplianceAutomationCondition condition,
            string title,
            string statement,
            string? impact,
            string? recommendation,
            string? severityKey,
            DateTime nowUtc,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            condition);

        if (
            targetOrganizationId == Guid.Empty ||
            condition.TargetOrganizationId !=
                targetOrganizationId)
        {
            throw new InvalidOperationException(
                "Automation Finding target scope is invalid.");
        }

        if (
            !string.Equals(
                condition.State,
                ComplianceOperationsAutomationConditionStates.Active,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Only an active automation condition can create or retain an automatic Finding.");
        }

        if (condition.FindingId.HasValue)
        {
            var existing =
                await db
                    .Set<AssessmentFinding>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                            condition.FindingId.Value,
                        cancellationToken);

            if (
                existing is null ||
                existing.AssessmentId.HasValue)
            {
                throw new InvalidOperationException(
                    "Automation condition Finding lineage is invalid.");
            }

            return existing;
        }

        var referenceCode =
            await _friendlyNumberAllocator(
                db,
                cancellationToken);

        var finding =
            new AssessmentFinding
            {
                AssessmentId =
                    null,

                AssessmentFrameworkNodeId =
                    null,

                ReferenceCode =
                    referenceCode,

                FindingTypeKey =
                    FindingTypeKeys.Gap,

                Title =
                    RequireText(
                        title,
                        500,
                        nameof(title)),

                Statement =
                    RequireText(
                        statement,
                        8000,
                        nameof(statement)),

                Impact =
                    OptionalText(
                        impact,
                        4000,
                        nameof(impact)),

                Recommendation =
                    OptionalText(
                        recommendation,
                        4000,
                        nameof(recommendation)),

                SeverityKey =
                    OptionalText(
                        severityKey,
                        100,
                        nameof(severityKey)),

                LifecycleState =
                    FindingLifecycleStates.Open,

                DeterminationSnapshot =
                    null,

                SourceType =
                    ComplianceOperationsAutomationFindingContracts
                        .SourceType,

                SourceReference =
                    condition.ConditionKey,

                CreatedByUserId =
                    null,

                CreatedAtUtc =
                    nowUtc,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<AssessmentFinding>()
            .Add(
                finding);

        db.Set<AssessmentFindingHistory>()
            .Add(
                new AssessmentFindingHistory
                {
                    FindingId =
                        finding.Id,

                    Action =
                        "AutomationCreated",

                    FromState =
                        null,

                    ToState =
                        FindingLifecycleStates.Open,

                    SnapshotJson =
                        JsonSerializer.Serialize(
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
                                finding.SourceType,
                                finding.SourceReference,
                                finding.IsArchived,
                                finding.ConcurrencyToken
                            }),

                    DetailJson =
                        JsonSerializer.Serialize(
                            new
                            {
                                automationConditionId =
                                    condition.Id,

                                condition.ConditionKey,
                                condition.RuleKey,
                                condition.SubjectKind,
                                condition.SubjectObjectId,
                                condition.RelatedObjectKind,
                                condition.RelatedObjectId
                            }),

                    ActorUserId =
                        null,

                    ActorOrganizationId =
                        null,

                    TargetOrganizationId =
                        targetOrganizationId,

                    AccessPath =
                        "System",

                    Designation =
                        null,

                    AccessGrantId =
                        null,

                    CreatedAtUtc =
                        nowUtc
                });

        condition.FindingId =
            finding.Id;

        condition.Version++;

        condition.ConcurrencyToken =
            Guid.NewGuid();

        condition.UpdatedAtUtc =
            nowUtc;

        db.Set<ComplianceAutomationConditionEvent>()
            .Add(
                new ComplianceAutomationConditionEvent
                {
                    TargetOrganizationId =
                        targetOrganizationId,

                    AutomationConditionId =
                        condition.Id,

                    EventType =
                        ComplianceOperationsAutomationConditionEventTypes
                            .FindingLinked,

                    RuleKey =
                        condition.RuleKey,

                    SubjectKind =
                        condition.SubjectKind,

                    SubjectObjectId =
                        condition.SubjectObjectId,

                    RelatedObjectKind =
                        condition.RelatedObjectKind,

                    RelatedObjectId =
                        condition.RelatedObjectId,

                    FindingId =
                        finding.Id,

                    DetailsJson =
                        JsonSerializer.Serialize(
                            new
                            {
                                finding.Id,
                                finding.ReferenceCode
                            }),

                    OccurredAtUtc =
                        nowUtc
                });

        return finding;
    }

    private static string RequireText(
        string? value,
        int maximumLength,
        string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"{fieldName} is required.",
                fieldName);
        }

        var normalized =
            value.Trim();

        if (normalized.Length > maximumLength)
        {
            throw new ArgumentOutOfRangeException(
                fieldName,
                $"{fieldName} cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static string? OptionalText(
        string? value,
        int maximumLength,
        string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (normalized.Length > maximumLength)
        {
            throw new ArgumentOutOfRangeException(
                fieldName,
                $"{fieldName} cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }
}