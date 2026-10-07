using Arty.Api.Data.Tenant.Services;
using Arty.Api.Data;
using Arty.Api.Endpoints;
using Arty.Api.Services;
using Arty.Api.Services.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Identity.Web;
using System.Text;
using Arty.Api.Authorization;
using Arty.Application.Security;
using Arty.Api.Services.Security;
using Arty.Api.Services.ComplianceOperations;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);
// A bounded development deployment produces this private workload profile.
// Human authentication and production host configuration remain independent.
var infrastructureProfile=builder.Configuration.GetSection(Arty.Api.Services.Artimation.ArtimationInfrastructureOptions.Section)
    .Get<Arty.Api.Services.Artimation.ArtimationInfrastructureOptions>() ?? new();
if(builder.Environment.IsDevelopment() && infrastructureProfile.EnableDevelopmentHost)
{
    Arty.Api.Services.Artimation.ArtimationInfrastructureDeploymentService.PrivateDirectory(infrastructureProfile.StateDirectory);
    builder.Configuration.AddJsonFile(Path.Combine(infrastructureProfile.StateDirectory,"workload-authentication.json"),optional:true,reloadOnChange:false);
}
builder.Services.AddOptions<Arty.Api.Services.Artimation.ArtimationInfrastructureOptions>()
    .Bind(builder.Configuration.GetSection(Arty.Api.Services.Artimation.ArtimationInfrastructureOptions.Section))
    .Validate(value => value.DeploymentProfile is "DevelopmentHost" or "ProductionControlPlane",
        "The Artimation infrastructure deployment profile is unsupported.")
    .Validate(value => value.DeploymentProfile != "ProductionControlPlane" || value.Production.IsValid(),
        "The Artimation production infrastructure control-plane profile is invalid.")
    .ValidateOnStart();
builder.Services.AddHttpClient(
    Arty.Api.Services.Artimation.ArtimationProductionInfrastructureControlPlane.HttpClientName,
    client => client.Timeout = TimeSpan.FromMinutes(2))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        AutomaticDecompression = System.Net.DecompressionMethods.None
    });
builder.Services.AddSingleton<Arty.Api.Services.Artimation.IArtimationProductionControlPlaneTokenProvider, Arty.Api.Services.Artimation.ArtimationProductionControlPlaneTokenProvider>();
builder.Services.AddSingleton<Arty.Api.Services.Artimation.IArtimationProductionInfrastructureControlPlane,
    Arty.Api.Services.Artimation.ArtimationProductionInfrastructureControlPlane>();
builder.Services.AddScoped<Arty.Api.Services.Artimation.IArtimationInfrastructureTenantContextFactory, Arty.Api.Services.Artimation.ArtimationInfrastructureTenantContextFactory>();
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationInfrastructureDeploymentService>();
builder.Services.AddHostedService<Arty.Api.Services.Artimation.ArtimationDevelopmentRunnerStartupService>();

IdentityConfigurationValidator.Validate(
    builder.Configuration,
    builder.Environment.IsDevelopment());


builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddCors(options =>
{
    options.AddPolicy("ArtyPortalDevelopment", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders(
                "X-Arty-Enrollment-Id",
                "X-Arty-Enrollment-Expires-At",
                "X-Arty-Package-Sha256",
                "Content-Disposition",
                "ETag"
            );
    });
});


builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Application.Findings.IFindingWorkspaceReadService,
    Arty.Application.Findings.FindingWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Application.Findings.IFindingReportingReadService,
    Arty.Application.Findings.FindingReportingReadService>();


builder.Services.AddScoped<
    Arty.Application.Reporting.IReportingReadService,
    Arty.Application.Reporting.ReportingReadService>();


builder.Services.AddScoped<
    Arty.Application.Reporting.IProviderReportingReadService,
    Arty.Application.Reporting.ProviderReportingReadService>();


builder.Services.AddScoped<
    Arty.Application.Reporting.IHistoricalReportingService,
    Arty.Application.Reporting.HistoricalReportingService>();


builder.Services.AddScoped<
    Arty.Application.ProviderOperations.IProviderOperationsReadService,
    Arty.Application.ProviderOperations.ProviderOperationsReadService>();


builder.Services.AddScoped<
    Arty.Application.ProviderOperations.IProviderResourceManagementService,
    Arty.Application.ProviderOperations.ProviderResourceManagementService>();


builder.Services.AddScoped<
    Arty.Application.ProviderOperations.IProviderAgreementOperationsReadService,
    Arty.Application.ProviderOperations.ProviderAgreementOperationsReadService>();


builder.Services.AddScoped<
    Arty.Application.Notifications.INotificationReadService,
    Arty.Application.Notifications.NotificationReadService>();


builder.Services.AddScoped<
    Arty.Application.Notifications.IAutomationRuleService,
    Arty.Application.Notifications.AutomationRuleService>();


builder.Services.AddScoped<
    Arty.Application.Notifications.IAutomationEventProcessor,
    Arty.Application.Notifications.AutomationEventProcessor>();


builder.Services.AddScoped<
    Arty.Application.Calendar.ICalendarReadService,
    Arty.Application.Calendar.CalendarReadService>();


builder.Services.AddScoped<
    Arty.Application.Calendar.IAssessmentTimelineService,
    Arty.Application.Calendar.AssessmentTimelineService>();


builder.Services.AddScoped<
    Arty.Application.Calendar.IReminderService,
    Arty.Application.Calendar.ReminderService>();

builder.Services.AddOpenApi();


// Control Plane Database
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddDbContext<ArtyDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));


// Existing Services
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<TenantDbContextResolver>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    AssessmentClosureSnapshotService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    AssessmentReportingService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Reporting.AssessmentReportingProjectionService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Services.Authority.OrganizationDataAuthorityResolver>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Services.Authority.ProviderOperationsAuthorityService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    ITenantDatabaseMigrationOperations,
    PostgresTenantDatabaseMigrationOperations>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<TenantMigrationService>();
builder.Services.AddScoped<CanonicalOrganizationDataMigrationService>();
builder.Services.AddScoped<TargetFriendlyNumberPreflightMaintenanceService>();
builder.Services.AddScoped<
    CmmcCorrectedFrameworkActivationMaintenanceService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    ITenantDatabaseProvisioningOperations,
    PostgresTenantDatabaseProvisioningOperations>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<TenantProvisioningService>();


// Identity Services


// JWT Service
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<IExternalIdentityResolver, ExternalIdentityResolver>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<IEntraPrincipalResolver, EntraPrincipalResolver>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<IEntraOrganizationResolver, EntraOrganizationResolver>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<IEntraTenantValidator, EntraTenantValidator>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<ICurrentSecurityContext, HttpCurrentSecurityContext>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<ISecurityContextSelectionService, SecurityContextSelectionService>();

// Authentication
const string AuthenticationSelector =
    AuthenticationSchemeRouting.SelectorScheme;

const string ArtyContextBearer =
    AuthenticationSchemeRouting.ArtyContextBearer;

const string EntraBearer =
    AuthenticationSchemeRouting.EntraBearer;

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            AuthenticationSelector;

        options.DefaultChallengeScheme =
            AuthenticationSelector;
    })
    .AddPolicyScheme(
        AuthenticationSelector,
        AuthenticationSelector,
        options =>
        {
            options.ForwardDefaultSelector =
                AuthenticationSchemeRouting.Select;
        })
    .AddJwtBearer(
        ArtyContextBearer,
        options =>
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
        })
    .AddMicrosoftIdentityWebApi(
        builder.Configuration.GetSection("Entra"),
        EntraBearer);

builder.Services.AddArtimationRunnerWorkloadAuthentication(builder.Configuration);

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.PostConfigure<JwtBearerOptions>(
    EntraBearer,
    options =>
    {
        options.MapInboundClaims = false;

        var existingOnTokenValidated =
            options.Events.OnTokenValidated;

        options.Events.OnTokenValidated =
            async context =>
            {
                if (existingOnTokenValidated is not null)
                {
                    await existingOnTokenValidated(context);
                }

                if (context.Result?.Failure is not null)
                {
                    return;
                }

                var principal =
                    context.Principal;

                var tenantId =
                    principal?
                        .FindFirst("tid")?
                        .Value;

                var issuer =
                    context.SecurityToken.Issuer;

                if (principal is null ||
                    string.IsNullOrWhiteSpace(tenantId) ||
                    string.IsNullOrWhiteSpace(issuer))
                {
                    context.Fail(
                        "The Entra token is missing required identity claims.");

                    return;
                }

                var tenantValidator =
                    context.HttpContext.RequestServices
                        .GetRequiredService<IEntraTenantValidator>();

                var tenantAllowed =
                    await tenantValidator.IsAllowedAsync(
                        tenantId,
                        issuer,
                        context.HttpContext.RequestAborted);

                if (!tenantAllowed)
                {
                    context.Fail(
                        "The Entra tenant is not enrolled or enabled.");

                    return;
                }

                var requiredAuthenticationContext =
                    builder.Configuration[
                        "Entra:RequiredAuthenticationContext"];

                if (!EntraAuthenticationContextValidator
                        .IsSatisfied(
                            principal,
                            requiredAuthenticationContext))
                {
                    context.Fail(
                        "The Entra authentication context does not satisfy the required authentication strength.");

                    return;
                }

                var principalResolver =
                    context.HttpContext.RequestServices
                        .GetRequiredService<IEntraPrincipalResolver>();

                var artyUser =
                    await principalResolver.ResolveUserAsync(
                        principal,
                        issuer,
                        context.HttpContext.RequestAborted);

                if (artyUser is null)
                {
                    context.Fail(
                        "The Entra identity is not mapped to an active Arty user.");

                    return;
                }

                if (!EntraPrincipalBinding.TryBindCanonicalUser(
                        principal,
                        artyUser))
                {
                    context.Fail(
                        "The canonical Arty user identity could not be established.");
                }
            };
    });
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddAuthorization(options =>
{
    foreach (
        var permission
        in Arty.Application.Security.ArtyPermissions.All)
    {
        options.AddPolicy(
            permission,
            policy =>
            {
                policy.RequireAuthenticatedUser();

                policy.Requirements.Add(
                    new PermissionRequirement(permission));
            });
    }
});


builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    IAuthorizationHandler,
    PermissionAuthorizationHandler>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<IOrganizationProvisioningService, OrganizationProvisioningService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Application.Auditing.ISecurityAuditWriter,
    Arty.Api.Services.Auditing.SecurityAuditWriter>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddSingleton<
    Arty.Api.Services.Deployment.DeploymentRuntimeProfile>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Services.Tags.TagTenantService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Services.Storage.OrganizationStorageBindingResolver>();
builder.Services.AddScoped<Arty.Api.Services.Storage.IArtifactObjectStorageBindingSessionFactory,
    Arty.Api.Services.Storage.ArtifactObjectStorageBindingSessionFactory>();
