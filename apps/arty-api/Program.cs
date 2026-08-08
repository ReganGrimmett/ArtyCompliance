using Arty.Api.Data;
using Arty.Api.Endpoints;
using Microsoft.EntityFrameworkCore;
using Arty.Api.Services;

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

builder.Services.AddDbContext<ArtyDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<TenantProvisioningService>();

builder.Services.AddScoped<TenantDbContextResolver>();

builder.Services.AddScoped<TenantMigrationService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("ArtyPortalDevelopment");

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

app.MapGet("/api/db-health", async (ArtyDbContext db) =>
{
    var canConnect = await db.Database.CanConnectAsync();

    return canConnect
        ? Results.Ok(new
        {
            status = "healthy",
            database = "PostgreSQL"
        })
        : Results.Problem("Unable to connect to PostgreSQL.");
});

app.MapOrganizationsEndpoints();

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
                database = tenantDb.Database.GetDbConnection().Database
            })
            : Results.Problem(
                "Unable to connect to the tenant database.");
    });

    app.MapPost(
    "/api/admin/tenant-migrations",
    async (
        TenantMigrationService migrationService,
        CancellationToken cancellationToken) =>
    {
        var migratedCount =
            await migrationService.MigrateAllAsync(cancellationToken);

        return Results.Ok(new
        {
            status = "completed",
            tenantDatabasesProcessed = migratedCount
        });
    });
    
app.MapAssessmentsEndpoints();

app.MapArtifactsEndpoints();

app.MapArtifactVersionsEndpoints();

app.Run();