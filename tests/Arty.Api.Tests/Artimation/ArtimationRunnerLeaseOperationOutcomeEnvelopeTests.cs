using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationRunnerLeaseOperationOutcomeEnvelopeTests
{
    private const int DefaultEnvelopeBytes = 6 * 65536 + 131072;

    [Fact]
    public async Task Supported_canonical_output_with_heavy_JSON_string_escaping_survives_transport_and_preserves_journal_limit()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        var action = await f.StartAndAdmitAsync();
        var outputs = ArtimationInvocationRules.CanonicalObject(JsonSerializer.Serialize(new
            { result = new { items = Enumerable.Repeat(string.Empty, 18000).ToArray() } }), 65536);
        Assert.True(Encoding.UTF8.GetByteCount(outputs) < 65536);
        var envelope = f.Outcome(action, outputs: outputs);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(envelope, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.True(bytes.Length > 131072); Assert.True(bytes.Length <= DefaultEnvelopeBytes);
        using var accepted = await f.PostAsync($"invocations/{action.Request.InvocationId:D}/outcome", envelope);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        await using var db = f.OpenTenant();
        var invocation = await db.ArtimationActionInvocations.AsNoTracking().SingleAsync();
        Assert.Equal(ArtimationInvocationStates.Succeeded, invocation.State); Assert.Equal(outputs, invocation.OutputsJson);
        Assert.Equal(2, await db.ArtimationInvocationEvents.CountAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Outcome_envelope_over_derived_limit_is_rejected_before_JSON_binding_or_target_open(bool unknownLength)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        var before = await f.SnapshotAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, f.Route($"invocations/{Guid.NewGuid():D}/outcome"))
        { Content = unknownLength ? new UnknownLengthJson(new string(' ', DefaultEnvelopeBytes + 1))
            : new StringContent(new string(' ', DefaultEnvelopeBytes + 1), Encoding.UTF8, "application/json") };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", f.Authentication.Token());
        using var denied = await f.Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, denied.StatusCode); Assert.True(denied.Headers.CacheControl?.NoStore);
        Assert.Empty(f.Tenants.RequestedTargets); Assert.Equal(before, await f.SnapshotAsync());
    }

    private sealed class UnknownLengthJson(string body) : HttpContent
    {
        private readonly byte[] _bytes = Encoding.UTF8.GetBytes(body);
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => stream.WriteAsync(_bytes).AsTask();
        protected override bool TryComputeLength(out long length) { length = 0; return false; }
    }
}