builder.Services.AddSingleton(Arty.Application.Artifacts.ArtifactUploadLimits.Default);
builder.Services.AddScoped<Arty.Api.Data.Tenant.Artifacts.IArtifactStorageAdmissionScopeFactory>(sp =>
    new Arty.Api.Data.Tenant.Artifacts.ArtifactStorageAdmissionScopeFactory(sp.GetRequiredService<Arty.Api.Data.Tenant.Artimation.IArtimationConnectionExecutionAuthority>()));
builder.Services.AddScoped<Arty.Api.Data.Tenant.Artifacts.IArtifactStorageAdmissionBudgetFenceProvider>(_ =>
    new Arty.Api.Data.Tenant.Artifacts.PostgresArtifactStorageAdmissionBudgetFenceProvider());
builder.Services.AddScoped<Arty.Api.Data.Tenant.Artifacts.ArtifactStorageQuotaTenantService>(sp =>
    new Arty.Api.Data.Tenant.Artifacts.ArtifactStorageQuotaTenantService(sp.GetRequiredService<Arty.Application.Artifacts.ArtifactUploadLimits>(),
        sp.GetRequiredService<Arty.Api.Data.Tenant.Artifacts.IArtifactStorageAdmissionBudgetFenceProvider>()));
builder.Services.AddScoped<Arty.Api.Data.Tenant.Artifacts.IArtifactUploadTenantServiceFactory>(sp =>
    new Arty.Api.Data.Tenant.Artifacts.ArtifactUploadTenantServiceFactory(sp.GetRequiredService<Arty.Api.Services.Storage.IArtifactObjectStorageBindingSessionFactory>(),
        sp.GetRequiredService<Arty.Api.Data.Tenant.Artifacts.IArtifactStorageAdmissionScopeFactory>(),
        sp.GetRequiredService<Arty.Api.Data.Tenant.Artifacts.ArtifactStorageQuotaTenantService>(), sp.GetRequiredService<Arty.Application.Artifacts.ArtifactUploadLimits>()));

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Services.Deployment.OrganizationStorageBindingService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Services.Storage.IArtifactObjectStorageBackend,
    Arty.Api.Services.Storage.DisabledArtifactObjectStorageBackend>();
builder.Services.AddDataProtection();
builder.Services.AddOptions<Arty.Api.Services.Storage.ArtyManagedStorageOptions>()
    .Bind(builder.Configuration.GetSection(Arty.Api.Services.Storage.ArtyManagedStorageOptions.Section))
    .Validate(value => value.IsValid(), "ARTY-managed evidence storage configuration is invalid.").ValidateOnStart();
builder.Services.AddScoped<Arty.Api.Services.Storage.ArtyManagedArtifactObjectStorageBackend>();
builder.Services.AddScoped<Arty.Api.Services.Storage.IArtifactObjectStorageBackend>(sp =>
    sp.GetRequiredService<Arty.Api.Services.Storage.ArtyManagedArtifactObjectStorageBackend>());

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Services.Storage.IArtifactObjectStorageBackend,
    Arty.Api.Services.Storage.RemoteArtifactObjectStorageBackend>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Application.Artifacts.IArtifactObjectStorage,
    Arty.Api.Services.Storage.AuthorityAwareArtifactObjectStorage>();
var defaultRichTextImageLimits =
    Arty.Application.Artifacts
        .OrganizationArtifactRichTextAssetLimits
        .Default;

var configuredRichTextImageLimits =
    new Arty.Application.Artifacts
        .OrganizationArtifactRichTextAssetLimits(
            MaxFileBytes:
                builder.Configuration.GetValue<long?>(
                    "Artifacts:RichTextImages:MaxFileBytes") ??
                defaultRichTextImageLimits
                    .MaxFileBytes,

            PartSizeBytes:
                builder.Configuration.GetValue<int?>(
                    "Artifacts:RichTextImages:PartSizeBytes") ??
                defaultRichTextImageLimits
                    .PartSizeBytes,

            MaximumPartCount:
                builder.Configuration.GetValue<int?>(
                    "Artifacts:RichTextImages:MaximumPartCount") ??
                defaultRichTextImageLimits
                    .MaximumPartCount,

            SessionLifetime:
                TimeSpan.FromMinutes(
                    builder.Configuration.GetValue<double?>(
                        "Artifacts:RichTextImages:SessionLifetimeMinutes") ??
                    defaultRichTextImageLimits
                        .SessionLifetime
                        .TotalMinutes))
        .Validate();

builder.Services.AddSingleton(
    configuredRichTextImageLimits);

var defaultRichTextAttachmentLimits =
    Arty.Application.Artifacts
        .OrganizationArtifactRichTextAttachmentLimits
        .Default;

var configuredRichTextAttachmentLimits =
    new Arty.Application.Artifacts
        .OrganizationArtifactRichTextAttachmentLimits(
            MaxFileBytes:
                builder.Configuration.GetValue<long?>(
                    "Artifacts:RichTextAttachments:MaxFileBytes") ??
                defaultRichTextAttachmentLimits
                    .MaxFileBytes,

            PartSizeBytes:
                builder.Configuration.GetValue<int?>(
                    "Artifacts:RichTextAttachments:PartSizeBytes") ??
                defaultRichTextAttachmentLimits
                    .PartSizeBytes,

            MaximumPartCount:
                builder.Configuration.GetValue<int?>(
                    "Artifacts:RichTextAttachments:MaximumPartCount") ??
                defaultRichTextAttachmentLimits
                    .MaximumPartCount,

            SessionLifetime:
                TimeSpan.FromMinutes(
                    builder.Configuration.GetValue<double?>(
                        "Artifacts:RichTextAttachments:SessionLifetimeMinutes") ??
                    defaultRichTextAttachmentLimits
                        .SessionLifetime
                        .TotalMinutes))
        .Validate();

builder.Services.AddSingleton(
    configuredRichTextAttachmentLimits);
builder.Services
    .AddHttpClient(
        Arty.Api.Data.Tenant.Artifacts
            .OrganizationArtifactRichTextAssetTenantService
            .InspectorHttpClientName,
        client =>
        {
            client.Timeout =
                TimeSpan.FromSeconds(15);
        })
    .ConfigurePrimaryHttpMessageHandler(
        () =>
            new HttpClientHandler
            {
                AllowAutoRedirect =
                    false,

                AutomaticDecompression =
                    System.Net
                        .DecompressionMethods
                        .None
            });

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services
    .AddOptions<Arty.Api.Data.Tenant.Artifacts.DefenderForStorageMalwareScannerOptions>()
    .Bind(builder.Configuration.GetSection(
        Arty.Api.Data.Tenant.Artifacts.DefenderForStorageMalwareScannerOptions.Section))
    .Validate(value => value.IsValid(),
        "Microsoft Defender for Storage malware-scanning configuration is invalid.")
    .ValidateOnStart();
var defenderForStorageOptions = builder.Configuration
    .GetSection(Arty.Api.Data.Tenant.Artifacts.DefenderForStorageMalwareScannerOptions.Section)
    .Get<Arty.Api.Data.Tenant.Artifacts.DefenderForStorageMalwareScannerOptions>() ?? new();
if (defenderForStorageOptions.Enabled)
{
    builder.Services.AddSingleton<Azure.Core.TokenCredential>(_ =>
        new Azure.Identity.ManagedIdentityCredential(
            string.IsNullOrWhiteSpace(defenderForStorageOptions.ManagedIdentityClientId)
                ? Azure.Identity.ManagedIdentityId.SystemAssigned
                : Azure.Identity.ManagedIdentityId.FromUserAssignedClientId(
                    defenderForStorageOptions.ManagedIdentityClientId)));
    builder.Services.AddHttpClient(
        Arty.Api.Data.Tenant.Artifacts.DefenderForStorageArtifactMalwareScanner.HttpClientName,
        client => client.Timeout = TimeSpan.FromSeconds(30));
    builder.Services.AddSingleton<
        Arty.Api.Data.Tenant.Artifacts.IDefenderForStorageObjectVerifier,
        Arty.Api.Data.Tenant.Artifacts.DefenderForStorageObjectVerifier>();
    builder.Services.AddSingleton<
        Arty.Application.Artifacts.IArtifactMalwareScanner,
        Arty.Api.Data.Tenant.Artifacts.DefenderForStorageArtifactMalwareScanner>();
}
else
{
    builder.Services.AddSingleton<
        Arty.Application.Artifacts.IArtifactMalwareScanner,
        Arty.Api.Data.Tenant.Artifacts.DisabledArtifactMalwareScanner>();
}
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Documents.ManagedDocumentRegistryTenantService>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Documents.ManagedDocumentEditingTenantService>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Documents.AssessmentDocumentWorkspaceTenantService>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Ssp.AssessmentSystemSecurityPlanTenantService>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Findings.FindingTenantService>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Poam.PoamTenantService>();builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Poam.PoamCloseoutTenantService>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.OperatingCalendar.CalendarTenantService>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.OperatingCalendar.AssessmentSchedulingTenantService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.WorkManagement.WorkManagementTenantService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Readiness.ReadinessTenantService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Execution.AssessmentExecutionTenantService>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddSingleton<
    Arty.Api.Data.Tenant.Artimation.IArtimationConnectionControlPlaneScopeFactory,
    Arty.Api.Services.Artimation.ArtimationConnectionControlPlaneScopeFactory>();
builder.Services.AddSingleton<
    Arty.Api.Data.Tenant.Artimation.IArtimationConnectionRuntimeTenantScopeFactory,
    Arty.Api.Services.Artimation.ArtimationConnectionRuntimeTenantScopeFactory>();
builder.Services.AddSingleton<Arty.Api.Services.Artimation.ArtimationConnectionExecutionAuthority>();
builder.Services.AddSingleton<Arty.Api.Data.Tenant.Artimation.IArtimationConnectionExecutionAuthority>(
    services => services.GetRequiredService<Arty.Api.Services.Artimation.ArtimationConnectionExecutionAuthority>());
builder.Services.AddSingleton<Arty.Api.Data.Tenant.Artimation.IArtimationConnectionSourceAdmissionAuthority>(
    services => services.GetRequiredService<Arty.Api.Services.Artimation.ArtimationConnectionExecutionAuthority>());
builder.Services.AddSingleton<
    Arty.Api.Services.Artimation.IArtimationConnectionTenantServiceFactory,
    Arty.Api.Services.Artimation.ArtimationConnectionTenantServiceFactory>();
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationConnectionSourceAdmissionService>();
builder.Services.AddSingleton<Arty.Api.Data.Tenant.Artimation.IArtimationMicrosoftDirectoryAuthority>(services => services.GetRequiredService<Arty.Api.Services.Artimation.ArtimationConnectionExecutionAuthority>());
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationMicrosoftBrowserConnectionService>();
builder.Services.AddSingleton<
    Arty.Api.Data.Tenant.Artimation.IArtimationPublishedRecipeAdmissionResolver,
    Arty.Api.Services.Artimation.ArtimationPublishedRecipeAdmissionResolver>();
