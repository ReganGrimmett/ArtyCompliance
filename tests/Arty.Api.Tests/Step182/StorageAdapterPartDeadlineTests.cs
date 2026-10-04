using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Services.Deployment;
using Arty.Api.Services.Secrets;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Deployment;
using Microsoft.Extensions.Configuration;

namespace Arty.Api.Tests.Step182;

public sealed class StorageAdapterPartDeadlineTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Original_deadline_is_sent_and_excessive_actual_capability_expiry_is_rejected(bool excessive)
    {
        var target = Guid.NewGuid(); var deadline = DateTime.UtcNow.AddMinutes(5);
        var actual = deadline.AddSeconds(excessive ? 1 : -1);
        using var wire = new Wire(actual);
        var profile = new DeploymentRuntimeProfile(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["Arty:Deployment:AllowedStorageAdapterHosts"] = "adapter.example.test" }).Build());
        var backend = new RemoteArtifactObjectStorageBackend(wire, new SyntheticSecret(), profile);
        var binding = new ResolvedOrganizationStorageBinding(Guid.NewGuid(), target, "original", "Hosted",
            ArtifactStorageProviderKinds.RemoteAdapter, "https://adapter.example.test/", "synthetic-ref",
            new[] { "objects.example.test" }, "synthetic", OrganizationStorageBindingStates.Validated);
        var request = new ArtifactObjectStoragePartRequest(target, Guid.NewGuid(), "original-provider", "synthetic/object", 1, 10)
            { MaximumExpiresAtUtc = deadline };
        if (excessive)
            await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => backend.AuthorizePartAsync(binding, request));
        else
        {
            var response = await backend.AuthorizePartAsync(binding, request);
            Assert.Equal(actual, response.ExpiresAtUtc);
        }
        Assert.Equal(deadline, wire.RequestedDeadline); Assert.Equal(target, wire.Target); Assert.Equal(1, wire.Calls);
    }

    private sealed class SyntheticSecret : ISecretReferenceResolver
    {
        public Task<string> ResolveAsync(string reference, CancellationToken cancellationToken = default)
        { Assert.Equal("synthetic-ref", reference); return Task.FromResult("synthetic-contract-only"); }
    }
    private sealed class Wire(DateTime expiry) : HttpMessageHandler, IHttpClientFactory
    {
        public DateTime RequestedDeadline { get; private set; }
        public Guid Target { get; private set; }
        public int Calls { get; private set; }
        public HttpClient CreateClient(string name) { Assert.Equal("ArtyStorageAdapter", name); return new(this, false); }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++; Assert.Equal("https://adapter.example.test/v1/sessions/authorize-part", request.RequestUri!.AbsoluteUri);
            using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            RequestedDeadline = json.RootElement.GetProperty("maximumExpiresAtUtc").GetDateTime();
            Target = json.RootElement.GetProperty("organizationId").GetGuid();
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(new ArtifactObjectStoragePartDestination(
                "https://objects.example.test/synthetic?sig=synthetic", expiry, new Dictionary<string, string>())) };
        }
    }
}