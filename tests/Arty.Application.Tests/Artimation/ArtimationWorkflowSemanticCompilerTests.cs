using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Xunit;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationWorkflowSemanticCompilerTests
{
    [Fact]
    public void Supported_web_action_compiles_for_publication()
    {
        var result =
            CompileWeb(
                """
                {
                  "id": "root",
                  "type": "action",
                  "actionType": "browser.wait",
                  "actionVersion": 1,
                  "selector": "body"
                }
                """);

        Assert.Contains(
            "\"actionVersion\":1",
            result.Plan.Nodes.Single().ConfigurationJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Supported_windows_action_compiles_for_publication()
    {
        var result =
            ArtimationWorkflowCompiler
                .CompileForPublication(
                    ArtimationWorkflowSchemaVersions.Graph,
                    Graph(
                        """
                        {
                          "id": "root",
                          "type": "action",
                          "actionType": "windows.system-info",
                          "actionVersion": 1
                        }
                        """),
                    ArtimationRunnerTypes.Windows,
                    "windows.local");

        Assert.Equal(
            ArtimationWorkflowCompatibilityModes.TypedGraph,
            result.Plan.CompatibilityMode);
    }

    [Fact]
    public void Action_version_is_required_for_new_publication()
    {
        var exception =
            Assert.Throws<
                ArtimationValidationException>(
                    () =>
                        CompileWeb(
                            """
                            {
                              "id": "root",
                              "type": "action",
                              "actionType": "browser.wait",
                              "selector": "body"
                            }
                            """));

        Assert.Equal(
            "artimation.workflow.action.version.required",
            exception.Code);
    }

    [Fact]
    public void Unsupported_action_is_rejected()
    {
        var exception =
            Assert.Throws<
                ArtimationValidationException>(
                    () =>
                        CompileWeb(
                            """
                            {
                              "id": "root",
                              "type": "action",
                              "actionType": "browser.not-real",
                              "actionVersion": 1
                            }
                            """));

        Assert.Equal(
            "artimation.workflow.action.unsupported",
            exception.Code);
    }

    [Fact]
    public void Unsupported_action_version_is_rejected()
    {
        var exception =
            Assert.Throws<
                ArtimationValidationException>(
                    () =>
                        CompileWeb(
                            """
                            {
                              "id": "root",
                              "type": "action",
                              "actionType": "browser.wait",
                              "actionVersion": 99,
                              "selector": "body"
                            }
                            """));

        Assert.Equal(
            "artimation.workflow.action.unsupported",
            exception.Code);
    }

    [Fact]
    public void Runner_mismatch_is_rejected()
    {
        var exception =
            Assert.Throws<
                ArtimationValidationException>(
                    () =>
                        ArtimationWorkflowCompiler
                            .CompileForPublication(
                                ArtimationWorkflowSchemaVersions.Graph,
                                Graph(
                                    """
                                    {
                                      "id": "root",
                                      "type": "action",
                                      "actionType": "browser.wait",
                                      "actionVersion": 1,
                                      "selector": "body"
                                    }
                                    """),
                                ArtimationRunnerTypes.Windows,
                                "windows.local"));

        Assert.Equal(
            "artimation.workflow.action.runner.unsupported",
            exception.Code);
    }

    [Fact]
    public void Missing_required_input_is_rejected()
    {
        var exception =
            Assert.Throws<
                ArtimationValidationException>(
                    () =>
                        CompileWeb(
                            """
                            {
                              "id": "root",
                              "type": "action",
                              "actionType": "browser.wait",
                              "actionVersion": 1
                            }
                            """));

        Assert.Equal(
            "artimation.workflow.action.input.required",
            exception.Code);
    }

    [Fact]
    public void Invalid_input_type_is_rejected()
    {
        var exception =
            Assert.Throws<
                ArtimationValidationException>(
                    () =>
                        CompileWeb(
                            """
                            {
                              "id": "root",
                              "type": "action",
                              "actionType": "browser.wait",
                              "actionVersion": 1,
                              "selector": 42
                            }
                            """));

        Assert.Equal(
            "artimation.workflow.action.input.type",
            exception.Code);
    }

    [Fact]
    public void Action_timeout_is_bounded()
    {
        var exception =
            Assert.Throws<
                ArtimationValidationException>(
                    () =>
                        CompileWeb(
                            """
                            {
                              "id": "root",
                              "type": "action",
                              "actionType": "browser.wait",
                              "actionVersion": 1,
                              "selector": "body",
                              "timeoutSeconds": 601
                            }
                            """));

        Assert.Equal(
            "artimation.workflow.action.timeout.invalid",
            exception.Code);
    }

    [Fact]
    public void Duplicate_action_output_keys_are_rejected()
    {
        var exception =
            Assert.Throws<
                ArtimationValidationException>(
                    () =>
                        ArtimationWorkflowCompiler
                            .CompileForPublication(
                                ArtimationWorkflowSchemaVersions.Graph,
                                Graph(
                                    """
                                    {
                                      "id": "root",
                                      "type": "action",
                                      "actionType": "browser.extract-text",
                                      "actionVersion": 1,
                                      "selector": "#first",
                                      "outputKey": "result",
                                      "next": ["second"]
                                    }
                                    """,
                                    """
                                    {
                                      "id": "second",
                                      "type": "action",
                                      "actionType": "browser.extract-text",
                                      "actionVersion": 1,
                                      "selector": "#second",
                                      "outputKey": "result"
                                    }
                                    """),
                                ArtimationRunnerTypes.Web,
                                "browser.service"));

        Assert.Equal(
            "artimation.workflow.action.output_key.duplicate",
            exception.Code);
    }

    [Fact]
    public void Catalogued_but_unavailable_action_is_rejected()
    {
        var exception =
            Assert.Throws<
                ArtimationValidationException>(
                    () =>
                        ArtimationWorkflowCompiler
                            .CompileForPublication(
                                ArtimationWorkflowSchemaVersions.Graph,
                                Graph(
                                    """
                                    {
                                      "id": "root",
                                      "type": "action",
                                      "actionType": "script.powershell",
                                      "actionVersion": 1
                                    }
                                    """),
                                ArtimationRunnerTypes.Windows,
                                "powershell.local"));

        Assert.Equal(
            "artimation.workflow.action.unavailable",
            exception.Code);
    }

    [Fact]
    public void Legacy_recipe_compatibility_does_not_require_action_catalog()
    {
        var result =
            ArtimationWorkflowCompiler
                .CompileForPublication(
                    ArtimationWorkflowSchemaVersions.LegacySequential,
                    """
                    {
                      "operation": "legacy-collector",
                      "providerDefinedShape": true
                    }
                    """,
                    ArtimationRunnerTypes.Windows,
                    "legacy.service");

        Assert.Equal(
            ArtimationWorkflowCompatibilityModes.LegacyOpaqueRecipe,
            result.Plan.CompatibilityMode);
    }

    private static ArtimationCompiledRecipe CompileWeb(
        string node)
    {
        return ArtimationWorkflowCompiler
            .CompileForPublication(
                ArtimationWorkflowSchemaVersions.Graph,
                Graph(node),
                ArtimationRunnerTypes.Web,
                "browser.service");
    }

    private static string Graph(
        params string[] nodes)
    {
        return
            """
            {
              "graphVersion": 2,
              "entryNodeId": "root",
              "nodes": [
            """ +
            string.Join(
                ",",
                nodes) +
            """
              ]
            }
            """;
    }
}