builder.Services.AddScoped<Arty.Api.Data.Tenant.Artimation.IArtimationStoredActorAuthority, Arty.Api.Services.Artimation.ArtimationStoredActorAuthority>();
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationRunAdmissionService>();
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationStoredActorAuthority>();
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationRecipeTestRunnerService>();
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationLiveRecorderRunnerService>();
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationInvocationEvidenceMaterializationService>(sp => new(
    sp.GetRequiredService<Arty.Api.Data.Tenant.Artimation.IArtimationConnectionRuntimeTenantScopeFactory>(),
    sp.GetRequiredService<Arty.Api.Services.Artimation.ArtimationStoredActorAuthority>(),
    sp.GetRequiredService<Arty.Api.Data.Tenant.Artifacts.IArtifactStorageAdmissionScopeFactory>(),
    sp.GetRequiredService<Arty.Api.Data.Tenant.Artifacts.ArtifactStorageQuotaTenantService>(),
    sp.GetRequiredService<Arty.Application.Artifacts.IArtifactObjectStorage>(),
    sp.GetRequiredService<ILogger<Arty.Api.Services.Artimation.ArtimationInvocationEvidenceMaterializationService>>(),
    sp.GetRequiredService<Arty.Application.Artifacts.IArtifactMalwareScanner>()));
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationRunBatchService>();
// Bounded hosted scheduling reuses canonical scopes and rechecks original Actor authority per admission.
builder.Services.AddSingleton(sp =>
    (builder.Configuration.GetSection("Artimation:ScheduleWorker")
        .Get<Arty.Api.Data.Tenant.Artimation.ArtimationRunScheduleWorkerOptions>() ?? new()).RequireValid());
builder.Services.AddScoped<Arty.Api.Services.Artimation.IArtimationRunScheduleWorkerDirectory>(sp =>
    new Arty.Api.Services.Artimation.ArtimationRunScheduleWorkerDirectory(
        sp.GetRequiredService<Arty.Api.Data.Tenant.Artimation.IArtimationConnectionControlPlaneScopeFactory>(),
        sp.GetRequiredService<TimeProvider>()));
builder.Services.AddScoped(sp => new Arty.Api.Services.Artimation.ArtimationRunScheduleDispatchService(
    sp.GetRequiredService<TimeProvider>(),sp.GetRequiredService<Arty.Api.Data.Tenant.Artimation.ArtimationRunScheduleWorkerOptions>()));
builder.Services.AddScoped<Arty.Api.Services.Artimation.IArtimationScheduledOccurrenceExecutor>(sp =>
    new Arty.Api.Services.Artimation.ArtimationScheduledOccurrenceExecutor(sp.GetRequiredService<Arty.Api.Services.Artimation.ArtimationRunAdmissionService>()));
builder.Services.AddScoped(sp => new Arty.Api.Services.Artimation.ArtimationRunScheduleSweepService(
    sp.GetRequiredService<Arty.Api.Services.Artimation.IArtimationRunScheduleWorkerDirectory>(),
    sp.GetRequiredService<Arty.Api.Data.Tenant.Artimation.IArtimationConnectionRuntimeTenantScopeFactory>(),
    sp.GetRequiredService<Arty.Api.Services.Artimation.ArtimationRunScheduleDispatchService>(),
    sp.GetRequiredService<Arty.Api.Services.Artimation.IArtimationScheduledOccurrenceExecutor>(),
    sp.GetRequiredService<Arty.Api.Data.Tenant.Artimation.ArtimationRunScheduleWorkerOptions>(),sp.GetRequiredService<TimeProvider>(),
    sp.GetRequiredService<Arty.Api.Services.Artimation.ArtimationInvocationEvidenceMaterializationService>()));
builder.Services.AddHostedService(sp => new Arty.Api.Services.Artimation.ArtimationRunScheduleWorker(
    sp.GetRequiredService<IServiceScopeFactory>(),sp.GetRequiredService<Arty.Api.Data.Tenant.Artimation.ArtimationRunScheduleWorkerOptions>(),
    sp.GetRequiredService<ILogger<Arty.Api.Services.Artimation.ArtimationRunScheduleWorker>>()));
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationRunScheduleService>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft.IComplianceMicrosoftTokenAcquirer,
    Arty.Api.Services.ComplianceOperations.Microsoft.MsalComplianceMicrosoftTokenAcquirer>();
builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Artimation.ArtimationJobTenantService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Services.Artimation.ArtimationRunnerRegistryService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Services.Artimation.ArtimationRunnerCapacityLeaseService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Artimation.ArtimationDispatcherTenantService>();

builder.Services.AddSingleton<TimeProvider>(
    TimeProvider.System);

builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Artimation.ArtimationInvocationJournalTenantService>();

builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Artimation.IArtimationReviewCapacityLeaseReleaser,
    Arty.Api.Services.Artimation.ArtimationReviewCapacityLeaseReleaser>();

builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Artimation.ArtimationHumanReviewRuntimeTenantService>();

builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Artimation.ArtimationWorkflowExecutionTenantService>();

builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationRunnerLeaseOperationAuthority>();
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationRunnerLeaseOperationService>();
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationInvocationOutputService>(sp =>
    new Arty.Api.Services.Artimation.ArtimationInvocationOutputService(
        sp.GetRequiredService<Arty.Api.Services.Artimation.ArtimationRunnerLeaseOperationAuthority>(),
        sp.GetRequiredService<Arty.Api.Data.Tenant.Artifacts.IArtifactStorageAdmissionScopeFactory>(),
        sp.GetRequiredService<Arty.Api.Data.Tenant.Artifacts.ArtifactStorageQuotaTenantService>(),
        sp.GetRequiredService<Arty.Api.Services.Storage.IArtifactObjectStorageBindingSessionFactory>(),
        sp.GetRequiredService<Arty.Api.Data.Tenant.Artimation.IArtimationConnectionExecutionAuthority>(),
        sp.GetRequiredService<Arty.Api.Data.Tenant.Artimation.IArtimationPublishedScriptRuntimeSourceResolver>() as
            Arty.Api.Data.Tenant.Artimation.IArtimationPublishedOutputPolicySource ??
            Arty.Api.Data.Tenant.Artimation.ArtimationPublishedOutputPolicyUnavailable.Instance,
        sp.GetRequiredService<Arty.Application.Artifacts.ArtifactUploadLimits>()));
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationRunnerClaimOperationService>();
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationRunnerRecoveryService>();
builder.Services.AddScoped<Arty.Api.Services.Artimation.ArtimationRunnerRequestSettlementService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Assurance.AssessmentAssuranceTenantService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Services.Security.AssessmentExternalGrantService>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Productivity.Step180TenantService>();

builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddSingleton<
    Arty.Api.Services.Secrets.ISecretReferenceResolver,
    Arty.Api.Services.Secrets.EnvironmentSecretReferenceResolver>();

builder.Services.AddScoped<
    Arty.Api.Services.Artimation.IArtimationScriptContentProtector,
    Arty.Api.Services.Artimation.ArtimationScriptContentProtector>();

builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Artimation.IArtimationPublishedScriptRuntimeSourceResolver,
    Arty.Api.Data.Tenant.Artimation.ArtimationPublishedScriptRuntimeSourceResolver>();
builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Artimation.ArtimationPowerShellRuntimeBinder>();

builder.Services.AddScoped<
    Arty.Api.Data.Tenant.Artimation.ArtimationScriptTestRunTenantService>();
builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();



builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();



builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();



builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();



builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();



builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();



builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();



builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services.AddScoped<
    Arty.Application.Organizations.IOrganizationWorkspaceReadService,
    Arty.Application.Organizations.OrganizationWorkspaceReadService>();


builder.Services
    .AddHttpClient(
        "ArtyStorageAdapter",
        client =>
        {
            client.Timeout =
                TimeSpan.FromSeconds(30);
        })
    .ConfigurePrimaryHttpMessageHandler(
        () =>
            new HttpClientHandler
            {
                AllowAutoRedirect =
                    false
            });

builder.Services.AddScoped<Arty.Application.Evidence.IEvidenceWorkspaceProjectionReader, Arty.Api.Data.Tenant.Evidence.EvidenceWorkspaceProjectionReader>();

var defaultRichTextImagePreviewLimits =
    Arty.Application.Artifacts
        .OrganizationArtifactRichTextAssetPreviewLimits
        .Default;

var configuredRichTextImagePreviewLimits =
    new Arty.Application.Artifacts
        .OrganizationArtifactRichTextAssetPreviewLimits(
            MaxWidth:
                builder.Configuration.GetValue<int?>(
                    "Artifacts:RichTextImages:PreviewMaxWidth") ??
                defaultRichTextImagePreviewLimits
                    .MaxWidth,

            MaxHeight:
                builder.Configuration.GetValue<int?>(
                    "Artifacts:RichTextImages:PreviewMaxHeight") ??
                defaultRichTextImagePreviewLimits
                    .MaxHeight,

            MaxDecodedPixels:
                builder.Configuration.GetValue<long?>(
                    "Artifacts:RichTextImages:PreviewMaxDecodedPixels") ??
                defaultRichTextImagePreviewLimits
                    .MaxDecodedPixels,

            WebpQuality:
                builder.Configuration.GetValue<int?>(
                    "Artifacts:RichTextImages:PreviewWebpQuality") ??
                defaultRichTextImagePreviewLimits
                    .WebpQuality,

            MaxPreviewBytes:
                builder.Configuration.GetValue<long?>(
                    "Artifacts:RichTextImages:PreviewMaxBytes") ??
                defaultRichTextImagePreviewLimits
                    .MaxPreviewBytes,

            GenerationLease:
                TimeSpan.FromSeconds(
                    builder.Configuration.GetValue<double?>(
                        "Artifacts:RichTextImages:PreviewGenerationLeaseSeconds") ??
                    defaultRichTextImagePreviewLimits
                        .GenerationLease
                        .TotalSeconds))
        .Validate();

builder.Services.AddSingleton(
    configuredRichTextImagePreviewLimits);

builder.Services
    .AddHttpClient(
        Arty.Api.Data.Tenant.Artifacts
            .OrganizationArtifactRichTextAssetPreviewTenantService
            .ProcessorHttpClientName,
        client =>
        {
            client.Timeout =
                TimeSpan.FromSeconds(
                    120);
        })
    .ConfigurePrimaryHttpMessageHandler(
        () =>
            new HttpClientHandler
            {
                AllowAutoRedirect =
                    false,

                AutomaticDecompression =
                    System.Net
                        .DecompressionMethods
                        .None
            });
builder.Services.AddScoped<
    Arty.Api.Data.Tenant.RichText.GovernedRichTextReferenceTenantService>();
