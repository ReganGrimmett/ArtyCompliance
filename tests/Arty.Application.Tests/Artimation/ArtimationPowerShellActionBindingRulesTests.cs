using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationPowerShellActionBindingRulesTests
{
    [Fact]
    public void Exact_script_identity_and_parameters_are_parsed()
    {
        var owner = Guid.NewGuid();
        var definition = Guid.NewGuid();
        var version = Guid.NewGuid();

        var parsed =
            ArtimationPowerShellActionBindingRules
                .Parse(
                    JsonSerializer.Serialize(
                        new
                        {
                            scriptOwnerOrganizationId =
                                owner,
                            scriptDefinitionId =
                                definition,
                            scriptVersionId =
                                version,
                            parameters =
                                new
                                {
                                    TenantId =
                                        Guid.NewGuid()
                                }
                        }));

        Assert.Equal(
            owner,
            parsed.ScriptOwnerOrganizationId);

        Assert.Equal(
            definition,
            parsed.ScriptDefinitionId);

        Assert.Equal(
            version,
            parsed.ScriptVersionId);

        Assert.Contains(
            "TenantId",
            parsed.ParameterValueJsonByName.Keys);
    }

    [Theory]
    [InlineData("connectionId")]
    [InlineData("credentialReference")]
    [InlineData("outputPath")]
    [InlineData("allowedHosts")]
    public void Runtime_authority_overrides_are_rejected(
        string forbiddenProperty)
    {
        var json =
            $$"""
            {
              "scriptOwnerOrganizationId": "{{Guid.NewGuid()}}",
              "scriptDefinitionId": "{{Guid.NewGuid()}}",
              "scriptVersionId": "{{Guid.NewGuid()}}",
              "parameters": {},
              "{{forbiddenProperty}}": "forbidden"
            }
            """;

        Assert.Throws<
            ArtimationValidationException>(
                () =>
                    ArtimationPowerShellActionBindingRules
                        .Parse(
                            json));
    }

    [Theory]
    [InlineData("ClientSecret")]
    [InlineData("Password")]
    [InlineData("AccessToken")]
    [InlineData("ApiKey")]
    public void Secret_parameter_names_are_rejected(
        string name)
    {
        var json =
            $$"""
            {
              "scriptOwnerOrganizationId": "{{Guid.NewGuid()}}",
              "scriptDefinitionId": "{{Guid.NewGuid()}}",
              "scriptVersionId": "{{Guid.NewGuid()}}",
              "parameters": {
                "{{name}}": "secret"
              }
            }
            """;

        Assert.Throws<
            ArtimationValidationException>(
                () =>
                    ArtimationPowerShellActionBindingRules
                        .Parse(
                            json));
    }

    [Fact]
    public void Unknown_parameter_is_rejected()
    {
        var parsed =
            Parse(
                new
                {
                    Unexpected =
                        "value"
                });

        Assert.Throws<
            ArtimationValidationException>(
                () =>
                    ArtimationPowerShellActionBindingRules
                        .BindParameters(
                            parsed,
                            Definitions()));
    }

    [Fact]
    public void Missing_required_parameter_is_rejected()
    {
        var parsed =
            Parse(
                new
                {
                    Optional =
                        true
                });

        Assert.Throws<
            ArtimationValidationException>(
                () =>
                    ArtimationPowerShellActionBindingRules
                        .BindParameters(
                            parsed,
                            Definitions()));
    }

    [Fact]
    public void Parameter_type_mismatch_is_rejected()
    {
        var parsed =
            Parse(
                new
                {
                    TenantId =
                        42
                });

        Assert.Throws<
            ArtimationValidationException>(
                () =>
                    ArtimationPowerShellActionBindingRules
                        .BindParameters(
                            parsed,
                            Definitions()));
    }

    [Fact]
    public void Declared_nonsecret_parameters_are_typed()
    {
        var tenant =
            Guid.NewGuid();

        var parsed =
            Parse(
                new
                {
                    TenantId =
                        tenant,
                    Optional =
                        true
                });

        var bound =
            ArtimationPowerShellActionBindingRules
                .BindParameters(
                    parsed,
                    Definitions());

        Assert.Equal(
            2,
            bound.Length);

        Assert.All(
            bound,
            value =>
                Assert.False(
                    value.Sensitive));
    }

    private static ArtimationPowerShellActionInputs
        Parse(
            object parameters)
    {
        return ArtimationPowerShellActionBindingRules
            .Parse(
                JsonSerializer.Serialize(
                    new
                    {
                        scriptOwnerOrganizationId =
                            Guid.NewGuid(),
                        scriptDefinitionId =
                            Guid.NewGuid(),
                        scriptVersionId =
                            Guid.NewGuid(),
                        parameters
                    }));
    }

    private static ArtimationScriptParameterDefinition[]
        Definitions() =>
        new[]
        {
            new ArtimationScriptParameterDefinition(
                "TenantId",
                ArtimationScriptParameterValueTypes.Guid,
                true),
            new ArtimationScriptParameterDefinition(
                "Optional",
                ArtimationScriptParameterValueTypes.Boolean,
                false)
        };
}