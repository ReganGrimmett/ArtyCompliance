namespace Arty.Api.Endpoints;

public static class TagEndpoints
{
    public static void MapTagEndpoints(
        this WebApplication app)
    {
        app.MapGet(
            "/api/organizations/{organizationId:guid}/tags",
            async (
                Guid organizationId,
                Arty.Api.Services.Tags.TagTenantService service,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(
                    await service.GetAsync(
                        organizationId,
                        cancellationToken));
            })
            .RequireAuthorization();
    }
}
