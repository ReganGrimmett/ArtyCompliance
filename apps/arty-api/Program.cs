using Arty.Api.Data;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Endpoints;
using Arty.Api.Services;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Arty.Api.Authorization;
using Arty.Application.Security;
using Arty.Api.Services.Security;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddCors(options =>
{
    options.AddPolicy("ArtyPortalDevelopment", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});


builder.Services.AddOpenApi();


// Control Plane Database
builder.Services.AddDbContext<ArtyDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));


// ASP.NET Identity
builder.Services
    .AddIdentity<User, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;

        options.Password.RequireDigit = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
    })
    .AddEntityFrameworkStores<ArtyDbContext>()
    .AddDefaultTokenProviders();


// Existing Services
builder.Services.AddScoped<TenantDbContextResolver>();

builder.Services.AddScoped<TenantMigrationService>();

builder.Services.AddScoped<TenantProvisioningService>();


// Identity Services
builder.Services.AddScoped<IIdentityService, IdentityService>();


// JWT Service
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<ICurrentSecurityContext, HttpCurrentSecurityContext>();
builder.Services.AddScoped<ISecurityContextSelectionService, SecurityContextSelectionService>();

// Authentication
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,

                ValidateAudience = true,

                ValidateLifetime = true,

                ValidateIssuerSigningKey = true,

                ValidIssuer =
                    builder.Configuration["Jwt:Issuer"],

                ValidAudience =
                    builder.Configuration["Jwt:Audience"],

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(
                            builder.Configuration["Jwt:Key"]!))
            };
    });


builder.Services.AddAuthorization(options =>
{
    foreach (var permission in new[]
    {
        "organization.view",
        "organization.manage",

        "users.view",
        "users.manage",

        "assessment.view",
        "assessment.create",
        "assessment.manage",

        "artifact.view",
        "artifact.upload",
        "artifact.review",
        "artifact.approve",

        "report.view",
        "report.export"
    })
    {
        options.AddPolicy(
            permission,
            policy =>
            {
                policy.RequireAuthenticatedUser();

                policy.RequireClaim(
                    "permission",
                    permission);
            });
    }
});


builder.Services.AddScoped<
    IAuthorizationHandler,
    PermissionAuthorizationHandler>();

builder.Services.AddScoped<IOrganizationProvisioningService, OrganizationProvisioningService>();

var app = builder.Build();


if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}


// Middleware
app.UseCors("ArtyPortalDevelopment");

app.UseAuthentication();

app.UseAuthorization();



// Health Check
app.MapGet("/api/health", () =>
{
    return Results.Ok(new
    {
        status = "healthy",
        service = "Arty.Api",
        timestamp = DateTimeOffset.UtcNow
    });
})
.WithName("HealthCheck");


// Database Health
app.MapGet("/api/db-health", async (ArtyDbContext db) =>
{
    var canConnect =
        await db.Database.CanConnectAsync();

    return canConnect
        ? Results.Ok(new
        {
            status = "healthy",
            database = "PostgreSQL"
        })
        : Results.Problem(
            "Unable to connect to PostgreSQL.");
});


// Organization endpoints
app.MapOrganizationsEndpoints();


// Authentication endpoints
app.MapAuthEndpoints();


// Tenant Health
app.MapGet(
    "/api/organizations/{organizationId:guid}/tenant-health",
    async (
        Guid organizationId,
        TenantDbContextResolver resolver,
        CancellationToken cancellationToken) =>
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);


        var canConnect =
            await tenantDb.Database.CanConnectAsync(
                cancellationToken);


        return canConnect
            ? Results.Ok(new
            {
                status = "healthy",
                organizationId,
                database =
                    tenantDb.Database.GetDbConnection().Database
            })
            : Results.Problem(
                "Unable to connect to the tenant database.");
    });


// Tenant migrations
app.MapPost(
    "/api/admin/tenant-migrations",
    async (
        TenantMigrationService migrationService,
        CancellationToken cancellationToken) =>
    {
        var migratedCount =
            await migrationService.MigrateAllAsync(
                cancellationToken);


        return Results.Ok(new
        {
            status = "completed",
            tenantDatabasesProcessed = migratedCount
        });
    });


// Assessment endpoints
app.MapAssessmentsEndpoints();


// Artifact endpoints
app.MapArtifactsEndpoints();

app.MapArtifactVersionsEndpoints();


app.Run();



