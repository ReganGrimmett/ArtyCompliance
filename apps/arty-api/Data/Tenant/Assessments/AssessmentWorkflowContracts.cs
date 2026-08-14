using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Assessments;

public sealed record TransitionAssessmentWorkflowCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid ExpectedConcurrencyToken,
    string TargetState,
    string? Reason,
    string? Comment,
    DefinitionActorContext Actor);

public sealed record ApproveAssessmentWorkflowCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid ExpectedConcurrencyToken,
    string? Reason,
    string? Comment,
    DefinitionActorContext Actor);

public sealed record ReopenAssessmentWorkflowCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid ExpectedConcurrencyToken,
    string Reason,
    string? Comment,
    DefinitionActorContext Actor);

public sealed record ArchiveAssessmentWorkflowCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid ExpectedConcurrencyToken,
    string? Reason,
    DefinitionActorContext Actor);

public sealed record RestoreAssessmentWorkflowCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid ExpectedConcurrencyToken,
    string? Reason,
    DefinitionActorContext Actor);

public sealed record AssessmentWorkflowResult(
    Guid AssessmentId,
    string WorkflowState,
    int WorkflowSequenceNumber,
    bool IsFinalized,
    int VersionNumber,
    Guid ConcurrencyToken,
    DateTime? WorkflowStateChangedAtUtc,
    IReadOnlyList<string> AvailableTransitions);

public sealed class AssessmentWorkflowValidationException
    : Exception
{
    public AssessmentWorkflowValidationException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed class AssessmentWorkflowConcurrencyException
    : Exception
{
    public AssessmentWorkflowConcurrencyException(
        string message)
        : base(message)
    {
    }
}