builder.Services.AddScoped<
    Arty.Api.Data.Tenant.RichText.GovernedRichTextReferencePersistenceValidator>();
builder.Services.AddScoped<
    Arty.Api.Data.Tenant.RichText.GovernedRichTextEditLeaseTenantService>();

builder.Services.AddScoped<
    Arty.Api.Data.Tenant.RichText.GovernedRichTextCollaborationEndpointAuthorizationService>();
builder.Services.AddScoped<Arty.Api.Services.ComplianceOperations.ComplianceOperationsAccessService>();

builder.Services.AddScoped<Arty.Api.Services.ComplianceOperations.ComplianceOperationsSettingsService>();
builder.Services.AddScoped<Arty.Api.Services.ComplianceOperations.ComplianceOperationsProviderPortfolioReadService>();
builder.Services.AddScoped<Arty.Api.Services.ComplianceOperations.ComplianceOperationsSettingsLiveValidationMaintenanceService>();

builder.Services.AddScoped<Arty.Api.Services.ComplianceOperations.ComplianceOperationsInventorySchemaLiveValidationMaintenanceService>();

builder.Services.AddScoped<Arty.Api.Services.ComplianceOperations.ComplianceOperationsInventoryIngestionLiveValidationMaintenanceService>();

builder.Services.AddScoped<Arty.Api.Services.ComplianceOperations.ComplianceOperationsInventoryRemainingProjectionLiveValidationMaintenanceService>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft.IComplianceMicrosoftAccessTokenProvider,
    Arty.Api.Services.ComplianceOperations.Microsoft.MsalComplianceMicrosoftAccessTokenProvider>();

builder.Services
    .AddHttpClient(
        Arty.Api.Services.ComplianceOperations.Microsoft
            .ComplianceMicrosoftGraphClient
            .HttpClientName,
        client =>
        {
            client.Timeout =
                TimeSpan.FromSeconds(60);
        })
    .ConfigurePrimaryHttpMessageHandler(
        () =>
            new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                AutomaticDecompression =
                    System.Net.DecompressionMethods.GZip |
                    System.Net.DecompressionMethods.Deflate,
                ConnectTimeout =
                    TimeSpan.FromSeconds(10),
                PooledConnectionLifetime =
                    TimeSpan.FromMinutes(10)
            });

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceMicrosoftGraphClient>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceMicrosoftConnectionTenantService>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceMicrosoftInventoryOrchestratorTenantService>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceEntraUsersCollector>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceEntraGroupsCollector>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceEntraPrivilegedAccessCollector>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceEntraInventorySyncCoordinatorTenantService>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceIntuneDevicesCollector>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceIntuneSoftwareCollector>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceIntuneInventorySyncCoordinatorTenantService>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft.IComplianceDefenderAccessTokenProvider,
    Arty.Api.Services.ComplianceOperations.Microsoft.MsalComplianceDefenderAccessTokenProvider>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceDefenderConnectionTenantService>();

builder.Services.AddSingleton<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .IComplianceConnectionBootstrapInstanceIdentity,
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ConfigurationComplianceConnectionBootstrapInstanceIdentity>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .IComplianceDefenderConnectionEnrollmentSecurity,
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceDefenderConnectionEnrollmentSecurity>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .IComplianceIntuneConnectionEnrollmentSecurity,
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceIntuneConnectionEnrollmentSecurity>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .IComplianceAzureConnectionEnrollmentSecurity,
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceAzureConnectionEnrollmentSecurity>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceDefenderConnectionEnrollmentTenantService>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceIntuneConnectionEnrollmentTenantService>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceAzureConnectionEnrollmentTenantService>();



builder.Services.AddSingleton<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceDefenderOnboardingPackageService>();

builder.Services.AddSingleton<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceIntuneOnboardingPackageService>();
builder.Services.AddSingleton<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceAzureOnboardingPackageService>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceIntuneConnectionActivationTenantService>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceAzureConnectionActivationTenantService>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceDefenderConnectionActivationTenantService>();

builder.Services
    .AddHttpClient(
        Arty.Api.Services.ComplianceOperations.Microsoft
            .ComplianceDefenderApiClient
            .HttpClientName,
        client =>
        {
            client.Timeout =
                TimeSpan.FromSeconds(
                    60);
        })
    .ConfigurePrimaryHttpMessageHandler(
        () =>
            new SocketsHttpHandler
            {
                AllowAutoRedirect = false,

                AutomaticDecompression =
                    System.Net.DecompressionMethods.GZip |
                    System.Net.DecompressionMethods.Deflate,

                ConnectTimeout =
                    TimeSpan.FromSeconds(
                        10),

                PooledConnectionLifetime =
                    TimeSpan.FromMinutes(
                        10)
            });

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceDefenderApiClient>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceDefenderInventoryOrchestratorTenantService>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceDefenderMachinesCollector>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceDefenderInventorySyncCoordinatorTenantService>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft.IComplianceAzureAccessTokenProvider,
    Arty.Api.Services.ComplianceOperations.Microsoft.MsalComplianceAzureAccessTokenProvider>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceAzureConnectionTenantService>();

builder.Services
    .AddHttpClient(
        Arty.Api.Services.ComplianceOperations.Microsoft
            .ComplianceAzureResourceManagerClient
            .HttpClientName,
        client =>
        {
            client.Timeout =
                TimeSpan.FromSeconds(
                    60);
        })
    .ConfigurePrimaryHttpMessageHandler(
        () =>
            new SocketsHttpHandler
            {
                AllowAutoRedirect = false,

                AutomaticDecompression =
                    System.Net.DecompressionMethods.GZip |
                    System.Net.DecompressionMethods.Deflate,

                ConnectTimeout =
                    TimeSpan.FromSeconds(
                        10),

                PooledConnectionLifetime =
                    TimeSpan.FromMinutes(
                        10)
            });

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceAzureResourceManagerClient>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceAzureInventoryOrchestratorTenantService>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceAzureResourcesCollector>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceAzureRoleAssignmentsCollector>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceAzureInventorySyncCoordinatorTenantService>();







builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations
        .ComplianceOperationsSourceHealthTenantService>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations
        .ComplianceOperationsSourceSyncDispatcherTenantService>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations
        .ComplianceOperationsScheduledReconciliationSweepService>();

builder.Services.AddHostedService<
    Arty.Api.Services.ComplianceOperations
        .ComplianceOperationsScheduledReconciliationHostedService>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceMicrosoftGraphChangeNotificationSecurity>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceEntraChangeNotificationQueueTenantService>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceEntraEventSyncTenantService>();

builder.Services.AddHostedService<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceEntraEventSyncHostedService>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceMicrosoftGraphCallbackUriAuthority>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceMicrosoftGraphSubscriptionApiClient>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceMicrosoftGraphSubscriptionStateTenantService>();

builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceMicrosoftGraphSubscriptionTenantService>();

builder.Services.AddHostedService<
    Arty.Api.Services.ComplianceOperations.Microsoft
        .ComplianceMicrosoftGraphSubscriptionHostedService>();
builder.Services
    .AddOptions<
        Arty.Api.Data.Tenant.ComplianceOperations
            .ComplianceOperationsChangeReviewMaterializationWorkerOptions>()
    .Bind(
        builder.Configuration.GetSection(
            Arty.Api.Data.Tenant.ComplianceOperations
                .ComplianceOperationsChangeReviewMaterializationWorkerOptions
                .SectionName))
    .Validate(
        options =>
            options.IntervalSeconds >= 5 &&
            options.IntervalSeconds <= 3600,
        "Compliance Operations Change Review materialization interval must be between 5 and 3600 seconds.")
    .Validate(
        options =>
            options.BatchSize >= 1 &&
            options.BatchSize <= 1000,
        "Compliance Operations Change Review materialization batch size must be between 1 and 1000.")
    .ValidateOnStart();

builder.Services.AddHostedService<
    Arty.Api.Data.Tenant.ComplianceOperations
        .ComplianceOperationsChangeReviewMaterializationWorker>();
builder.Services
    .AddOptions<
        Arty.Api.Data.Tenant.ComplianceOperations
            .ComplianceOperationsScheduledReviewMaterializationWorkerOptions>()
    .Bind(
        builder.Configuration.GetSection(
            Arty.Api.Data.Tenant.ComplianceOperations
                .ComplianceOperationsScheduledReviewMaterializationWorkerOptions
                .SectionName))
    .Validate(
        options =>
            options.IntervalSeconds >= 5 &&
            options.IntervalSeconds <= 3600,
        "Compliance Operations Scheduled Review materialization interval must be between 5 and 3600 seconds.")
    .Validate(
        options =>
            options.BatchSize >= 1 &&
            options.BatchSize <= 1000,
        "Compliance Operations Scheduled Review materialization batch size must be between 1 and 1000.")
    .ValidateOnStart();

builder.Services.AddHostedService<
    Arty.Api.Data.Tenant.ComplianceOperations
        .ComplianceOperationsScheduledReviewMaterializationWorker>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations
        .ComplianceEntraSourceSyncLiveValidationMaintenanceService>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations
        .ComplianceEntraSourceBindingRepairMaintenanceService>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations
        .ComplianceEntraCapabilityPersistenceLiveValidationMaintenanceService>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations
        .ComplianceEntraDeepIntegrityLiveValidationMaintenanceService>();
builder.Services.AddScoped<
    Arty.Api.Services.ComplianceOperations
        .ComplianceRemainingProviderSourceSyncLiveValidationMaintenanceService>();
builder.Services.AddScoped<Arty.Api.Services.Administration.IApplicationUserAssignmentPages, Arty.Api.Services.Administration.ApplicationUserAssignmentPages>();
builder.Services.AddScoped<Arty.Api.Services.Administration.IApplicationUserSyncConnectionResolver, Arty.Api.Services.Administration.ApplicationUserSyncConnectionResolver>();
builder.Services.AddScoped<Arty.Api.Services.Administration.ApplicationUserAssignmentReader>();
builder.Services.AddScoped<Arty.Api.Services.Administration.IApplicationUserSyncPreviewService>(services => services.GetRequiredService<Arty.Api.Services.Administration.ApplicationUserSyncPreviewService>());
builder.Services.AddScoped<Arty.Api.Services.Administration.IApplicationUserSyncConfigurationCatalog, Arty.Api.Services.Administration.ApplicationUserSyncConfigurationCatalog>();
builder.Services.AddScoped<Arty.Api.Services.Administration.ApplicationUserSyncConfigurationService>();
builder.Services.AddScoped<Arty.Api.Services.Administration.ApplicationUserSynchronizationService>();
builder.Services.AddScoped<Arty.Api.Services.Administration.ApplicationUserScheduledSynchronizationSweepService>();
builder.Services.AddHostedService<Arty.Api.Services.Administration.ApplicationUserScheduledSynchronizationHostedService>();
builder.Services.AddScoped<Arty.Api.Services.Administration.ApplicationUserSyncSourceService>();
builder.Services.AddScoped<Arty.Api.Services.Administration.ApplicationUserSyncPreviewService>();
builder.Services.AddScoped<Arty.Api.Services.Administration.ApplicationUserDirectoryService>();
var app = builder.Build();


