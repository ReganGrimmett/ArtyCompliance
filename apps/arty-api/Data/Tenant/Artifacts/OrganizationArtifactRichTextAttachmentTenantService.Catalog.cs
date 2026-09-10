using Arty.Api.Data.Tenant.Definitions;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class
    OrganizationArtifactRichTextAttachmentTenantService
{
    public async Task<
        OrganizationArtifactRichTextAttachmentCatalogResult>
        ListReleasedAsync(
            ListOrganizationArtifactRichTextAttachmentsCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        if (
            command.OrganizationId ==
                Guid.Empty ||
            command.ArtifactId ==
                Guid.Empty)
        {
            throw Validation(
                "artifact.rich_text_attachment.catalog_identity_required",
                "Organization and Artifact identifiers are required.");
        }

        var page =
            command.Page ??
            1;

        var pageSize =
            command.PageSize ??
            12;

        if (
            page < 1 ||
            page >
                1_000_000)
        {
            throw Validation(
                "artifact.rich_text_attachment.catalog_page_invalid",
                "Image catalog page must be between 1 and 1000000.");
        }

        if (
            pageSize < 1 ||
            pageSize >
                50)
        {
            throw Validation(
                "artifact.rich_text_attachment.catalog_page_size_invalid",
                "Image catalog page size must be between 1 and 50.");
        }

        var search =
            string.IsNullOrWhiteSpace(
                command.Search)
                ? null
                : command.Search.Trim();

        if (
            search is not null &&
            (
                search.Length >
                    200 ||
                search.Any(
                    char.IsControl)
            ))
        {
            throw Validation(
                "artifact.rich_text_attachment.catalog_search_invalid",
                "Image catalog search text is invalid.");
        }

        /*
         * Confirm the canonical owning Artifact before querying
         * media. Read access is allowed for archived Artifacts,
         * but deleted Artifacts continue to fail closed.
         */
        await RequireArtifactAsync(
            command.OrganizationId,
            command.ArtifactId,
            requireMutable:
                false,
            cancellationToken);

        var query =
            _db
                .OrganizationArtifactRichTextAttachments
                .AsNoTracking()
                .Where(
                    asset =>
                        asset.OrganizationId ==
                            command.OrganizationId &&
                        asset.ArtifactId ==
                            command.ArtifactId &&
                        asset.Status ==
                            OrganizationArtifactRichTextAttachmentStatuses
                                .Released &&
                        asset.SecurityState ==
                            OrganizationArtifactRichTextAttachmentSecurityStates
                                .Released &&
                        asset.ScanStatus ==
                            ArtifactMalwareScanStates
                                .Clean &&
                        asset.SignatureVerified &&
                        asset.SignatureVerifiedAtUtc !=
                            null &&
                        asset.ReleasedAtUtc !=
                            null);

        if (search is not null)
        {
            var searchLower =
                search.ToLowerInvariant();

            query =
                query.Where(
                    asset =>
                        asset.OriginalFileName
                            .ToLower()
                            .Contains(
                                searchLower));
        }

        var totalCount =
            await query.CountAsync(
                cancellationToken);

        var skip =
            checked(
                (page - 1) *
                pageSize);

        var items =
            await query
                .OrderByDescending(
                    asset =>
                        asset.ReleasedAtUtc)
                .ThenByDescending(
                    asset =>
                        asset.CreatedAtUtc)
                .ThenBy(
                    asset =>
                        asset.OriginalFileName)
                .Skip(
                    skip)
                .Take(
                    pageSize)
                .Select(
                    asset =>
                        new
                            OrganizationArtifactRichTextAttachmentCatalogItem(
                                asset.Id,
                                asset.ArtifactId,
                                asset.OriginalFileName,
                                asset.ContentType,
                                asset.ExpectedBytes,
                                asset.CreatedAtUtc,
                                asset.ReleasedAtUtc!.Value))
                .ToArrayAsync(
                    cancellationToken);

        return new(
            items,
            totalCount,
            page,
            pageSize);
    }
}

public sealed record
    ListOrganizationArtifactRichTextAttachmentsCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        string? Search,
        int? Page,
        int? PageSize,
        DefinitionActorContext Actor);

public sealed record
    OrganizationArtifactRichTextAttachmentCatalogItem(
        Guid AttachmentId,
        Guid ArtifactId,
        string FileName,
        string ContentType,
        long FileSizeBytes,
        DateTime CreatedAtUtc,
        DateTime ReleasedAtUtc);

public sealed record
    OrganizationArtifactRichTextAttachmentCatalogResult(
        IReadOnlyList<
            OrganizationArtifactRichTextAttachmentCatalogItem>
            Items,
        int TotalCount,
        int Page,
        int PageSize);
