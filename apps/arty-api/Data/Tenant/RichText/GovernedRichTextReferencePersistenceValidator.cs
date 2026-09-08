using Arty.Application.RichText;

namespace Arty.Api.Data.Tenant.RichText;

public sealed class
    GovernedRichTextReferencePersistenceValidator
{
    private readonly
        GovernedRichTextReferenceTenantService
        _referenceService;

    public
        GovernedRichTextReferencePersistenceValidator(
            GovernedRichTextReferenceTenantService
                referenceService)
    {
        _referenceService =
            referenceService ??
            throw new ArgumentNullException(
                nameof(referenceService));
    }

    public async Task ValidateAsync(
        TenantDbContext db,
        Guid organizationId,
        int? schemaVersion,
        string? contentJson,
        Guid? currentAssessmentId,
        CancellationToken cancellationToken =
            default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (
            !schemaVersion.HasValue &&
            string.IsNullOrWhiteSpace(
                contentJson)
        )
        {
            return;
        }

        if (
            !schemaVersion.HasValue ||
            string.IsNullOrWhiteSpace(
                contentJson)
        )
        {
            throw InvalidContent(
                "Governed rich-text schema version and content must be supplied together.");
        }

        IReadOnlyList<
            GovernedRichTextReferenceIdentity>
            references;

        try
        {
            references =
                GovernedRichTextRules
                    .ExtractReferences(
                        schemaVersion.Value,
                        contentJson);
        }
        catch (
            ArgumentException exception)
        {
            throw InvalidContent(
                exception.Message,
                exception);
        }

        foreach (
            var reference
            in references)
        {
            /*
             * ResolveAsync is the authorization boundary.
             *
             * It re-evaluates:
             * - target organization
             * - actor security context
             * - assessment scope
             * - target-domain View permission
             * - canonical target ownership
             * - exact version identity
             * - exact section identity where supported
             *
             * A browser-provided reference is never accepted
             * merely because its identifier is structurally valid.
             */
            await _referenceService
                .ResolveAsync(
                    db,
                    organizationId,
                    new
                        GovernedRichTextReferenceResolveRequest(
                            TargetObjectType:
                                reference
                                    .TargetObjectType,
                            TargetObjectId:
                                reference
                                    .TargetObjectId,
                            TargetVersionId:
                                reference
                                    .TargetVersionId,
                            TargetSectionId:
                                reference
                                    .TargetSectionId,
                            DisplayLabel:
                                reference
                                    .DisplayLabel,
                            CurrentAssessmentId:
                                currentAssessmentId),
                    cancellationToken);
        }
    }

    private static
        GovernedRichTextReferenceTenantException
        InvalidContent(
            string message,
            Exception? innerException =
                null)
    {
        return new
            GovernedRichTextReferenceTenantException(
                400,
                "rich_text.reference.content_invalid",
                message,
                innerException);
    }
}
