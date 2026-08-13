using Arty.Application.Security;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Arty.Api.Authorization;

namespace Arty.Api.Tests.Definitions;

public sealed class
    DefinitionSchemaHttpAuthorizationTests
{
    [Fact]
    public async Task RegistryList_WithoutAuthentication_ReturnsUnauthorized()
    {
        await using var factory =
            new DefinitionSchemaApiFactory();

        var client =
            factory.CreateClient();

        var response =
            await client.GetAsync(
                $"/api/organizations/{Guid.NewGuid()}/definitions/schemas");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task RegistryList_WrongTargetOrganization_ReturnsForbidden()
    {
        await using var factory =
            new DefinitionSchemaApiFactory();

        var scenario =
            await factory
                .CreateDirectMemberTokenAsync(
                    ArtyPermissions.Framework.View);

        var client =
            CreateAuthenticatedClient(
                factory,
                scenario.Token);

        var response =
            await client.GetAsync(
                $"/api/organizations/{scenario.OtherOrganizationId}/definitions/schemas");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task FrameworkView_CannotCreateRegistry()
    {
        await using var factory =
            new DefinitionSchemaApiFactory();

        var scenario =
            await factory
                .CreateDirectMemberTokenAsync(
                    ArtyPermissions.Framework.View);

        var client =
            CreateAuthenticatedClient(
                factory,
                scenario.Token);

        var response =
            await client.PostAsJsonAsync(
                $"/api/organizations/{scenario.OrganizationId}/definitions/schemas",
                new
                {
                    key =
                        "test.schema",

                    name =
                        "Test Schema",

                    targetType =
                        "test.schema",

                    description =
                        "Authorization boundary test"
                });

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task FrameworkView_CannotReadDraft()
    {
        await using var factory =
            new DefinitionSchemaApiFactory();

        var scenario =
            await factory
                .CreateDirectMemberTokenAsync(
                    ArtyPermissions.Framework.View);

        var client =
            CreateAuthenticatedClient(
                factory,
                scenario.Token);

        var response =
            await client.GetAsync(
                $"/api/organizations/{scenario.OrganizationId}/definitions/schemas/{Guid.NewGuid()}/draft");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task FrameworkManage_CannotPublish()
    {
        await using var factory =
            new DefinitionSchemaApiFactory();

        var scenario =
            await factory
                .CreateDirectMemberTokenAsync(
                    ArtyPermissions.Framework.Manage);

        var client =
            CreateAuthenticatedClient(
                factory,
                scenario.Token);

        var response =
            await client.PostAsJsonAsync(
                $"/api/organizations/{scenario.OrganizationId}/definitions/schemas/{Guid.NewGuid()}/publish",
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
    public async Task FrameworkPublish_CannotSaveDraft()
    {
        await using var factory =
            new DefinitionSchemaApiFactory();

        var scenario =
            await factory
                .CreateDirectMemberTokenAsync(
                    ArtyPermissions.Framework.Publish);

        var client =
            CreateAuthenticatedClient(
                factory,
                scenario.Token);

        var response =
            await client.PutAsJsonAsync(
                $"/api/organizations/{scenario.OrganizationId}/definitions/schemas/{Guid.NewGuid()}/draft",
                new
                {
                    expectedConcurrencyToken =
                        Guid.NewGuid(),

                    schema =
                        new
                        {
                            targetType =
                                "test.schema",

                            versionNumber =
                                1,

                            fields =
                                Array.Empty<object>()
                        }
                });

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    private static HttpClient
        CreateAuthenticatedClient(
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