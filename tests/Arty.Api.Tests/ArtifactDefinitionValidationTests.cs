using Arty.Application.Artifacts;

namespace Arty.Api.Tests;

public sealed class ArtifactDefinitionValidationTests
{
    [Fact]
    public void ValidManualDefinition_IsAccepted()
    {
        var result =
            ArtifactDefinitionValidator.Validate(
                ManualDraft());

        Assert.True(
            result.IsValid);
    }

    [Fact]
    public void AutomaticCollection_RequiresExactArtimationVersion()
    {
        var draft =
            ManualDraft() with
            {
                CollectionMethod =
                    ArtifactCollectionMethods.Automatic,

                ArtimationDefinitionId =
                    null,

                ArtimationVersionId =
                    null
            };

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.artimation.required");
    }

    [Fact]
    public void ManualCollection_RejectsArtimationBinding()
    {
        var draft =
            ManualDraft() with
            {
                ArtimationDefinitionId =
                    Guid.NewGuid(),

                ArtimationVersionId =
                    Guid.NewGuid()
            };

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.artimation.forbidden");
    }

    [Fact]
    public void InvalidRequirementLevel_IsRejected()
    {
        var draft =
            ManualDraft() with
            {
                RequirementLevel =
                    "Sometimes"
            };

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.False(
            result.IsValid);
    }

    [Fact]
    public void ExpectedMetadata_MustBeJsonObject()
    {
        var draft =
            ManualDraft() with
            {
                ExpectedEvidenceMetadataJson =
                    "[]"
            };

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.expected_metadata.object_required");
    }

    [Fact]
    public void CustomFieldSchemaBinding_MustBeComplete()
    {
        var draft =
            ManualDraft() with
            {
                CustomFieldSchemaRegistryId =
                    Guid.NewGuid(),

                CustomFieldSchemaVersionNumber =
                    null
            };

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.custom_schema.incomplete");
    }

    [Fact]
    public void EffectiveEnd_MustFollowStart()
    {
        var now =
            DateTime.UtcNow;

        var draft =
            ManualDraft() with
            {
                EffectiveFromUtc =
                    now,

                EffectiveToUtc =
                    now.AddMinutes(-1)
            };

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.effective_dates.invalid");
    }

    [Fact]
    public void NodeMapping_RequiresLogicalNodeIdentity()
    {
        var draft =
            ManualDraft() with
            {
                FrameworkMappings =
                    new[]
                    {
                        new ArtifactDefinitionFrameworkMappingInput(
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            null,
                            ArtifactDefinitionMappingScopes.Node)
                    }
            };

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.framework_mapping.node_required");
    }

    [Fact]
    public void FrameworkMapping_RejectsLogicalNodeIdentity()
    {
        var draft =
            ManualDraft() with
            {
                FrameworkMappings =
                    new[]
                    {
                        new ArtifactDefinitionFrameworkMappingInput(
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            ArtifactDefinitionMappingScopes.Framework)
                    }
            };

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.framework_mapping.node_forbidden");
    }

    [Fact]
    public void DuplicateFrameworkMapping_IsRejected()
    {
        var frameworkId =
            Guid.NewGuid();

        var frameworkVersionId =
            Guid.NewGuid();

        var logicalNodeId =
            Guid.NewGuid();

        var mapping =
            new ArtifactDefinitionFrameworkMappingInput(
                frameworkId,
                frameworkVersionId,
                logicalNodeId,
                ArtifactDefinitionMappingScopes.Node);

        var draft =
            ManualDraft() with
            {
                FrameworkMappings =
                    new[]
                    {
                        mapping,
                        mapping
                    }
            };

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.framework_mapping.duplicate");
    }

    [Fact]
    public void InvalidRelationshipType_IsRejected()
    {
        var draft =
            ManualDraft() with
            {
                Relationships =
                    new[]
                    {
                        new ArtifactDefinitionRelationshipInput(
                            "Unknown",
                            Guid.NewGuid())
                    }
            };

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.relationship.type_invalid");
    }

    [Fact]
    public void ProviderSource_RequiresOrganization()
    {
        var result =
            ArtifactDefinitionValidator.ValidateSource(
                ArtifactDefinitionSourceTypes.Provider,
                null);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.source.organization_required");
    }

    [Fact]
    public void Fingerprint_IsStableAcrossCollectionOrdering()
    {
        var frameworkId =
            Guid.NewGuid();

        var versionId =
            Guid.NewGuid();

        var first =
            ManualDraft() with
            {
                FrameworkMappings =
                    new[]
                    {
                        new ArtifactDefinitionFrameworkMappingInput(
                            frameworkId,
                            versionId,
                            Guid.Parse(
                                "22222222-2222-2222-2222-222222222222"),
                            ArtifactDefinitionMappingScopes.Node),

                        new ArtifactDefinitionFrameworkMappingInput(
                            frameworkId,
                            versionId,
                            Guid.Parse(
                                "11111111-1111-1111-1111-111111111111"),
                            ArtifactDefinitionMappingScopes.Node)
                    }
            };

        var second =
            first with
            {
                FrameworkMappings =
                    first.FrameworkMappings
                        .Reverse()
                        .ToArray()
            };

        Assert.Equal(
            ArtifactDefinitionFingerprint.Compute(
                first),
            ArtifactDefinitionFingerprint.Compute(
                second));
    }

    private static ArtifactDefinitionDraft ManualDraft()
    {
        return
            new ArtifactDefinitionDraft(
                Name:
                    "Conditional Access Configuration",

                Description:
                    "Evidence of conditional access configuration.",

                ArtifactType:
                    "identity.conditional_access",

                RequirementLevel:
                    ArtifactRequirementLevels.Required,

                CollectionMethod:
                    ArtifactCollectionMethods.Manual,

                CollectionInstructions:
                    "Export or capture the applicable configuration.",

                ExpectedEvidenceMetadataJson:
                    """
                    {
                      "freshnessDays": 30,
                      "formats": ["pdf", "png", "json"]
                    }
                    """,

                CustomFieldSchemaRegistryId:
                    null,

                CustomFieldSchemaVersionNumber:
                    null,

                ArtimationDefinitionId:
                    null,

                ArtimationVersionId:
                    null,

                EffectiveFromUtc:
                    null,

                EffectiveToUtc:
                    null,

                FrameworkMappings:
                    Array.Empty<
                        ArtifactDefinitionFrameworkMappingInput>(),

                Relationships:
                    Array.Empty<
                        ArtifactDefinitionRelationshipInput>());
    }
}