using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.RichText;

public static class
    GovernedRichTextPersistedCommentAnchorValidator
{
    private const int MaximumThreadReferences =
        500;

    public static async Task ValidateAsync(
        TenantDbContext db,
        Guid organizationId,
        string resourceType,
        Guid resourceId,
        Guid? assessmentId,
        string fieldKey,
        IReadOnlyCollection<Guid> threadIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            threadIds);

        if (
            organizationId ==
                Guid.Empty ||
            resourceId ==
                Guid.Empty ||
            string.IsNullOrWhiteSpace(
                resourceType) ||
            string.IsNullOrWhiteSpace(
                fieldKey)
        )
        {
            throw new
                GovernedRichTextPersistedCommentAnchorValidationException(
                    "The governed rich-text comment scope is invalid.");
        }

        var uniqueThreadIds =
            threadIds
                .Distinct()
                .ToArray();

        if (
            uniqueThreadIds.Length >
                MaximumThreadReferences ||
            uniqueThreadIds.Any(
                value =>
                    value ==
                        Guid.Empty)
        )
        {
            throw new
                GovernedRichTextPersistedCommentAnchorValidationException(
                    "The governed rich-text comment references are invalid.");
        }

        if (
            uniqueThreadIds.Length ==
                0
        )
        {
            return;
        }

        var validThreadIds =
            await db.Set<
                    GovernedRichTextCommentThread>()
                .AsNoTracking()
                .Where(
                    thread =>
                        uniqueThreadIds.Contains(
                            thread.Id) &&
                        thread.OrganizationId ==
                            organizationId &&
                        thread.ResourceType ==
                            resourceType &&
                        thread.ResourceId ==
                            resourceId &&
                        thread.AssessmentId ==
                            assessmentId &&
                        thread.FieldKey ==
                            fieldKey)
                .Select(
                    thread =>
                        thread.Id)
                .Distinct()
                .ToArrayAsync(
                    cancellationToken);

        if (
            validThreadIds.Length !=
                uniqueThreadIds.Length
        )
        {
            throw new
                GovernedRichTextPersistedCommentAnchorValidationException(
                    "One or more governed rich-text comment references are unavailable in the requested resource scope.");
        }
    }
}

public sealed class
    GovernedRichTextPersistedCommentAnchorValidationException
    : Exception
{
    public
        GovernedRichTextPersistedCommentAnchorValidationException(
            string message)
        : base(
            message)
    {
    }
}
