using System.Collections.Concurrent;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

internal sealed class ArtimationApprovedSourceFixture : IAsyncDisposable
{
    internal static readonly DateTime SeedUtc = new(2026, 10, 3, 12, 0, 0, DateTimeKind.Utc);
    internal Guid Target { get; } = Guid.NewGuid();
    internal Guid ForeignTarget { get; } = Guid.NewGuid();
    internal Guid DirectoryTenant { get; } = Guid.NewGuid();
    internal Guid Client { get; } = Guid.NewGuid();
    internal Guid EnterpriseApplication { get; } = Guid.NewGuid();
    internal Guid IdentityProvider { get; } = Guid.NewGuid();
    internal Guid SourceId { get; } = Guid.NewGuid();
    internal Guid SourceVersionId { get; } = Guid.NewGuid();
    internal Guid SourceToken { get; } = Guid.NewGuid();
    internal TenantDbContext Db { get; }
    internal ArtimationConnectionState Anchor { get; private set; } = null!;
    internal ArtimationConnectionVersionDescriptor AnchorVersion { get; private set; } = null!;
    internal ArtimationConnectionState Destination { get; private set; } = null!;
    internal ArtimationActorContext Actor { get; }
    internal ArtimationActorContext ProviderActor { get; }
    internal ControlScopes Control { get; }
    internal TenantScopes Tenants { get; }
    internal ArtimationConnectionExecutionAuthority Authority { get; }
    internal ArtimationConnectionSourceAdmissionService Admissions { get; }
    private readonly DbContextOptions<ArtyDbContext> _controlOptions;
    private readonly DbContextOptions<TenantDbContext> _tenantOptions;
    internal string Issuer => $"https://login.microsoftonline.com/{DirectoryTenant:D}/v2.0";
    internal const string Credential = "secretref:env:APPROVED_GRAPH_CREDENTIAL";
    internal ArtimationConnectionVersionDraft AnchorDraft => new("Commercial", "ApplicationOAuth", Credential,
        ["graph.microsoft.com", "login.microsoftonline.com"], ["User.Read.All"], ["C:/Governed"], ["HKLM/Software/Arty"],
        JsonSerializer.Serialize(new { directoryTenantId = DirectoryTenant, clientId = Client,
            downloadPolicy = new { maximumBytes = 4096, allowedExtensions = new[] { ".json" } }, region = "approved-metadata-sentinel" }));

    private ArtimationApprovedSourceFixture()
    {
        _controlOptions = new DbContextOptionsBuilder<ArtyDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options;
        _tenantOptions = new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options;
        Db = Open();
        Actor = new(Guid.NewGuid(), Target, Target, "DirectMember", null, null);
        ProviderActor = new(Guid.NewGuid(), Guid.NewGuid(), Target, "ProviderDelegated", "Operator", Guid.NewGuid());
        Control = new(_controlOptions);
        Tenants = new(new Dictionary<Guid, DbContextOptions<TenantDbContext>>
        {
            [Target] = _tenantOptions,
            [ForeignTarget] = new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options
        });
        Authority = new(Control, Tenants);
        Admissions = new(Control, Authority, new ArtimationConnectionTenantServiceFactory(Authority));
    }
    internal TenantDbContext Open() => new(_tenantOptions);
    internal ArtyDbContext OpenControl() => new(_controlOptions);
    internal ArtimationConnectionTenantService Connections(TenantDbContext? db = null) => new(db ?? Db, Authority);

