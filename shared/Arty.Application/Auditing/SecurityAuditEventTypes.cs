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
