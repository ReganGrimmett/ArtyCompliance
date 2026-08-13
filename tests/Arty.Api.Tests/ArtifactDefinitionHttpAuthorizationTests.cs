using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Tests.Definitions;

namespace Arty.Api.Tests.Artifacts;

public sealed class ArtifactDefinitionHttpAuthorizationTests
{
    [Fact]
    public async Task Definitions_WithoutAuthentication_ReturnUnauthorized()
    {
        await using var factory =
            new DefinitionSchemaApiFactory();

        var client =
            factory.CreateClient();

        var response =
            await client.GetAsync(
                $"/api/organizations/{Guid.NewGuid()}/artifact-definitions");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Definitions_WrongTargetOrganization_ReturnForbidden()
    {
        await using var factory =
            new DefinitionSchemaApiFactory();

        var scenario =
            await factory.CreateDirectMemberTokenAsync(
                ArtifactDefinitionPermissions.View);

        var client =
            Client(
                factory,
                scenario.Token);

        var response =
            await client.GetAsync(
                $"/api/organizations/{scenario.OtherOrganizationId}/artifact-definitions");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task ViewPermission_CannotCreateDefinition()
    {
        await using var factory =
            new DefinitionSchemaApiFactory();

        var scenario =
            await factory.CreateDirectMemberTokenAsync(
                ArtifactDefinitionPermissions.View);

        var client =
            Client(
                factory,
                scenario.Token);

        var response =
            await client.PostAsJsonAsync(
                $"/api/organizations/{scenario.OrganizationId}/artifact-definitions",
                new
                {
                    key =
                        "test.definition",

                    sourceType =
                        "Customer",

                    sourceOrganizationId =
                        scenario.OrganizationId
                });

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task ManagePermission_CannotPublishWhenPublishIsDistinct()
    {
        if (string.Equals(
                ArtifactDefinitionPermissions.Manage,
                ArtifactDefinitionPermissions.Publish,
                StringComparison.Ordinal))
        {
            return;
        }

        await using var factory =
            new DefinitionSchemaApiFactory();

        var scenario =
            await factory.CreateDirectMemberTokenAsync(
                ArtifactDefinitionPermissions.Manage);

        var client =
            Client(
                factory,
                scenario.Token);

        var response =
            await client.PostAsJsonAsync(
                $"/api/organizations/{scenario.OrganizationId}/artifact-definitions/{Guid.NewGuid()}/publish",
                new
                {
                    expectedConcurrencyToken =
                        Guid.NewGuid()
                });

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task ViewPermission_CannotMaterializeRequirements()
    {
        await using var factory =
            new DefinitionSchemaApiFactory();

        var scenario =
            await factory.CreateDirectMemberTokenAsync(
                ArtifactDefinitionPermissions.View);

        var client =
            Client(
                factory,
                scenario.Token);

        var response =
            await client.PostAsJsonAsync(
                $"/api/organizations/{scenario.OrganizationId}/assessments/{Guid.NewGuid()}/artifact-requirements/materialize",
                new
                {
                    frameworkVersionId =
                        Guid.NewGuid()
                });

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    private static HttpClient Client(
        DefinitionSchemaApiFactory factory,
        string token)
    {
        var client =
            factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        return client;
    }
}