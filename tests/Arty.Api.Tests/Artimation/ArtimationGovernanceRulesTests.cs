using Arty.Application.Artimation;
using Arty.Application.Technologies;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationGovernanceRulesTests
{
    [Fact]
    public void Recipe_fingerprint_is_independent_of_json_property_order()
    {
        var first =
            ArtimationGovernanceRules
                .NormalizeRecipeDraft(
                    CreateRecipe(
                        """{"b":2,"a":1}"""));

        var second =
            ArtimationGovernanceRules
                .NormalizeRecipeDraft(
                    CreateRecipe(
                        """{"a":1,"b":2}"""));

        Assert.Equal(
            ArtimationFingerprint.ComputeRecipe(first),
            ArtimationFingerprint.ComputeRecipe(second));
    }

    [Fact]
    public void Recipe_rejects_secret_property()
    {
        Assert.Throws<
            ArtimationValidationException>(
                () =>
                    ArtimationGovernanceRules
                        .NormalizeRecipeDraft(
                            CreateRecipe(
                                """
                                {
                                  "clientSecret": "never-store-this"
                                }
                                """)));
    }

    [Fact]
    public void Recipe_rejects_url_credentials()
    {
        Assert.Throws<
            ArtimationValidationException>(
                () =>
                    ArtimationGovernanceRules
                        .NormalizeRecipeDraft(
                            CreateRecipe(
                                """
                                {
                                  "url": "https://user:password@example.com"
                                }
                                """)));
    }

    [Fact]
    public void Recipe_normalizes_cloud_and_hosts()
    {
        var draft =
            CreateRecipe(
                """{"step":"capture"}""") with
            {
                SupportedCloudEnvironments =
                    new[]
                    {
                        "commercial",
                        "GCCHigh"
                    },
                DestinationHosts =
                    new[]
                    {
                        "PORTAL.EXAMPLE.COM",
                        "portal.example.com"
                    }
            };

        var normalized =
            ArtimationGovernanceRules
                .NormalizeRecipeDraft(draft);

        Assert.Equal(
            new[]
            {
                TechnologyCloudEnvironments.Commercial,
                TechnologyCloudEnvironments.GCCHigh
            },
            normalized.SupportedCloudEnvironments);

        Assert.Single(
            normalized.DestinationHosts);

        Assert.Equal(
            "portal.example.com",
            normalized.DestinationHosts[0]);
    }

    [Fact]
    public void Connection_requires_opaque_secret_reference()
    {
        var draft =
            CreateConnection() with
            {
                AuthenticationMode =
                    ArtimationAuthenticationModes.ApplicationOAuth,
                CredentialReference =
                    "this-is-a-client-secret"
            };

        Assert.Throws<
            ArtimationValidationException>(
                () =>
                    ArtimationGovernanceRules
                        .NormalizeConnectionDraft(
                            "microsoft.graph",
                            draft));
    }

    [Fact]
    public void Connection_allows_none_without_credential()
    {
        var normalized =
            ArtimationGovernanceRules
                .NormalizeConnectionDraft(
                    "windows.local",
                    CreateConnection() with
                    {
                        CloudEnvironment =
                            TechnologyCloudEnvironments.OnPremises,
                        AuthenticationMode =
                            ArtimationAuthenticationModes.None,
                        CredentialReference =
                            null,
                        ApprovedHosts =
                            Array.Empty<string>()
                    });

        Assert.Null(
            normalized.CredentialReference);
    }

    [Fact]
    public void External_grant_cannot_authorize_execution()
    {
        var target =
            Guid.NewGuid();

        Assert.Throws<
            ArtimationValidationException>(
                () =>
                    ArtimationGovernanceRules
                        .ValidateExecutionActor(
                            new ArtimationActorContext(
                                Guid.NewGuid(),
                                Guid.NewGuid(),
                                target,
                                "ExternalGrant",
                                "Assessor",
                                Guid.NewGuid()),
                            target));
    }

    private static ArtimationRecipeDraft CreateRecipe(
        string json)
    {
        return new ArtimationRecipeDraft(
            "Secure Recipe",
            null,
            1,
            ArtimationRunnerTypes.Web,
            "microsoft.graph",
            json,
            new[]
            {
                TechnologyCloudEnvironments.Commercial
            },
            new[]
            {
                "portal.example.com"
            });
    }

    private static ArtimationConnectionVersionDraft
        CreateConnection()
    {
        return new ArtimationConnectionVersionDraft(
            TechnologyCloudEnvironments.Commercial,
            ArtimationAuthenticationModes.ApplicationOAuth,
            "secretref:keyvault:connection-01",
            new[]
            {
                "portal.example.com"
            },
            new[]
            {
                "Policy.Read.All"
            },
            Array.Empty<string>(),
            Array.Empty<string>(),
            "{}");
    }
}