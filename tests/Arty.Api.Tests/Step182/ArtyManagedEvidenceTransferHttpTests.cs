using System.Net;
using Arty.Api.Data;
using Arty.Api.Endpoints;
using Arty.Api.Services.Authority;
using Arty.Api.Services.Storage;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Arty.Api.Tests.Step182;

public sealed partial class ArtyManagedEvidenceStorageTests
{
    [Theory]
    [InlineData("missing-get")]
    [InlineData("missing-put")]
    [InlineData("tampered")]
    [InlineData("duplicate")]
    [InlineData("wrong-operation")]
    [InlineData("insecure-transport")]
    public async Task Transfer_http_pipeline_rejects_untrusted_capabilities_without_binary_effects(string condition)
    {
        using var f=new Fixture();
        var builder=WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName="Testing" });
        builder.Logging.ClearProviders();builder.WebHost.UseTestServer();
        await using var control=new ArtyDbContext(new DbContextOptionsBuilder<ArtyDbContext>().UseInMemoryDatabase("transfer-"+Guid.NewGuid()).Options);
        builder.Services.AddSingleton(f.Backend);
        builder.Services.AddSingleton(new OrganizationStorageBindingResolver(control,new OrganizationDataAuthorityResolver(control)));
        await using var app=builder.Build();app.MapArtyManagedEvidenceTransfers();await app.StartAsync();
        using var client=app.GetTestClient();client.BaseAddress=new Uri(condition=="insecure-transport"?"http://localhost:7058/":"https://localhost:7058/");
        f.Session=await f.Backend.BeginAsync(f.Binding,f.Request());
        var authorization=await f.Backend.AuthorizePartAsync(f.Binding,f.Part());
        var method=condition is "missing-get" or "wrong-operation"?HttpMethod.Get:HttpMethod.Put;
        using var request=new HttpRequestMessage(method,ArtyManagedArtifactObjectStorageBackend.TransferRoute);
        if(method==HttpMethod.Put)request.Content=new ByteArrayContent(f.Bytes);
        if(condition is not ("missing-get" or "missing-put"))
        {
            var capability=authorization.RequiredHeaders[ArtyManagedArtifactObjectStorageBackend.CapabilityHeader];
            if(condition=="tampered")capability="invalid";
            request.Headers.Add(ArtyManagedArtifactObjectStorageBackend.CapabilityHeader,capability);
            if(condition=="duplicate")request.Headers.Add(ArtyManagedArtifactObjectStorageBackend.CapabilityHeader,capability);
        }
        using var response=await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);
        Assert.Contains("no-store",response.Headers.CacheControl!.ToString());
        Assert.Equal("nosniff",Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Empty(Directory.EnumerateFiles(f.Root,"*.blob",SearchOption.AllDirectories));
        Assert.Empty(Directory.EnumerateFiles(f.Root,"*.part-*",SearchOption.AllDirectories));
        Assert.Empty(await control.OrganizationStorageBindings.ToArrayAsync());
        await app.StopAsync();
    }
}
