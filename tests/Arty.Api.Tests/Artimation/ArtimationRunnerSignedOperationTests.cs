using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Endpoints;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artimation;

[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationRunnerSignedOperationTests
{
    [Fact]
    public async Task Signed_real_Program_heartbeat_changes_only_own_liveness_and_rejects_stale_or_untrusted_authority_inputs()
    {
        using var factory = new ArtimationRunnerSignedAuthenticationFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        client.Timeout = TimeSpan.FromSeconds(15);
        var bearer = factory.Token();
        using var self = await ArtimationRunnerSignedAuthenticationFactory.GetAsync(client, "/api/artimation/runner/self", bearer);
        Assert.Equal(HttpStatusCode.OK, self.StatusCode);
        var original = (await self.Content.ReadFromJsonAsync<ArtimationRunnerDescriptor>())!;
        var authority = await ImmutableAuthorityAsync(factory);
        var command = new ArtimationRunnerOperationEndpoints.RunnerHeartbeatRequest(original.ConcurrencyToken,
            original.ProtocolVersion, original.ApplicationVersion, original.BuildSha256);
        var json = JsonSerializer.Serialize(command, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using var heartbeat = await PostAsync(client, bearer, json,
            $"/api/artimation/runner/heartbeat?runnerInstanceId={Guid.NewGuid():D}&targetOrganizationId={Guid.NewGuid():D}");
        Assert.Equal(HttpStatusCode.OK, heartbeat.StatusCode);
        Assert.Equal("no-store", heartbeat.Headers.CacheControl?.ToString());
        var current = (await heartbeat.Content.ReadFromJsonAsync<ArtimationRunnerDescriptor>())!;
        Assert.Equal(factory.RunnerId, current.RunnerInstanceId);
        Assert.Equal(original.Id, current.Id);
        Assert.Equal(original.RunnerType, current.RunnerType);
        Assert.Equal(original.ScopeType, current.ScopeType);
        Assert.Equal(original.ScopeOrganizationId, current.ScopeOrganizationId);
        Assert.Equal(original.AllowedCloudEnvironments, current.AllowedCloudEnvironments);
        Assert.Equal(original.ApplicationVersion, current.ApplicationVersion);
        Assert.Equal(original.BuildSha256, current.BuildSha256);
        Assert.Equal(original.ProtocolVersion, current.ProtocolVersion);
        Assert.Equal(original.MaxConcurrentJobs, current.MaxConcurrentJobs);
        Assert.Equal(original.IsEnabled, current.IsEnabled);
        Assert.NotEqual(original.ConcurrencyToken, current.ConcurrencyToken);
        Assert.True(current.LastHeartbeatAtUtc >= original.LastHeartbeatAtUtc);
        Assert.Equal(authority, await ImmutableAuthorityAsync(factory));
        var accepted = await factory.SnapshotAsync();

        using var stale = await PostAsync(client, bearer, json);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        using (var problem = JsonDocument.Parse(await stale.Content.ReadAsStringAsync()))
            Assert.Equal("artimation.runner.registration_conflict", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal(accepted, await factory.SnapshotAsync());

        var fresh = JsonSerializer.Serialize(command with { ExpectedConcurrencyToken = current.ConcurrencyToken },
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        foreach (var field in new[] { "actorOrganizationId", "targetOrganizationId", "runnerInstanceId", "scopeType",
            "scopeOrganizationId", "leaseToken", "credential", "secretReference" })
        {
            var poisoned = fresh[..^1] + ",\"" + field + "\":\"untrusted\"}";
            using var denied = await PostAsync(client, bearer, poisoned);
            Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
            Assert.Equal(accepted, await factory.SnapshotAsync());
            Assert.Equal(authority, await ImmutableAuthorityAsync(factory));
        }
        using var final = await ArtimationRunnerSignedAuthenticationFactory.GetAsync(client, "/api/artimation/runner/self", bearer);
        Assert.Equal(HttpStatusCode.OK, final.StatusCode);
        var finalRunner = (await final.Content.ReadFromJsonAsync<ArtimationRunnerDescriptor>())!;
        Assert.Equal(current.ConcurrencyToken, finalRunner.ConcurrencyToken);
        Assert.Equal(current.RunnerInstanceId, finalRunner.RunnerInstanceId);
        Assert.Equal(0, factory.MetadataRequests);
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string bearer, string json,
        string path = "/api/artimation/runner/heartbeat")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        return await client.SendAsync(request);
    }

    private static async Task<string> ImmutableAuthorityAsync(ArtimationRunnerSignedAuthenticationFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
        var bindings = await db.ArtimationRunnerWorkloadBindings.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync();
        var audits = await db.SecurityAuditEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync();
        var capacity = await db.ArtimationRunnerCapacityLeases.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync();
        var users = await db.Users.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync();
        var memberships = await db.OrganizationMemberships.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync();
        return ArtimationFingerprint.ComputeObject(new { bindings, audits, capacity, users, memberships });
    }
}