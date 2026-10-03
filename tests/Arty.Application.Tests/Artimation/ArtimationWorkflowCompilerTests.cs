using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Xunit;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationWorkflowCompilerTests
{
    [Fact]
    public void Legacy_recipe_compiles_without_changing_opaque_meaning()
    {
        var result =
            ArtimationWorkflowCompiler.Compile(
                ArtimationWorkflowSchemaVersions.LegacySequential,
                """
                {
                  "operation": "users-export",
                  "format": "csv"
                }
                """,
                "Windows",
                "entra");

        Assert.Equal(
            ArtimationWorkflowCompatibilityModes.LegacyOpaqueRecipe,
            result.Plan.CompatibilityMode);

        Assert.Equal(
            ArtimationWorkflowNodeTypes.Legacy,
            Assert.Single(result.Plan.Nodes).Type);

        Assert.Equal(
            "legacy-root",
            result.Plan.EntryNodeId);

        Assert.Equal(
            64,
            result.Plan.Fingerprint.Length);
    }

    [Fact]
    public void Legacy_recipe_fingerprint_is_canonical()
    {
        var left =
            ArtimationWorkflowCompiler.Compile(
                1,
                """{"b":2,"a":1}""",
                "Windows",
                "entra");

        var right =
            ArtimationWorkflowCompiler.Compile(
                1,
                """
                {
                  "a": 1,
                  "b": 2
                }
                """,
                "Windows",
                "entra");

        Assert.Equal(
            left.Plan.Fingerprint,
            right.Plan.Fingerprint);
    }

    [Fact]
    public void Legacy_compilation_preserves_preexisting_opaque_property_shapes()
    {
        var result =
            ArtimationWorkflowCompiler.Compile(
                ArtimationWorkflowSchemaVersions.LegacySequential,
                """
                {
                  "operation": "legacy-collector",
                  "tokenBehavior": "provider-defined"
                }
                """,
                "Windows",
                "legacy.service");

        Assert.Equal(
            ArtimationWorkflowCompatibilityModes.LegacyOpaqueRecipe,
            result.Plan.CompatibilityMode);

        Assert.Contains(
            "tokenBehavior",
            result.NormalizedRecipeJson,
            StringComparison.Ordinal);
    }
    [Fact]
    public void Typed_graph_compiles_all_canonical_node_types()
    {
        var result =
            CompileGraph(
                """
                {
                  "graphVersion": 2,
                  "entryNodeId": "root",
                  "variables": [
                    {
                      "name": "tenantId",
                      "type": "string",
                      "required": true
                    }
                  ],
                  "outputs": [
                    {
                      "name": "evidence",
                      "type": "file",
                      "source": "actionA.output"
                    }
                  ],
                  "nodes": [
                    {
                      "id": "root",
                      "type": "sequence",
                      "children": [
                        "actionA",
                        "conditionA",
                        "switchA",
                        "validationA",
                        "retryA",
                        "attemptA",
                        "fallbackA",
                        "foreachA",
                        "repeatA",
                        "parallelA"
                      ]
                    },
                    {
                      "id": "actionA",
                      "type": "action",
                      "actionType": "collect.file"
                    },
                    {
                      "id": "actionB",
                      "type": "action",
                      "actionType": "collect.screenshot"
                    },
                    {
                      "id": "conditionA",
                      "type": "condition",
                      "expression": "variables.tenantId != null",
                      "trueNode": "actionA",
                      "falseNode": "actionB"
                    },
                    {
                      "id": "switchA",
                      "type": "switch",
                      "expression": "variables.tenantId",
                      "cases": {
                        "commercial": "actionA"
                      },
                      "defaultNode": "actionB"
                    },
                    {
                      "id": "validationA",
                      "type": "validation",
                      "validator": "file.exists"
                    },
                    {
                      "id": "retryA",
                      "type": "retry",
                      "targetNode": "actionA",
                      "maxAttempts": 3,
                      "baseDelaySeconds": 15
                    },
                    {
                      "id": "attemptA",
                      "type": "attempt-group",
                      "attempts": [
                        "actionA",
                        "actionB"
                      ]
                    },
                    {
                      "id": "fallbackA",
                      "type": "fallback",
                      "primaryNode": "actionA",
                      "fallbackNodes": [
                        "actionB"
                      ]
                    },
                    {
                      "id": "foreachA",
                      "type": "for-each",
                      "source": "variables.items",
                      "itemVariable": "item",
                      "bodyNode": "actionA",
                      "maxItems": 100
                    },
                    {
                      "id": "repeatA",
                      "type": "repeat-until",
                      "condition": "outputs.complete == true",
                      "bodyNode": "actionA",
                      "maxIterations": 5
                    },
                    {
                      "id": "parallelA",
                      "type": "parallel",
                      "branches": [
                        "actionA",
                        "actionB"
                      ],
                      "maxDegreeOfParallelism": 2,
                      "joinNode": "joinA"
                    },
                    {
                      "id": "joinA",
                      "type": "join",
                      "sourceNodes": [
                        "actionA",
                        "actionB"
                      ],
                      "mode": "All"
                    }
                  ]
                }
                """);

        Assert.Equal(
            ArtimationWorkflowCompatibilityModes.TypedGraph,
            result.Plan.CompatibilityMode);

        Assert.Equal(
            2,
            result.Plan.GraphSchemaVersion);

        Assert.Equal(
            13,
            result.Plan.Nodes.Count);

        Assert.Single(
            result.Plan.Variables);

        Assert.Single(
            result.Plan.Outputs);

        Assert.Equal(
            64,
            result.Plan.Fingerprint.Length);
    }

    [Fact]
    public void Typed_graph_fingerprint_is_stable_across_node_order()
    {
        var first =
            CompileGraph(
                """
                {
                  "graphVersion": 2,
                  "entryNodeId": "root",
                  "nodes": [
                    {
                      "id": "root",
                      "type": "sequence",
                      "children": ["a", "b"]
                    },
                    {
                      "id": "a",
                      "type": "action",
                      "actionType": "collect.first"
                    },
                    {
                      "id": "b",
                      "type": "action",
                      "actionType": "collect.second"
                    }
                  ]
                }
                """);

        var second =
            CompileGraph(
                """
                {
                  "nodes": [
                    {
                      "actionType": "collect.second",
                      "type": "action",
                      "id": "b"
                    },
                    {
                      "children": ["a", "b"],
                      "type": "sequence",
                      "id": "root"
                    },
                    {
                      "actionType": "collect.first",
                      "type": "action",
                      "id": "a"
                    }
                  ],
                  "entryNodeId": "root",
                  "graphVersion": 2
                }
                """);

        Assert.Equal(
            first.Plan.Fingerprint,
            second.Plan.Fingerprint);
    }

    [Fact]
    public void Duplicate_node_ids_are_rejected()
    {
        var exception =
            Assert.Throws<ArtimationValidationException>(
                () =>
                    CompileGraph(
                        """
                        {
                          "graphVersion": 2,
                          "entryNodeId": "a",
                          "nodes": [
                            {
                              "id": "a",
                              "type": "action",
                              "actionType": "collect.one"
                            },
                            {
                              "id": "a",
                              "type": "action",
                              "actionType": "collect.two"
                            }
                          ]
                        }
                        """));

        Assert.Equal(
            "artimation.workflow.node.duplicate",
            exception.Code);
    }

    [Fact]
    public void Unknown_node_type_is_rejected()
    {
        var exception =
            Assert.Throws<ArtimationValidationException>(
                () =>
                    CompileGraph(
                        """
                        {
                          "graphVersion": 2,
                          "entryNodeId": "a",
                          "nodes": [
                            {
                              "id": "a",
                              "type": "shell",
                              "actionType": "unsafe.shell"
                            }
                          ]
                        }
                        """));

        Assert.Equal(
            "artimation.workflow.node.type.invalid",
            exception.Code);
    }

    [Fact]
    public void Missing_node_reference_is_rejected()
    {
        var exception =
            Assert.Throws<ArtimationValidationException>(
                () =>
                    CompileGraph(
                        """
                        {
                          "graphVersion": 2,
                          "entryNodeId": "root",
                          "nodes": [
                            {
                              "id": "root",
                              "type": "retry",
                              "targetNode": "missing",
                              "maxAttempts": 2,
                              "baseDelaySeconds": 1
                            }
                          ]
                        }
                        """));

        Assert.Equal(
            "artimation.workflow.reference.missing",
            exception.Code);
    }

    [Fact]
    public void Unreachable_nodes_are_rejected()
    {
        var exception =
            Assert.Throws<ArtimationValidationException>(
                () =>
                    CompileGraph(
                        """
                        {
                          "graphVersion": 2,
                          "entryNodeId": "root",
                          "nodes": [
                            {
                              "id": "root",
                              "type": "action",
                              "actionType": "collect.one"
                            },
                            {
                              "id": "orphan",
                              "type": "action",
                              "actionType": "collect.two"
                            }
                          ]
                        }
                        """));

        Assert.Equal(
            "artimation.workflow.node.unreachable",
            exception.Code);
    }

    [Fact]
    public void Unstructured_cycle_is_rejected()
    {
        var exception =
            Assert.Throws<ArtimationValidationException>(
                () =>
                    CompileGraph(
                        """
                        {
                          "graphVersion": 2,
                          "entryNodeId": "a",
                          "nodes": [
                            {
                              "id": "a",
                              "type": "action",
                              "actionType": "collect.one",
                              "next": ["b"]
                            },
                            {
                              "id": "b",
                              "type": "action",
                              "actionType": "collect.two",
                              "next": ["a"]
                            }
                          ]
                        }
                        """));

        Assert.Equal(
            "artimation.workflow.cycle.invalid",
            exception.Code);
    }

    [Fact]
    public void Retry_is_bounded()
    {
        var exception =
            Assert.Throws<ArtimationValidationException>(
                () =>
                    CompileGraph(
                        """
                        {
                          "graphVersion": 2,
                          "entryNodeId": "retry",
                          "nodes": [
                            {
                              "id": "retry",
                              "type": "retry",
                              "targetNode": "action",
                              "maxAttempts": 99,
                              "baseDelaySeconds": 1
                            },
                            {
                              "id": "action",
                              "type": "action",
                              "actionType": "collect.one"
                            }
                          ]
                        }
                        """));

        Assert.Equal(
            "artimation.workflow.integer.invalid",
            exception.Code);
    }

    [Fact]
    public void Repeat_until_is_bounded()
    {
        var exception =
            Assert.Throws<ArtimationValidationException>(
                () =>
                    CompileGraph(
                        """
                        {
                          "graphVersion": 2,
                          "entryNodeId": "repeat",
                          "nodes": [
                            {
                              "id": "repeat",
                              "type": "repeat-until",
                              "condition": "done",
                              "bodyNode": "action",
                              "maxIterations": 51
                            },
                            {
                              "id": "action",
                              "type": "action",
                              "actionType": "collect.one"
                            }
                          ]
                        }
                        """));

        Assert.Equal(
            "artimation.workflow.integer.invalid",
            exception.Code);
    }

    [Fact]
    public void Parallelism_is_bounded()
    {
        var exception =
            Assert.Throws<ArtimationValidationException>(
                () =>
                    CompileGraph(
                        """
                        {
                          "graphVersion": 2,
                          "entryNodeId": "parallel",
                          "nodes": [
                            {
                              "id": "parallel",
                              "type": "parallel",
                              "branches": ["a", "b"],
                              "maxDegreeOfParallelism": 9,
                              "joinNode": "join"
                            },
                            {
                              "id": "a",
                              "type": "action",
                              "actionType": "collect.one"
                            },
                            {
                              "id": "b",
                              "type": "action",
                              "actionType": "collect.two"
                            },
                            {
                              "id": "join",
                              "type": "join",
                              "sourceNodes": ["a", "b"],
                              "mode": "All"
                            }
                          ]
                        }
                        """));

        Assert.Equal(
            "artimation.workflow.integer.invalid",
            exception.Code);
    }

    [Fact]
    public void Duplicate_variables_are_rejected()
    {
        var exception =
            Assert.Throws<ArtimationValidationException>(
                () =>
                    CompileGraph(
                        """
                        {
                          "graphVersion": 2,
                          "entryNodeId": "a",
                          "variables": [
                            {
                              "name": "tenant",
                              "type": "string"
                            },
                            {
                              "name": "tenant",
                              "type": "string"
                            }
                          ],
                          "nodes": [
                            {
                              "id": "a",
                              "type": "action",
                              "actionType": "collect.one"
                            }
                          ]
                        }
                        """));

        Assert.Equal(
            "artimation.workflow.variable.duplicate",
            exception.Code);
    }

    [Fact]
    public void Duplicate_outputs_are_rejected()
    {
        var exception =
            Assert.Throws<ArtimationValidationException>(
                () =>
                    CompileGraph(
                        """
                        {
                          "graphVersion": 2,
                          "entryNodeId": "a",
                          "outputs": [
                            {
                              "name": "evidence",
                              "type": "file",
                              "source": "a.output"
                            },
                            {
                              "name": "evidence",
                              "type": "file",
                              "source": "a.other"
                            }
                          ],
                          "nodes": [
                            {
                              "id": "a",
                              "type": "action",
                              "actionType": "collect.one"
                            }
                          ]
                        }
                        """));

        Assert.Equal(
            "artimation.workflow.output.duplicate",
            exception.Code);
    }

    [Fact]
    public void Secret_shaped_recipe_properties_are_rejected()
    {
        var exception =
            Assert.Throws<ArtimationValidationException>(
                () =>
                    CompileGraph(
                        """
                        {
                          "graphVersion": 2,
                          "entryNodeId": "a",
                          "nodes": [
                            {
                              "id": "a",
                              "type": "action",
                              "actionType": "collect.one",
                              "clientSecret": "do-not-store-this"
                            }
                          ]
                        }
                        """));

        Assert.Equal(
            "artimation.workflow.secret.invalid",
            exception.Code);
    }

    [Fact]
    public void Failure_fallback_requires_a_bounded_target()
    {
        var exception =
            Assert.Throws<ArtimationValidationException>(
                () =>
                    CompileGraph(
                        """
                        {
                          "graphVersion": 2,
                          "entryNodeId": "a",
                          "nodes": [
                            {
                              "id": "a",
                              "type": "action",
                              "actionType": "collect.one",
                              "failureBehavior": "Fallback"
                            }
                          ]
                        }
                        """));

        Assert.Equal(
            "artimation.workflow.string.required",
            exception.Code);
    }

    private static ArtimationCompiledRecipe CompileGraph(
        string json)
    {
        return ArtimationWorkflowCompiler.Compile(
            ArtimationWorkflowSchemaVersions.Graph,
            json,
            "Windows",
            "entra");
    }
}