if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--validate-compliance-settings-live",
            StringComparison.OrdinalIgnoreCase)))
{
    using var scope =
        app.Services.CreateScope();

    var maintenance =
        scope.ServiceProvider
            .GetRequiredService<
                Arty.Api.Services.ComplianceOperations
                    .ComplianceOperationsSettingsLiveValidationMaintenanceService>();

    var states =
        await maintenance.ValidateAllAsync();

    foreach (var state in states)
    {
        var failureMessage =
            string.IsNullOrWhiteSpace(
                state.FailureMessage)
                ? string.Empty
                : state.FailureMessage.Replace(
                    "|",
                    "/",
                    StringComparison.Ordinal);

        Console.WriteLine(
            $"COMPLIANCE_SETTINGS_LIVE|organization={state.OrganizationId}|authorityResolved={state.AuthorityResolved}|step240CMigrationApplied={state.Step240CMigrationApplied}|settingsChangedMigrationApplied={state.Step240CSettingsChangedMigrationApplied}|defaultRead={state.DefaultReadValidated}|defaultSaveNoOp={state.DefaultSaveNoOpValidated}|firstPersistence={state.FirstPersistenceValidated}|persistenceNoOp={state.PersistenceNoOpValidated}|postgresJsonbSemanticNoOp={state.PostgreSqlJsonbSemanticNoOpValidated}|update={state.UpdateValidated}|staleTokenRejected={state.StaleTokenRejected}|staleSemanticTokenRejected={state.StaleTokenSemanticEqualityRejected}|audit={state.AuditValidated}|durableEvent={state.DurableEventValidated}|rollback={state.RollbackValidated}|passed={state.Passed}|failureCode={state.FailureCode ?? string.Empty}|failureMessage={failureMessage}");
    }

    var passedCount =
        states.Count(
            state =>
                state.Passed);

    Console.WriteLine(
        $"COMPLIANCE_SETTINGS_LIVE_COMPLETE|tenants={states.Count}|passed={passedCount}|failed={states.Count - passedCount}|syntheticPersistenceRetained=false");

    if (
        states.Count == 0 ||
        passedCount != states.Count
    )
    {
        throw new InvalidOperationException(
            "Compliance Operations live settings validation failed.");
    }

    return;
}

if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--inspect-target-friendly-numbers",
            StringComparison.OrdinalIgnoreCase)))
{
    using var scope =
        app.Services.CreateScope();

    var maintenance =
        scope.ServiceProvider
            .GetRequiredService<
                TargetFriendlyNumberPreflightMaintenanceService>();

    var states =
        await maintenance
            .InspectAllAsync();

    foreach (var state in states)
    {
        Console.WriteLine(
            $"FRIENDLY_NUMBER_PREFLIGHT|organization={state.OrganizationId}|authorityResolved={state.AuthorityResolved}|step240B3Applied={state.Step240B3Applied}|sequenceTableExists={state.SequenceTableExists}|safeToMigrate={state.SafeToMigrate}|failureCode={state.FailureCode ?? string.Empty}");

        if (state.Tasks is not null)
        {
            Console.WriteLine(
                $"FRIENDLY_NUMBER_DOMAIN|organization={state.OrganizationId}|domain=Task|records={state.Tasks.RecordCount}|duplicates={state.Tasks.DuplicateKeyCount}|max={state.Tasks.MaximumNumericSuffix}|fitsInt64={state.Tasks.MaximumFitsInt64}");
        }

        if (state.Findings is not null)
        {
            Console.WriteLine(
                $"FRIENDLY_NUMBER_DOMAIN|organization={state.OrganizationId}|domain=Finding|records={state.Findings.RecordCount}|duplicates={state.Findings.DuplicateKeyCount}|max={state.Findings.MaximumNumericSuffix}|fitsInt64={state.Findings.MaximumFitsInt64}");
        }

        if (state.Poams is not null)
        {
            Console.WriteLine(
                $"FRIENDLY_NUMBER_DOMAIN|organization={state.OrganizationId}|domain=POAM|records={state.Poams.RecordCount}|duplicates={state.Poams.DuplicateKeyCount}|max={state.Poams.MaximumNumericSuffix}|fitsInt64={state.Poams.MaximumFitsInt64}");
        }

        foreach (
            var duplicate
            in state.Tasks?.DuplicateSamples ??
                Array.Empty<TargetFriendlyNumberDuplicateSummary>())
        {
            Console.WriteLine(
                $"FRIENDLY_NUMBER_DUPLICATE|organization={state.OrganizationId}|domain=Task|identifier={duplicate.Identifier}|count={duplicate.Count}");
        }

        foreach (
            var duplicate
            in state.Findings?.DuplicateSamples ??
                Array.Empty<TargetFriendlyNumberDuplicateSummary>())
        {
            Console.WriteLine(
                $"FRIENDLY_NUMBER_DUPLICATE|organization={state.OrganizationId}|domain=Finding|identifier={duplicate.Identifier}|count={duplicate.Count}");
        }

        foreach (
            var duplicate
            in state.Poams?.DuplicateSamples ??
                Array.Empty<TargetFriendlyNumberDuplicateSummary>())
        {
            Console.WriteLine(
                $"FRIENDLY_NUMBER_DUPLICATE|organization={state.OrganizationId}|domain=POAM|identifier={duplicate.Identifier}|count={duplicate.Count}");
        }

        if (!string.IsNullOrWhiteSpace(
                state.FailureMessage))
        {
            Console.WriteLine(
                $"FRIENDLY_NUMBER_PREFLIGHT_REASON|organization={state.OrganizationId}|reason={state.FailureMessage.Replace("|", "/", StringComparison.Ordinal)}");
        }
    }

    var safeCount =
        states.Count(
            state =>
                state.SafeToMigrate);

    Console.WriteLine(
        $"FRIENDLY_NUMBER_PREFLIGHT_COMPLETE|tenants={states.Count}|safe={safeCount}|unsafe={states.Count - safeCount}|databaseChanged=false|migrationApplied=false");

    return;
}

if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--validate-compliance-inventory-schema-live",
            StringComparison.OrdinalIgnoreCase)))
{
    using var scope =
        app.Services.CreateScope();

    var validator =
        scope.ServiceProvider
            .GetRequiredService<
                Arty.Api.Services.ComplianceOperations
                    .ComplianceOperationsInventorySchemaLiveValidationMaintenanceService>();

    var states =
        await validator.ValidateAllAsync();

    foreach (var state in states)
    {
        Console.WriteLine(
            $"COMPLIANCE_INVENTORY_SCHEMA_LIVE|organization={state.OrganizationId:D}|authorityResolved={state.AuthorityResolved}|postgres={state.PostgreSqlProvider}|migrationHistory={state.MigrationHistoryCount}/1|tables={state.TablesFound}/{state.TablesExpected}|uniqueIndexes={state.UniqueIndexesFound}/{state.UniqueIndexesExpected}|checks={state.CheckConstraintsFound}/{state.CheckConstraintsExpected}|jsonb={state.JsonbColumnsFound}/{state.JsonbColumnsExpected}|deviceIdentifierLookupPresent={state.DeviceIdentifierLookupPresent}|deviceIdentifierLookupUnique={state.DeviceIdentifierLookupUnique}|passed={state.Passed}|failureCode={state.FailureCode}|failureMessage={state.FailureMessage}");
    }

    var passed =
        states.Count(
            state =>
                state.Passed);

    Console.WriteLine(
        $"COMPLIANCE_INVENTORY_SCHEMA_LIVE_COMPLETE|tenants={states.Count}|passed={passed}|failed={states.Count - passed}|databaseChanged=false");

    return;
}

if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--validate-compliance-inventory-ingestion-live",
            StringComparison.OrdinalIgnoreCase)))
{
    using var scope =
        app.Services.CreateScope();

    var validator =
        scope.ServiceProvider
            .GetRequiredService<
                Arty.Api.Services.ComplianceOperations
                    .ComplianceOperationsInventoryIngestionLiveValidationMaintenanceService>();

    var states =
        await validator.ValidateAllAsync();

    foreach (var state in states)
    {
        Console.WriteLine(
            $"COMPLIANCE_INVENTORY_INGESTION_LIVE|organization={state.OrganizationId:D}|authorityResolved={state.AuthorityResolved}|postgres={state.PostgreSqlProvider}|migrationApplied={state.MigrationApplied}|transactionalIdempotency={state.TransactionalIdempotencyValidated}|rollback={state.RollbackValidated}|concurrentRaceExecuted={state.ConcurrentRaceExecuted}|concurrentRaceConverged={state.ConcurrentRaceConverged}|cleanup={state.CleanupValidated}|syntheticPersistenceRetained={state.SyntheticPersistenceRetained}|passed={state.Passed}|failureCode={state.FailureCode}|failureMessage={state.FailureMessage}");
    }

    var passed =
        states.Count(
            state =>
                state.Passed);

    var syntheticPersistenceRetained =
        states.Any(
            state =>
                state.SyntheticPersistenceRetained);

    Console.WriteLine(
        $"COMPLIANCE_INVENTORY_INGESTION_LIVE_COMPLETE|tenants={states.Count}|passed={passed}|failed={states.Count - passed}|syntheticPersistenceRetained={syntheticPersistenceRetained.ToString().ToLowerInvariant()}");

    return;
}

if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--validate-compliance-inventory-remaining-projections-live",
            StringComparison.OrdinalIgnoreCase)))
{
    using var scope =
        app.Services.CreateScope();

    var validator =
        scope.ServiceProvider
            .GetRequiredService<
                Arty.Api.Services.ComplianceOperations
                    .ComplianceOperationsInventoryRemainingProjectionLiveValidationMaintenanceService>();

    var states =
        await validator.ValidateAllAsync();

    foreach (var state in states)
    {
        Console.WriteLine(
            $"COMPLIANCE_INVENTORY_REMAINING_LIVE|organization={state.OrganizationId:D}|authorityResolved={state.AuthorityResolved}|postgres={state.PostgreSqlProvider}|migrationApplied={state.MigrationApplied}|groupMembership={state.GroupMembershipValidated}|groupOwner={state.GroupOwnerValidated}|privileged={state.PrivilegedAssignmentValidated}|unknownPrivilegeRetained={state.UnknownPrivilegeRetentionValidated}|serviceAccountCandidate={state.ServiceAccountLikelyValidated}|softwareProduct={state.SoftwareProductValidated}|softwareVersion={state.SoftwareVersionValidated}|softwareInstallation={state.SoftwareInstallationValidated}|relationshipDeletion={state.RelationshipDeletionValidated}|rollback={state.RollbackValidated}|cleanup={state.CleanupValidated}|syntheticPersistenceRetained={state.SyntheticPersistenceRetained}|passed={state.Passed}|failureCode={state.FailureCode}|failureMessage={state.FailureMessage}");
    }

    var passed =
        states.Count(
            state =>
                state.Passed);

    var syntheticPersistenceRetained =
        states.Any(
            state =>
                state.SyntheticPersistenceRetained);

    Console.WriteLine(
        $"COMPLIANCE_INVENTORY_REMAINING_LIVE_COMPLETE|tenants={states.Count}|passed={passed}|failed={states.Count - passed}|syntheticPersistenceRetained={syntheticPersistenceRetained.ToString().ToLowerInvariant()}");

    return;
}

