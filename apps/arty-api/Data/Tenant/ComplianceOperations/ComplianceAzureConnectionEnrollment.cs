namespace Arty.Api.Data.Tenant.ComplianceOperations;

/*
 * STEP240RCB_AZURE_GOVERNED_ONBOARDING_LIFECYCLE
 *
 * The synchronization-source service principal below is provenance.
 * Runtime Azure execution uses the service principal resolved from the
 * canonical ApplicationOAuth ClientId and that object may legitimately
 * differ from the provenance ServicePrincipalId.
 *
 * No raw Microsoft credential is persisted here.
 */
public static class ComplianceAzureConnectionEnrollmentStatuses
{
    public const string Pending = "Pending";
    public const string Submitted = "Submitted";
    public const string Validated = "Validated";
    public const string Activated = "Activated";
    public const string Expired = "Expired";
    public const string Revoked = "Revoked";
    public const string Failed = "Failed";

    public static bool IsDefined(
        string value) =>
        value is
            Pending or
            Submitted or
            Validated or
            Activated or
            Expired or
            Revoked or
            Failed;

    public static bool IsTerminal(
        string value) =>
        value is
            Activated or
            Expired or
            Revoked or
            Failed;
}

public static class ComplianceAzureConnectionEnrollmentRules
{
    public const string ConnectorType =
        "MicrosoftAzure";

    public const string ConnectionKey =
        "compliance.azure.arm";

    public const string RequiredResourceReadAction =
        "Microsoft.Resources/subscriptions/resources/read";

    public const string RequiredRoleAssignmentsReadAction =
        "Microsoft.Authorization/roleAssignments/read";

    public const string ReaderRoleDefinitionId =
        "acdd72a7-3385-48ef-bd42-f606fba81ae7";

    public const string ReaderRoleDisplayName =
        "Reader";

    public const int MaximumSubscriptions =
        250;

    public const int MaximumValidatedCompletionFailures =
        3;

    public static readonly TimeSpan EnrollmentLifetime =
        TimeSpan.FromMinutes(
            20);

    public static IReadOnlyList<string>
        RequiredActions { get; } =
            Array.AsReadOnly(
                new[]
                {
                    RequiredResourceReadAction,
                    RequiredRoleAssignmentsReadAction
                });
}

public sealed class ComplianceAzureConnectionEnrollment
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ArtyInstanceId { get; set; }

    public string ConnectorType { get; set; } =
        ComplianceAzureConnectionEnrollmentRules
            .ConnectorType;

    public string Status { get; set; } =
        ComplianceAzureConnectionEnrollmentStatuses
            .Pending;

    public bool IsCurrent { get; set; }

    /*
     * Approved Microsoft Enterprise Application source provenance.
     */
    public Guid IdentityProviderId { get; set; }

    public Guid EnterpriseApplicationId { get; set; }

    public Guid DirectoryTenantId { get; set; }

    public Guid ClientId { get; set; }

    public Guid ServicePrincipalId { get; set; }

    public Guid SourceConnectionId { get; set; }

    public Guid SourceConnectionVersionId { get; set; }

    public string CloudEnvironment { get; set; } =
        string.Empty;

    /*
     * Runtime actions approved by the eventual ARM connection.
     */
    public string RequiredActionsJson { get; set; } =
        "[]";

    /*
     * Subscriptions explicitly selected by the Azure administrator.
     * Empty until a valid signed completion callback is accepted.
     */
    public string SelectedSubscriptionIdsJson { get; set; } =
        "[]";

    /*
     * Issuing actor provenance is retained because the callback itself
     * is external capability authentication rather than an Arty user
     * session.
     */
    public Guid? IssuedByUserId { get; set; }

    public Guid ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    /*
     * Microsoft observations supplied by the administrator package.
     * These are claims only until Arty performs its independent ARM
     * application-token proof.
     */
    public Guid? ObservedDirectoryTenantId { get; set; }

    public Guid? ObservedClientId { get; set; }

    public Guid? ObservedEnterpriseApplicationId { get; set; }

    public Guid? ObservedServicePrincipalId { get; set; }

    public Guid? ObservedReaderRoleDefinitionId { get; set; }

    public string? ObservedActionsJson { get; set; }

    public string? CompletionFingerprint { get; set; }

    /*
     * Only SHA-256 of the one-time enrollment capability is persisted.
     */
    public string EnrollmentTokenSha256 { get; set; } =
        string.Empty;

    public string PackageFingerprint { get; set; } =
        string.Empty;

    public DateTime IssuedAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? SubmittedAtUtc { get; set; }

    public DateTime? ValidatedAtUtc { get; set; }

    public DateTime? ActivatedAtUtc { get; set; }

    public DateTime? ConsumedAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    public DateTime? FailedAtUtc { get; set; }

    public int FailedCompletionAttempts { get; set; }

    public DateTime? LastFailureAtUtc { get; set; }

    public string? LastFailureCode { get; set; }

    public string? LastFailureMessage { get; set; }

    public Guid? AzureConnectionId { get; set; }

    public Guid? AzureConnectionVersionId { get; set; }

    public Guid ConcurrencyToken { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}