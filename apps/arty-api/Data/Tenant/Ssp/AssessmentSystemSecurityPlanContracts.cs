namespace Arty.Api.Data.Tenant.Ssp;

public sealed record
    InitializeAssessmentSystemSecurityPlanRequest(
        Guid ManagedDocumentDefinitionVersionId,
        Guid GenerationId,
        Guid ExpectedAssessmentConcurrencyToken,
        string? Title);

public sealed record
    GenerateAssessmentSystemSecurityPlanRequest(
        Guid GenerationId,
        Guid ExpectedAssessmentConcurrencyToken,
        Guid ExpectedSspConcurrencyToken,
        Guid ExpectedDocumentConcurrencyToken);

public sealed record
    AssessmentSystemSecurityPlanWorkflowRequest(
        Guid ExpectedDocumentConcurrencyToken,
        string? Comment = null);

public sealed record AssessmentSystemSecurityPlanResult(
    Guid SspId,
    Guid AssessmentId,
    Guid ManagedDocumentId,
    Guid ManagedDocumentDefinitionVersionId,
    int GenerationNumber,
    Guid? LastGeneratedContentRevisionId,
    DateTime? LastGeneratedAtUtc,
    string WorkflowState,
    bool IsFinalized,
    Guid? ReviewContentRevisionId,
    Guid? FinalizedContentRevisionId,
    Guid AssessmentConcurrencyToken,
    Guid DocumentConcurrencyToken,
    Guid SspConcurrencyToken,
    int? ContentRevisionNumber,
    string? ContentSchemaVersion,
    long? ContentLengthBytes,
    string? ContentSha256Hash);

public sealed record
    AssessmentSystemSecurityPlanRevisionDescriptor(
        Guid RevisionId,
        int RevisionNumber,
        Guid ClientSaveId,
        string ContentSchemaVersion,
        long ContentLengthBytes,
        string ContentSha256Hash,
        Guid CreatedByUserId,
        Guid? ActorOrganizationId,
        Guid TargetOrganizationId,
        string AccessPath,
        Guid? AccessGrantId,
        DateTime CreatedAtUtc);

public sealed record
    AssessmentSystemSecurityPlanRevisionResult(
        Guid RevisionId,
        int RevisionNumber,
        Guid ClientSaveId,
        string ContentSchemaVersion,
        string ContentJson,
        long ContentLengthBytes,
        string ContentSha256Hash,
        Guid CreatedByUserId,
        Guid? ActorOrganizationId,
        Guid TargetOrganizationId,
        string AccessPath,
        Guid? AccessGrantId,
        DateTime CreatedAtUtc);

public sealed class
    AssessmentSystemSecurityPlanTenantException
    : Exception
{
    public AssessmentSystemSecurityPlanTenantException(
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