namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed record
    IssueComplianceDefenderConnectionEnrollmentCommand(
        Guid TargetOrganizationId,
        Guid? MicrosoftSourceId,
        Guid? RequestedByUserId,
        Guid ActorOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId);

public sealed record
    CompleteComplianceDefenderConnectionEnrollmentCommand(
        Guid TargetOrganizationId,
        Guid EnrollmentId,
        string EnrollmentToken,
        Guid ArtyInstanceId,
        Guid DirectoryTenantId,
        Guid ClientId,
        Guid EnterpriseApplicationId,
        Guid ServicePrincipalId,
        string CloudEnvironment,
        string PackageFingerprint,
        DateTime ExpiresAtUtc,
        IReadOnlyCollection<string>? GrantedPermissions);

public sealed record
    RevokeComplianceDefenderConnectionEnrollmentCommand(
        Guid TargetOrganizationId,
        Guid EnrollmentId,
        Guid ExpectedConcurrencyToken,
        Guid? RequestedByUserId,
        Guid ActorOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId);

public sealed record
    ComplianceDefenderConnectionEnrollmentState(
        Guid EnrollmentId,
        Guid TargetOrganizationId,
        Guid ArtyInstanceId,
        string ConnectorType,
        string Status,
        bool IsCurrent,
        Guid IdentityProviderId,
        Guid EnterpriseApplicationId,
        Guid DirectoryTenantId,
        Guid ClientId,
        Guid ServicePrincipalId,
        Guid SourceConnectionId,
        Guid SourceConnectionVersionId,
        string CloudEnvironment,
        IReadOnlyList<string> RequiredPermissions,
        string PackageFingerprint,
        DateTime IssuedAtUtc,
        DateTime ExpiresAtUtc,
        DateTime? SubmittedAtUtc,
        DateTime? ConsumedAtUtc,
        DateTime? RevokedAtUtc,
        int FailedCompletionAttempts,
        Guid? DefenderConnectionId,
        Guid? DefenderConnectionVersionId,
        Guid ConcurrencyToken);

public sealed record
    ComplianceDefenderMicrosoftSourceOption(
        Guid MicrosoftSourceId,
        string ApplicationName,
        string CloudEnvironment,
        int VersionNumber);
public sealed record
    ComplianceDefenderConnectionEnrollmentIssue(
        ComplianceDefenderConnectionEnrollmentState Enrollment,
        string EnrollmentToken,
        string PackageSignature,
        string CompletionUri);

public sealed class
    ComplianceDefenderConnectionEnrollmentException
    : Exception
{
    public ComplianceDefenderConnectionEnrollmentException(
        int statusCode,
        string code,
        string message)
        : base(message)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}