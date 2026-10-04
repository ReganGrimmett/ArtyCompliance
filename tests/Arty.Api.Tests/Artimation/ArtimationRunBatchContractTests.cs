using System.Text.Json;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunBatchContractTests
{
    [Theory]
    [InlineData("", "POST")][InlineData("/{batchId:guid}","GET")][InlineData("/{batchId:guid}/cancel","POST")]
    public void BatchEndpointsRequireOwnerBulkPermissionAndTargetBoundary(string suffix,string method)
    {
        using var factory=new WebApplicationFactory<Program>();using var client=factory.CreateClient();
        var endpoint=Assert.Single(factory.Services.GetServices<EndpointDataSource>().SelectMany(x=>x.Endpoints).OfType<RouteEndpoint>(),
            x=>x.RoutePattern.RawText?.TrimEnd('/')==("/api/organizations/{organizationId:guid}/artimation/batches"+suffix).TrimEnd('/'));
        Assert.Contains(ArtyPermissions.Artimation.Collection.BulkCollect,endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(x=>x.Policy));
        Assert.Equal(new[]{method},endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods);
    }
    [Theory]
    [InlineData("initialVariablesJson")][InlineData("actorOrganizationId")][InlineData("accessGrantId")][InlineData("permissions")]
    [InlineData("database")][InlineData("credential")]
    public void BatchWireSelectionCannotSupplyPrivateVariablesOrAuthority(string field)
    {
        var options=new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Assert.Throws<JsonException>(()=>JsonSerializer.Deserialize<ArtimationRunBatchEndpoints.ItemRequest>("{\""+field+"\":\"forged\"}",options));
    }
    [Theory]
    [InlineData(0)][InlineData(101)]
    public void BatchInputsAreBounded(int count)
    {
        var items=Enumerable.Range(0,count).Select(_=>new ArtimationRunBatchSelection(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid())).ToArray();
        Assert.Throws<Arty.Api.Data.Tenant.Artimation.ArtimationRunAdmissionException>(()=>ArtimationRunBatchRules.RequireRequest(new("key",items)));
    }
    [Fact]
    public void DuplicateTargetSelectionsCannotCreateMultipleChildContexts()
    {
        var selection=new ArtimationRunBatchSelection(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid());
        Assert.Throws<Arty.Api.Data.Tenant.Artimation.ArtimationRunAdmissionException>(()=>ArtimationRunBatchRules.RequireRequest(new("key",new[]{selection,selection})));
    }
}
