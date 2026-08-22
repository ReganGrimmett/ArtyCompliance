using System.Text.Json.Nodes;
using Arty.Api.Data.Tenant.Ssp;

namespace Arty.Api.Tests.Ssp;

public sealed class
    AssessmentSystemSecurityPlanEditableContentRulesTests
{
    [Fact]
    public void Editable_body_changes_are_merged()
    {
        var state =
            CreateGeneratedState();

        var proposed =
            JsonNode.Parse(
                state.ContentJson)!
                .AsObject();

        var sections =
            proposed["sections"]!
                .AsArray();

        var editable =
            sections
                .Select(x => x!.AsObject())
                .Single(
                    x =>
                        x["key"]!
                            .GetValue<string>() ==
                        "system-scope");

        editable["body"] =
            "Updated authorization boundary.";

        var merged =
            AssessmentSystemSecurityPlanEditableContentRules
                .MergeEditableBodies(
                    state.ContentJson,
                    proposed.ToJsonString(),
                    Template());

        var mergedRoot =
            JsonNode.Parse(merged)!
                .AsObject();

        var mergedSection =
            mergedRoot["sections"]!
                .AsArray()
                .Select(x => x!.AsObject())
                .Single(
                    x =>
                        x["key"]!
                            .GetValue<string>() ==
                        "system-scope");

        Assert.Equal(
            "Updated authorization boundary.",
            mergedSection["body"]!
                .GetValue<string>());
    }

    [Fact]
    public void Generated_metadata_cannot_be_modified()
    {
        var state =
            CreateGeneratedState();

        var proposed =
            JsonNode.Parse(
                state.ContentJson)!
                .AsObject();

        var section =
            proposed["sections"]!
                .AsArray()[0]!
                .AsObject();

        section["generatedText"] =
            "tampered generated content";

        var exception =
            Assert.Throws<
                AssessmentSspValidationException>(
                () =>
                    AssessmentSystemSecurityPlanEditableContentRules
                        .MergeEditableBodies(
                            state.ContentJson,
                            proposed.ToJsonString(),
                            Template()));

        Assert.Equal(
            "ssp.edit.generated_field_modified",
            exception.Code);
    }

    [Fact]
    public void Generated_only_body_cannot_be_modified()
    {
        var state =
            CreateGeneratedState();

        var proposed =
            JsonNode.Parse(
                state.ContentJson)!
                .AsObject();

        var section =
            proposed["sections"]!
                .AsArray()
                .Select(x => x!.AsObject())
                .Single(
                    x =>
                        x["key"]!
                            .GetValue<string>() ==
                        "assessment-summary");

        section["body"] =
            "unauthorized text";

        var exception =
            Assert.Throws<
                AssessmentSspValidationException>(
                () =>
                    AssessmentSystemSecurityPlanEditableContentRules
                        .MergeEditableBodies(
                            state.ContentJson,
                            proposed.ToJsonString(),
                            Template()));

        Assert.Equal(
            "ssp.edit.generated_body_modified",
            exception.Code);
    }

    [Fact]
    public void Missing_template_section_is_rejected()
    {
        var state =
            CreateGeneratedState();

        var proposed =
            JsonNode.Parse(
                state.ContentJson)!
                .AsObject();

        proposed["sections"]!
            .AsArray()
            .RemoveAt(0);

        var exception =
            Assert.Throws<
                AssessmentSspValidationException>(
                () =>
                    AssessmentSystemSecurityPlanEditableContentRules
                        .MergeEditableBodies(
                            state.ContentJson,
                            proposed.ToJsonString(),
                            Template()));

        Assert.Equal(
            "ssp.edit.section_set_invalid",
            exception.Code);
    }

    [Fact]
    public void Schema_tampering_is_rejected()
    {
        var state =
            CreateGeneratedState();

        var proposed =
            JsonNode.Parse(
                state.ContentJson)!
                .AsObject();

        proposed["schema"] =
            "other-schema";

        var exception =
            Assert.Throws<
                AssessmentSspValidationException>(
                () =>
                    AssessmentSystemSecurityPlanEditableContentRules
                        .MergeEditableBodies(
                            state.ContentJson,
                            proposed.ToJsonString(),
                            Template()));

        Assert.Equal(
            "ssp.edit.schema_invalid",
            exception.Code);
    }

    private static
        AssessmentSspGeneratedContent
        CreateGeneratedState()
    {
        return AssessmentSystemSecurityPlanTemplateRules
            .Generate(
                Template(),
                Guid.NewGuid(),
                1,
                1,
                new DateTime(
                    2026,
                    8,
                    22,
                    12,
                    0,
                    0,
                    DateTimeKind.Utc),
                new AssessmentSspGenerationSource(
                    Guid.NewGuid(),
                    "Assessment",
                    null,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Framework",
                    "2",
                    "1",
                    "Readiness",
                    "InProgress",
                    null,
                    1,
                    Array.Empty<
                        AssessmentSspGenerationNode>()));
    }

    private static
        AssessmentSspTemplateDefinition
        Template() =>
        new(
            "1",
            new[]
            {
                new AssessmentSspTemplateSection(
                    "assessment-summary",
                    "Assessment Summary",
                    1,
                    AssessmentSspSectionModes
                        .Generated,
                    AssessmentSspPrefillModes
                        .AssessmentSummary,
                    null),

                new AssessmentSspTemplateSection(
                    "system-scope",
                    "System Scope",
                    1,
                    AssessmentSspSectionModes
                        .Editable,
                    null,
                    "Describe scope."),

                new AssessmentSspTemplateSection(
                    "implementation",
                    "Implementation Statements",
                    1,
                    AssessmentSspSectionModes
                        .GeneratedEditable,
                    AssessmentSspPrefillModes
                        .ImplementationStatements,
                    null)
            });
}