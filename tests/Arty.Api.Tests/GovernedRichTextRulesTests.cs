using Arty.Application.RichText;

namespace Arty.Api.Tests;

public sealed class GovernedRichTextRulesTests
{
    [Fact]
    public void Normalize_AcceptsCanonicalStructuredContent()
    {
        var result =
            GovernedRichTextRules
                .Normalize(
                    1,
                    """
                    {
                      "type":"doc",
                      "content":[
                        {
                          "type":"paragraph",
                          "content":[
                            {
                              "type":"text",
                              "text":"Artifact narrative"
                            }
                          ]
                        }
                      ]
                    }
                    """);

        Assert.NotNull(
            result);

        Assert.Equal(
            1,
            result!.SchemaVersion);

        Assert.Contains(
            "Artifact narrative",
            result.ContentJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Normalize_RejectsUnsafeLinkScheme()
    {
        Assert.Throws<
            ArgumentException>(
            () =>
                GovernedRichTextRules
                    .Normalize(
                        1,
                        """
                        {
                          "type":"doc",
                          "content":[
                            {
                              "type":"paragraph",
                              "content":[
                                {
                                  "type":"text",
                                  "text":"unsafe",
                                  "marks":[
                                    {
                                      "type":"link",
                                      "attrs":{
                                        "href":"javascript:alert(1)"
                                      }
                                    }
                                  ]
                                }
                              ]
                            }
                          ]
                        }
                        """));
    }

    [Fact]
    public void Normalize_RejectsUnsupportedNodeType()
    {
        Assert.Throws<
            ArgumentException>(
            () =>
                GovernedRichTextRules
                    .Normalize(
                        1,
                        """
                        {
                          "type":"doc",
                          "content":[
                            {
                              "type":"script"
                            }
                          ]
                        }
                        """));
    }

    [Fact]
    public void FromPlainText_ProvidesLegacyCompatibility()
    {
        var result =
            GovernedRichTextRules
                .FromPlainText(
                    "Legacy Artifact guidance");

        Assert.NotNull(
            result);

        Assert.Contains(
            "Legacy Artifact guidance",
            result!.ContentJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Normalize_RejectsUnsupportedSchemaVersion()
    {
        Assert.Throws<
            ArgumentOutOfRangeException>(
            () =>
                GovernedRichTextRules
                    .Normalize(
                        999,
                        """
                        {
                          "type":"doc",
                          "content":[]
                        }
                        """));
    }

    [Fact]
    public void Normalize_AcceptsControlledEnterpriseFormatting()
    {
        const string json =
            """
            {
              "type": "doc",
              "content": [
                {
                  "type": "heading",
                  "attrs": {
                    "level": 1,
                    "textAlign": "center",
                    "indentLevel": 1
                  },
                  "content": [
                    {
                      "type": "text",
                      "text": "Enterprise content",
                      "marks": [
                        {
                          "type": "textStyle",
                          "attrs": {
                            "fontFamily": "arial",
                            "fontSize": 14,
                            "textColor": "blue"
                          }
                        },
                        {
                          "type": "highlight",
                          "attrs": {
                            "highlightColor": "yellow"
                          }
                        },
                        {
                          "type": "strike"
                        }
                      ]
                    }
                  ]
                },
                {
                  "type": "orderedList",
                  "attrs": {
                    "listStyleType": "lower-alpha",
                    "start": 1
                  },
                  "content": []
                }
              ]
            }
            """;

        var normalized =
            GovernedRichTextRules.Normalize(
                GovernedRichTextRules.CurrentSchemaVersion,
                json);

        Assert.NotNull(
            normalized);
    }

    [Theory]
    [InlineData("comic-sans")]
    [InlineData("url(evil)")]
    public void Normalize_RejectsUnapprovedFontFamily(
        string fontFamily)
    {
        var json =
            $$"""
            {
              "type":"doc",
              "content":[
                {
                  "type":"paragraph",
                  "content":[
                    {
                      "type":"text",
                      "text":"unsafe",
                      "marks":[
                        {
                          "type":"textStyle",
                          "attrs":{
                            "fontFamily":"{{fontFamily}}"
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
                    GovernedRichTextRules.CurrentSchemaVersion,
                    json));
    }

    [Fact]
    public void Normalize_RejectsUnapprovedFontSize()
    {
        Assert.Throws<ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    GovernedRichTextRules.CurrentSchemaVersion,
                    """
                    {
                      "type":"doc",
                      "content":[
                        {
                          "type":"paragraph",
                          "content":[
                            {
                              "type":"text",
                              "text":"unsafe",
                              "marks":[
                                {
                                  "type":"textStyle",
                                  "attrs":{
                                    "fontSize":999
                                  }
                                }
                              ]
                            }
                          ]
                        }
                      ]
                    }
                    """));
    }

    [Fact]
    public void Normalize_RejectsUnapprovedTextColor()
    {
        Assert.Throws<ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    GovernedRichTextRules.CurrentSchemaVersion,
                    """
                    {
                      "type":"doc",
                      "content":[
                        {
                          "type":"paragraph",
                          "content":[
                            {
                              "type":"text",
                              "text":"unsafe",
                              "marks":[
                                {
                                  "type":"textStyle",
                                  "attrs":{
                                    "textColor":"expression"
                                  }
                                }
                              ]
                            }
                          ]
                        }
                      ]
                    }
                    """));
    }

    [Fact]
    public void Normalize_RejectsIndentBeyondMaximum()
    {
        Assert.Throws<ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    GovernedRichTextRules.CurrentSchemaVersion,
                    """
                    {
                      "type":"doc",
                      "content":[
                        {
                          "type":"paragraph",
                          "attrs":{
                            "indentLevel":99
                          }
                        }
                      ]
                    }
                    """));
    }

    [Fact]
    public void Normalize_RejectsUnsupportedHeadingLevel()
    {
        Assert.Throws<ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    GovernedRichTextRules.CurrentSchemaVersion,
                    """
                    {
                      "type":"doc",
                      "content":[
                        {
                          "type":"heading",
                          "attrs":{
                            "level":9
                          }
                        }
                      ]
                    }
                    """));
    }

    [Fact]
    public void Normalize_RejectsFutureSchemaWithoutMigration()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () =>
                GovernedRichTextRules.Normalize(
                    GovernedRichTextRules.CurrentSchemaVersion + 1,
                    """
                    {
                      "type":"doc",
                      "content":[]
                    }
                    """));
    }}
