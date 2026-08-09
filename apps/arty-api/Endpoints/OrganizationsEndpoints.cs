using Arty.Api.Authorization;
using Arty.Api.Data;
using Arty.Api.Services;
using Arty.Contracts.Organizations;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Arty.Api.Endpoints;

public static class OrganizationsEndpoints
{
    public static void MapOrganizationsEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/organizations");


        group.MapGet("", async (
            ArtyDbContext db) =>
        {
            var organizations =
                await db.Organizations
                    .AsNoTracking()
                    .OrderBy(x => x.Name)
                    .ToListAsync();

            return Results.Ok(organizations);
        })
        .RequirePermission("organization.view");



        group.MapGet("/{id:guid}", async (
            Guid id,
            ArtyDbContext db) =>
        {
            var organization =
                await db.Organizations
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.Id == id);


            return organization is null
                ? Results.NotFound()
                : Results.Ok(organization);
        })
        .RequirePermission("organization.view");



        group.MapPost("",
            async (
                CreateOrganizationRequest request,
                HttpContext httpContext,
                IOrganizationProvisioningService provisioningService,
                CancellationToken cancellationToken) =>
            {
                var userId =
                    httpContext.User.FindFirstValue(
                        ClaimTypes.NameIdentifier);


                if (string.IsNullOrWhiteSpace(userId))
                {
                    return Results.Unauthorized();
                }


                var organization =
                    await provisioningService.CreateAsync(
                        userId,
                        request,
                        cancellationToken);


                return Results.Created(
                    $"/api/organizations/{organization.Id}",
                    organization);
            })
        .RequirePermission("organization.manage");
    }
}