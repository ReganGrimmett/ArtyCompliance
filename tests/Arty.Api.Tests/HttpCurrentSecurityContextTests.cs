using System.Security.Claims;
using Arty.Api.Data;
using Arty.Api.Services.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Security;

public sealed class HttpCurrentSecurityContextTests
{
    [Fact]
    public async Task GetCurrentAsync_LegacyOrganizationIdWithoutTargetOrganizationId_ReturnsNull()
    {
        await using var db = CreateDb();

        var principal =
            CreatePrincipal(
                new Claim(
                    ClaimTypes.NameIdentifier,
                    Guid.NewGuid().ToString()),
                new Claim(
                    "organizationId",
                    Guid.NewGuid().ToString()),
                new Claim(
                    "accessPath",
                    "DirectMember"));

        var service =
            CreateService(
                db,
                principal);

        var context =
            await service.GetCurrentAsync();

        Assert.Null(context);
    }

    [Fact]
    public async Task GetCurrentAsync_TargetOrganizationWithoutAccessPath_ReturnsNull()
    {
        await using var db = CreateDb();

        var principal =
            CreatePrincipal(
                new Claim(
                    ClaimTypes.NameIdentifier,
                    Guid.NewGuid().ToString()),
                new Claim(
                    "targetOrganizationId",
                    Guid.NewGuid().ToString()));

        var service =
            CreateService(
                db,
                principal);

        var context =
            await service.GetCurrentAsync();

        Assert.Null(context);
    }

    private static HttpCurrentSecurityContext CreateService(
        ArtyDbContext db,
        ClaimsPrincipal principal)
    {
        var httpContext =
            new DefaultHttpContext
            {
                User = principal
            };

        var accessor =
            new HttpContextAccessor
            {
                HttpContext = httpContext
            };

        return new HttpCurrentSecurityContext(
            accessor,
            db);
    }

    private static ClaimsPrincipal CreatePrincipal(
        params Claim[] claims)
    {
        var identity =
            new ClaimsIdentity(
                claims,
                authenticationType: "Test");

        return new ClaimsPrincipal(identity);
    }

    private static ArtyDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new ArtyDbContext(options);
    }
}
