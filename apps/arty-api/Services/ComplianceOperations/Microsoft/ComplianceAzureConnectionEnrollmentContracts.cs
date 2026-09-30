namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed record
    IssueComplianceAzureConnectionEnrollmentCommand(
        Guid TargetOrganizationId,
        Guid? MicrosoftSourceId,
        Guid? RequestedByUserId,
        Guid ActorOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId);

public sealed record
    CompleteComplianceAzureConnectionEnrollmentCommand(
        Guid TargetOrganizationId,
        Guid EnrollmentId,
        string EnrollmentToken,
        Guid ArtyInstanceId,
        Guid DirectoryTenantId,
        Guid ClientId,
        Guid EnterpriseApplicationId,
        Guid ServicePrincipalId,
        Guid ObservedReaderRoleDefinitionId,
        string CloudEnvironment,
        string PackageFingerprint,
        DateTime ExpiresAtUtc,
        IReadOnlyCollection<Guid>? SelectedSubscriptionIds,
        IReadOnlyCollection<string>? GrantedActions);

public sealed record
    RevokeComplianceAzureConnectionEnrollmentCommand(
        Guid TargetOrganizationId,
        Guid EnrollmentId,
        Guid ExpectedConcurrencyToken,
        Guid? RequestedByUserId,
        Guid ActorOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId);

public sealed record
    ComplianceAzureConnectionEnrollmentState(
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
        IReadOnlyList<string> RequiredActions,
        IReadOnlyList<Guid> SelectedSubscriptionIds,
        string PackageFingerprint,
        DateTime IssuedAtUtc,
        DateTime ExpiresAtUtc,
        DateTime? SubmittedAtUtc,
        DateTime? ConsumedAtUtc,
        DateTime? RevokedAtUtc,
        int FailedCompletionAttempts,
        Guid? ObservedServicePrincipalId,
        Guid? ObservedReaderRoleDefinitionId,
        Guid? AzureConnectionId,
        Guid? AzureConnectionVersionId,
        Guid ConcurrencyToken);

public sealed record
    ComplianceAzureMicrosoftSourceOption(
        Guid MicrosoftSourceId,
        string ApplicationName,
        string CloudEnvironment,
        int VersionNumber);

public sealed record
    ComplianceAzureConnectionEnrollmentIssue(
        ComplianceAzureConnectionEnrollmentState Enrollment,
        string EnrollmentToken,
        string PackageSignature,
        string CompletionUri);

public sealed class
    ComplianceAzureConnectionEnrollmentException
    : Exception
{
    public ComplianceAzureConnectionEnrollmentException(
        int statusCode,
        string code,
        string message)
        : base(
            message)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}