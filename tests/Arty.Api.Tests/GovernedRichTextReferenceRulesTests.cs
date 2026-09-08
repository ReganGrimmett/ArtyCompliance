using Arty.Application.RichText;

namespace Arty.Api.Tests;

public sealed class
    GovernedRichTextReferenceRulesTests
{
    [Fact]
    public void Normalize_AcceptsStableInlineArtyReferenceIdentity()
    {
        var result =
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
                          "type":"artyReference",
                          "attrs":{
                            "targetObjectType":"Artifact",
                            "targetObjectId":"11111111-1111-1111-1111-111111111111",
                            "targetVersionId":"22222222-2222-2222-2222-222222222222",
                            "targetSectionId":null,
                            "displayLabel":"Quarterly Access Review"
                          }
                        }
                      ]
                    }
                  ]
                }
                """);

        Assert.NotNull(
            result);

        var references =
            GovernedRichTextRules.ExtractReferences(
                result!.SchemaVersion,
                result.ContentJson);

        var reference =
            Assert.Single(
                references);

        Assert.Equal(
            "Artifact",
            reference.TargetObjectType);

        Assert.Equal(
            Guid.Parse(
                "11111111-1111-1111-1111-111111111111"),
            reference.TargetObjectId);

        Assert.Equal(
            Guid.Parse(
                "22222222-2222-2222-2222-222222222222"),
            reference.TargetVersionId);
    }

    [Fact]
    public void Normalize_AcceptsInternalArtyLinkMark()
    {
        var result =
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
                          "text":"Access Control Policy",
                          "marks":[
                            {
                              "type":"artyInternalLink",
                              "attrs":{
                                "targetObjectType":"DocumentSection",
                                "targetObjectId":"11111111-1111-1111-1111-111111111111",
                                "targetVersionId":null,
                                "targetSectionId":"section-4.2",
                                "displayLabel":"Access Control Policy §4.2"
                              }
                            }
                          ]
                        }
                      ]
                    }
                  ]
                }
                """);

        Assert.NotNull(
            result);

        Assert.True(
            GovernedRichTextRules.ContainsReferences(
                result!.SchemaVersion,
                result.ContentJson));
    }

    [Theory]
    [InlineData("SecretObject")]
    [InlineData("User")]
    [InlineData("Organization")]
    public void Normalize_RejectsUnsupportedReferenceTargetType(
        string targetObjectType)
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
                      "type":"artyReference",
                      "attrs":{
                        "targetObjectType":"{{targetObjectType}}",
                        "targetObjectId":"11111111-1111-1111-1111-111111111111",
                        "targetVersionId":null,
                        "targetSectionId":null,
                        "displayLabel":"Unauthorized"
                      }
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
    public void Normalize_RejectsEmptyReferenceObjectId()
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
                              "type":"artyReference",
                              "attrs":{
                                "targetObjectType":"Artifact",
                                "targetObjectId":"00000000-0000-0000-0000-000000000000",
                                "targetVersionId":null,
                                "targetSectionId":null,
                                "displayLabel":"Invalid"
                              }
                            }
                          ]
                        }
                      ]
                    }
                    """));
    }

    [Fact]
    public void Normalize_RejectsArbitraryReferenceAttributes()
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
                              "type":"artyReference",
                              "attrs":{
                                "targetObjectType":"Artifact",
                                "targetObjectId":"11111111-1111-1111-1111-111111111111",
                                "targetVersionId":null,
                                "targetSectionId":null,
                                "displayLabel":"Invalid",
                                "browserUrl":"https://example.invalid"
                              }
                            }
                          ]
                        }
                      ]
                    }
                    """));
    }

    [Fact]
    public void
        ArtifactAndObjectiveConsumers_UseInstalledResolverBeforePersistence()
    {
        var artifactRules =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.RichText.cs");

        var objectiveRules =
            ReadRepositoryFile(
                "shared",
                "Arty.Application",
                "AssessmentExecution",
                "AssessmentObjectiveRichTextRules.cs");

        var artifactEndpoints =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactLibraryEndpoints.cs");

        var objectiveEndpoints =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionObjectiveOperationalEndpoints.cs");

        Assert.DoesNotContain(
            "artifact.rich_text.reference_resolution_required",
            artifactRules,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "Objective rich-text does not yet accept unresolved Arty references.",
            objectiveRules,
            StringComparison.Ordinal);

        Assert.Contains(
            "GovernedRichTextReferencePersistenceValidator",
            artifactEndpoints,
            StringComparison.Ordinal);

        Assert.Contains(
            "GovernedRichTextReferencePersistenceValidator",
            objectiveEndpoints,
            StringComparison.Ordinal);

        Assert.Contains(
            "referenceValidator",
            artifactEndpoints,
            StringComparison.Ordinal);

        Assert.Contains(
            "referenceValidator",
            objectiveEndpoints,
            StringComparison.Ordinal);

        Assert.Contains(
            "ContainsImageNodes",
            objectiveRules,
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
                        "tests")))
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
