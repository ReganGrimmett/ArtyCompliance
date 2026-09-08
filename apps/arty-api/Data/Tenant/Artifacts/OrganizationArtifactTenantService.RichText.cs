using Arty.Api.Data.Tenant.Entities;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.RichText;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class OrganizationArtifactTenantService
{
    private sealed record
        NormalizedOrganizationArtifactRichText(
            GovernedRichTextValue? Description,
            GovernedRichTextValue?
                CollectionInstructions,
            GovernedRichTextValue?
                ReviewerGuidance);

    private static
        NormalizedOrganizationArtifactRichText
        NormalizeOrganizationArtifactRichText(
            OrganizationArtifactRichTextInput value)
    {
        ArgumentNullException.ThrowIfNull(
            value);

        return new(
            NormalizeArtifactRichTextDocument(
                value.Description,
                "Artifact Description"),
            NormalizeArtifactRichTextDocument(
                value.CollectionInstructions,
                "Artifact Collection Instructions"),
            NormalizeArtifactRichTextDocument(
                value.ReviewerGuidance,
                "Artifact Reviewer Guidance"));
    }

    private static GovernedRichTextValue?
        NormalizeArtifactRichTextDocument(
            OrganizationArtifactRichTextDocument?
                value,
            string fieldName)
    {
        if (value is null)
        {
            return null;
        }

        try
        {
            var normalized =
                GovernedRichTextRules
                    .Normalize(
                        value.SchemaVersion,
                        value.ContentJson);

            return normalized;
        }
        catch (ArgumentException exception)
        {
            throw Validation(
                "artifact.rich_text.invalid",
                $"{fieldName}: {exception.Message}");
        }
    }

    private async Task<
        OrganizationArtifactRichTextResult>
        LoadOrganizationArtifactRichTextAsync(
            Guid targetOrganizationId,
            Artifact artifact,
            CancellationToken cancellationToken)
    {
        var configuration =
            await _db
                .OrganizationArtifactConfigurations
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.ArtifactId ==
                            artifact.Id &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken);

        return new(
            ProjectStoredArtifactRichText(
                artifact.DescriptionSchemaVersion,
                artifact.DescriptionJson,
                artifact.Description,
                "Artifact Description"),
            ProjectStoredArtifactRichText(
                configuration?
                    .CollectionInstructionsSchemaVersion,
                configuration?
                    .CollectionInstructionsJson,
                configuration?
                    .CollectionInstructions,
                "Artifact Collection Instructions"),
            ProjectStoredArtifactRichText(
                configuration?
                    .ReviewerGuidanceSchemaVersion,
                configuration?
                    .ReviewerGuidanceJson,
                configuration?
                    .ReviewerGuidance,
                "Artifact Reviewer Guidance"));
    }

    private static
        OrganizationArtifactRichTextDocument?
        ProjectStoredArtifactRichText(
            int? schemaVersion,
            string? contentJson,
            string? legacyPlainText,
            string fieldName)
    {
        if (
            schemaVersion.HasValue ||
            !string.IsNullOrWhiteSpace(
                contentJson)
        )
        {
            if (
                !schemaVersion.HasValue ||
                string.IsNullOrWhiteSpace(
                    contentJson)
            )
            {
                throw InvalidPersistedRichText(
                    fieldName);
            }

            try
            {
                var normalized =
                    GovernedRichTextRules
                        .Normalize(
                            schemaVersion.Value,
                            contentJson)
                    ?? throw
                        InvalidPersistedRichText(
                            fieldName);

                return new(
                    normalized.SchemaVersion,
                    normalized.ContentJson);
            }
            catch (ArgumentException exception)
            {
                throw new
                    OrganizationArtifactTenantException(
                        StatusCodes
                            .Status500InternalServerError,
                        "artifact.rich_text.persisted_invalid",
                        $"Persisted {fieldName} rich-text content is invalid.",
                        exception);
            }
        }

        var legacy =
            GovernedRichTextRules
                .FromPlainText(
                    legacyPlainText);

        return legacy is null
            ? null
            : new(
                legacy.SchemaVersion,
                legacy.ContentJson);
    }

    private static
        OrganizationArtifactTenantException
        InvalidPersistedRichText(
            string fieldName)
    {
        return new(
            StatusCodes
                .Status500InternalServerError,
            "artifact.rich_text.persisted_invalid",
            $"Persisted {fieldName} rich-text content is invalid.");
    }

    private static bool
        RichTextStorageEquals(
            int? schemaVersion,
            string? contentJson,
            GovernedRichTextValue? value)
    {
        if (value is null)
        {
            return
                !schemaVersion.HasValue &&
                string.IsNullOrWhiteSpace(
                    contentJson);
        }

        return
            schemaVersion ==
                value.SchemaVersion &&
            string.Equals(
                contentJson,
                value.ContentJson,
                StringComparison.Ordinal);
    }

    private static string?
        ToLegacyPlainText(
            GovernedRichTextValue? value,
            int maximumLength)
    {
        if (value is null)
        {
            return null;
        }

        using var document =
            JsonDocument.Parse(
                value.ContentJson);

        var builder =
            new StringBuilder();

        AppendRichTextPlainText(
            document.RootElement,
            builder);

        var normalized =
            string.Join(
                " ",
                builder
                    .ToString()
                    .Split(
                        (char[]?)null,
                        StringSplitOptions
                            .RemoveEmptyEntries));

        if (
            normalized.Length >
            maximumLength
        )
        {
            normalized =
                normalized[
                    ..maximumLength];
        }

        return normalized.Length == 0
            ? null
            : normalized;
    }

    private static void
        AppendRichTextPlainText(
            JsonElement element,
            StringBuilder builder)
    {
        switch (
            element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (
                    var property
                    in element
                        .EnumerateObject())
                {
                    if (
                        string.Equals(
                            property.Name,
                            "text",
                            StringComparison.Ordinal) &&
                        property.Value.ValueKind ==
                            JsonValueKind.String
                    )
                    {
                        var text =
                            property.Value
                                .GetString();

                        if (
                            !string.IsNullOrEmpty(
                                text)
                        )
                        {
                            builder.Append(
                                text);

                            builder.Append(
                                ' ');
                        }

                        continue;
                    }

                    AppendRichTextPlainText(
                        property.Value,
                        builder);
                }

                break;

            case JsonValueKind.Array:
                foreach (
                    var item
                    in element
                        .EnumerateArray())
                {
                    AppendRichTextPlainText(
                        item,
                        builder);
                }

                break;
        }
    }

    private static object
        ToRichTextAuditSummary(
            GovernedRichTextValue? value)
    {
        if (value is null)
        {
            return new
            {
                HasContent =
                    false,
                SchemaVersion =
                    (int?)null,
                Sha256 =
                    (string?)null
            };
        }

        var hash =
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    value.ContentJson));

        return new
        {
            HasContent =
                true,
            SchemaVersion =
                (int?)
                value.SchemaVersion,
            Sha256 =
                Convert
                    .ToHexString(
                        hash)
                    .ToLowerInvariant()
        };
    }
}
