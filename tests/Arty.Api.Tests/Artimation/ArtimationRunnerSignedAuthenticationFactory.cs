using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Arty.Api.Tests.Artimation;

/// <summary>The real Program/policy/middleware and persisted workload resolver run unchanged.
/// Only central storage and fixed trusted OIDC signing metadata are local deterministic adapters.</summary>
internal sealed class ArtimationRunnerSignedAuthenticationFactory : WebApplicationFactory<Program>
{
    private readonly string _database = Guid.NewGuid().ToString("N");
    private readonly RSA _signer = RSA.Create(2048);
    private readonly RsaSecurityKey _privateKey;
    private readonly RsaSecurityKey _publicKey;
    private readonly bool _enabled;
    internal const string Audience = "api://arty-synthetic-runner";
    internal const string Role = "Artimation.Runner";
    internal const string Profile = "synthetic-workload";
    internal Guid Tenant { get; } = Guid.NewGuid();
    internal Guid ObjectId { get; } = Guid.NewGuid();
    internal Guid ApplicationId { get; } = Guid.NewGuid();
    internal Guid OrganizationId { get; } = Guid.NewGuid();
    internal Guid RunnerId { get; } = Guid.NewGuid();
    internal string Issuer { get; }
    internal string Host { get; }
    internal int MetadataRequests => _metadata.Attempts;
    private readonly RejectMetadataHandler _metadata = new();

