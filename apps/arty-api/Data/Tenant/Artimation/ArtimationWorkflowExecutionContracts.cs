using Arty.Application.Artimation.Workflow;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record ArtimationAdmittedAction(
    ArtimationInvocationReceipt Receipt,
    ArtimationNativeActionRequest Request);

public sealed record ArtimationWorkflowAdmissionResult(
    ArtimationScheduleDecision Decision,
    IReadOnlyList<ArtimationAdmittedAction> Actions);

public sealed record ArtimationWorkflowCompletionResult(
    ArtimationInvocationReceipt Receipt,
    ArtimationScheduleDecision Decision);
