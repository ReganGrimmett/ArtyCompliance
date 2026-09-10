using Arty.Application.RichText;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.RichText;

public sealed class
    GovernedRichTextCommentThreadScopeValidator
{
    public async Task ValidateThreadIdsAsync(
        TenantDbContext db,
        Guid organizationId,
        string resourceType,
        Guid resourceId,
        Guid? assessmentId,
        string fieldKey,
        IReadOnlySet<Guid> threadIds,
        CancellationToken cancellationToken =
            default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            threadIds);

        var identity =
            GovernedRichTextCollaborationRules
                .ValidateIdentity(
                    organizationId,
                    resourceType,
                    resourceId,
                    assessmentId,
                    fieldKey);

        if (
            threadIds.Count ==
                0)
        {
            return;
        }

        if (
            threadIds.Any(
                threadId =>
                    threadId ==
                    Guid.Empty))
        {
            throw Validation(
                "rich_text.comment_anchor.thread_invalid",
                "Rich-text comment anchors must reference non-empty thread identifiers.");
        }

        var authorizedIds =
            await db
                .GovernedRichTextCommentThreads
                .AsNoTracking()
                .Where(
                    thread =>
                        threadIds.Contains(
                            thread.Id) &&
                        thread.OrganizationId ==
                            identity.OrganizationId &&
                        thread.ResourceType ==
                            identity.ResourceType &&
                        thread.ResourceId ==
                            identity.ResourceId &&
                        thread.AssessmentId ==
                            identity.AssessmentId &&
                        thread.FieldKey ==
                            identity.FieldKey)
                .Select(
                    thread =>
                        thread.Id)
                .Distinct()
                .ToArrayAsync(
                    cancellationToken);

        if (
            authorizedIds.Length !=
                threadIds.Count)
        {
            throw Validation(
                "rich_text.comment_anchor.scope_invalid",
                "Rich-text content references a comment thread that is missing or belongs to another governed resource or field.");
        }
    }

    private static
        GovernedRichTextCollaborationTenantException
        Validation(
            string code,
            string message)
    {
        return new(
            StatusCodes.Status400BadRequest,
            code,
            message);
    }
}
