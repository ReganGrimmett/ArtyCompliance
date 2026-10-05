using System.Text.Json.Serialization;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant;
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

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record SourceRequest(Guid SourceId, Guid SourceVersionId);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record FromSourceRequest(Guid ExpectedConcurrencyToken, Guid SourceId, Guid SourceVersionId);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record MicrosoftBrowserRequest(Guid ExpectedConcurrencyToken,string ValidatedConfigurationFingerprint);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record MicrosoftBrowserValidationRequest;
    public static void MapArtimationConnectionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/organizations/{organizationId:guid}/artimation/connections")
            .EnforceTargetOrganizationBoundary();
        group.MapGet("", ListAsync).RequirePermission(P.Connection.View);
        group.MapGet("/capabilities", (Guid organizationId, TenantDbContextResolver resolver,
            ICurrentSecurityContext security, CancellationToken ct) =>
            WithTenantAsync(organizationId, [P.Connection.View], resolver, security, ct, (_, _) =>
                Task.FromResult<object>(new {
                    TargetOrganizationId = organizationId,
                    CloudEnvironments = Arty.Application.Technologies.TechnologyCloudEnvironments.All.Order().ToArray(),
                    PublicAuthenticationMode = ArtimationAuthenticationModes.None,
                    MicrosoftBrowserProfileAvailable = true,
                    Statuses = new[] { ArtimationConnectionStatuses.Draft, ArtimationConnectionStatuses.Active,
                        ArtimationConnectionStatuses.Disabled, ArtimationConnectionStatuses.Retired }
                }))).RequirePermission(P.Connection.View);
        group.MapGet("/sources", SourcesAsync).RequirePermission(P.Connection.View);
        group.MapPost("/{connectionId:guid}/validate-source", ValidateSourceAsync).RequirePermission(P.Connection.Validate);
        group.MapPost("/{connectionId:guid}/versions/from-source", PublishFromSourceAsync)
            .RequirePermission(P.Connection.Publish).RequirePermission(P.Connection.Activate);
        group.MapPost("/{connectionId:guid}/validate-microsoft-browser",ValidateMicrosoftBrowserAsync).RequirePermission(P.Connection.Validate);
        group.MapPost("/{connectionId:guid}/versions/microsoft-browser",PublishMicrosoftBrowserAsync).RequirePermission(P.Connection.Publish).RequirePermission(P.Connection.Activate);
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
        string? serviceType, TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtimationConnectionTenantServiceFactory connections, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [P.Connection.View], resolver, security, connections, cancellationToken,
            async (service, actor) => await service.ListAsync(organizationId, actor, skip ?? 0, take ?? 25,
                query, status, serviceType, cancellationToken));

    private static Task<IResult> GetAsync(Guid organizationId, Guid connectionId, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, IArtimationConnectionTenantServiceFactory connections, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [P.Connection.View], resolver, security, connections, cancellationToken,
            async (service, actor) => await service.GetAsync(organizationId, connectionId, actor, cancellationToken));

    private static Task<IResult> HistoryAsync(Guid organizationId, Guid connectionId, int? skip, int? take,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtimationConnectionTenantServiceFactory connections, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [P.Connection.View], resolver, security, connections, cancellationToken,
            async (service, actor) => await service.HistoryAsync(organizationId, connectionId, actor,
                skip ?? 0, take ?? 25, cancellationToken));

    private static Task<IResult> GetVersionAsync(Guid organizationId, Guid connectionId, Guid versionId,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtimationConnectionTenantServiceFactory connections, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [P.Connection.View], resolver, security, connections, cancellationToken,
            async (service, actor) => await service.GetVersionAsync(organizationId, connectionId, versionId, actor, cancellationToken));

    private static Task<IResult> CreateAsync(Guid organizationId, CreateRequest request, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, IArtimationConnectionTenantServiceFactory connections, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [P.Connection.Create], resolver, security, connections, cancellationToken,
            async (service, actor) => await service.CreateAsync(new(organizationId, request.Key, request.ServiceType, actor), cancellationToken));

    private static Task<IResult> ValidateAsync(Guid organizationId, Guid connectionId, ConfigurationRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtimationConnectionTenantServiceFactory connections, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [P.Connection.Validate], resolver, security, connections, cancellationToken,
            async (service, actor) => await service.ValidateConfigurationAsync(organizationId, connectionId,
                request.ToDraft(), actor, cancellationToken));

    private static Task<IResult> PublishAsync(Guid organizationId, Guid connectionId, VersionRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtimationConnectionTenantServiceFactory connections, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [P.Connection.Publish, P.Connection.Activate], resolver, security, connections, cancellationToken,
            async (service, actor) => await service.PublishPublicVersionAsync(organizationId,
                new(connectionId, request.ExpectedConcurrencyToken, RequireDraft(request), actor), cancellationToken));

    private static ArtimationConnectionVersionDraft RequireDraft(VersionRequest request) =>
        request.Draft?.ToDraft() ?? throw new ArtimationValidationException("artimation.connection.draft.required", "Connection draft is required.");
    private static Task<IResult> ActivateAsync(Guid organizationId, Guid connectionId, ConcurrencyRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtimationConnectionTenantServiceFactory connections, CancellationToken cancellationToken) =>
        ChangeStatusAsync(organizationId, connectionId, request, P.Connection.Activate, ArtimationConnectionStatuses.Active,
            resolver, security, connections, cancellationToken);
    private static Task<IResult> DisableAsync(Guid organizationId, Guid connectionId, ConcurrencyRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtimationConnectionTenantServiceFactory connections, CancellationToken cancellationToken) =>
        ChangeStatusAsync(organizationId, connectionId, request, P.Connection.Disable, ArtimationConnectionStatuses.Disabled,
            resolver, security, connections, cancellationToken);
    private static Task<IResult> RetireAsync(Guid organizationId, Guid connectionId, ConcurrencyRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtimationConnectionTenantServiceFactory connections, CancellationToken cancellationToken) =>
        ChangeStatusAsync(organizationId, connectionId, request, P.Connection.Retire, ArtimationConnectionStatuses.Retired,
            resolver, security, connections, cancellationToken);

    private static Task<IResult> ChangeStatusAsync(Guid organizationId, Guid connectionId, ConcurrencyRequest request,
        string permission, string status, TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtimationConnectionTenantServiceFactory connections, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, [permission], resolver, security, connections, cancellationToken, async (service, actor) =>
        {
            _ = await service.GetAsync(organizationId, connectionId, actor, cancellationToken);
            return await service.ChangeStatusAsync(new(connectionId, request.ExpectedConcurrencyToken, status, actor), cancellationToken);
        });

    private static Task<IResult> SourcesAsync(Guid organizationId, int? skip, int? take,
        TenantDbContextResolver resolver, ICurrentSecurityContext security,
        ArtimationConnectionSourceAdmissionService sources, CancellationToken cancellationToken) =>
        WithTenantAsync(organizationId, [P.Connection.View], resolver, security, cancellationToken,
            async (db, actor) => await sources.ListSourcesAsync(db, organizationId, actor,
                skip ?? 0, take ?? 25, cancellationToken));

    private static Task<IResult> ValidateSourceAsync(Guid organizationId, Guid connectionId, SourceRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security,
        ArtimationConnectionSourceAdmissionService sources, CancellationToken cancellationToken) =>
        WithTenantAsync(organizationId, [P.Connection.Validate], resolver, security, cancellationToken,
            async (db, actor) => await sources.ValidateSourceAsync(db, organizationId, connectionId,
                request.SourceId, request.SourceVersionId, actor, cancellationToken));

    private static Task<IResult> PublishFromSourceAsync(Guid organizationId, Guid connectionId, FromSourceRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security,
        ArtimationConnectionSourceAdmissionService sources, CancellationToken cancellationToken) =>
        WithTenantAsync(organizationId, [P.Connection.Publish, P.Connection.Activate], resolver, security, cancellationToken,
            async (db, actor) => await sources.PublishFromSourceAsync(db,
                new(organizationId, connectionId, request.ExpectedConcurrencyToken, request.SourceId,
                    request.SourceVersionId, actor), cancellationToken));

    private static Task<IResult> ValidateMicrosoftBrowserAsync(Guid organizationId,Guid connectionId,MicrosoftBrowserValidationRequest request,TenantDbContextResolver resolver,
        ICurrentSecurityContext security,ArtimationMicrosoftBrowserConnectionService service,CancellationToken ct)=>
        WithTenantAsync(organizationId,[P.Connection.Validate],resolver,security,ct,async(db,actor)=>await service.ValidateAsync(db,organizationId,connectionId,actor,ct));
    private static Task<IResult> PublishMicrosoftBrowserAsync(Guid organizationId,Guid connectionId,MicrosoftBrowserRequest request,TenantDbContextResolver resolver,
        ICurrentSecurityContext security,ArtimationMicrosoftBrowserConnectionService service,CancellationToken ct)=>
        WithTenantAsync(organizationId,[P.Connection.Publish,P.Connection.Activate],resolver,security,ct,
            async(db,actor)=>await service.PublishAsync(db,organizationId,connectionId,request.ExpectedConcurrencyToken,request.ValidatedConfigurationFingerprint,actor,ct));
    private static Task<IResult> WithServiceAsync(Guid organizationId, string[] permissions,
        TenantDbContextResolver resolver, ICurrentSecurityContext security,
        IArtimationConnectionTenantServiceFactory connections, CancellationToken cancellationToken,
        Func<ArtimationConnectionTenantService, ArtimationActorContext, Task<object>> operation) =>
        WithTenantAsync(organizationId, permissions, resolver, security, cancellationToken,
            (db, actor) => operation(connections.Create(db), actor));

    private static async Task<IResult> WithTenantAsync(Guid organizationId, string[] permissions,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken,
        Func<TenantDbContext, ArtimationActorContext, Task<object>> operation)
    {
        try
        {
            var actor = ArtimationConnectionAuthority.Require(await security.GetCurrentAsync(cancellationToken), organizationId, permissions);
            await using var db = await resolver.CreateAsync(organizationId, cancellationToken);
            return Results.Ok(await operation(db, actor));
        }
        catch (UnauthorizedAccessException) { return Problem(403, "forbidden"); }
        catch (ArtimationNotFoundException) { return Problem(404, "not_found"); }
        catch (ArtimationConcurrencyException) { return Problem(409, "concurrency"); }
        catch (ArtimationPolicyException) { return Problem(409, "policy"); }
        catch (ArtimationValidationException) { return Problem(400, "invalid"); }
        catch (OrganizationDataAuthorityUnavailableException) { return Problem(503, "authority_unavailable"); }
        catch (ArtimationConnectionAuthorityUnavailableException) { return Problem(503, "source.authority_unavailable"); }
    }
    private static IResult Problem(int status, string code) => Results.Problem(statusCode: status,
        title: "artimation.connection." + code,
        detail: "Connection operation is unavailable or invalid in this Target Organization or source configuration context.");
}
