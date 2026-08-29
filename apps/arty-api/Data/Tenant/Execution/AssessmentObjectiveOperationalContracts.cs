namespace Arty.Api.Data.Tenant.Execution;

public sealed record
    AssessmentObjectiveRichTextDocument(
        int SchemaVersion,
        string ContentJson);

public sealed record
    AssessmentObjectiveOperationalCapabilities(
        bool CanView,
        bool CanEditPreparationStatus,
        bool CanEditTrendingDetermination,
        bool CanEditImplementationStatement,
        bool CanEditSummaryNotes,
        bool CanEditC3PaoEvidenceStatus,
        bool CanSetFinalDetermination,
        bool CanEditC3PaoAssessmentNotes,
        bool CanViewArtifacts,
        bool CanViewDocuments,
        bool CanCreateFinding,
        bool CanCreatePoam,
        bool CanCreateTask,
        bool CanViewHistory);

public sealed record
    AssessmentObjectiveOperationalWorkspaceResult(
        Guid AssessmentId,
        Guid AssessmentFrameworkNodeId,
        IReadOnlyList<string> PreparationStatuses,
        string? TrendingDetermination,
        string? ImplementationStatement,
        AssessmentObjectiveRichTextDocument?
            SummaryNotes,
        IReadOnlyList<string> C3PaoEvidenceStatuses,
        string FinalDetermination,
        AssessmentObjectiveRichTextDocument?
            C3PaoAssessmentNotes,
        Guid? UpdatedByUserId,
        DateTime? UpdatedAtUtc,
        Guid? OperationalConcurrencyToken,
        Guid AssessmentConcurrencyToken,
        Guid? ExecutionConcurrencyToken,
        AssessmentObjectiveOperationalCapabilities
            Capabilities);

public sealed record
    UpdateAssessmentObjectivePreparationStatusesRequest(
        Guid? ExpectedOperationalConcurrencyToken,
        IReadOnlyList<string> PreparationStatuses);

public sealed record
    UpdateAssessmentObjectiveTrendingRequest(
        Guid? ExpectedOperationalConcurrencyToken,
        string? TrendingDetermination);

public sealed record
    UpdateAssessmentObjectiveImplementationStatementRequest(
        Guid? ExpectedOperationalConcurrencyToken,
        string? ImplementationStatement);

public sealed record
    UpdateAssessmentObjectiveSummaryNotesRequest(
        Guid? ExpectedOperationalConcurrencyToken,
        AssessmentObjectiveRichTextDocument?
            SummaryNotes);

public sealed record
    UpdateAssessmentObjectiveC3PaoEvidenceStatusesRequest(
        Guid? ExpectedOperationalConcurrencyToken,
        IReadOnlyList<string> C3PaoEvidenceStatuses);

public sealed record
    UpdateAssessmentObjectiveFinalDeterminationRequest(
        Guid ExpectedAssessmentConcurrencyToken,
        Guid? ExpectedExecutionConcurrencyToken,
        Guid? ExpectedOperationalConcurrencyToken,
        string FinalDetermination);

public sealed record
    UpdateAssessmentObjectiveC3PaoAssessmentNotesRequest(
        Guid? ExpectedOperationalConcurrencyToken,
        AssessmentObjectiveRichTextDocument?
            C3PaoAssessmentNotes);
public sealed record
    AssessmentObjectiveOperationalHistoryItemResult(
        Guid Id,
        string EventType,
        string? BeforeJson,
        string AfterJson,
        Guid ChangedByUserId,
        Guid? ActorOrganizationId,
        Guid TargetOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId,
        DateTime OccurredAtUtc);