using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Contracts.Organizations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services;

public class OrganizationProvisioningService
    : IOrganizationProvisioningService
{
    private readonly ArtyDbContext _context;


    public OrganizationProvisioningService(
        ArtyDbContext context)
    {
        _context = context;
    }


    public async Task<OrganizationResponse> CreateAsync(
        string userId,
        CreateOrganizationRequest request,
        CancellationToken cancellationToken = default)
    {
        var existingMembership =
        await _context.OrganizationMemberships
            .AsNoTracking()
            .AnyAsync(
                x => x.UserId == userId,
                cancellationToken);

    if (existingMembership)
    {
        throw new InvalidOperationException(
            "Organization bootstrap is only available to users without an organization membership.");
    }


    var existingOrganization =
            await _context.Organizations
                .AnyAsync(
                    x => x.Slug == request.Slug,
                    cancellationToken);


        if (existingOrganization)
        {
            throw new Exception(
                "Organization slug already exists.");
        }


        var ownerRole =
            await _context.ArtyRoles
                .FirstAsync(
                    x => x.Id == Guid.Parse(
                        "11111111-1111-1111-1111-111111111111"),
                    cancellationToken);


        if (ownerRole == null)
        {
            throw new Exception(
                "Owner role has not been configured.");
        }


        var organization = new Organization
        {
            Name = request.Name,
            Slug = request.Slug,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };


        _context.Organizations.Add(organization);


        var membership = new OrganizationMembership
        {
            UserId = userId,
            OrganizationId = organization.Id,
            RoleId = ownerRole.Id,
            CreatedAtUtc = DateTime.UtcNow
        };


        _context.OrganizationMemberships.Add(membership);


        await _context.SaveChangesAsync(
            cancellationToken);


        return new OrganizationResponse
        {
            Id = organization.Id,
            Name = organization.Name,
            Slug = organization.Slug,
            Role = ownerRole.Name
        };
    }
}