    internal static async Task<ArtimationApprovedSourceFixture> CreateAsync(Action<ApplicationUserSyncSourceVersion>? configureSource = null,
        Func<ArtimationConnectionVersionDraft, ArtimationConnectionVersionDraft>? configureAnchor = null)
    {
        var f = new ArtimationApprovedSourceFixture();
        try
        {
            f.Anchor = await f.Connections().CreateAsync(new(f.Target, "approved-anchor", "microsoft.graph", f.Actor));
            f.AnchorVersion = await f.Connections().PublishVersionAsync(new(f.Anchor.Id, f.Anchor.ConcurrencyToken,
                configureAnchor?.Invoke(f.AnchorDraft) ?? f.AnchorDraft, f.Actor));
            f.Destination = await f.Connections().CreateAsync(new(f.Target, "destination", "microsoft.graph", f.Actor));
            await using var control = f.OpenControl();
            control.Organizations.AddRange(new Organization { Id = f.Target, Name = "Target", Slug = "target", CreatedAtUtc = SeedUtc },
                new Organization { Id = f.ForeignTarget, Name = "Foreign", Slug = "foreign", CreatedAtUtc = SeedUtc });
            control.OrganizationIdentityProviders.Add(new OrganizationIdentityProvider
            {
                Id = f.IdentityProvider, OrganizationId = f.Target, ProviderType = IdentityProviderType.MicrosoftEntra,
                ExternalTenantId = f.DirectoryTenant.ToString("D"), Issuer = f.Issuer, CreatedAtUtc = SeedUtc
            });
            control.ApplicationUserSyncSources.Add(new ApplicationUserSyncSource
            {
                Id = f.SourceId, TargetOrganizationId = f.Target, IdentityProviderId = f.IdentityProvider,
                EnterpriseApplicationId = f.EnterpriseApplication, CurrentVersionNumber = 1,
                ConcurrencyToken = f.SourceToken, CreatedAtUtc = SeedUtc, UpdatedAtUtc = SeedUtc
            });
            var version = f.NewSourceVersion(f.SourceId, f.SourceVersionId, 1);
            configureSource?.Invoke(version);
            control.ApplicationUserSyncSourceVersions.Add(version);
            await control.SaveChangesAsync();
            f.Db.ChangeTracker.Clear();
            return f;
        }
        catch { await f.DisposeAsync(); throw; }
    }
    internal ApplicationUserSyncSourceVersion NewSourceVersion(Guid sourceId, Guid id, int number) => new()
    {
        Id = id, SourceId = sourceId, TargetOrganizationId = Target, VersionNumber = number, IdempotencyKey = Guid.NewGuid(),
        RequestFingerprint = new string('a', 64), IsEnabled = true, ConnectionId = Anchor.Id,
        ConnectionVersionId = AnchorVersion.ConnectionVersionId, ConnectionFingerprint = AnchorVersion.Fingerprint,
        DirectoryTenantId = DirectoryTenant, AuthorityIssuer = Issuer, ServicePrincipalId = Guid.NewGuid(),
        ApplicationName = "Approved application", AssignmentRequired = true, InitialRoleId = Guid.NewGuid(),
        InitialRoleName = "Reader", RolePermissionsFingerprint = new string('b', 64),
        AssignmentPreviewCompletedAtUtc = SeedUtc, ApprovedByUserId = Actor.UserId!.Value,
        ActorOrganizationId = Target, AccessPath = "DirectMember", Reason = "Synthetic approved source", CreatedAtUtc = SeedUtc
    };
    internal async Task<ArtimationConnectionVersionDescriptor> PublishAsync()
    {
        var current = await Connections().GetAsync(Target, Destination.Id, ProviderActor);
        return await Admissions.PublishFromSourceAsync(Db, new(Target, Destination.Id, current.ConcurrencyToken,
            SourceId, SourceVersionId, ProviderActor));
    }
    internal async Task RevokeAsync(string change)
    {
        if (change is "anchor-disabled" or "anchor-version")
        {
            await using var tenant = Open();
            var connection = await Connections(tenant).GetAsync(Target, Anchor.Id, Actor);
            if (change == "anchor-disabled")
                await Connections(tenant).ChangeStatusAsync(new(Anchor.Id, connection.ConcurrencyToken, ArtimationConnectionStatuses.Disabled, Actor));
            else
                await Connections(tenant).PublishVersionAsync(new(Anchor.Id, connection.ConcurrencyToken,
                    AnchorDraft with { ApprovedScopes = ["User.Read.All", "Group.Read.All"] }, Actor));
            return;
        }
        await using var control = OpenControl();
        var source = await control.ApplicationUserSyncSources.SingleAsync(value => value.Id == SourceId);
        switch (change)
        {
            case "source-token": source.ConcurrencyToken = Guid.NewGuid(); break;
            case "restore-token": source.ConcurrencyToken = SourceToken; break;
            case "source-version": case "source-disabled":
                var version = NewSourceVersion(SourceId, Guid.NewGuid(), 2);
                version.IsEnabled = change != "source-disabled";
                control.ApplicationUserSyncSourceVersions.Add(version);
                source.CurrentVersionNumber = 2;
                source.ConcurrencyToken = Guid.NewGuid();
                break;
            case "idp-disabled":
                (await control.OrganizationIdentityProviders.SingleAsync(value => value.Id == IdentityProvider)).IsEnabled = false; break;
            case "idp-issuer":
                (await control.OrganizationIdentityProviders.SingleAsync(value => value.Id == IdentityProvider)).Issuer = "https://foreign.example.test/v2.0"; break;
            case "idp-tenant":
                (await control.OrganizationIdentityProviders.SingleAsync(value => value.Id == IdentityProvider)).ExternalTenantId = Guid.NewGuid().ToString("D"); break;
            case "organization-disabled":
                (await control.Organizations.SingleAsync(value => value.Id == Target)).IsActive = false; break;
            default: throw new ArgumentException("Unknown synthetic lifecycle change.", nameof(change));
        }
        await control.SaveChangesAsync();
    }
    public ValueTask DisposeAsync() => Db.DisposeAsync();

    internal sealed class ControlScopes(DbContextOptions<ArtyDbContext> options) : IArtimationConnectionControlPlaneScopeFactory
    {
        public Task<ArtimationConnectionControlPlaneScope> OpenAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var db = new ArtyDbContext(options);
            return Task.FromResult(new ArtimationConnectionControlPlaneScope(db, db));
        }
    }
    internal sealed class TenantScopes(IReadOnlyDictionary<Guid, DbContextOptions<TenantDbContext>> targets) : IArtimationConnectionRuntimeTenantScopeFactory
    {
        public ConcurrentQueue<Guid> OpenedTargets { get; } = new();
        public TaskCompletionSource<bool>? NextOpen { get; set; }
        public Task<ArtimationConnectionRuntimeTenantScope> OpenAsync(Guid targetOrganizationId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!targets.TryGetValue(targetOrganizationId, out var options))
                throw new ArtimationConnectionAuthorityUnavailableException();
            OpenedTargets.Enqueue(targetOrganizationId);
            NextOpen?.TrySetResult(true);
            var db = new TenantDbContext(options);
            return Task.FromResult(new ArtimationConnectionRuntimeTenantScope(db, db));
        }
    }
}