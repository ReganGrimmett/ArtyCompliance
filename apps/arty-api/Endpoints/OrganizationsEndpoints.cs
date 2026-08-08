using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Arty.Api.Services;

namespace Arty.Api.Endpoints;

public static class OrganizationsEndpoints
{
    public static void MapOrganizationsEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/organizations");

        group.MapGet("", async (ArtyDbContext db) =>
        {
            var organizations = await db.Organizations
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .ToListAsync();

            return Results.Ok(organizations);
        });

        group.MapGet("/{id:guid}", async (Guid id, ArtyDbContext db) =>
        {
            var organization = await db.Organizations
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            return organization is null
                ? Results.NotFound()
                : Results.Ok(organization);
        });

        group.MapPost("", async (
            CreateOrganizationRequest request,
            ArtyDbContext db,
            TenantProvisioningService tenantProvisioningService) =>
        {
            var name = request.Name.Trim();
            var slug = request.Slug.Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(name))
            {
                return Results.BadRequest(new
                {
                    error = "Organization name is required."
                });
            }

            if (string.IsNullOrWhiteSpace(slug))
            {
                return Results.BadRequest(new
                {
                    error = "Organization slug is required."
                });
            }

            var exists = await db.Organizations
                .AnyAsync(x => x.Slug == slug);

            if (exists)
            {
                return Results.Conflict(new
                {
                    error = "An organization with this slug already exists."
                });
            }

            var organization = new Organization
            {
                Name = name,
                Slug = slug
            };

            db.Organizations.Add(organization);

await db.SaveChangesAsync();

var tenantDatabase =
    await tenantProvisioningService.ProvisionAsync(organization);

return Results.Created(
    $"/api/organizations/{organization.Id}",
    new
    {
        organization.Id,
        organization.Name,
        organization.Slug,
        organization.IsActive,
        organization.CreatedAtUtc,

        TenantDatabase = new
        {
            tenantDatabase.Id,
            tenantDatabase.DatabaseName,
            tenantDatabase.ServerHost,
            tenantDatabase.ProvisioningStatus
        }
    });
        });
    }
}

public record CreateOrganizationRequest(
    string Name,
    string Slug);