namespace Arty.Application.Auditing;

public static class SecurityAuditEventTypes
{
    public const string WorkspaceDiscovery =
        "security.workspace.discovery";

    public const string WorkspaceSelection =
        "security.workspace.selection";

    public const string ContextValidation =
        "security.context.validation";

    public const string PermissionDenied =
        "security.permission.denied";

    public const string ArtimationJobQueued =
        "artimation.job.queued";

    public const string ArtimationJobCancellationRequested =
        "artimation.job.cancellation.requested";

    // STEP241D5EF_REVIEW_AUDIT_EVENTS
    public const string ArtimationHumanReviewContinued =
        "artimation.human-review.continued";

    public const string ArtimationHumanReviewRejected =
        "artimation.human-review.rejected";

    public const string ArtimationHumanReviewCancelled =
        "artimation.human-review.cancelled";
}

public static class SecurityAuditOutcomes
{
    public const string Succeeded =
        "Succeeded";

    public const string Denied =
        "Denied";

    public const string Failed =
        "Failed";
}
