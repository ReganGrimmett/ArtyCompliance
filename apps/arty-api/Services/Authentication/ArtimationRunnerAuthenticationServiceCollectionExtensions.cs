using Arty.Api.Services.Artimation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Arty.Api.Services.Authentication;

public static class ArtimationRunnerAuthenticationServiceCollectionExtensions
{
    public static IServiceCollection AddArtimationRunnerWorkloadAuthentication(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ArtimationRunnerWorkloadIdentityResolver>();
        services.AddScoped<ArtimationRunnerEnrollmentService>(provider=>new(
            provider.GetRequiredService<Arty.Api.Data.ArtyDbContext>(),provider.GetRequiredService<ArtimationRunnerRegistryService>(),
            Microsoft.Extensions.Options.Options.Create(configuration.GetSection(ArtimationRunnerAuthenticationOptions.SectionName).Get<ArtimationRunnerAuthenticationOptions>()??new())));
        services.AddScoped<ArtimationRunnerSelfService>();
        services.AddOptions<ArtimationRunnerAuthenticationOptions>()
            .Bind(configuration.GetSection(ArtimationRunnerAuthenticationOptions.SectionName))
            .Validate(value => value.IsValid(), "Artimation runner workload authentication configuration is invalid.")
            .ValidateOnStart();
        services.AddAuthentication().AddJwtBearer(ArtimationRunnerAuthenticationOptions.Scheme, options =>
        {
            // Resolve configuration when named options are built, after host configuration callbacks.
            var configured = configuration.GetSection(ArtimationRunnerAuthenticationOptions.SectionName)
                .Get<ArtimationRunnerAuthenticationOptions>() ?? new();
            options.MapInboundClaims = false;
            options.RequireHttpsMetadata = true;
            if (configured.Enabled)
            {
                options.Authority = configured.Authority;
                options.Audience = configured.Audience;
            }
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true,
                ValidateIssuerSigningKey = true, RequireSignedTokens = true, RequireExpirationTime = true,
                ValidIssuers = configured.TrustedIssuers, ValidAudience = configured.Audience,
                ClockSkew = TimeSpan.FromSeconds(30), RoleClaimType = "roles", NameClaimType = "oid"
            };
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    if (!configured.Enabled) context.NoResult();
                    return Task.CompletedTask;
                },
                OnTokenValidated = context =>
                {
                    if (context.Principal is null || !ArtimationRunnerPrincipalValidator.TryRead(
                        context.Principal, context.SecurityToken.Issuer, configured, out var workload))
                        context.Fail("A registered application workload identity is required.");
                    else ArtimationRunnerPrincipalValidator.BindRequest(context.HttpContext, workload!);
                    return Task.CompletedTask;
                }
            };
        });
        services.AddAuthorization(options => options.AddPolicy(ArtimationRunnerAuthenticationOptions.Policy,
            policy => policy.AddAuthenticationSchemes(ArtimationRunnerAuthenticationOptions.Scheme)
                .RequireAuthenticatedUser().RequireAssertion(context => context.Resource is HttpContext http &&
                    ArtimationRunnerPrincipalValidator.FromRequest(http) is not null)));
        return services;
    }
}