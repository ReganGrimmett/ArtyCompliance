using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation.Orchestration;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Arty.Api.Tests.Artimation;

[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationRunnerWorkloadAuthenticationTests
{
    [Theory]
    [InlineData("login.microsoftonline.com")]
    [InlineData("login.microsoftonline.us")]
    public async Task Signed_application_workload_reaches_only_its_registered_self_through_real_program(string host)
    {
        using var factory = new ArtimationRunnerSignedAuthenticationFactory(host);
        await factory.SeedAsync(); using var client = Client(factory);
        var before = await factory.SnapshotAsync();
        using var response = await ArtimationRunnerSignedAuthenticationFactory.GetAsync(client, "/api/artimation/runner/self", factory.Token());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var descriptor = await response.Content.ReadFromJsonAsync<ArtimationRunnerDescriptor>();
        Assert.NotNull(descriptor); Assert.Equal(factory.RunnerId, descriptor.RunnerInstanceId);
        Assert.Equal(factory.OrganizationId, descriptor.ScopeOrganizationId);
        Assert.Equal(ArtimationRunnerScopes.Organization, descriptor.ScopeType);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.Equal(before, await factory.SnapshotAsync()); Assert.Equal(0, factory.MetadataRequests);
    }

    [Fact]
    public async Task Signed_v2_application_optional_alias_and_multiple_roles_preserve_exact_persisted_identity()
    {
        using var factory = new ArtimationRunnerSignedAuthenticationFactory();
        await factory.SeedAsync(); using var client = Client(factory);
        var before = await factory.SnapshotAsync();
        foreach (var option in new[] { "matching-appid", "extra-role" })
        {
            var token = factory.Token(claims =>
            {
                if (option == "matching-appid") claims.Add(new("appid", factory.ApplicationId.ToString("D")));
                if (option == "extra-role") claims.Add(new("roles", "Unrelated.Application.Role"));
            });
            using var response = await ArtimationRunnerSignedAuthenticationFactory.GetAsync(client, "/api/artimation/runner/self", token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(factory.RunnerId, (await response.Content.ReadFromJsonAsync<ArtimationRunnerDescriptor>())!.RunnerInstanceId);
        }
        Assert.Equal(before, await factory.SnapshotAsync()); Assert.Equal(0, factory.MetadataRequests);
    }

    [Theory]
    [InlineData("signature")]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("expired")]
    [InlineData("future")]
    [InlineData("missing-expiration")]
    [InlineData("unsigned")]
    [InlineData("public-key-hmac-confusion")]
    public async Task Cryptographically_invalid_or_wrong_boundary_token_is_unauthorized_without_metadata_fetch(string mutation)
    {
        using var factory = new ArtimationRunnerSignedAuthenticationFactory();
        await factory.SeedAsync(); using var client = Client(factory);
        using var wrongSigner = RSA.Create(2048);
        var token = mutation switch
        {
            "signature" => factory.Token(signingKey: new RsaSecurityKey(wrongSigner) { KeyId = "synthetic-workload-key" }),
            "issuer" => factory.Token(issuer: $"https://untrusted.example/{factory.Tenant:D}/v2.0"),
            "audience" => factory.Token(audience: "api://unrelated-resource"),
            "expired" => factory.Token(notBefore: DateTime.UtcNow.AddMinutes(-10), expires: DateTime.UtcNow.AddMinutes(-2)),
            "future" => factory.Token(notBefore: DateTime.UtcNow.AddMinutes(3), expires: DateTime.UtcNow.AddMinutes(7)),
            "missing-expiration" => factory.Token(omitExpiration: true),
            "unsigned" => factory.Token(unsigned: true),
            "public-key-hmac-confusion" => factory.Token(signingKey: factory.PublicKeyConfusionKey()),
            _ => throw new InvalidOperationException()
        };
        var before = await factory.SnapshotAsync();
        using var response = await ArtimationRunnerSignedAuthenticationFactory.GetAsync(client, "/api/artimation/runner/self", token);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain(token, await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(before, await factory.SnapshotAsync()); Assert.Equal(0, factory.MetadataRequests);
    }

    [Theory]
    [InlineData("human")]
    [InlineData("delegated")]
    [InlineData("empty-scp")]
    [InlineData("old-version")]
    [InlineData("missing-version")]
    [InlineData("duplicate-version")]
    [InlineData("missing-tenant")]
    [InlineData("empty-tenant")]
    [InlineData("malformed-tenant")]
    [InlineData("wrong-tenant")]
    [InlineData("duplicate-tenant")]
    [InlineData("missing-object")]
    [InlineData("empty-object")]
    [InlineData("malformed-object")]
    [InlineData("duplicate-object")]
    [InlineData("missing-client")]
    [InlineData("empty-client")]
    [InlineData("malformed-client")]
    [InlineData("duplicate-client")]
    [InlineData("missing-role")]
    [InlineData("wrong-role")]
    [InlineData("missing-idtyp")]
    [InlineData("duplicate-idtyp")]
    [InlineData("wrong-idtyp")]
    [InlineData("alias-mismatch")]
    [InlineData("alias-malformed")]
    [InlineData("duplicate-alias")]
    [InlineData("human-role-namespace")]
    public async Task Signed_human_delegated_missing_or_ambiguous_application_claims_fail_before_workload_lookup(string mutation)
    {
        using var factory = new ArtimationRunnerSignedAuthenticationFactory();
        await factory.SeedAsync(); using var client = Client(factory);
        var token = factory.Token(claims => MutateClaims(claims, mutation, factory));
        var before = await factory.SnapshotAsync();
        using var response = await ArtimationRunnerSignedAuthenticationFactory.GetAsync(client, "/api/artimation/runner/self", token);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain(token, await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(before, await factory.SnapshotAsync()); Assert.Equal(0, factory.MetadataRequests);
    }
    [Theory]
    [InlineData("object")]
    [InlineData("client")]
    public async Task Signed_valid_but_unenrolled_object_or_application_cannot_borrow_another_registration(string mutation)
    {
        using var factory = new ArtimationRunnerSignedAuthenticationFactory();
        await factory.SeedAsync(); using var client = Client(factory);
        var token = factory.Token(claims => Replace(claims, mutation == "object" ? "oid" : "azp", Guid.NewGuid().ToString("D")));
        var before = await factory.SnapshotAsync();
        using var response = await ArtimationRunnerSignedAuthenticationFactory.GetAsync(client, "/api/artimation/runner/self", token);
        await AssertWorkloadForbiddenAsync(response, token);
        Assert.Equal(before, await factory.SnapshotAsync()); Assert.Equal(0, factory.MetadataRequests);
    }

    [Theory]
    [InlineData("unbound")]
    [InlineData("binding-disabled")]
    [InlineData("binding-disabled-at")]
    [InlineData("registration-disabled")]
    [InlineData("idp-disabled")]
    [InlineData("organization-disabled")]
    [InlineData("idp-issuer")]
    [InlineData("idp-tenant")]
    [InlineData("protocol")]
    public async Task Valid_application_token_reloads_current_persisted_binding_idp_organization_and_registration(string mutation)
    {
        using var factory = new ArtimationRunnerSignedAuthenticationFactory();
        await factory.SeedAsync(mutation); using var client = Client(factory);
        var token = factory.Token(); var before = await factory.SnapshotAsync();
        using var response = await ArtimationRunnerSignedAuthenticationFactory.GetAsync(client, "/api/artimation/runner/self", token);
        await AssertWorkloadForbiddenAsync(response, token);
        Assert.Equal(before, await factory.SnapshotAsync()); Assert.Equal(0, factory.MetadataRequests);
    }

    [Fact]
    public async Task Disabled_workload_configuration_starts_the_human_application_but_never_authenticates_runner_bearer()
    {
        using var factory = new ArtimationRunnerSignedAuthenticationFactory(enabled: false);
        await factory.SeedAsync(); using var client = Client(factory);
        var before = await factory.SnapshotAsync();
        using var response = await ArtimationRunnerSignedAuthenticationFactory.GetAsync(client, "/api/artimation/runner/self", factory.Token());
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var health = await client.GetAsync("/api/health"); Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(before, await factory.SnapshotAsync()); Assert.Equal(0, factory.MetadataRequests);
    }

    [Fact]
    public async Task No_bearer_token_cannot_reach_workload_self_even_when_registration_is_enabled()
    {
        using var factory = new ArtimationRunnerSignedAuthenticationFactory();
        await factory.SeedAsync(); using var client = Client(factory);
        var before = await factory.SnapshotAsync();
        using var response = await ArtimationRunnerSignedAuthenticationFactory.GetAsync(client, "/api/artimation/runner/self");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(before, await factory.SnapshotAsync()); Assert.Equal(0, factory.MetadataRequests);
    }

    [Fact]
    public async Task Actual_program_keeps_human_context_and_workload_routes_separate_without_ambient_context_injection()
    {
        using var factory = new ArtimationRunnerSignedAuthenticationFactory();
        await factory.SeedAsync(); using var client = Client(factory);
        var human = await factory.HumanTokenAsync();
        using (var response = await ArtimationRunnerSignedAuthenticationFactory.GetAsync(client, "/api/auth/context/current", human))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var current = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(factory.OrganizationId, current.RootElement.GetProperty("targetOrganizationId").GetGuid());
            Assert.Equal(factory.OrganizationId, current.RootElement.GetProperty("actorOrganizationId").GetGuid());
        }
        using (var response = await ArtimationRunnerSignedAuthenticationFactory.GetAsync(client, "/api/artimation/runner/self", human))
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var workload = factory.Token(claims =>
        {
            claims.Add(new("targetOrganizationId", Guid.NewGuid().ToString("D")));
            claims.Add(new("actorOrganizationId", Guid.NewGuid().ToString("D")));
            claims.Add(new("accessPath", "DirectMember")); claims.Add(new("permission", "artimation.runner.admin"));
        });
        using (var response = await ArtimationRunnerSignedAuthenticationFactory.GetAsync(client, "/api/auth/context/current", workload))
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using (var response = await ArtimationRunnerSignedAuthenticationFactory.GetAsync(client,
            $"/api/artimation/runner/self?targetOrganizationId={Guid.NewGuid():D}&runnerInstanceId={Guid.NewGuid():D}", workload))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(factory.RunnerId, (await response.Content.ReadFromJsonAsync<ArtimationRunnerDescriptor>())!.RunnerInstanceId);
        }
        using var enrollment = new HttpRequestMessage(HttpMethod.Post, $"/api/organizations/{factory.OrganizationId:D}/artimation/runners")
        { Content = JsonContent.Create(new { }) };
        enrollment.Headers.Authorization = new("Bearer", workload);
        using var denied = await client.SendAsync(enrollment); Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        Assert.Equal(0, factory.MetadataRequests);
    }

    [Fact]
    public async Task Production_policy_uses_only_explicit_workload_scheme_and_preserves_human_default_selector()
    {
        using var factory = new ArtimationRunnerSignedAuthenticationFactory(); using var client = Client(factory);
        var schemes = factory.Services.GetRequiredService<IAuthenticationSchemeProvider>();
        Assert.Equal(AuthenticationSchemeRouting.SelectorScheme, (await schemes.GetDefaultAuthenticateSchemeAsync())!.Name);
        Assert.Equal(AuthenticationSchemeRouting.SelectorScheme, (await schemes.GetDefaultChallengeSchemeAsync())!.Name);
        var policy = await factory.Services.GetRequiredService<IAuthorizationPolicyProvider>().GetPolicyAsync(ArtimationRunnerAuthenticationOptions.Policy);
        Assert.NotNull(policy); Assert.Equal(ArtimationRunnerAuthenticationOptions.Scheme, Assert.Single(policy.AuthenticationSchemes));
        var context = new DefaultHttpContext(); context.Request.Path = "/api/artimation/runner/self";
        Assert.Equal(AuthenticationSchemeRouting.ArtyContextBearer, AuthenticationSchemeRouting.Select(context));
        context.Request.Path = "/api/auth/entra/workspaces";
        Assert.Equal(AuthenticationSchemeRouting.EntraBearer, AuthenticationSchemeRouting.Select(context));
        context.Request.Path = "/api/auth/entra-invalid";
        Assert.Equal(AuthenticationSchemeRouting.ArtyContextBearer, AuthenticationSchemeRouting.Select(context));
        Assert.Equal(0, factory.MetadataRequests);
    }

    private static HttpClient Client(ArtimationRunnerSignedAuthenticationFactory factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        client.Timeout = TimeSpan.FromSeconds(15); return client;
    }
    private static async Task AssertWorkloadForbiddenAsync(HttpResponseMessage response, string token)
    {
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        using var problem = JsonDocument.Parse(body);
        Assert.Equal("artimation.runner.workload.denied", problem.RootElement.GetProperty("title").GetString());
        Assert.DoesNotContain(token, body, StringComparison.Ordinal);
    }
    private static void Replace(List<Claim> claims, string type, string value)
    { claims.RemoveAll(claim => claim.Type == type); claims.Add(new(type, value)); }
    private static void MutateClaims(List<Claim> claims, string mutation, ArtimationRunnerSignedAuthenticationFactory factory)
    {
        switch (mutation)
        {
            case "human": Replace(claims, "idtyp", "user"); break;
            case "delegated": claims.Add(new("scp", "User.Read")); break;
            case "empty-scp": claims.Add(new("scp", string.Empty)); break;
            case "old-version": Replace(claims, "ver", "1.0"); break;
            case "missing-version": claims.RemoveAll(value => value.Type == "ver"); break;
            case "duplicate-version": claims.Add(new("ver", "2.0")); break;
            case "missing-tenant": claims.RemoveAll(value => value.Type == "tid"); break;
            case "empty-tenant": Replace(claims, "tid", Guid.Empty.ToString("D")); break;
            case "malformed-tenant": Replace(claims, "tid", "not-a-tenant-guid"); break;
            case "wrong-tenant": Replace(claims, "tid", Guid.NewGuid().ToString("D")); break;
            case "duplicate-tenant": claims.Add(new("tid", factory.Tenant.ToString("D"))); break;
            case "missing-object": claims.RemoveAll(value => value.Type == "oid"); break;
            case "empty-object": Replace(claims, "oid", Guid.Empty.ToString("D")); break;
            case "malformed-object": Replace(claims, "oid", "not-an-object-guid"); break;
            case "duplicate-object": claims.Add(new("oid", factory.ObjectId.ToString("D"))); break;
            case "missing-client": claims.RemoveAll(value => value.Type == "azp"); break;
            case "empty-client": Replace(claims, "azp", Guid.Empty.ToString("D")); break;
            case "malformed-client": Replace(claims, "azp", "not-an-application-guid"); break;
            case "duplicate-client": claims.Add(new("azp", factory.ApplicationId.ToString("D"))); break;
            case "missing-role": claims.RemoveAll(value => value.Type == "roles"); break;
            case "wrong-role": Replace(claims, "roles", "artimation.runner"); break;
            case "missing-idtyp": claims.RemoveAll(value => value.Type == "idtyp"); break;
            case "duplicate-idtyp": claims.Add(new("idtyp", "app")); break;
            case "wrong-idtyp": Replace(claims, "idtyp", "service"); break;
            case "alias-mismatch": claims.Add(new("appid", Guid.NewGuid().ToString("D"))); break;
            case "alias-malformed": claims.Add(new("appid", "not-an-application-guid")); break;
            case "duplicate-alias": claims.Add(new("appid", factory.ApplicationId.ToString("D"))); claims.Add(new("appid", factory.ApplicationId.ToString("D"))); break;
            case "human-role-namespace": claims.RemoveAll(value => value.Type == "roles"); claims.Add(new(ClaimTypes.Role, ArtimationRunnerSignedAuthenticationFactory.Role)); break;
            default: throw new InvalidOperationException("Unknown local signed-token mutation.");
        }
    }
}
