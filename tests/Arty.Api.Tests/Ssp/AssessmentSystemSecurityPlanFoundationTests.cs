using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Ssp;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Ssp;

public sealed class
    AssessmentSystemSecurityPlanFoundationTests
{
    [Fact]
    public void ValidTemplate_Parses()
    {
        var template =
            AssessmentSystemSecurityPlanTemplateRules
                .ParseTemplate(
                    ValidTemplate());

        Assert.Equal(
            "1",
            template.SchemaVersion);

        Assert.Equal(
            3,
            template.Sections.Count);

        Assert.Equal(
            AssessmentSspSectionModes.Generated,
            template.Sections[0].Mode);

        Assert.Equal(
            AssessmentSspSectionModes.Editable,
            template.Sections[1].Mode);

        Assert.Equal(
            AssessmentSspSectionModes.GeneratedEditable,
            template.Sections[2].Mode);
    }

    [Fact]
    public void MissingSspTemplate_IsRejected()
    {
        var exception =
            Assert.Throws<
                AssessmentSspValidationException>(
                () =>
                    AssessmentSystemSecurityPlanTemplateRules
                        .ParseTemplate(
                            """{"type":"object"}"""));

        Assert.Equal(
            "ssp.template.missing",
            exception.Code);
    }

    [Fact]
    public void DuplicateSectionKeys_AreRejected()
    {
        var exception =
            Assert.Throws<
                AssessmentSspValidationException>(
                () =>
                    AssessmentSystemSecurityPlanTemplateRules
                        .ParseTemplate(
                            """
                            {
                              "sspTemplate": {
                                "schemaVersion": "1",
                                "sections": [
                                  {
                                    "key": "scope",
                                    "title": "Scope",
                                    "level": 1,
                                    "mode": "Editable"
                                  },
                                  {
                                    "key": "scope",
                                    "title": "Scope Again",
                                    "level": 1,
                                    "mode": "Editable"
                                  }
                                ]
                              }
                            }
                            """));

        Assert.Equal(
            "ssp.template.section_key_duplicate",
            exception.Code);
    }

    [Fact]
    public void GeneratedSection_RequiresPrefill()
    {
        var exception =
            Assert.Throws<
                AssessmentSspValidationException>(
                () =>
                    AssessmentSystemSecurityPlanTemplateRules
                        .ParseTemplate(
                            """
                            {
                              "sspTemplate": {
                                "schemaVersion": "1",
                                "sections": [
                                  {
                                    "key": "summary",
                                    "title": "Summary",
                                    "level": 1,
                                    "mode": "Generated"
                                  }
                                ]
                              }
                            }
                            """));

        Assert.Equal(
            "ssp.template.prefill_required",
            exception.Code);
    }

    [Fact]
    public void EditableSection_CannotDeclarePrefill()
    {
        var exception =
            Assert.Throws<
                AssessmentSspValidationException>(
                () =>
                    AssessmentSystemSecurityPlanTemplateRules
                        .ParseTemplate(
                            """
                            {
                              "sspTemplate": {
                                "schemaVersion": "1",
                                "sections": [
                                  {
                                    "key": "scope",
                                    "title": "Scope",
                                    "level": 1,
                                    "mode": "Editable",
                                    "prefill": "AssessmentSummary"
                                  }
                                ]
                              }
                            }
                            """));

        Assert.Equal(
            "ssp.template.editable_prefill_invalid",
            exception.Code);
    }

    [Fact]
    public void Generation_ProducesDeterministicHashForSameInputs()
    {
        var template =
            AssessmentSystemSecurityPlanTemplateRules
                .ParseTemplate(
                    ValidTemplate());

        var definitionVersionId =
            Guid.NewGuid();

        var generatedAt =
            new DateTime(
                2026,
                8,
                22,
                12,
                0,
                0,
                DateTimeKind.Utc);

        var source =
            Source();

        var first =
            AssessmentSystemSecurityPlanTemplateRules
                .Generate(
                    template,
                    definitionVersionId,
                    1,
                    1,
                    generatedAt,
                    source);

        var second =
            AssessmentSystemSecurityPlanTemplateRules
                .Generate(
                    template,
                    definitionVersionId,
                    1,
                    1,
                    generatedAt,
                    source);

        Assert.Equal(
            first.ContentJson,
            second.ContentJson);

        Assert.Equal(
            first.ContentSha256Hash,
            second.ContentSha256Hash);

        Assert.Equal(
            64,
            first.ContentSha256Hash.Length);

        Assert.Equal(
            first.ContentLengthBytes,
            System.Text.Encoding.UTF8
                .GetByteCount(
                    first.ContentJson));
    }

    [Fact]
    public void Generation_PrefillsAssessmentData()
    {
        var template =
            AssessmentSystemSecurityPlanTemplateRules
                .ParseTemplate(
                    ValidTemplate());

        var result =
            AssessmentSystemSecurityPlanTemplateRules
                .Generate(
                    template,
                    Guid.NewGuid(),
                    1,
                    1,
                    DateTime.UtcNow,
                    Source());

        var generated =
            Assert.Single(
                result.Sections,
                x =>
                    x.Key ==
                        "assessment-summary");

        Assert.Contains(
            "Assessment: Test Assessment",
            generated.GeneratedText,
            StringComparison.Ordinal);

        Assert.Contains(
            "Framework: Test Framework",
            generated.GeneratedText,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Regeneration_PreservesEditableBodiesBySectionKey()
    {
        var template =
            AssessmentSystemSecurityPlanTemplateRules
                .ParseTemplate(
                    ValidTemplate());

        var first =
            AssessmentSystemSecurityPlanTemplateRules
                .Generate(
                    template,
                    Guid.NewGuid(),
                    1,
                    1,
                    DateTime.UtcNow,
                    Source());

        using var parsed =
            System.Text.Json.JsonDocument.Parse(
                first.ContentJson);

        var mutable =
            System.Text.Json.Nodes.JsonNode.Parse(
                first.ContentJson)!;

        var sections =
            mutable["sections"]!
                .AsArray();

        foreach (var section in sections)
        {
            var key =
                section!["key"]!
                    .GetValue<string>();

            if (key == "system-scope")
            {
                section["body"] =
                    "User-authored system scope.";
            }

            if (key == "implementation")
            {
                section["body"] =
                    "User-authored implementation narrative.";
            }
        }

        var previous =
            mutable.ToJsonString(
                new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNamingPolicy =
                        System.Text.Json.JsonNamingPolicy
                            .CamelCase
                });

        var regenerated =
            AssessmentSystemSecurityPlanTemplateRules
                .Generate(
                    template,
                    Guid.NewGuid(),
                    2,
                    2,
                    DateTime.UtcNow,
                    Source(),
                    previous);

        Assert.Equal(
            "User-authored system scope.",
            Assert.Single(
                regenerated.Sections,
                x => x.Key == "system-scope")
                .Body);

        Assert.Equal(
            "User-authored implementation narrative.",
            Assert.Single(
                regenerated.Sections,
                x => x.Key == "implementation")
                .Body);
    }

    [Fact]
    public void GeneratedOnlySection_DoesNotAcquireEditableBody()
    {
        var template =
            AssessmentSystemSecurityPlanTemplateRules
                .ParseTemplate(
                    ValidTemplate());

        var previous =
            """
            {
              "schema": "arty.ssp.v1",
              "sections": [
                {
                  "key": "assessment-summary",
                  "body": "This must not survive."
                }
              ]
            }
            """;

        var result =
            AssessmentSystemSecurityPlanTemplateRules
                .Generate(
                    template,
                    Guid.NewGuid(),
                    1,
                    2,
                    DateTime.UtcNow,
                    Source(),
                    previous);

        Assert.Equal(
            string.Empty,
            Assert.Single(
                result.Sections,
                x =>
                    x.Key ==
                        "assessment-summary")
                .Body);
    }

    [Fact]
    public void PersistenceModel_EnforcesOneSspPerAssessmentAndDocument()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        using var db =
            new TenantDbContext(options);

        var entity =
            db.Model.FindEntityType(
                typeof(
                    AssessmentSystemSecurityPlan));

        Assert.NotNull(entity);

        var indexes =
            entity!.GetIndexes()
                .ToArray();

        Assert.Contains(
            indexes,
            index =>
                index.IsUnique &&
                index.Properties.Count == 1 &&
                index.Properties[0].Name ==
                    nameof(
                        AssessmentSystemSecurityPlan
                            .AssessmentId));

        Assert.Contains(
            indexes,
            index =>
                index.IsUnique &&
                index.Properties.Count == 1 &&
                index.Properties[0].Name ==
                    nameof(
                        AssessmentSystemSecurityPlan
                            .ManagedDocumentId));

        var concurrencyProperty =
            entity.FindProperty(
                nameof(
                    AssessmentSystemSecurityPlan
                        .ConcurrencyToken));

        Assert.NotNull(
            concurrencyProperty);

        Assert.True(
            concurrencyProperty!
                .IsConcurrencyToken);

        var foreignKeys =
            entity.GetForeignKeys()
                .ToArray();

        Assert.Equal(
            4,
            foreignKeys.Length);

        Assert.All(
            foreignKeys,
            foreignKey =>
                Assert.Equal(
                    DeleteBehavior.Restrict,
                    foreignKey.DeleteBehavior));
    }

    private static string ValidTemplate() =>
        """
        {
          "sspTemplate": {
            "schemaVersion": "1",
            "sections": [
              {
                "key": "assessment-summary",
                "title": "Assessment Summary",
                "level": 1,
                "mode": "Generated",
                "prefill": "AssessmentSummary"
              },
              {
                "key": "system-scope",
                "title": "System Scope",
                "level": 1,
                "mode": "Editable",
                "defaultBody": "Describe the authorization boundary and system scope."
              },
              {
                "key": "implementation",
                "title": "Implementation Statements",
                "level": 1,
                "mode": "GeneratedEditable",
                "prefill": "ImplementationStatements"
              }
            ]
          }
        }
        """;

    private static AssessmentSspGenerationSource
        Source() =>
        new(
            AssessmentId:
                Guid.NewGuid(),

            AssessmentName:
                "Test Assessment",

            AssessmentDescription:
                "Assessment description",

            FrameworkId:
                Guid.NewGuid(),

            FrameworkVersionId:
                Guid.NewGuid(),

            Framework:
                "Test Framework",

            Level:
                "Level 2",

            Revision:
                "Revision 1",

            AssessmentType:
                "Readiness",

            Status:
                "InProgress",

            Outcome:
                null,

            AssessmentVersionNumber:
                7,

            Nodes:
                new[]
                {
                    new AssessmentSspGenerationNode(
                        Code:
                            "AC-1",

                        Title:
                            "Access Control",

                        SortOrder:
                            1,

                        Determination:
                            null,

                        WorkflowState:
                            "InProgress",

                        EvaluationState:
                            "NeedsEvidence",

                        ResponsibilityType:
                            "Organization",

                        InheritedFromOrganizationId:
                            null,

                        SharedResponsibilityNotes:
                            null,

                        ImplementationStatement:
                            "The organization implements access controls.",

                        AssessmentNotes:
                            null,

                        DeterminationRationale:
                            null)
                });
}