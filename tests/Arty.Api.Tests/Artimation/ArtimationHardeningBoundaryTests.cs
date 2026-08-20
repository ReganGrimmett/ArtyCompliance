using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Technologies;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationHardeningBoundaryTests
{
    [Fact]
    public void Current_protocol_runner_is_eligible()
    {
        var now =
            DateTime.UtcNow;

        var runner =
            Runner(
                ArtimationProtocol.CurrentVersion,
                TechnologyCloudEnvironments
                    .Commercial,
                now);

        Assert.True(
            ArtimationOrchestrationRules
                .IsRunnerEligible(
                    runner,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "DirectMember",
                    ArtimationRunnerTypes.Web,
                    TechnologyCloudEnvironments
                        .Commercial,
                    now));
    }

    [Fact]
    public void Incompatible_protocol_runner_is_denied()
    {
        var now =
            DateTime.UtcNow;

        var runner =
            Runner(
                ArtimationProtocol.CurrentVersion +
                    1,
                TechnologyCloudEnvironments
                    .Commercial,
                now);

        Assert.False(
            ArtimationOrchestrationRules
                .IsRunnerEligible(
                    runner,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "DirectMember",
                    ArtimationRunnerTypes.Web,
                    TechnologyCloudEnvironments
                        .Commercial,
                    now));
    }

    [Theory]
    [InlineData("Commercial")]
    [InlineData("GCC")]
    [InlineData("GCCHigh")]
    public void Microsoft_cloud_matrix_is_preserved(
        string cloudEnvironment)
    {
        var normalized =
            ArtimationOrchestrationRules
                .NormalizeRunnerRegistration(
                    new ArtimationRunnerRegistrationDraft(
                        Guid.NewGuid(),
                        ArtimationRunnerTypes.Web,
                        ArtimationRunnerScopes.Hosted,
                        null,
                        new[]
                        {
                            cloudEnvironment
                        },
                        "1.0.0",
                        new string('a', 64),
                        ArtimationProtocol.CurrentVersion,
                        4));

        Assert.Single(
            normalized.AllowedCloudEnvironments);

        Assert.Equal(
            cloudEnvironment,
            normalized
                .AllowedCloudEnvironments[0]);
    }

    [Fact]
    public void Public_evidence_contract_does_not_expose_provider_recipe_internals()
    {
        var names =
            typeof(
                    ArtimationEvidenceMaterializationState)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        var forbidden =
            new[]
            {
                "RecipeJson",
                "RecipeBody",
                "RecipeSteps",
                "Steps",
                "Selectors",
                "Queries",
                "CredentialReference",
                "SecretReference",
                "Secret"
            };

        foreach (var property in forbidden)
        {
            Assert.DoesNotContain(
                property,
                names);
        }
    }

    [Fact]
    public void Public_evidence_contract_preserves_defensible_lineage()
    {
        var names =
            typeof(
                    ArtimationEvidenceMaterializationState)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            "ExecutionId",
            names);

        Assert.Contains(
            "CorrelationId",
            names);

        Assert.Contains(
            "ArtifactDefinitionVersionId",
            names);

        Assert.Contains(
            "ArtimationVersionId",
            names);

        Assert.Contains(
            "ConnectionVersionId",
            names);

        Assert.Contains(
            "RunnerBuildSha256",
            names);

        Assert.Contains(
            "ArtifactMappingFingerprint",
            names);

        Assert.Contains(
            "OutputManifestFingerprint",
            names);
    }

    [Fact]
    public void Artimation_materialization_does_not_create_a_parallel_QA_terminal_state()
    {
        Assert.Contains(
            ArtimationEvidenceMaterializationStates
                .Quarantined,
            ArtimationEvidenceMaterializationStates
                .All);

        Assert.DoesNotContain(
            "Approved",
            ArtimationEvidenceMaterializationStates
                .All);

        Assert.DoesNotContain(
            "Finalized",
            ArtimationEvidenceMaterializationStates
                .All);

        Assert.DoesNotContain(
            "Released",
            ArtimationEvidenceMaterializationStates
                .All);

        Assert.DoesNotContain(
            "Satisfied",
            ArtimationEvidenceMaterializationStates
                .All);
    }

    private static ArtimationRunnerDescriptor Runner(
        int protocolVersion,
        string cloudEnvironment,
        DateTime heartbeatUtc)
    {
        return
            new ArtimationRunnerDescriptor(
                Guid.NewGuid(),
                Guid.NewGuid(),
                ArtimationRunnerTypes.Web,
                ArtimationRunnerScopes.Hosted,
                null,
                new[]
                {
                    cloudEnvironment
                },
                "1.0.0",
                new string('b', 64),
                protocolVersion,
                4,
                true,
                heartbeatUtc,
                Guid.NewGuid());
    }
}