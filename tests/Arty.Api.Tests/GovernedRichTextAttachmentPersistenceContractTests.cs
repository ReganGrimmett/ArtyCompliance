using System.Text.Json;
using Arty.Application.RichText;
using Arty.Application.AssessmentExecution;

namespace Arty.Api.Tests;

public sealed class
    GovernedRichTextAttachmentPersistenceContractTests
{
    [Fact]
    public void Normalize_AcceptsStableAttachmentIdentity()
    {
        var attachmentId =
            Guid.NewGuid();

        var content =
            AttachmentDocument(
                attachmentId);

        var normalized =
            GovernedRichTextRules.Normalize(
                GovernedRichTextRules
                    .CurrentSchemaVersion,
                content);

        Assert.NotNull(
            normalized);

        Assert.Contains(
            attachmentId.ToString(),
            normalized!.ContentJson,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Normalize_RejectsMissingAttachmentAttrs()
    {
        var content =
            JsonSerializer.Serialize(
                new
                {
                    type =
                        "doc",

                    content =
                        new object[]
                        {
                            new
                            {
                                type =
                                    "governedAttachment"
                            }
                        }
                });

        Assert.Throws<
            ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    GovernedRichTextRules
                        .CurrentSchemaVersion,
                    content));
    }

    [Fact]
    public void Normalize_RejectsInvalidAttachmentIdentity()
    {
        var content =
            JsonSerializer.Serialize(
                new
                {
                    type =
                        "doc",

                    content =
                        new object[]
                        {
                            new
                            {
                                type =
                                    "governedAttachment",

                                attrs =
                                    new
                                    {
                                        attachmentId =
                                            Guid.Empty
                                                .ToString()
                                    }
                            }
                        }
                });

        Assert.Throws<
            ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    GovernedRichTextRules
                        .CurrentSchemaVersion,
                    content));
    }

    [Fact]
    public void Normalize_RejectsAttachmentMetadataSnapshots()
    {
        var content =
            JsonSerializer.Serialize(
                new
                {
                    type =
                        "doc",

                    content =
                        new object[]
                        {
                            new
                            {
                                type =
                                    "governedAttachment",

                                attrs =
                                    new
                                    {
                                        attachmentId =
                                            Guid.NewGuid()
                                                .ToString(),

                                        fileName =
                                            "untrusted.pdf"
                                    }
                            }
                        }
                });

        Assert.Throws<
            ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    GovernedRichTextRules
                        .CurrentSchemaVersion,
                    content));
    }

    [Fact]
    public void Normalize_RejectsAttachmentChildContent()
    {
        var content =
            JsonSerializer.Serialize(
                new
                {
                    type =
                        "doc",

                    content =
                        new object[]
                        {
                            new
                            {
                                type =
                                    "governedAttachment",

                                attrs =
                                    new
                                    {
                                        attachmentId =
                                            Guid.NewGuid()
                                                .ToString()
                                    },

                                content =
                                    new object[]
                                    {
                                        new
                                        {
                                            type =
                                                "text",

                                            text =
                                                "unexpected"
                                        }
                                    }
                            }
                        }
                });

        Assert.Throws<
            ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    GovernedRichTextRules
                        .CurrentSchemaVersion,
                    content));
    }

    [Fact]
    public void ExtractAttachmentIds_ReturnsStableUniqueIdentities()
    {
        var first =
            Guid.NewGuid();

        var second =
            Guid.NewGuid();

        var content =
            JsonSerializer.Serialize(
                new
                {
                    type =
                        "doc",

                    content =
                        new[]
                        {
                            AttachmentNode(
                                first),

                            AttachmentNode(
                                second),

                            AttachmentNode(
                                first)
                        }
                });

        var identities =
            GovernedRichTextRules
                .ExtractAttachmentIds(
                    GovernedRichTextRules
                        .CurrentSchemaVersion,
                    content);

        Assert.Equal(
            2,
            identities.Count);

        Assert.Contains(
            first,
            identities);

        Assert.Contains(
            second,
            identities);
    }

    [Fact]
    public void Normalize_EnforcesAttachmentNodeLimit()
    {
        var content =
            JsonSerializer.Serialize(
                new
                {
                    type =
                        "doc",

                    content =
                        Enumerable
                            .Range(
                                0,
                                GovernedRichTextRules
                                    .MaximumAttachmentCount +
                                1)
                            .Select(
                                _ =>
                                    AttachmentNode(
                                        Guid.NewGuid()))
                            .ToArray()
                });

        Assert.Throws<
            ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    GovernedRichTextRules
                        .CurrentSchemaVersion,
                    content));
    }

    [Fact]
    public void ObjectiveNarrative_RejectsGovernedAttachments()
    {
        var content =
            AttachmentDocument(
                Guid.NewGuid());

        var exception =
            Assert.Throws<
                ArgumentException>(
                () =>
                    AssessmentObjectiveRichTextRules
                        .Normalize(
                            GovernedRichTextRules
                                .CurrentSchemaVersion,
                            content));

        Assert.Contains(
            "does not support governed attachments",
            exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ArtifactPersistence_ValidatesAllThreeNarrativeFields()
    {
        var source =
            ReadRepositoryFile(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactTenantService.RichTextAssets.cs");

        /*
         * Three narrative-field call sites plus the AddAttachmentIds
         * helper declaration itself are present in this source file.
         */
        Assert.Equal(
            4,
            CountOccurrences(
                source,
                "AddAttachmentIds("));

        Assert.Contains(
            "richText.Description",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "richText.CollectionInstructions",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "richText.ReviewerGuidance",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ArtifactPersistence_RequiresExactAttachmentScopeAndRelease()
    {
        var source =
            ReadRepositoryFile(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactTenantService.RichTextAssets.cs");

        foreach (
            var marker
            in new[]
            {
                "OrganizationArtifactRichTextAttachments",
                "attachment.OrganizationId ==",
                "targetOrganizationId",
                "attachment.ArtifactId ==",
                "artifactId",
                "OrganizationArtifactRichTextAttachmentStatuses",
                ".Released",
                "OrganizationArtifactRichTextAttachmentSecurityStates",
                "ArtifactMalwareScanStates",
                ".Clean",
                "attachment.SignatureVerified",
                "attachment.SignatureVerifiedAtUtc",
                "attachment.ReleasedAtUtc"
            })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ArtifactPersistence_RetainsExistingGovernedImageValidation()
    {
        var source =
            ReadRepositoryFile(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactTenantService.RichTextAssets.cs");

        Assert.Contains(
            "ValidateOrganizationArtifactRichTextImageReferencesAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationArtifactRichTextAssets",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ExtractImageAssetIds",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AttachmentGrammar_PersistsNoMutableOrStorageMetadata()
    {
        var source =
            ReadRepositoryFile(
                "shared/Arty.Application/RichText/GovernedRichTextRules.cs");

        var start =
            source.IndexOf(
                "AttachmentAttributeNames =",
                StringComparison.Ordinal);

        var end =
            source.IndexOf(
                "ImageAlignments =",
                start,
                StringComparison.Ordinal);

        Assert.True(
            start >=
            0);

        Assert.True(
            end >
            start);

        var attachmentAttributes =
            source.Substring(
                start,
                end -
                    start);

        Assert.Contains(
            "\"attachmentId\"",
            attachmentAttributes,
            StringComparison.Ordinal);

        foreach (
            var forbidden
            in new[]
            {
                "\"fileName\"",
                "\"contentType\"",
                "\"fileSizeBytes\"",
                "\"sha256\"",
                "\"downloadUri\"",
                "\"storageObjectKey\"",
                "\"url\"",
                "\"href\""
            })
        {
            Assert.DoesNotContain(
                forbidden,
                attachmentAttributes,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void AttachmentReferenceValidation_DoesNotMutateArtifactEvidenceVersions()
    {
        var source =
            ReadRepositoryFile(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactTenantService.RichTextAssets.cs");

        Assert.DoesNotContain(
            "new ArtifactVersion",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "CurrentVersionId =",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ArtifactVersionId =",
            source,
            StringComparison.Ordinal);
    }

    private static object AttachmentNode(
        Guid attachmentId)
    {
        return new
        {
            type =
                "governedAttachment",

            attrs =
                new
                {
                    attachmentId =
                        attachmentId
                            .ToString()
                }
        };
    }

    private static string AttachmentDocument(
        Guid attachmentId)
    {
        return JsonSerializer.Serialize(
            new
            {
                type =
                    "doc",

                content =
                    new[]
                    {
                        AttachmentNode(
                            attachmentId)
                    }
            });
    }

    private static int CountOccurrences(
        string source,
        string value)
    {
        var count =
            0;

        var index =
            0;

        while (true)
        {
            index =
                source.IndexOf(
                    value,
                    index,
                    StringComparison.Ordinal);

            if (index <
                0)
            {
                return count;
            }

            count++;

            index +=
                value.Length;
        }
    }

    private static string ReadRepositoryFile(
        string relativePath)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (
            directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "shared")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests")))
            {
                return File.ReadAllText(
                    Path.Combine(
                        directory.FullName,
                        relativePath.Replace(
                            '/',
                            Path.DirectorySeparatorChar)));
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Arty repository root could not be located.");
    }
}