if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--inspect-compliance-entra-live-operator-candidates",
            StringComparison.OrdinalIgnoreCase)))
{
    using var operatorInspectionScope =
        app.Services.CreateScope();

    var inspector =
        operatorInspectionScope.ServiceProvider
            .GetRequiredService<
                Arty.Api.Services.ComplianceOperations
                    .ComplianceEntraSourceSyncLiveValidationMaintenanceService>();

    var result =
        await inspector.InspectProvisioningOperatorsAsync(
            Environment.GetEnvironmentVariable(
                "ARTY_COMPLIANCE_LIVE_ENTRA_TENANT_ID"));

    Console.WriteLine(
        $"COMPLIANCE_ENTRA_OPERATOR_INSPECTION|organization={result.OrganizationId:D}|organizationName={result.OrganizationName}|directoryTenantId={result.DirectoryTenantId:D}|candidates={result.Candidates.Count}");

    foreach (var candidate in result.Candidates)
    {
        Console.WriteLine(
            $"COMPLIANCE_ENTRA_OPERATOR_CANDIDATE|userId={candidate.UserId:D}|displayName={candidate.DisplayName}|email={candidate.Email}|matchingEntraIdentity={candidate.MatchingEntraIdentity}|matchingEntraIdentityCount={candidate.MatchingEntraIdentityCount}");
    }

    Console.WriteLine(
        "COMPLIANCE_ENTRA_OPERATOR_INSPECTION_COMPLETE");

    return;
}

if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--provision-compliance-entra-source-sync-live",
            StringComparison.OrdinalIgnoreCase)))
{
    using var provisioningScope =
        app.Services.CreateScope();

    var provisioner =
        provisioningScope.ServiceProvider
            .GetRequiredService<
                Arty.Api.Services.ComplianceOperations
                    .ComplianceEntraSourceSyncLiveValidationMaintenanceService>();

    var result =
        await provisioner.ProvisionAsync(
            new Arty.Api.Services.ComplianceOperations
                .ComplianceEntraSourceSyncLiveProvisioningRequest(
                    Environment.GetEnvironmentVariable(
                        "ARTY_COMPLIANCE_LIVE_ENTRA_TENANT_ID"),
                    Environment.GetEnvironmentVariable(
                        "ARTY_COMPLIANCE_LIVE_ENTRA_CLIENT_ID"),
                    Environment.GetEnvironmentVariable(
                        "ARTY_COMPLIANCE_LIVE_ENTRA_CREDENTIAL_REFERENCE"),
                    Environment.GetEnvironmentVariable(
                        "ARTY_COMPLIANCE_LIVE_OPERATOR_USER_ID")));

    Console.WriteLine(
        $"COMPLIANCE_ENTRA_SOURCE_SYNC_PROVISIONED|organization={result.OrganizationId:D}|connectionId={result.ConnectionId:D}|connectionVersionId={result.ConnectionVersionId:D}|connectionVersion={result.ConnectionVersionNumber}|settingsVersion={result.SettingsVersion}|connectionResolved={result.ConnectionResolved}|entraSourceBound={result.EntraSourceBound}");

    return;
}

if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--run-application-user-sync-sweep",
            StringComparison.OrdinalIgnoreCase)))
{
    using var applicationUserSyncScope =
        app.Services.CreateScope();

    var applicationUserSyncSweep =
        applicationUserSyncScope.ServiceProvider
            .GetRequiredService<
                Arty.Api.Services.Administration
                    .ApplicationUserScheduledSynchronizationSweepService>();

    var applicationUserSyncResult =
        await applicationUserSyncSweep
            .SweepAsync(
                force:
                    true);

    Console.WriteLine(
        $"APPLICATION_USER_SYNC_SWEEP|evaluated={applicationUserSyncResult.EvaluatedSources}|due={applicationUserSyncResult.DueSources}|succeeded={applicationUserSyncResult.SucceededSources}|replayed={applicationUserSyncResult.ReplayedSources}|failed={applicationUserSyncResult.FailedSources}");

    if (applicationUserSyncResult.FailedSources > 0)
    {
        throw new InvalidOperationException(
            "One or more approved Enterprise Application user sources failed routine synchronization.");
    }

    return;
}

if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--repair-compliance-entra-source-current-binding",
            StringComparison.OrdinalIgnoreCase)))
{
    using var repairScope =
        app.Services.CreateScope();

    var repair =
        repairScope.ServiceProvider
            .GetRequiredService<
                Arty.Api.Services.ComplianceOperations
                    .ComplianceEntraSourceBindingRepairMaintenanceService>();

    var result =
        await repair.RepairAsync(
            Environment.GetEnvironmentVariable(
                "ARTY_COMPLIANCE_LIVE_ENTRA_TENANT_ID"),
            Environment.GetEnvironmentVariable(
                "ARTY_COMPLIANCE_LIVE_OPERATOR_USER_ID"));

    Console.WriteLine(
        $"COMPLIANCE_ENTRA_SOURCE_BINDING_REPAIR|organization={result.OrganizationId:D}|connectionId={result.ConnectionId:D}|previousConnectionVersionId={result.PreviousConnectionVersionId:D}|currentConnectionVersionId={result.CurrentConnectionVersionId:D}|currentConnectionVersion={result.CurrentConnectionVersionNumber}|changed={result.BindingChanged}|settingsVersion={result.SettingsVersion}");

    return;
}

