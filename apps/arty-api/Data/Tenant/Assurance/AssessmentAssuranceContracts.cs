namespace Arty.Api.Data.Tenant.Assurance;

public sealed record CreateAssessmentAssuranceReviewRequest(
    string ReviewKey,
    string ReviewType,
    string Title,
    string? Notes);

public sealed record TransitionAssessmentAssuranceReviewRequest(
    Guid ExpectedConcurrencyToken,
    string ToState,
    string? Comment = null);

public sealed record CreateAssessmentAssuranceObservationRequest(
    string TargetType,
    Guid TargetId,
    Guid? TargetVersionId,
    string Category,
    string? SeverityKey,
    string Title,
    string Body);

public sealed record
    TransitionAssessmentAssuranceObservationRequest(
        Guid ExpectedConcurrencyToken,
        string ToState,
        string? Resolution = null);

public sealed record CreateAssessmentAssuranceCommentRequest(
    Guid? ObservationId,
    string Body);

public sealed class AssessmentAssuranceTenantException
    : Exception
{
    public AssessmentAssuranceTenantException(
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