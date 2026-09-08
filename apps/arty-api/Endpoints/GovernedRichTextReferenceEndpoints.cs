using Arty.Api.Data.Tenant.RichText;
using Arty.Api.Services;

namespace Arty.Api.Endpoints;

public static class
    GovernedRichTextReferenceEndpoints
{
    public static void
        MapGovernedRichTextReferenceEndpoints(
            this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/rich-text/references")
                .RequireAuthorization();

        group.MapGet(
            "/search",
            async (
                Guid organizationId,
                string? search,
                string? targetTypes,
                Guid? currentAssessmentId,
                int? take,
                TenantDbContextResolver resolver,
                GovernedRichTextReferenceTenantService
                    service,
                CancellationToken cancellationToken) =>
                await ExecuteAsync(
                    async () =>
                    {
                        await using var db =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var result =
                            await service.SearchAsync(
                                db,
                                organizationId,
                                new
                                    GovernedRichTextReferenceSearchRequest(
                                        search,
                                        ParseTargetTypes(
                                            targetTypes),
                                        currentAssessmentId,
                                        take ?? 20),
                                cancellationToken);

                        return Results.Ok(
                            result);
                    }));

        group.MapPost(
            "/resolve",
            async (
                Guid organizationId,
                GovernedRichTextReferenceResolveRequest
                    request,
                TenantDbContextResolver resolver,
                GovernedRichTextReferenceTenantService
                    service,
                CancellationToken cancellationToken) =>
                await ExecuteAsync(
                    async () =>
                    {
                        await using var db =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.ResolveAsync(
                                db,
                                organizationId,
                                request,
                                cancellationToken));
                    }));
    }

    private static IReadOnlyList<string>?
        ParseTargetTypes(
            string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value
            .Split(
                ',',
                StringSplitOptions
                    .RemoveEmptyEntries |
                StringSplitOptions
                    .TrimEntries)
            .Distinct(
                StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static async Task<IResult>
        ExecuteAsync(
            Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (
            GovernedRichTextReferenceTenantException
                exception)
        {
            return Results.Json(
                new
                {
                    error =
                        exception.Code,
                    detail =
                        exception.Message
                },
                statusCode:
                    exception.StatusCode);
        }
        catch (UnauthorizedAccessException)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status403Forbidden,
                detail:
                    "The active security context cannot access this Organization.");
        }
    }
}