if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--inspect-compliance-entra-source-sync-live-config",
            StringComparison.OrdinalIgnoreCase)))
{
    using var inspectionScope =
        app.Services.CreateScope();

    var inspector =
        inspectionScope.ServiceProvider
            .GetRequiredService<
                Arty.Api.Services.ComplianceOperations
                    .ComplianceEntraSourceSyncLiveValidationMaintenanceService>();

    var inspectionStates =
        await inspector.InspectAllAsync();

    foreach (var state in inspectionStates)
    {
        var executableCandidates =
            state.Candidates.Count(
                candidate =>
                    candidate.Executable);

        Console.WriteLine(
            $"COMPLIANCE_ENTRA_SOURCE_SYNC_CONFIG|organization={state.OrganizationId:D}|organizationName={state.OrganizationName}|organizationSlug={state.OrganizationSlug}|organizationActive={state.OrganizationActive}|entraExternalTenantIds={string.Join(",", state.EnabledEntraExternalTenantIds)}|dataSourcesPersisted={state.DataSourcesSectionPersisted}|entraRulePresent={state.EntraRulePresent}|configuredConnectionId={state.ConfiguredConnectionId}|configuredConnectionVersionId={state.ConfiguredConnectionVersionId}|configuredIdentityComplete={state.ConfiguredConnectionIdentityComplete}|graphCandidates={state.Candidates.Count}|executableCandidates={executableCandidates}");

        foreach (var candidate in state.Candidates)
        {
            Console.WriteLine(
                $"COMPLIANCE_ENTRA_SOURCE_SYNC_CONFIG_CANDIDATE|organization={state.OrganizationId:D}|connectionId={candidate.ConnectionId:D}|status={candidate.Status}|publishedVersion={candidate.PublishedVersionNumber}|connectionVersionId={candidate.ConnectionVersionId}|authenticationMode={candidate.AuthenticationMode}|credentialReferencePresent={candidate.CredentialReferencePresent}|credentialReferenceOpaque={candidate.CredentialReferenceOpaque}|executable={candidate.Executable}|failureCode={candidate.FailureCode}");
        }
    }

    Console.WriteLine(
        $"COMPLIANCE_ENTRA_SOURCE_SYNC_CONFIG_COMPLETE|tenants={inspectionStates.Count}");

    return;
}
if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--validate-compliance-entra-source-sync-live",
            StringComparison.OrdinalIgnoreCase)))
{
    using var scope =
        app.Services.CreateScope();

    var validator =
        scope.ServiceProvider
            .GetRequiredService<
                Arty.Api.Services.ComplianceOperations
                    .ComplianceEntraSourceSyncLiveValidationMaintenanceService>();

    var states =
        await validator.ValidateAllAsync();

    foreach (var state in states)
    {
        Console.WriteLine(
            $"COMPLIANCE_ENTRA_SOURCE_SYNC_LIVE|organization={state.OrganizationId:D}|configured={state.EntraConfigured}|connectionId={state.ConnectionId}|connectionVersionId={state.ConnectionVersionId}|connectionIdentityComplete={state.ConnectionIdentityComplete}|runs={state.RunCount}|runScopes={state.RunScopesValidated}|runsPersisted={state.RunsPersisted}|health={state.SourceHealthValidated}|authority={state.SourceAuthorityKey}|users={state.UserBindingCount}|groups={state.GroupBindingCount}|privileged={state.PrivilegedBindingCount}|privilegedTotal={state.PrivilegedTotalBindingCount}|privilegedUnbound={state.PrivilegedUnboundBindingCount}|privilegedObservations={state.PrivilegedObservationCount}|privilegedCurrentCanonical={state.PrivilegedCurrentCanonicalCount}|privilegedUnboundMethods={state.PrivilegedUnboundMatchMethods}|privilegedReadTotal={state.PrivilegedReadTotalCount}|privilegedReadUsers={state.PrivilegedReadDistinctUserCount}|privilegedReadDirect={state.PrivilegedReadDirectCount}|privilegedReadGroupBased={state.PrivilegedReadGroupBasedCount}|privilegedReadValid={state.PrivilegedReadProjectionValidated}|canonicalReferences={state.CanonicalReferencesValidated}|userInventory={state.UserInventoryObserved}|passed={state.Passed}|failureCode={state.FailureCode}|failureMessage={state.FailureMessage}");
    }

    var passed =
        states.Count(
            state =>
                state.Passed);

    Console.WriteLine(
        $"COMPLIANCE_ENTRA_SOURCE_SYNC_LIVE_COMPLETE|tenants={states.Count}|passed={passed}|failed={states.Count - passed}");

    if (states.Count == 0)
    {
        throw new InvalidOperationException(
            "No canonically authoritative tenant has a configured Entra source connection.");
    }

    if (passed != states.Count)
    {
        throw new InvalidOperationException(
            "One or more configured Entra source-sync live validations failed.");
    }

    return;
}
if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--validate-compliance-entra-deep-integrity-read-only",
            StringComparison.OrdinalIgnoreCase)))
{
    using var scope =
        app.Services.CreateScope();

    var validator =
        scope.ServiceProvider
            .GetRequiredService<
                Arty.Api.Services.ComplianceOperations
                    .ComplianceEntraDeepIntegrityLiveValidationMaintenanceService>();

    var states =
        await validator.ValidateAllAsync();

    foreach (var state in states)
    {
        Console.WriteLine(
            $"COMPLIANCE_ENTRA_DEEP_INTEGRITY|organization={state.OrganizationId:D}|configured={state.Configured}|postgres={state.PostgreSqlProvider}|isolationClean={state.IsolationClean}|healthHealthy={state.HealthHealthy}|runGroupFound={state.RunGroupFound}|runs={state.CorrelatedRunCount}|cursorValid={state.CursorValid}|users={state.UserBindingCount}|groups={state.GroupBindingCount}|privileged={state.PrivilegedBindingCount}|canonicalReferences={state.CanonicalReferencesValid}|userObservations={state.UserObservationCount}|userFlags={state.UserObservationFlagsValid}|serviceAccountSignalUsers={state.ServiceAccountSignalUserCount}|activeAutomaticCandidates={state.ActiveAutomaticServiceAccountCandidateCount}|serviceAccountConsistency={state.ServiceAccountConsistencyValid}|capabilityPersistenceObserved={state.CapabilityPersistenceObserved}|capabilityBackfillRequired={state.CapabilityBackfillRequired}|coreIntegrity={state.CoreIntegrityPassed}|passed={state.Passed}|failureCode={state.FailureCode}|failureMessage={state.FailureMessage}");
    }

    var configured =
        states.Count(
            state =>
                state.Configured);

    var passed =
        states.Count(
            state =>
                state.Passed);

    var backfillRequired =
        states.Count(
            state =>
                state.CapabilityBackfillRequired);

    Console.WriteLine(
        $"COMPLIANCE_ENTRA_DEEP_INTEGRITY_COMPLETE|tenants={states.Count}|configured={configured}|passed={passed}|failed={states.Count - passed}|capabilityBackfillRequired={backfillRequired}|databaseChanged=false|graphCalled=false");

    if (
        states.Count == 0 ||
        configured == 0 ||
        passed != states.Count)
    {
        throw new InvalidOperationException(
            "Compliance Entra deep-integrity validation failed.");
    }

    return;
}
if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--inspect-compliance-remaining-provider-source-sync-live-config",
            StringComparison.OrdinalIgnoreCase)))
{
    using var scope =
        app.Services.CreateScope();

    var inspector =
        scope.ServiceProvider
            .GetRequiredService<
                Arty.Api.Services.ComplianceOperations
                    .ComplianceRemainingProviderSourceSyncLiveValidationMaintenanceService>();

    var states =
        await inspector.InspectAllAsync();

    foreach (var state in states)
    {
        var failureMessage =
            string.IsNullOrWhiteSpace(
                state.FailureMessage)
                ? string.Empty
                : state.FailureMessage.Replace(
                    "|",
                    "/",
                    StringComparison.Ordinal);

        Console.WriteLine(
            $"COMPLIANCE_REMAINING_PROVIDER_CONFIG|organization={state.OrganizationId:D}|organizationName={state.OrganizationName}|organizationSlug={state.OrganizationSlug}|source={state.SourceKey}|rulePresent={state.RulePresent}|configured={state.Configured}|connectionIdentityComplete={state.ConnectionIdentityComplete}|connectionId={state.ConnectionId}|connectionVersionId={state.ConnectionVersionId}|configurationValid={state.ConfigurationValid}|failureCode={state.FailureCode}|failureMessage={failureMessage}");
    }

    var configuredCount =
        states.Count(
            state =>
                state.Configured);

    var invalidCount =
        states.Count(
            state =>
                !state.ConfigurationValid);

    Console.WriteLine(
        $"COMPLIANCE_REMAINING_PROVIDER_CONFIG_COMPLETE|states={states.Count}|configured={configuredCount}|unconfigured={states.Count - configuredCount}|invalid={invalidCount}|databaseChanged=false|remoteApiCalled=false");

    if (invalidCount != 0)
    {
        throw new InvalidOperationException(
            "One or more remaining-provider data-source configurations are invalid.");
    }

    return;
}
if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--validate-compliance-remaining-provider-source-sync-live",
            StringComparison.OrdinalIgnoreCase)))
{
    using var scope =
        app.Services.CreateScope();

    var validator =
        scope.ServiceProvider
            .GetRequiredService<
                Arty.Api.Services.ComplianceOperations
                    .ComplianceRemainingProviderSourceSyncLiveValidationMaintenanceService>();

    var states =
        await validator.ValidateAllAsync();

    foreach (var state in states)
    {
        var failureMessage =
            string.IsNullOrWhiteSpace(
                state.FailureMessage)
                ? string.Empty
                : state.FailureMessage.Replace(
                    "|",
                    "/",
                    StringComparison.Ordinal);

        Console.WriteLine(
            $"COMPLIANCE_REMAINING_PROVIDER_SOURCE_SYNC_LIVE|organization={state.OrganizationId:D}|source={state.SourceKey}|configured={state.Configured}|connectionIdentityComplete={state.ConnectionIdentityComplete}|connectionId={state.ConnectionId}|connectionVersionId={state.ConnectionVersionId}|runs={state.RunCount}|runScopes={state.RunScopesValidated}|runsPersisted={state.RunsPersisted}|health={state.SourceHealthValidated}|boundObjects={state.BoundSourceObjectCount}|observations={state.ObservationCount}|passed={state.Passed}|failureCode={state.FailureCode}|failureMessage={failureMessage}");
    }

    var configuredCount =
        states.Count(
            state =>
                state.Configured);

    var passedCount =
        states.Count(
            state =>
                state.Passed);

    var failedCount =
        states.Count -
        passedCount;

    Console.WriteLine(
        $"COMPLIANCE_REMAINING_PROVIDER_SOURCE_SYNC_LIVE_COMPLETE|states={states.Count}|configured={configuredCount}|passed={passedCount}|failed={failedCount}");

    if (failedCount != 0)
    {
        throw new InvalidOperationException(
            "One or more remaining provider source-sync live validations failed.");
    }

    return;
}
if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--validate-compliance-entra-capability-persistence-live",
            StringComparison.OrdinalIgnoreCase)))
{
    using var scope =
        app.Services.CreateScope();

    var validator =
        scope.ServiceProvider
            .GetRequiredService<
                Arty.Api.Services.ComplianceOperations
                    .ComplianceEntraCapabilityPersistenceLiveValidationMaintenanceService>();

    var states =
        await validator.ValidateAllAsync();

    foreach (var state in states)
    {
        Console.WriteLine(
            $"COMPLIANCE_ENTRA_CAPABILITY_PERSISTENCE_LIVE|organization={state.OrganizationId:D}|authorityResolved={state.AuthorityResolved}|postgres={state.PostgreSqlProvider}|migrationApplied={state.MigrationApplied}|columnPresent={state.ColumnPresent}|columnTypeValid={state.ColumnTypeValid}|columnLengthValid={state.ColumnLengthValid}|columnNullable={state.ColumnNullable}|passed={state.Passed}|failureCode={state.FailureCode}|failureMessage={state.FailureMessage}");
    }

    var passed =
        states.Count(
            state =>
                state.Passed);

    Console.WriteLine(
        $"COMPLIANCE_ENTRA_CAPABILITY_PERSISTENCE_LIVE_COMPLETE|tenants={states.Count}|passed={passed}|failed={states.Count - passed}|databaseChanged=false");

    if (
        states.Count == 0 ||
        passed != states.Count)
    {
        throw new InvalidOperationException(
            "Compliance Entra capability persistence live validation failed.");
    }

    return;
}
if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--migrate-tenants",
            StringComparison.OrdinalIgnoreCase)))
{
    using var scope =
        app.Services.CreateScope();

    var canonicalMigrationService =
        scope.ServiceProvider
            .GetRequiredService<
                CanonicalOrganizationDataMigrationService>();

    var migratedCount =
        await canonicalMigrationService
            .MigrateAllAsync();

    app.Logger.LogInformation(
        "Canonical Organization data migration completed for {TenantCount} authoritative tenant context(s).",
        migratedCount);

    return;
}


if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--inspect-cmmc-corrected-frameworks",
            StringComparison.OrdinalIgnoreCase)))
{
    using var scope =
        app.Services.CreateScope();

    var maintenance =
        scope.ServiceProvider
            .GetRequiredService<
                CmmcCorrectedFrameworkActivationMaintenanceService>();

    var states =
        await maintenance
            .InspectAllAsync();

    foreach (var state in states)
    {
        Console.WriteLine(
            $"CMMC_SOURCE_STATE|organization={state.OrganizationId}|state={state.State}|currentVersion={state.CurrentFrameworkVersionId}|currentLabel={state.CurrentVersionLabel}|currentStatus={state.CurrentVersionStatus}|currentTitle={state.CurrentControlTitle}|currentDiscussion={state.CurrentDiscussionPresent}|currentFurtherDiscussion={state.CurrentFurtherDiscussionPresent}|candidateExists={state.CandidateExists}|candidateStatus={state.CandidateStatus}|candidateCurrent={state.CandidateIsCurrent}|candidateTitle={state.CandidateControlTitle}|candidateDiscussion={state.CandidateDiscussionPresent}|candidateFurtherDiscussion={state.CandidateFurtherDiscussionPresent}");
    }

    Console.WriteLine(
        $"CMMC_SOURCE_INSPECTION_COMPLETE|tenants={states.Count}");

    return;
}


if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--stage-cmmc-corrected-frameworks",
            StringComparison.OrdinalIgnoreCase)))
{
    using var scope =
        app.Services.CreateScope();

    var maintenance =
        scope.ServiceProvider
            .GetRequiredService<
                CmmcCorrectedFrameworkActivationMaintenanceService>();

    var states =
        await maintenance
            .StageAllAsync();

    foreach (var state in states)
    {
        Console.WriteLine(
            $"CMMC_SOURCE_STAGE_RESULT|organization={state.OrganizationId}|state={state.State}|currentVersion={state.CurrentFrameworkVersionId}|currentLabel={state.CurrentVersionLabel}|currentStatus={state.CurrentVersionStatus}|currentTitle={state.CurrentControlTitle}|candidateExists={state.CandidateExists}|candidateStatus={state.CandidateStatus}|candidateCurrent={state.CandidateIsCurrent}|candidateTitle={state.CandidateControlTitle}|candidateDiscussion={state.CandidateDiscussionPresent}|candidateFurtherDiscussion={state.CandidateFurtherDiscussionPresent}");
    }

    Console.WriteLine(
        $"CMMC_SOURCE_STAGE_COMPLETE|tenants={states.Count}");

    return;
}

