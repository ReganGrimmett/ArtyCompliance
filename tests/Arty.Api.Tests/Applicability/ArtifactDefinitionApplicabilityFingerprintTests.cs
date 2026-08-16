using Arty.Application.Artifacts;

namespace Arty.Api.Tests.Applicability;

public sealed class
    ArtifactDefinitionApplicabilityFingerprintTests
{
    [Fact]
    public void ApplicabilityChange_ChangesFingerprint()
    {
        var frameworkId =
            Guid.NewGuid();

        var frameworkVersionId =
            Guid.NewGuid();

        var logicalNodeId =
            Guid.NewGuid();

        ArtifactDefinitionDraft Create(
            Guid technologyId) =>
                new(
                    "Assessment Evidence",
                    null,
                    "screenshot",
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
                            frameworkId,
                            frameworkVersionId,
                            logicalNodeId,
                            ArtifactDefinitionMappingScopes.Node)
                    },
                    Array.Empty<
                        ArtifactDefinitionRelationshipInput>(),
                    new ArtifactApplicabilityDraft(
                        ArtifactApplicabilityModes.Restricted,
                        new[]
                        {
                            technologyId
                        },
                        ArtifactApplicabilityModes.Unrestricted,
                        Array.Empty<Guid>()));

        var first =
            ArtifactDefinitionFingerprint.Compute(
                Create(Guid.NewGuid()));

        var second =
            ArtifactDefinitionFingerprint.Compute(
                Create(Guid.NewGuid()));

        Assert.NotEqual(
            first,
            second);
    }
}