    internal ArtimationRunnerSignedAuthenticationFactory(string host = "login.microsoftonline.com", bool enabled = true)
    {
        Host = host; _enabled = enabled;
        Issuer = $"https://{host}/{Tenant:D}/v2.0";
        _privateKey = new(_signer) { KeyId = "synthetic-workload-key" };
        _publicKey = new(_signer.ExportParameters(false)) { KeyId = _privateKey.KeyId };
    }
    protected override IHost CreateHost(IHostBuilder builder)
    {
        // Program validates human identity immediately after CreateBuilder, before web configuration callbacks.
        // Supply only synthetic test settings through the deferred host's early configuration path.
        builder.ConfigureHostConfiguration(configuration => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Entra:Instance"] = "https://login.microsoftonline.com/",
            ["Entra:TenantId"] = "organizations",
            ["Entra:ClientId"] = "a945d0c8-bede-4674-829a-59e5b81db6b2",
            ["Entra:Audience"] = "api://arty-synthetic-human",
            ["Entra:RequiredAuthenticationContext"] = "c1",
            ["Jwt:Key"] = "ARTY_TEST_ONLY_KEY_0123456789_ABCDEFGHIJKLMNOPQRSTUVWXYZ",
            ["Jwt:Issuer"] = "ArtyCompliance", ["Jwt:Audience"] = "ArtyUsers", ["Jwt:ExpirationMinutes"] = "60"
        }));
        return base.CreateHost(builder);
    }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "ARTY_TEST_ONLY_KEY_0123456789_ABCDEFGHIJKLMNOPQRSTUVWXYZ",
            ["Jwt:Issuer"] = "ArtyCompliance", ["Jwt:Audience"] = "ArtyUsers", ["Jwt:ExpirationMinutes"] = "60",
            ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=arty_runner_auth_test",
            [$"{ArtimationRunnerAuthenticationOptions.SectionName}:Enabled"] = enabledText(),
            [$"{ArtimationRunnerAuthenticationOptions.SectionName}:AuthorityProfileKey"] = Profile,
            [$"{ArtimationRunnerAuthenticationOptions.SectionName}:Authority"] = $"https://{Host}/common/v2.0",
            [$"{ArtimationRunnerAuthenticationOptions.SectionName}:Audience"] = Audience,
            [$"{ArtimationRunnerAuthenticationOptions.SectionName}:RequiredApplicationRole"] = Role,
            [$"{ArtimationRunnerAuthenticationOptions.SectionName}:TrustedIssuers:0"] = Issuer
        }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ArtyDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ArtyDbContext>>();
            services.RemoveAll<ArtyDbContext>();
            services.AddDbContext<ArtyDbContext>(options => options.UseInMemoryDatabase(_database));
            services.PostConfigure<JwtBearerOptions>(ArtimationRunnerAuthenticationOptions.Scheme, options =>
            {
                var trusted = new OpenIdConnectConfiguration { Issuer = Issuer };
                trusted.SigningKeys.Add(_publicKey);
                // Preserve the production validator/events, including issuer/audience/lifetime and typed request binding.
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(trusted);
                options.Backchannel = new HttpClient(_metadata, disposeHandler: false);
            });
        });
        string enabledText() => _enabled ? "true" : "false";
    }
    internal async Task SeedAsync(string? mutation = null)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
        var organization = new Organization { Id = OrganizationId, Name = "Signed workload test",
            Slug = "runner-auth-" + OrganizationId.ToString("N"), IsActive = mutation != "organization-disabled" };
        var provider = new OrganizationIdentityProvider { OrganizationId = organization.Id, Organization = organization,
            ProviderType = IdentityProviderType.MicrosoftEntra, Issuer = mutation == "idp-issuer" ? "https://invalid.example/v2.0" : Issuer,
            ExternalTenantId = mutation == "idp-tenant" ? Guid.NewGuid().ToString("D") : Tenant.ToString("D"),
            IsEnabled = mutation != "idp-disabled" };
        db.AddRange(organization, provider); await db.SaveChangesAsync();
        var registry = scope.ServiceProvider.GetRequiredService<ArtimationRunnerRegistryService>();
        var registration = await registry.RegisterOrUpdateAsync(new(RunnerId, ArtimationRunnerTypes.Windows,
            ArtimationRunnerScopes.Organization, OrganizationId, ["Commercial"], "signed.acceptance",
            ArtimationFingerprint.ComputeObject(new { Build = "synthetic-authentication" }), ArtimationProtocol.CurrentVersion, 2));
        if (mutation != "unbound")
            db.ArtimationRunnerWorkloadBindings.Add(new ArtimationRunnerWorkloadBinding
            {
                RunnerRegistrationId = registration.Id, OrganizationIdentityProviderId = provider.Id,
                AuthorityProfileKey = Profile, Issuer = Issuer, TenantId = Tenant,
                ServicePrincipalObjectId = ObjectId, ApplicationId = ApplicationId,
                IsEnabled = mutation != "binding-disabled", DisabledAtUtc = mutation is "binding-disabled" or "binding-disabled-at" ? DateTime.UtcNow : null
            });
        var row = await db.ArtimationRunnerRegistrations.SingleAsync(value => value.Id == registration.Id);
        if (mutation == "registration-disabled") row.IsEnabled = false;
        if (mutation == "protocol") row.ProtocolVersion = ArtimationProtocol.CurrentVersion + 1;
        await db.SaveChangesAsync();
    }
    internal string Token(Action<List<Claim>>? change = null, string? issuer = null, string? audience = null,
        SecurityKey? signingKey = null, DateTime? notBefore = null, DateTime? expires = null,
        bool omitExpiration = false, bool unsigned = false)
    {
        var claims = new List<Claim>
        {
            new("ver", "2.0"), new("tid", Tenant.ToString("D")), new("oid", ObjectId.ToString("D")),
            new("azp", ApplicationId.ToString("D")), new("roles", Role), new("idtyp", "app")
        };
        change?.Invoke(claims);
        var key = signingKey ?? _privateKey;
        var credentials = unsigned ? null : new SigningCredentials(key,
            key is SymmetricSecurityKey ? SecurityAlgorithms.HmacSha256 : SecurityAlgorithms.RsaSha256);
        var token = new JwtSecurityToken(issuer ?? Issuer, audience ?? Audience, claims,
            notBefore ?? DateTime.UtcNow.AddMinutes(-1), omitExpiration ? null : expires ?? DateTime.UtcNow.AddMinutes(5), credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
    internal SymmetricSecurityKey PublicKeyConfusionKey() => new(_signer.ExportSubjectPublicKeyInfo()) { KeyId = _publicKey.KeyId };
    internal async Task<string> HumanTokenAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
        var user = new User { Id = Guid.NewGuid().ToString(), Email = "signed-human@example.test", DisplayName = "Signed human", IsActive = true };
        var role = new ArtyRole { Name = "Signed context member", Scope = "Organization" };
        db.AddRange(user, role, new OrganizationMembership { UserId = user.Id, User = user,
            OrganizationId = OrganizationId, RoleId = role.Id, Role = role });
        await db.SaveChangesAsync();
        return scope.ServiceProvider.GetRequiredService<IJwtTokenService>().GenerateToken(user, OrganizationId);
    }
    internal async Task<string> SnapshotAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
        var registrations = await db.ArtimationRunnerRegistrations.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync();
        var bindings = await db.ArtimationRunnerWorkloadBindings.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync();
        var audits = await db.SecurityAuditEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync();
        return ArtimationFingerprint.ComputeObject(new { registrations, bindings, audits });
    }
    internal static async Task<HttpResponseMessage> GetAsync(HttpClient client, string path, string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }
    protected override void Dispose(bool disposing)
    {
        try { base.Dispose(disposing); }
        finally { if (disposing) { _signer.Dispose(); _metadata.Dispose(); } }
    }
    private sealed class RejectMetadataHandler : HttpMessageHandler
    {
        private int _attempts;
        internal int Attempts => Volatile.Read(ref _attempts);
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _attempts);
            throw new InvalidOperationException("External signing metadata is forbidden in this local signed-token acceptance fixture.");
        }
    }
}
