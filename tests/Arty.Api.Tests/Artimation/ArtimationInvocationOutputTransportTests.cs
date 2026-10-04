using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Arty.Api.Tests.Artimation;

[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationInvocationOutputTransportTests
{
    [Theory]
    [InlineData("begin")]
    [InlineData("stage/state")]
    [InlineData("stage/parts/1/authorize")]
    [InlineData("stage/parts/1/record")]
    [InlineData("stage/complete")]
    [InlineData("stage/abort")]
    public async Task Output_routes_reject_human_identity_before_target_database_access(string operation)
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        f.Tenants.RequestedTargets.Clear();
        using var response=await f.PostAsync(Path(operation),token:f.HumanToken);
        Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
        Assert.Empty(f.Tenants.RequestedTargets);
    }
    [Theory]
    [InlineData("targetOrganizationId")]
    [InlineData("storageObjectKey")]
    [InlineData("fileName")]
    [InlineData("contentType")]
    [InlineData("sourceMetadataJson")]
    public async Task Output_begin_rejects_caller_policy_or_storage_substitution_before_service_access(string field)
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        f.Tenants.RequestedTargets.Clear();
        var body=JsonSerializer.Serialize(new { f.Body.LeaseToken,f.Body.ProtocolVersion,f.Body.ApplicationVersion,f.Body.BuildSha256,
            OutputKey="users",FileSizeBytes=10,Sha256Hex=new string('a',64),ObservedAtUtc=DateTime.UtcNow });
        body=body[..^1]+",\""+field+"\":\"untrusted-substitution\"}";
        using var request=new HttpRequestMessage(HttpMethod.Post,f.Route(Path("begin"))) { Content=new StringContent(body,Encoding.UTF8,"application/json") };
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",f.Authentication.Token());
        using var response=await f.Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode); Assert.Empty(f.Tenants.RequestedTargets);
    }
    [Fact]
    public async Task Output_begin_bounds_body_before_json_binding_and_service_access()
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        f.Tenants.RequestedTargets.Clear();
        using var request=new HttpRequestMessage(HttpMethod.Post,f.Route(Path("begin"))) { Content=new StringContent(new string('x',32769),Encoding.UTF8,"application/json") };
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",f.Authentication.Token());
        using var response=await f.Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge,response.StatusCode); Assert.Empty(f.Tenants.RequestedTargets);
    }
    private static string Path(string operation)=>"invocations/"+Guid.NewGuid().ToString("D")+"/outputs/"+operation.Replace("stage",Guid.NewGuid().ToString("D"),StringComparison.Ordinal);
}