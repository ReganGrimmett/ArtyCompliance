using Arty.Application.AssessmentExecution;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveRichTextRulesTests
{
    [Fact]
    public void ValidStructuredDocument_IsCanonicalized()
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
                      "text": "Objective note"
                    }
                  ]
                }
              ]
            }
            """;

        var result =
            AssessmentObjectiveRichTextRules
                .Normalize(
                    1,
                    json);

        Assert.NotNull(
            result);

        Assert.Equal(
            1,
            result!.SchemaVersion);

        Assert.Contains(
            "\"type\":\"doc\"",
            result.ContentJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public void PlainTextMigration_EscapesContentIntoStructuredDocument()
    {
        var result =
            AssessmentObjectiveRichTextRules
                .FromPlainText(
                    "<script>alert('x')</script>");

        Assert.NotNull(
            result);

        Assert.Contains(
            "\"type\":\"text\"",
            result!.ContentJson,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "\"script\":",
            result.ContentJson,
            StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(
        """{"type":"doc","content":[],"html":"<script>x</script>"}""")]
    [InlineData(
        """{"type":"doc","content":[],"onload":"run()"}""")]
    [InlineData(
        """{"type":"doc","content":[{"type":"link","href":"javascript:alert(1)"}]}""")]
    [InlineData(
        """{"type":"doc","content":[{"type":"link","href":"data:text/html,x"}]}""")]
    [InlineData(
        """{"type":"doc","content":[{"type":"link","href":"//evil.example"}]}""")]
    public void UnsafeStructuredContent_IsRejected(
        string json)
    {
        Assert.Throws<
            ArgumentException>(
                () =>
                    AssessmentObjectiveRichTextRules
                        .Normalize(
                            1,
                            json));
    }

    [Fact]
    public void SafeHttpsLink_IsAccepted()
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
                      "text": "Reference",
                      "marks": [
                        {
                          "type": "link",
                          "attrs": {
                            "href": "https://example.com/reference"
                          }
                        }
                      ]
                    }
                  ]
                }
              ]
            }
            """;

        Assert.NotNull(
            AssessmentObjectiveRichTextRules
                .Normalize(
                    1,
                    json));
    }

    [Fact]
    public void InvalidRoot_IsRejected()
    {
        Assert.Throws<
            ArgumentException>(
                () =>
                    AssessmentObjectiveRichTextRules
                        .Normalize(
                            1,
                            "[]"));
    }

    [Theory]
    [InlineData("script")]
    [InlineData("iframe")]
    [InlineData("object")]
    [InlineData("embed")]
    [InlineData("unknownNode")]
    public void UnsafeNodeType_IsRejected(
        string type)
    {
        var json =
            $$"""
            {
              "type": "doc",
              "content": [
                {
                  "type": "{{type}}",
                  "content": []
                }
              ]
            }
            """;

        Assert.Throws<
            ArgumentException>(
                () =>
                    AssessmentObjectiveRichTextRules
                        .Normalize(
                            1,
                            json));
    }

    [Fact]
    public void GovernedEditorStructures_AreAccepted()
    {
        const string json =
            """
            {
              "type": "doc",
              "content": [
                {
                  "type": "heading",
                  "attrs": {
                    "level": 2
                  },
                  "content": [
                    {
                      "type": "text",
                      "text": "Assessment Notes"
                    }
                  ]
                },
                {
                  "type": "bulletList",
                  "content": [
                    {
                      "type": "listItem",
                      "content": [
                        {
                          "type": "paragraph",
                          "content": [
                            {
                              "type": "text",
                              "text": "Item"
                            }
                          ]
                        }
                      ]
                    }
                  ]
                },
                {
                  "type": "table",
                  "content": [
                    {
                      "type": "tableRow",
                      "content": [
                        {
                          "type": "tableHeader",
                          "content": [
                            {
                              "type": "paragraph",
                              "content": [
                                {
                                  "type": "text",
                                  "text": "Status"
                                }
                              ]
                            }
                          ]
                        },
                        {
                          "type": "tableCell",
                          "content": [
                            {
                              "type": "paragraph",
                              "content": [
                                {
                                  "type": "text",
                                  "text": "Met",
                                  "marks": [
                                    {
                                      "type": "bold"
                                    }
                                  ]
                                }
                              ]
                            }
                          ]
                        }
                      ]
                    }
                  ]
                }
              ]
            }
            """;

        Assert.NotNull(
            AssessmentObjectiveRichTextRules
                .Normalize(
                    1,
                    json));
    }}