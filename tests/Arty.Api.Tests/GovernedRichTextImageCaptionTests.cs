using Arty.Application.RichText;

namespace Arty.Api.Tests;

public sealed class
    GovernedRichTextImageCaptionTests
{
    [Fact]
    public void
        Normalize_AcceptsGovernedImageCaption()
    {
        var assetId =
            Guid.NewGuid();

        var result =
            GovernedRichTextRules.Normalize(
                GovernedRichTextRules
                    .CurrentSchemaVersion,
                $$"""
                {
                  "type":"doc",
                  "content":[
                    {
                      "type":"governedImage",
                      "attrs":{
                        "assetId":"{{assetId}}",
                        "alt":"Architecture diagram",
                        "caption":"Figure 1 - Network architecture",
                        "widthPct":80,
                        "alignment":"center"
                      }
                    }
                  ]
                }
                """);

        Assert.NotNull(
            result);

        Assert.Contains(
            "Figure 1 - Network architecture",
            result!.ContentJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Normalize_RejectsOversizedGovernedImageCaption()
    {
        var assetId =
            Guid.NewGuid();

        var caption =
            new string(
                'x',
                GovernedRichTextRules
                    .MaximumImageCaptionLength +
                1);

        var json =
            $$"""
            {
              "type":"doc",
              "content":[
                {
                  "type":"governedImage",
                  "attrs":{
                    "assetId":"{{assetId}}",
                    "alt":"",
                    "caption":"{{caption}}",
                    "widthPct":100,
                    "alignment":"center"
                  }
                }
              ]
            }
            """;

        Assert.Throws<
            ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    GovernedRichTextRules
                        .CurrentSchemaVersion,
                    json));
    }

    [Fact]
    public void
        Normalize_RejectsControlCharactersInGovernedImageCaption()
    {
        var assetId =
            Guid.NewGuid();

        var json =
            $$"""
            {
              "type":"doc",
              "content":[
                {
                  "type":"governedImage",
                  "attrs":{
                    "assetId":"{{assetId}}",
                    "alt":"",
                    "caption":"Unsafe\u0001caption",
                    "widthPct":100,
                    "alignment":"center"
                  }
                }
              ]
            }
            """;

        Assert.Throws<
            ArgumentException>(
            () =>
                GovernedRichTextRules.Normalize(
                    GovernedRichTextRules
                        .CurrentSchemaVersion,
                    json));
    }
}
