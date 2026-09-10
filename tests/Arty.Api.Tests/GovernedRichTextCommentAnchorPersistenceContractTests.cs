using System.Text.Json;
using Arty.Application.AssessmentExecution;
using Arty.Application.RichText;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    GovernedRichTextCommentAnchorPersistenceContractTests
{
    private const string ThreadA =
        "11111111-1111-1111-1111-111111111111";

    [Fact]
    public void
        CanonicalCommentAnchorMark_IsAccepted()
    {
        var normalized =
            GovernedRichTextRules.Normalize(
                1,
                CommentDocument(
                    ThreadA));

        Assert.NotNull(
            normalized);
    }

    [Fact]
    public void
        CommentAnchor_AsDocumentNode_IsRejected()
    {
        const string json =
            """
            {
              "type": "doc",
              "content": [
                {
                  "type": "artyCommentAnchor",
                  "attrs": {
                    "threadId": "11111111-1111-1111-1111-111111111111"
                  }
                }
              ]
            }
            """;

        Assert.Throws<ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    1,
                    json));
    }

    [Fact]
    public void
        CommentAnchor_WithoutAttrs_IsRejected()
    {
        const string json =
            """
            {
              "type": "doc",
              "content": [
                {
                  "type": "paragraph",
                  "content": [
                    {
                      "type": "text",
                      "text": "Anchor",
                      "marks": [
                        {
                          "type": "artyCommentAnchor"
                        }
                      ]
                    }
                  ]
                }
              ]
            }
            """;

        Assert.Throws<ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    1,
                    json));
    }

    [Fact]
    public void
        CommentAnchor_WithInvalidGuid_IsRejected()
    {
        Assert.Throws<ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    1,
                    CommentDocument(
                        "not-a-guid")));
    }

    [Fact]
    public void
        CommentAnchor_WithEmptyGuid_IsRejected()
    {
        Assert.Throws<ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    1,
                    CommentDocument(
                        Guid.Empty.ToString(
                            "D"))));
    }

    [Fact]
    public void
        CommentAnchor_WithExtraAttribute_IsRejected()
    {
        const string json =
            """
            {
              "type": "doc",
              "content": [
                {
                  "type": "paragraph",
                  "content": [
                    {
                      "type": "text",
                      "text": "Anchor",
                      "marks": [
                        {
                          "type": "artyCommentAnchor",
                          "attrs": {
                            "threadId": "11111111-1111-1111-1111-111111111111",
                            "position": 42
                          }
                        }
                      ]
                    }
                  ]
                }
              ]
            }
            """;

        Assert.Throws<ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    1,
                    json));
    }

    [Fact]
    public void
        CommentAnchor_WithExtraMarkProperty_IsRejected()
    {
        const string json =
            """
            {
              "type": "doc",
              "content": [
                {
                  "type": "paragraph",
                  "content": [
                    {
                      "type": "text",
                      "text": "Anchor",
                      "marks": [
                        {
                          "type": "artyCommentAnchor",
                          "attrs": {
                            "threadId": "11111111-1111-1111-1111-111111111111"
                          },
                          "position": 42
                        }
                      ]
                    }
                  ]
                }
              ]
            }
            """;

        Assert.Throws<ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    1,
                    json));
    }

    [Fact]
    public void
        Extractor_DeduplicatesSplitMarkThreadIdentity()
    {
        const string json =
            """
            {
              "type": "doc",
              "content": [
                {
                  "type": "paragraph",
                  "content": [
                    {
                      "type": "text",
                      "text": "First",
                      "marks": [
                        {
                          "type": "artyCommentAnchor",
                          "attrs": {
                            "threadId": "11111111-1111-1111-1111-111111111111"
                          }
                        }
                      ]
                    },
                    {
                      "type": "text",
                      "text": "Second",
                      "marks": [
                        {
                          "type": "artyCommentAnchor",
                          "attrs": {
                            "threadId": "11111111-1111-1111-1111-111111111111"
                          }
                        }
                      ]
                    }
                  ]
                }
              ]
            }
            """;

        var threadIds =
            GovernedRichTextRules
                .ExtractCommentThreadIds(
                    1,
                    json);

        Assert.Single(
            threadIds);

        Assert.Equal(
            Guid.Parse(
                ThreadA),
            threadIds[0]);
    }

    [Fact]
    public void
        ContainsCommentAnchors_DetectsGovernedMarks()
    {
        Assert.True(
            GovernedRichTextRules
                .ContainsCommentAnchors(
                    1,
                    CommentDocument(
                        ThreadA)));

        var plain =
            GovernedRichTextRules
                .FromPlainText(
                    "No comment.");

        Assert.NotNull(
            plain);

        Assert.False(
            GovernedRichTextRules
                .ContainsCommentAnchors(
                    plain!.SchemaVersion,
                    plain.ContentJson));
    }

    [Fact]
    public void
        ArtifactNarrative_ValidatesAllThreeExactFields()
    {
        var validation =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.RichTextCollaboration.cs");

        var lifecycle =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.Lifecycle.cs");

        Assert.Contains(
            "\"ArtifactNarrative\"",
            validation,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"Description\"",
            validation,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"CollectionInstructions\"",
            validation,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"ReviewerGuidance\"",
            validation,
            StringComparison.Ordinal);

        Assert.Contains(
            "GovernedRichTextPersistedCommentAnchorValidator",
            validation,
            StringComparison.Ordinal);

        Assert.Contains(
            "ValidateOrganizationArtifactRichTextCommentAnchorsAsync(",
            lifecycle,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ObjectiveNarrative_UsesOnlyThreeGovernedCollaborationFields()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveRichTextCollaborationTenantService.cs");

        Assert.Contains(
            "\"AssessmentObjectiveNarrative\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"ImplementationStatement\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"SummaryNotes\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"C3PaoAssessmentNotes\"",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ProviderInternalNotes",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ObjectivePersistence_AuthorizesBeforeThreadValidationBeforeMutation()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveOperationalTenantService.cs");

        foreach (
            var method
            in new[]
            {
                "UpdateObjectiveImplementationStatementAsync",
                "UpdateObjectiveSummaryNotesAsync",
                "UpdateObjectiveC3PaoAssessmentNotesAsync"
            })
        {
            var region =
                MethodRegion(
                    source,
                    method);

            var authorize =
                region.IndexOf(
                    "AuthorizeObjectiveRichTextCollaborationAsync(",
                    StringComparison.Ordinal);

            var validate =
                region.IndexOf(
                    "ValidateObjectiveRichTextCommentAnchorsAsync(",
                    StringComparison.Ordinal);

            var mutate =
                region.IndexOf(
                    "ApplyOperationalMutationAsync(",
                    StringComparison.Ordinal);

            Assert.True(
                authorize >= 0,
                $"{method} is missing collaboration authorization.");

            Assert.True(
                validate >
                    authorize,
                $"{method} validates comment scope before authorization.");

            Assert.True(
                mutate >
                    validate,
                $"{method} mutates before comment scope validation.");
        }
    }

    [Fact]
    public void
        PersistedAnchorValidator_RequiresExactFiveDimensionScope()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "RichText",
                "GovernedRichTextPersistedCommentAnchorValidator.cs");

        var compact =
            new string(
                source
                    .Where(
                        value =>
                            !char.IsWhiteSpace(
                                value))
                    .ToArray());

        Assert.Contains(
            ".AsNoTracking()",
            compact,
            StringComparison.Ordinal);

        Assert.Contains(
            "thread.OrganizationId==organizationId",
            compact,
            StringComparison.Ordinal);

        Assert.Contains(
            "thread.ResourceType==resourceType",
            compact,
            StringComparison.Ordinal);

        Assert.Contains(
            "thread.ResourceId==resourceId",
            compact,
            StringComparison.Ordinal);

        Assert.Contains(
            "thread.AssessmentId==assessmentId",
            compact,
            StringComparison.Ordinal);

        Assert.Contains(
            "thread.FieldKey==fieldKey",
            compact,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ObjectiveRichText_AcceptsCommentsWhileMediaRestrictionsRemain()
    {
        var normalized =
            AssessmentObjectiveRichTextRules
                .Normalize(
                    1,
                    CommentDocument(
                        ThreadA));

        Assert.NotNull(
            normalized);

        var source =
            ReadRepositoryFile(
                "shared",
                "Arty.Application",
                "AssessmentExecution",
                "AssessmentObjectiveRichTextRules.cs");

        Assert.Contains(
            "ContainsImageNodes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ContainsAttachmentNodes",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        CommentGrammar_ContainsNoPersistentNumericPositionIdentity()
    {
        var source =
            ReadRepositoryFile(
                "shared",
                "Arty.Application",
                "RichText",
                "GovernedRichTextRules.CommentAnchors.cs");

        Assert.DoesNotContain(
            "ProseMirrorPosition",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "AnchorFrom",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "AnchorTo",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"threadId\"",
            source,
            StringComparison.Ordinal);
    }

    private static string CommentDocument(
        string threadId)
    {
        return JsonSerializer.Serialize(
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
                                "paragraph",

                            content =
                                new object[]
                                {
                                    new
                                    {
                                        type =
                                            "text",

                                        text =
                                            "Anchor",

                                        marks =
                                            new object[]
                                            {
                                                new
                                                {
                                                    type =
                                                        "artyCommentAnchor",

                                                    attrs =
                                                        new
                                                        {
                                                            threadId
                                                        }
                                                }
                                            }
                                    }
                                }
                        }
                    }
            });
    }

    private static string MethodRegion(
        string source,
        string methodName)
    {
        var start =
            source.IndexOf(
                methodName,
                StringComparison.Ordinal);

        if (start < 0)
        {
            throw new InvalidOperationException(
                $"Method '{methodName}' was not found.");
        }

        var next =
            source.IndexOf(
                "public async Task<",
                start +
                    methodName.Length,
                StringComparison.Ordinal);

        return next < 0
            ? source[start..]
            : source[start..next];
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            var candidate =
                segments.Aggregate(
                    current.FullName,
                    Path.Combine);

            if (
                File.Exists(
                    candidate)
            )
            {
                return File.ReadAllText(
                    candidate);
            }

            current =
                current.Parent;
        }

        throw new FileNotFoundException(
            "Repository source file was not found.",
            Path.Combine(
                segments));
    }
}
