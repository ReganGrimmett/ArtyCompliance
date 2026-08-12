using Arty.Api.Authorization;
using Arty.Api.Data;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class OrganizationsEndpoints
{
    public static void MapOrganizationsEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/organizations");

        group.MapGet("", async (
            ArtyDbContext db,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        {
            var current =
                await securityContext.GetCurrentAsync(cancellationToken);

            if (current is null)
            {
                return Results.Unauthorized();
            }

            var organizations =
                await db.Organizations
                    .AsNoTracking()
                    .Where(x =>
                        x.Id == current.TargetOrganizationId)
                    .ToListAsync(cancellationToken);

            return Results.Ok(organizations);
        })
        .RequirePermission(ArtyPermissions.Organization.View);

        group.MapGet("/{id:guid}", async (
            Guid id,
            ArtyDbContext db,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        {
            var current =
                await securityContext.GetCurrentAsync(cancellationToken);

            if (current is null)
            {
                return Results.Unauthorized();
            }

            if (id != current.TargetOrganizationId)
            {
                return Results.NotFound();
            }

            var organization =
                await db.Organizations
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.Id == id,
                        cancellationToken);

            return organization is null
                ? Results.NotFound()
                : Results.Ok(organization);
        })
        .RequirePermission(ArtyPermissions.Organization.View);
    }
}
