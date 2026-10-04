using System.Text.Json.Serialization;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authority;
using Arty.Application.Artimation;
using Arty.Application.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Endpoints;

public static class ArtimationConnectionEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record CreateRequest(string Key, string ServiceType);

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record ConfigurationRequest(string CloudEnvironment,
        string AuthenticationMode = ArtimationAuthenticationModes.None,
        IReadOnlyList<string>? ApprovedHosts = null, IReadOnlyList<string>? ApprovedScopes = null,
        IReadOnlyList<string>? ApprovedFileRoots = null, IReadOnlyList<string>? ApprovedRegistryRoots = null,
        string? MetadataJson = null)
    {
        public ArtimationConnectionVersionDraft ToDraft() => new(CloudEnvironment, AuthenticationMode,
            null, ApprovedHosts ?? [], ApprovedScopes ?? [], ApprovedFileRoots ?? [], ApprovedRegistryRoots ?? [], MetadataJson ?? "{}");
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record VersionRequest(Guid ExpectedConcurrencyToken, ConfigurationRequest Draft);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record ConcurrencyRequest(Guid ExpectedConcurrencyToken);

    public static void MapArtimationConnectionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/organizations/{organizationId:guid}/artimation/connections")
            .EnforceTargetOrganizationBoundary();
        group.MapGet("", ListAsync).RequirePermission(P.Connection.View);
        group.MapGet("/{connectionId:guid}", GetAsync).RequirePermission(P.Connection.View);
        group.MapGet("/{connectionId:guid}/versions", HistoryAsync).RequirePermission(P.Connection.View);
        group.MapGet("/{connectionId:guid}/versions/{versionId:guid}", GetVersionAsync).RequirePermission(P.Connection.View);
        group.MapPost("", CreateAsync).RequirePermission(P.Connection.Create);
        group.MapPost("/{connectionId:guid}/validate", ValidateAsync).RequirePermission(P.Connection.Validate);
        // Existing publication also activates its new immutable version.
        group.MapPost("/{connectionId:guid}/versions", PublishAsync)
            .RequirePermission(P.Connection.Publish).RequirePermission(P.Connection.Activate);
        group.MapPost("/{connectionId:guid}/activate", ActivateAsync).RequirePermission(P.Connection.Activate);
        group.MapPost("/{connectionId:guid}/disable", DisableAsync).RequirePermission(P.Connection.Disable);
        group.MapPost("/{connectionId:guid}/retire", RetireAsync).RequirePermission(P.Connection.Retire);
    }

    private static Task<IResult> ListAsync(Guid organizationId, int? skip, int? take, string? query, string? status,
        string? serviceType, TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [P.Connection.View], resolver, security, cancellationToken,
            async (service, actor) => await service.ListAsync(organizationId, actor, skip ?? 0, take ?? 25,
                query, status, serviceType, cancellationToken));

    private static Task<IResult> GetAsync(Guid organizationId, Guid connectionId, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [P.Connection.View], resolver, security, cancellationToken,
            async (service, actor) => await service.GetAsync(organizationId, connectionId, actor, cancellationToken));

    private static Task<IResult> HistoryAsync(Guid organizationId, Guid connectionId, int? skip, int? take,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [P.Connection.View], resolver, security, cancellationToken,
            async (service, actor) => await service.HistoryAsync(organizationId, connectionId, actor,
                skip ?? 0, take ?? 25, cancellationToken));

    private static Task<IResult> GetVersionAsync(Guid organizationId, Guid connectionId, Guid versionId,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [P.Connection.View], resolver, security, cancellationToken,
            async (service, actor) => await service.GetVersionAsync(organizationId, connectionId, versionId, actor, cancellationToken));

    private static Task<IResult> CreateAsync(Guid organizationId, CreateRequest request, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [P.Connection.Create], resolver, security, cancellationToken,
            async (service, actor) => await service.CreateAsync(new(organizationId, request.Key, request.ServiceType, actor), cancellationToken));

    private static Task<IResult> ValidateAsync(Guid organizationId, Guid connectionId, ConfigurationRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [P.Connection.Validate], resolver, security, cancellationToken,
            async (service, actor) => await service.ValidateConfigurationAsync(organizationId, connectionId,
                request.ToDraft(), actor, cancellationToken));

    private static Task<IResult> PublishAsync(Guid organizationId, Guid connectionId, VersionRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [P.Connection.Publish, P.Connection.Activate], resolver, security, cancellationToken,
            async (service, actor) => await service.PublishPublicVersionAsync(organizationId,
                new(connectionId, request.ExpectedConcurrencyToken, RequireDraft(request), actor), cancellationToken));

    private static ArtimationConnectionVersionDraft RequireDraft(VersionRequest request) =>
        request.Draft?.ToDraft() ?? throw new ArtimationValidationException("artimation.connection.draft.required", "Connection draft is required.");
    private static Task<IResult> ActivateAsync(Guid organizationId, Guid connectionId, ConcurrencyRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        ChangeStatusAsync(organizationId, connectionId, request, P.Connection.Activate, ArtimationConnectionStatuses.Active,
            resolver, security, cancellationToken);
    private static Task<IResult> DisableAsync(Guid organizationId, Guid connectionId, ConcurrencyRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        ChangeStatusAsync(organizationId, connectionId, request, P.Connection.Disable, ArtimationConnectionStatuses.Disabled,
            resolver, security, cancellationToken);
    private static Task<IResult> RetireAsync(Guid organizationId, Guid connectionId, ConcurrencyRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        ChangeStatusAsync(organizationId, connectionId, request, P.Connection.Retire, ArtimationConnectionStatuses.Retired,
            resolver, security, cancellationToken);

    private static Task<IResult> ChangeStatusAsync(Guid organizationId, Guid connectionId, ConcurrencyRequest request,
        string permission, string status, TenantDbContextResolver resolver, ICurrentSecurityContext security,
        CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [permission], resolver, security, cancellationToken, async (service, actor) =>
        {
            _ = await service.GetAsync(organizationId, connectionId, actor, cancellationToken);
            return await service.ChangeStatusAsync(new(connectionId, request.ExpectedConcurrencyToken, status, actor), cancellationToken);
        });

    private static async Task<IResult> WithServiceAsync(Guid organizationId, string[] permissions,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken,
        Func<ArtimationConnectionTenantService, ArtimationActorContext, Task<object>> operation)
    {
        try
        {
            var actor = ArtimationConnectionAuthority.Require(await security.GetCurrentAsync(cancellationToken), organizationId, permissions);
            await using var db = await resolver.CreateAsync(organizationId, cancellationToken);
            return Results.Ok(await operation(new(db), actor));
        }
        catch (UnauthorizedAccessException) { return Problem(403, "forbidden"); }
        catch (ArtimationNotFoundException) { return Problem(404, "not_found"); }
        catch (ArtimationConcurrencyException) { return Problem(409, "concurrency"); }
        catch (ArtimationPolicyException) { return Problem(409, "policy"); }
        catch (ArtimationValidationException) { return Problem(400, "invalid"); }
        catch (OrganizationDataAuthorityUnavailableException) { return Problem(503, "authority_unavailable"); }
    }
    private static IResult Problem(int status, string code) => Results.Problem(statusCode: status,
        title: "artimation.connection." + code,
        detail: "Connection operation is unavailable or invalid in this Target Organization or source configuration context.");
}
