namespace Arty.Api.Tests;

public sealed class
    GovernedRichTextReferenceHistoricalContractTests
{
    [Fact]
    public void
        ReferenceIdentity_PreservesVersionAndSectionIdentifiers()
    {
        var source =
            ReadRepositoryFile(
                "shared",
                "Arty.Application",
                "RichText",
                "GovernedRichTextReferenceRules.cs");

        Assert.Contains(
            "TargetVersionId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "TargetSectionId",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        EvidenceResolver_UsesPinnedFinalizedReleasedVersionRatherThanCurrentPointer()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "RichText",
                "GovernedRichTextReferenceTenantService.cs");

        /*
         * Locate the actual private method declaration rather than
         * the earlier ResolveEvidenceAsync(...) invocation inside
         * the canonical ResolveAsync switch.
         */
        var declaration =
            System.Text.RegularExpressions.Regex.Match(
                source,
                @"(?ms)^[ \t]*private\s+static\s+async\s+Task<\s*GovernedRichTextReferenceTargetResult\s*>\s*ResolveEvidenceAsync\s*\(");

        Assert.True(
            declaration.Success,
            "The actual ResolveEvidenceAsync declaration was not found.");

        var openingBrace =
            source.IndexOf(
                '{',
                declaration.Index);

        Assert.True(
            openingBrace >= 0,
            "ResolveEvidenceAsync opening brace was not found.");

        var depth =
            0;

        var end =
            -1;

        for (
            var index =
                openingBrace;
            index <
                source.Length;
            index++)
        {
            if (
                source[index] ==
                    '{')
            {
                depth++;
            }
            else if (
                source[index] ==
                    '}')
            {
                depth--;

                if (
                    depth ==
                        0)
                {
                    end =
                        index +
                        1;

                    break;
                }
            }
        }

        Assert.True(
            end >
                declaration.Index,
            "ResolveEvidenceAsync closing brace was not found.");

        var region =
            source.Substring(
                declaration.Index,
                end -
                    declaration.Index);

        Assert.Contains(
            "version.Id ==",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "versionId",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"Finalized\"",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"Released\"",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireScopedArtifactVersionAsync(",
            region,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "CurrentFinalizedVersionId",
            region,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        DocumentSectionResolution_RemainsFailClosedWithoutStableSectionIdentity()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "RichText",
                "GovernedRichTextReferenceTenantService.cs");

        Assert.Contains(
            "rich_text.reference.document_section_unavailable",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        BrokenReferences_AreNotDeletedFromPersistedRichText()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "RichText",
                "GovernedRichTextReferencePersistenceValidator.cs");

        Assert.Contains(
            "ExtractReferences(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ResolveAsync(",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "RemoveReference",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "DeleteReference",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests"))
            )
            {
                var path =
                    segments.Aggregate(
                        directory.FullName,
                        Path.Combine);

                return File.ReadAllText(
                    path);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}
