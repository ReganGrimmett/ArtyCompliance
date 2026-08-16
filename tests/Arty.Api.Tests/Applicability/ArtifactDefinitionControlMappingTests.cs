using Arty.Application.Artifacts;

namespace Arty.Api.Tests.Applicability;

public sealed class ArtifactDefinitionControlMappingTests
{
    [Fact]
    public void WholeFrameworkMapping_IsRejected()
    {
        var draft =
            new ArtifactDefinitionDraft(
                "Assessment Evidence",
                null,
                "Screenshot",
                "Required",
                "Manual",
                null,
                "{}",
                null,
                null,
                null,
                null,
                null,
                null,
                new[]
                {
                    new ArtifactDefinitionFrameworkMappingInput(
                        Guid.NewGuid(),
                        Guid.NewGuid(),
                        null,
                        ArtifactDefinitionMappingScopes.Framework)
                },
                Array.Empty<
                    ArtifactDefinitionRelationshipInput>());

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.framework_mapping.scope_invalid");
    }

    [Fact]
    public void NodeMapping_RequiresLogicalNodeIdentity()
    {
        var draft =
            new ArtifactDefinitionDraft(
                "Assessment Evidence",
                null,
                "Screenshot",
                "Required",
                "Manual",
                null,
                "{}",
                null,
                null,
                null,
                null,
                null,
                null,
                new[]
                {
                    new ArtifactDefinitionFrameworkMappingInput(
                        Guid.NewGuid(),
                        Guid.NewGuid(),
                        null,
                        ArtifactDefinitionMappingScopes.Node)
                },
                Array.Empty<
                    ArtifactDefinitionRelationshipInput>());

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.framework_mapping.node_required");
    }
}