using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.RichText;

public sealed record
    CreateGovernedRichTextCommentThreadCommand(
        Guid ThreadId,
        Guid InitialCommentId,
        Guid OrganizationId,
        string ResourceType,
        Guid ResourceId,
        Guid? AssessmentId,
        string FieldKey,
        string AnchorTextSnapshot,
        string InitialCommentBody,
        DefinitionActorContext Actor);

public sealed record
    AddGovernedRichTextCommentReplyCommand(
        Guid CommentId,
        Guid OrganizationId,
        string ResourceType,
        Guid ResourceId,
        Guid? AssessmentId,
        string FieldKey,
        Guid ThreadId,
        Guid ExpectedConcurrencyToken,
        string Body,
        DefinitionActorContext Actor);

public sealed record
    ChangeGovernedRichTextCommentThreadStatusCommand(
        Guid OrganizationId,
        string ResourceType,
        Guid ResourceId,
        Guid? AssessmentId,
        string FieldKey,
        Guid ThreadId,
        Guid ExpectedConcurrencyToken,
        DefinitionActorContext Actor);

public sealed record
    GovernedRichTextCommentResult(
        Guid CommentId,
        Guid ThreadId,
        string Body,
        Guid CreatedByUserId,
        Guid? ActorOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId,
        DateTime CreatedAtUtc);

public sealed record
    GovernedRichTextCommentThreadResult(
        Guid ThreadId,
        Guid OrganizationId,
        string ResourceType,
        Guid ResourceId,
        Guid? AssessmentId,
        string FieldKey,
        string AnchorTextSnapshot,
        string Status,
        Guid CreatedByUserId,
        Guid? ActorOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId,
        DateTime CreatedAtUtc,
        Guid? ResolvedByUserId,
        DateTime? ResolvedAtUtc,
        Guid ConcurrencyToken,
        IReadOnlyList<
            GovernedRichTextCommentResult>
            Comments);

public sealed class
    GovernedRichTextCollaborationTenantException
    : Exception
{
    public GovernedRichTextCollaborationTenantException(
        int statusCode,
        string code,
        string message,
        Exception? innerException =
            null)
        : base(
            message,
            innerException)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}