if (
    args.Any(argument =>
        string.Equals(
            argument,
            "--activate-cmmc-corrected-frameworks",
            StringComparison.OrdinalIgnoreCase)))
{
    using var scope =
        app.Services.CreateScope();

    var maintenance =
        scope.ServiceProvider
            .GetRequiredService<
                CmmcCorrectedFrameworkActivationMaintenanceService>();

    var states =
        await maintenance
            .ActivateAllAsync();

    foreach (var state in states)
    {
        Console.WriteLine(
            $"CMMC_SOURCE_ACTIVATION_RESULT|organization={state.OrganizationId}|state={state.State}|activationPerformed={state.ActivationPerformed}|currentVersion={state.CurrentFrameworkVersionId}|currentLabel={state.CurrentVersionLabel}|currentStatus={state.CurrentVersionStatus}|currentTitle={state.CurrentControlTitle}|currentDiscussion={state.CurrentDiscussionPresent}|currentFurtherDiscussion={state.CurrentFurtherDiscussionPresent}");
    }

    Console.WriteLine(
        $"CMMC_SOURCE_ACTIVATION_COMPLETE|tenants={states.Count}");

    return;
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}


// Middleware
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode =
            StatusCodes.Status500InternalServerError;

        await context.Response.WriteAsJsonAsync(new
        {
            error = "An unexpected server error occurred."
        });
    });
});

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (UnauthorizedAccessException)
    {
        if (context.Response.HasStarted)
        {
            throw;
        }

        context.Response.Clear();

        context.Response.StatusCode =
            StatusCodes.Status403Forbidden;

        await context.Response.WriteAsJsonAsync(new
        {
            error = "Access to the requested organization is forbidden."
        });
    }
});

app.UseCors("ArtyPortalDevelopment");

app.UseAuthentication();

app.UseAuthorization();
app.UseMiddleware<Arty.Api.Services.Artimation.ArtimationRunnerLeaseBodyLimitMiddleware>();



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
Arty.Api.Endpoints.ApplicationUserSyncConfigurationEndpoints.MapApplicationUserSyncConfigurationEndpoints(app);
Arty.Api.Endpoints.ApplicationUserSynchronizationEndpoints.MapApplicationUserSynchronizationEndpoints(app);
Arty.Api.Endpoints.ApplicationUserSyncSourceEndpoints.MapApplicationUserSyncSourceEndpoints(app);
Arty.Api.Endpoints.ApplicationUserSyncPreviewEndpoints.MapApplicationUserSyncPreviewEndpoints(app);
Arty.Api.Endpoints.ApplicationUserDirectoryEndpoints.MapApplicationUserDirectoryEndpoints(app);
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
                organizationId
            })
            : Results.Problem(
                "Unable to connect to the tenant database.");
    })
    .RequirePermission(ArtyPermissions.Organization.Manage);


// Assessment endpoints
app.MapAssessmentsEndpoints();
app.MapAssessmentConfigurationEndpoints();
app.MapAssessmentPointOfContactEndpoints();
app.MapAssessmentLandingEndpoints();


// Framework / scoring endpoints
app.MapFrameworksEndpoints();
app.MapDefinitionSchemasEndpoints();
app.MapArtifactDefinitionsEndpoints();
app.MapArtifactApplicabilityEndpoints();
app.MapArtifactTypeEndpoints();
app.MapArtifactApplicabilityConfigurationEndpoints();
app.MapArtifactEvidenceGovernanceEndpoints();
app.MapArtifactEvidenceDownloadEndpoints();
app.MapArtifactEvidencePurgeEndpoints();
app.MapArtifactEvidenceReuseCandidateEndpoints();
app.MapArtifactLifecycleEndpoints();
app.MapArtifactUploadEndpoints();
app.MapArtyManagedEvidenceTransfers();
app.MapAssessmentWorkflowEndpoints();
app.MapAssessmentWorkspaceEndpoints();
app.MapAssessmentQaEndpoints();
app.MapAssessmentQaMutationEndpoints();
app.MapAssessmentQaCompletionEndpoints();
app.MapAssessmentLifecycleEndpoints();
app.MapArtifactQuarantineEndpoints();
app.MapTechnologyRegistryEndpoints();
app.MapAssessmentFrameworkEndpoints();


// Artifact endpoints
app.MapArtifactsEndpoints();
app.MapOrganizationArtifactLibraryEndpoints();
app.MapOrganizationArtifactLibraryWorkflowEndpoints();
app.MapArtifactEvidenceRequestEndpoints();
app.MapOrganizationArtifactIngestionEndpoints();
app.MapOrganizationArtifactRichTextAssetEndpoints();
Arty.Api.Endpoints.OrganizationArtifactRichTextAttachmentEndpoints
    .MapOrganizationArtifactRichTextAttachmentEndpoints(app);

app.MapArtifactVersionsEndpoints();


Arty.Api.Endpoints.ManagedDocumentRegistryEndpoints
    .MapManagedDocumentRegistryEndpoints(app);

Arty.Api.Endpoints.ManagedDocumentEditingEndpoints
    .MapManagedDocumentEditingEndpoints(app);

Arty.Api.Endpoints.AssessmentDocumentWorkspaceEndpoints
    .MapAssessmentDocumentWorkspaceEndpoints(app);
Arty.Api.Endpoints.AssessmentSystemSecurityPlanEndpoints
    .MapAssessmentSystemSecurityPlanEndpoints(app);

Arty.Api.Endpoints.FindingEndpoints
    .MapFindingEndpoints(app);

Arty.Api.Endpoints.PoamEndpoints
    .MapPoamEndpoints(app);

Arty.Api.Endpoints.CalendarEndpoints
    .MapCalendarEndpoints(app);
Arty.Api.Endpoints.AssessmentSchedulingEndpoints
    .MapAssessmentSchedulingEndpoints(app);
Arty.Api.Endpoints.WorkManagementEndpoints
    .MapWorkManagementEndpoints(app);

Arty.Api.Endpoints.ReadinessEndpoints
    .MapReadinessEndpoints(app);

Arty.Api.Endpoints.AssessmentExecutionEndpoints
    .MapAssessmentExecutionEndpoints(app);
app.MapDashboardEndpoints();
Arty.Api.Endpoints.ArtimationJobEndpoints
    .MapArtimationJobEndpoints(app);

Arty.Api.Endpoints.ArtimationHumanReviewEndpoints
    .MapArtimationHumanReviewEndpoints(app);
Arty.Api.Endpoints.ArtimationScriptEndpoints
    .MapArtimationScriptEndpoints(app);
app.MapArtimationRecipeEndpoints();
app.MapArtimationTargetWorkspaceEndpoints();
app.MapArtimationAutomationWorkspaceEndpoints();
app.MapArtifactAutomationExperienceEndpoints();
app.MapArtimationOperationalWorkspaceEndpoints();
app.MapArtimationRecorderEndpoints();
app.MapArtimationRecipeTestRunEndpoints();
app.MapArtimationReferenceImageEndpoints();
app.MapArtimationConnectionEndpoints();
app.MapArtimationRunScheduleEndpoints();
app.MapArtimationRunBatchEndpoints();
app.MapAssessmentArtimationCollectionEndpoints();
app.MapArtimationCalendarEndpoints();
app.MapArtimationRunnerEnrollmentEndpoints();
app.MapArtimationInfrastructureEndpoints();
app.MapArtimationRunnerOperationEndpoints();
app.MapArtimationRunnerLeaseOperationEndpoints();
app.MapArtimationRecipeTestRunnerEndpoints();
app.MapArtimationLiveRecorderRunnerEndpoints();
app.MapArtimationInvocationOutputEndpoints();
app.MapArtimationRunnerClaimOperationEndpoints();
app.MapArtimationRunnerRecoveryEndpoints();
app.MapArtimationRunnerRequestSettlementEndpoints();
Arty.Api.Endpoints.ArtimationScriptTestRunEndpoints
    .MapArtimationScriptTestRunEndpoints(app);app.MapArtimationEvidenceEndpoints();

Arty.Api.Endpoints.AssessmentAssuranceEndpoints
    .MapAssessmentAssuranceEndpoints(app);
Arty.Api.Endpoints.Step180Endpoints
    .MapStep180Endpoints(app);
app.MapStep181ProviderOperationsEndpoints();
app.MapStep182DeploymentEndpoints();

app.MapNotificationEndpoints();

app.MapTagEndpoints();
app.MapAssessmentClosureEndpoints();

Arty.Api.Endpoints.OrganizationInventoryEndpoints.MapOrganizationInventoryEndpoints(app);
Arty.Api.Endpoints.FindingsPoamWorkspaceReadEndpoints.MapFindingsPoamWorkspaceReadEndpoints(app);
Arty.Api.Endpoints.FindingsPoamRelationshipReadEndpoints.MapFindingsPoamRelationshipReadEndpoints(app);
Arty.Api.Endpoints.ComplianceOperationsAccessEndpoints.MapComplianceOperationsAccessEndpoints(app);

Arty.Api.Endpoints.GovernedRichTextReferenceEndpoints
    .MapGovernedRichTextReferenceEndpoints(app);
Arty.Api.Endpoints.GovernedRichTextCollaborationEndpoints
    .MapGovernedRichTextCollaborationEndpoints(app);
Arty.Api.Endpoints.GovernedRichTextEditLeaseEndpoints
    .MapGovernedRichTextEditLeaseEndpoints(app);
Arty.Api.Endpoints.ComplianceOperationsSettingsEndpoints.MapComplianceOperationsSettingsEndpoints(app);
Arty.Api.Endpoints.ComplianceOperationsSourceEndpoints.MapComplianceOperationsSourceEndpoints(app);
Arty.Api.Endpoints.ComplianceDefenderConnectionEnrollmentEndpoints.MapComplianceDefenderConnectionEnrollmentEndpoints(app);
Arty.Api.Endpoints.ComplianceIntuneConnectionEnrollmentEndpoints
    .MapComplianceIntuneConnectionEnrollmentEndpoints(app);
Arty.Api.Endpoints.ComplianceAzureConnectionEnrollmentEndpoints
    .MapComplianceAzureConnectionEnrollmentEndpoints(app);
Arty.Api.Endpoints.ComplianceMicrosoftGraphChangeNotificationEndpoints.MapComplianceMicrosoftGraphChangeNotificationEndpoints(app);

app.MapComplianceOperationsChangeReviewEndpoints();

app.MapComplianceOperationsClassificationGovernanceEndpoints();

app.MapComplianceOperationsServiceAccountGovernanceEndpoints();

app.MapComplianceOperationsSoftwareGovernanceEndpoints();

app.MapComplianceOperationsScheduledReviewEndpoints();
app.MapComplianceOperationsInventoryReadEndpoints();
app.MapComplianceOperationsOverviewEndpoints();
app.Run();
public partial class Program { }
