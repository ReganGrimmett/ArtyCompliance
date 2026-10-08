using Arty.Application.Artimation;
using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Application.Artifacts;
using Arty.Api.Data.Deployment;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Deployment;
using Arty.Api.Services;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.Authority;
using Arty.Api.Services.Deployment;
using Arty.Api.Services.Storage;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Deployment;
using Arty.Application.ProviderOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Arty.Api.Services.Artimation;

public sealed class ArtimationInfrastructureOptions
{
    public const string Section = "Arty:ArtimationInfrastructure";
    public bool EnableDevelopmentHost { get; set; }
    public string BundleDirectory { get; set; } = string.Empty;
    public string ReleaseBundleDirectory { get; set; } = string.Empty;
    // Operator-approved immutable prior packages stay readable during a reviewed update.
    // Never supplied by a deployment request or client-selected filesystem path.
    public string[] RetainedReleaseBundleDirectories { get; set; } = [];
    public string PowerShellExecutable { get; set; } = string.Empty;
    public string ApiBaseUri { get; set; } = string.Empty;
    public string StateDirectory { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ArtyCompliance", "ArtimationInfrastructure");
    // Browser collection can remain available while one interactive session is active.
    // Capacity is operator-owned deployment policy, never a client-selected runner binding.
    public int BrowserRunnerInstances { get; set; } = 2;
    public int PowerShellRunnerInstances { get; set; } = 1;
    // Server-selected. End users never choose infrastructure, identity or storage profiles.
    public string DeploymentProfile { get; set; } = "DevelopmentHost";
    public ArtimationProductionInfrastructureOptions Production { get; set; } = new();
}
public sealed record ArtimationInfrastructureIntent(bool Browser, bool PowerShell, bool EvidenceStorage);
internal sealed record ArtimationInfrastructureRunnerSlot(string RunnerType, int Slot, string DirectoryName);
public sealed record ArtimationInfrastructureRequirement(string Name, string State, string Detail);
public sealed record ArtimationInfrastructurePlan(Guid TargetOrganizationId, string Profile, bool CanDeploy,
    IReadOnlyList<ArtimationInfrastructureRequirement> Requirements);
public sealed record ArtimationInfrastructureDeployment(Guid TargetOrganizationId, Guid DeploymentId, string State,
    string? FailureCode, DateTime UpdatedAtUtc, bool RequiresConfigurationVerification = false);
public sealed record ArtimationInfrastructureIdentity(string Kind, string Name, Guid DirectoryTenantId,
    Guid? ApplicationId, Guid ServicePrincipalObjectId, string Status);
public sealed record ArtimationInfrastructureIdentityInventory(Guid TargetOrganizationId, bool HasCollision,
    string Summary, IReadOnlyList<ArtimationInfrastructureIdentity> Items);

/// <summary>Server-selected development or production deployment profiles use canonical Target authority and durable TenantDeployment history.</summary>
public sealed partial class ArtimationInfrastructureDeploymentService(ArtyDbContext control, IArtimationInfrastructureTenantContextFactory tenants,
    ICurrentSecurityContext security, OrganizationDataAuthorityResolver authority, OrganizationStorageBindingResolver storage,
    IOptions<ArtimationInfrastructureOptions> configured, IOptions<ArtyManagedStorageOptions> managed,
    IHostEnvironment environment, IConfiguration configuration, IOptionsMonitorCache<JwtBearerOptions> bearerCache,
    IOptionsMonitorCache<ArtimationRunnerAuthenticationOptions> workloadCache, ArtyManagedArtifactObjectStorageBackend managedBackend,
    IArtimationProductionInfrastructureControlPlane productionControlPlane,
    IOptions<DefenderForStorageMalwareScannerOptions> defender, DeploymentRuntimeProfile runtimeProfile)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private ArtimationInfrastructureOptions Options => configured.Value;
    private bool IsProductionProfile => string.Equals(Options.DeploymentProfile, "ProductionControlPlane", StringComparison.Ordinal);
    public async Task<ArtimationInfrastructurePlan> PlanAsync(Guid target, ArtimationInfrastructureIntent intent, CancellationToken ct)
    {
        await RequireAsync(target, intent, false, ct);
        ValidateIntent(intent);
        var requirements = new List<ArtimationInfrastructureRequirement>();
        var developmentProfile = string.Equals(Options.DeploymentProfile, "DevelopmentHost", StringComparison.Ordinal);
        var supportedProfile = developmentProfile || IsProductionProfile;
        var host = developmentProfile && environment.IsDevelopment() && OperatingSystem.IsWindows() && Options.EnableDevelopmentHost;
        requirements.Add(IsProductionProfile
            ? productionControlPlane.Readiness
            : new("Deployment host", host ? "READY" : "BLOCKED", host ? "Authorized development host profile" : supportedProfile ? "No supported development deployment host is enabled for this environment." : "The server-selected infrastructure deployment profile is not supported."));
        var capacity = ValidRunnerCapacity(intent, Options);
        requirements.Add(new("Runner availability", capacity ? "READY" : "BLOCKED", capacity
            ? intent.Browser
                ? $"{Options.BrowserRunnerInstances} independently enrolled Browser Runners keep warm capacity available when one collection is active."
                : $"{Options.PowerShellRunnerInstances} independently enrolled PowerShell Runner instance(s) are maintained by server policy."
            : "Browser collection requires at least two and no more than ten server-managed instances; PowerShell collection requires one to ten instances."));
        var providers = await control.OrganizationIdentityProviders.AsNoTracking().Where(value => value.OrganizationId == target && value.IsEnabled && value.ProviderType == IdentityProviderType.MicrosoftEntra).Take(2).ToArrayAsync(ct);
        var cloud = IsProductionProfile ? Options.Production.CloudEnvironment : "Commercial";
        var directory = providers.Length == 1 && Guid.TryParse(providers[0].ExternalTenantId, out var tenant) && tenant != Guid.Empty &&
            providers[0].Issuer == ArtimationProductionInfrastructureOptions.ExpectedIssuer(cloud, tenant);
        requirements.Add(new("Organization identity", directory ? "READY" : "BLOCKED", directory ? $"Existing {cloud} Entra organization mapping" : $"A unique approved {cloud} Entra mapping is required."));
        if (intent.Browser || intent.PowerShell)
        {
            var identityInventory = await IdentityInventoryCoreAsync(target, ct);
            requirements.Add(new("Identity separation", identityInventory.HasCollision ? "BLOCKED" : "READY", identityInventory.Summary));
            if (IsProductionProfile)
            {
                var configured = Options.Production.IsValid();
                requirements.Add(new("Workload authentication profile", configured && directory ? "READY" : "BLOCKED", configured && directory
                    ? "The production control plane provisions distinct target-scoped workload identities and protected certificate references."
                    : "The approved production managed-identity profile and exact Entra authority must be configured."));
                requirements.Add(new("Runner release packages", configured ? "READY" : "BLOCKED", configured
                    ? $"Immutable runner release {Options.Production.ReleaseVersion} is pinned by SHA-256 for the target region."
                    : "The production profile needs an immutable runner release version and SHA-256."));
                requirements.Add(new("Administrator consent", "ACTION REQUIRED", "The production control-plane managed identity must hold the pre-approved least-privilege ARTY runner app-role provisioning authority. Deployment never uses an end-user browser credential."));
            }
            else
            {
                var authentication = configuration.GetSection(ArtimationRunnerAuthenticationOptions.SectionName).Get<ArtimationRunnerAuthenticationOptions>() ?? new();
                var compatible = !authentication.Enabled || directory && authentication.AuthorityProfileKey == "arty-development" && authentication.TrustedIssuers.SequenceEqual(new[] { providers[0].Issuer });
                requirements.Add(new("Workload authentication profile", compatible ? "READY" : "BLOCKED", compatible ? "Dedicated ARTY development runner authentication profile" : "Existing runner authentication is incompatible; changing it requires an approved migration."));
                var files = intent.Browser ? new[] { "Web" } : Array.Empty<string>();
                if (intent.PowerShell) files = files.Append("Windows").ToArray();
                var bundles = files.All(type => File.Exists(Path.Combine(Options.BundleDirectory, type, $"Arty.Artimation.{type}Runner.exe")) && File.Exists(Path.Combine(Options.BundleDirectory, type, $"Arty.Artimation.{type}Runner.dll")) && (type != "Web" || File.Exists(Path.Combine(Options.BundleDirectory, type, "playwright.ps1")))) &&
                    Path.IsPathFullyQualified(Options.PowerShellExecutable) && File.Exists(Options.PowerShellExecutable) &&
                    Uri.TryCreate(Options.ApiBaseUri, UriKind.Absolute, out var api) && api.Scheme == "https" && api.UserInfo.Length == 0 && api.AbsolutePath == "/" && api.Query.Length == 0 && api.Fragment.Length == 0;
                requirements.Add(new("Runner release packages", bundles ? "READY" : "BLOCKED", bundles ? "Approved native runner packages are installed on the deployment host." : "The deployment host needs approved runner packages, PowerShell and a fixed HTTPS API profile."));
                requirements.Add(new("Administrator consent", "ACTION REQUIRED", "Deployment provisions certificate workload identities and grants only the ARTY runner application role using the signed-in development administrator."));
            }
        }
        if (intent.EvidenceStorage)
            requirements.Add(IsProductionProfile
                ? await ProductionStorageRequirementAsync(target, ct)
                : new("ARTY evidence storage", managed.Value.Enabled && managed.Value.IsValid() ? "READY" : "BLOCKED", managed.Value.Enabled && managed.Value.IsValid() ? "ARTY-managed provider configured; deployment initializes its protected application data directory." : "The ARTY-managed provider must be enabled by the deployment host administrator."));
        var profile = IsProductionProfile ? "ARTY production control plane" : "ARTY development host";
        return new(target, profile, supportedProfile && requirements.All(value => value.State != "BLOCKED"), requirements);
    }
    public async Task<ArtimationInfrastructureDeployment> DeployAsync(Guid target, ArtimationInfrastructureIntent intent, CancellationToken ct)
    {
        var current = await RequireAsync(target, intent, true, ct);
        ValidateIntent(intent);
        var plan = await PlanAsync(target, intent, ct);
        if (!plan.CanDeploy) throw Failure(409, "prerequisites_unavailable");
        if (IsProductionProfile) return await DeployProductionAsync(target, intent, current, ct);
        var profile = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { target, intent, Options.BundleDirectory, Options.ApiBaseUri }, Json)));
        var key = "artimation.infrastructure." + profile;
        PrivateDirectory(Options.StateDirectory);
        var targetDirectory = Path.Combine(Options.StateDirectory, target.ToString("N")); PrivateDirectory(targetDirectory);
        await using var deploymentLock = new FileStream(Path.Combine(targetDirectory, "deployment.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        await using var db = await tenants.CreateAsync(target, ct);
        var request = await db.TenantDeploymentRequests.SingleOrDefaultAsync(value => value.TargetOrganizationId == target && value.DeploymentKey == key, ct);
        if (request?.Status == (int)TenantDeploymentStatus.Active)
        {
            // Explicitly reusing an approved deployment may resume its stopped processes.
            // Native durable selectors, identity/configuration pins and workload authority
            // remain intact; a previous verification never supplies current runtime health.
            foreach(var runner in DeploymentRunnerSlots(intent, Options))
            {
                await RequireAsync(target,intent,true,ct);
                await ProvisionRunnerAsync(target,runner,current,targetDirectory,ct);
            }
            await RequireAsync(target,intent,true,ct);
            control.SecurityAuditEvents.Add(new(){EventType="artimation.infrastructure.processes_resumed",Outcome="Succeeded",UserId=current.UserId.ToString(),TargetOrganizationId=target,ActorOrganizationId=current.ActorOrganizationId,AccessPath=current.AccessPath.ToString(),Permission=ArtyPermissions.Deployment.Manage,Reason=$"DeploymentId={request.Id}"});
            await control.SaveChangesAsync(ct);
            return Map(request);
        }
        if (request?.Status == (int)TenantDeploymentStatus.Failed) throw Failure(409, "failed_deployment_requires_review");
        if (request is null)
        {
            request = new() { Id = Guid.NewGuid(), TargetOrganizationId = target, ActorOrganizationId = target,
                AccessPath = current.AccessPath.ToString(), DeploymentKey = key, Status = (int)TenantDeploymentStatus.Requested,
                CreatedUtc = DateTime.UtcNow, ModifiedUtc = DateTime.UtcNow };
            db.TenantDeploymentRequests.Add(request); await db.SaveChangesAsync(ct);
        }
        try
        {
            AtomicWrite(Path.Combine(targetDirectory, request.Id.ToString("N")+".json"),JsonSerializer.Serialize(intent,Json));
            if(request.Status == (int)TenantDeploymentStatus.Requested) await TransitionAsync(db, request, TenantDeploymentStatus.Validating, current, ct);
            if (intent.EvidenceStorage) await ProvisionStorageAsync(target, current, db, ct);
            await RequireAsync(target, intent, true, ct);
            if(request.Status == (int)TenantDeploymentStatus.Validating) await TransitionAsync(db, request, TenantDeploymentStatus.Provisioning, current, ct);
            foreach (var runner in DeploymentRunnerSlots(intent, Options))
            {
                await RequireAsync(target, intent, true, ct);
                await ProvisionRunnerAsync(target, runner, current, targetDirectory, ct);
            }
            if(request.Status == (int)TenantDeploymentStatus.Provisioning) await TransitionAsync(db, request, TenantDeploymentStatus.Initializing, current, ct);
            // A launched process or newly-created registration is not a workload heartbeat.
            return Map(request);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            request.FailureReason = error is ArtimationRunnerWorkloadException known ? known.Code : "artimation.deployment.provisioning_failed";
            await TransitionAsync(db, request, TenantDeploymentStatus.Failed, current, CancellationToken.None);
            throw Failure(409, request.FailureReason.Replace("artimation.deployment.", "", StringComparison.Ordinal));
        }
    }
    private async Task<ArtimationInfrastructureDeployment> DeployProductionAsync(Guid target, ArtimationInfrastructureIntent intent, ActiveSecurityContext current, CancellationToken ct)
    {
        var storageCommand = intent.EvidenceStorage ? await ProductionStorageCommandAsync(target, ct) : null;
        var key = ProductionDeploymentKey(target, intent, storageCommand);
        await using var db = await tenants.CreateAsync(target, ct);
        var request = await db.TenantDeploymentRequests.SingleOrDefaultAsync(value => value.TargetOrganizationId == target && value.DeploymentKey == key, ct);
        if (request?.Status == (int)TenantDeploymentStatus.Failed) throw Failure(409, "failed_deployment_requires_review");
        if (request?.Status == (int)TenantDeploymentStatus.Active) return Map(request);
        if (request is null)
        {
            request = new TenantDeploymentRequest
            {
                Id = Guid.NewGuid(), TargetOrganizationId = target, ActorOrganizationId = current.ActorOrganizationId!.Value,
                AccessPath = current.AccessPath.ToString(), DeploymentKey = key, Status = (int)TenantDeploymentStatus.Requested,
                CreatedUtc = DateTime.UtcNow, ModifiedUtc = DateTime.UtcNow
            };
            db.TenantDeploymentRequests.Add(request);
            await db.SaveChangesAsync(ct);
        }
        try
        {
            if (request.Status == (int)TenantDeploymentStatus.Requested) await TransitionAsync(db, request, TenantDeploymentStatus.Validating, current, ct);
            await RequireAsync(target, intent, true, ct);
            if (request.Status == (int)TenantDeploymentStatus.Validating) await TransitionAsync(db, request, TenantDeploymentStatus.Provisioning, current, ct);
            var command = await ProductionCommandAsync(target, request.Id, intent, storageCommand, null, ct);
            var result = await productionControlPlane.DeployAsync(command, ct);
            await RequireAsync(target, intent, true, ct);
            if (intent.EvidenceStorage) await BindProductionStorageAsync(target, command.Storage!, result, current, db, ct);
            if (request.Status == (int)TenantDeploymentStatus.Provisioning) await TransitionAsync(db, request, TenantDeploymentStatus.Initializing, current, ct);
            control.SecurityAuditEvents.Add(new()
            {
                EventType = "artimation.infrastructure.production_requested", Outcome = "Succeeded", UserId = current.UserId.ToString(),
                TargetOrganizationId = target, ActorOrganizationId = current.ActorOrganizationId, AccessPath = current.AccessPath.ToString(),
                Permission = ArtyPermissions.Deployment.Manage, Reason = $"DeploymentId={request.Id:D};RequestSha256={result.RequestSha256};ReceiptSha256={result.ReceiptSha256}"
            });
            await control.SaveChangesAsync(ct);
            return Map(request);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            request.FailureReason = error is ArtimationRunnerWorkloadException known ? known.Code : "artimation.deployment.production_control_plane_unavailable";
            if (request.Status is (int)TenantDeploymentStatus.Validating or (int)TenantDeploymentStatus.Provisioning or (int)TenantDeploymentStatus.Initializing)
                await TransitionAsync(db, request, TenantDeploymentStatus.Failed, current, CancellationToken.None);
            throw Failure(409, request.FailureReason.Replace("artimation.deployment.", "", StringComparison.Ordinal));
        }
    }

    private async Task<ArtimationProductionInfrastructureCommand> ProductionCommandAsync(Guid target, Guid deploymentId, ArtimationInfrastructureIntent intent,
        ArtimationProductionStorageCommand? storageCommand, string? verificationChallenge, CancellationToken ct)
    {
        var providers = await control.OrganizationIdentityProviders.AsNoTracking()
            .Where(value => value.OrganizationId == target && value.IsEnabled && value.ProviderType == IdentityProviderType.MicrosoftEntra)
            .Take(2).ToArrayAsync(ct);
        if (providers.Length != 1 || !Guid.TryParse(providers[0].ExternalTenantId, out var directoryTenantId) || directoryTenantId == Guid.Empty ||
            providers[0].Issuer != ArtimationProductionInfrastructureOptions.ExpectedIssuer(Options.Production.CloudEnvironment, directoryTenantId))
            throw Failure(409, "organization_identity_invalid");
        storageCommand = intent.EvidenceStorage ? storageCommand ?? await ProductionStorageCommandAsync(target, ct) : null;
        return new(target, deploymentId, directoryTenantId, Options.Production.CloudEnvironment, Options.Production.Region,
            intent.Browser, intent.PowerShell, intent.Browser ? Options.BrowserRunnerInstances : 0,
            intent.PowerShell ? Options.PowerShellRunnerInstances : 0, intent.EvidenceStorage,
            Options.Production.ReleaseVersion, Options.Production.ReleaseSha256, Options.Production.ApiBaseUri, storageCommand, verificationChallenge);
    }

    private string ProductionDeploymentKey(Guid target, ArtimationInfrastructureIntent intent, ArtimationProductionStorageCommand? storageCommand)
    {
        var profileHash = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            target,
            intent,
            Options.DeploymentProfile,
            Options.Production.CloudEnvironment,
            Options.Production.Region,
            Options.Production.ReleaseVersion,
            Options.Production.ReleaseSha256,
            Options.Production.ApiBaseUri,
            Options.BrowserRunnerInstances,
            Options.PowerShellRunnerInstances,
            Storage = storageCommand
        }, Json)));
        return $"artimation.infrastructure.production.b{(intent.Browser ? 1 : 0)}.p{(intent.PowerShell ? 1 : 0)}.s{(intent.EvidenceStorage ? 1 : 0)}.{profileHash}";
    }
    private static ArtimationInfrastructureIntent ProductionIntent(string key)
    {
        var prefix = "artimation.infrastructure.production.";
        if (!key.StartsWith(prefix, StringComparison.Ordinal)) throw Failure(409, "production_receipt_invalid");
        var parts = key[prefix.Length..].Split('.', StringSplitOptions.None);
        if (parts.Length != 4 || parts[0] is not ("b0" or "b1") || parts[1] is not ("p0" or "p1") || parts[2] is not ("s0" or "s1") ||
            parts[3].Length != 64 || parts[3].Any(value => !char.IsAsciiHexDigit(value))) throw Failure(409, "production_receipt_invalid");
        var intent = new ArtimationInfrastructureIntent(parts[0] == "b1", parts[1] == "p1", parts[2] == "s1");
        ValidateIntent(intent);
        return intent;
    }
    public async Task<ArtimationInfrastructureDeployment?> LatestAsync(Guid target,CancellationToken ct)
    {
        await RequireAsync(target,new(false,false,false),false,ct);await using var db=await tenants.CreateAsync(target,ct);
        var request=await db.TenantDeploymentRequests.AsNoTracking().Where(value=>value.TargetOrganizationId==target && value.DeploymentKey.StartsWith("artimation.infrastructure.")).OrderByDescending(value=>value.ModifiedUtc).ThenBy(value=>value.Id).FirstOrDefaultAsync(ct);
        return request is null?null:Map(request);
    }
    public async Task<ArtimationInfrastructureDeployment> ReadAsync(Guid target, Guid id, CancellationToken ct)
    {
        await RequireAsync(target, new(false,false,false), false, ct);
        await using var db = await tenants.CreateAsync(target, ct);
        var request = await db.TenantDeploymentRequests.AsNoTracking().SingleOrDefaultAsync(value => value.Id == id && value.TargetOrganizationId == target && value.DeploymentKey.StartsWith("artimation.infrastructure."), ct) ?? throw Failure(404,"not_found");
        return Map(request);
    }
    public async Task<ArtimationInfrastructureIdentityInventory> ReadIdentityInventoryAsync(Guid target, CancellationToken ct)
    {
        await RequireAsync(target, new(false, false, false), false, ct);
        return await IdentityInventoryCoreAsync(target, ct);
    }
    private async Task<ArtimationInfrastructureIdentityInventory> IdentityInventoryCoreAsync(Guid target, CancellationToken ct)
    {
        var collectors = await (
            from source in control.ApplicationUserSyncSources.AsNoTracking()
            join version in control.ApplicationUserSyncSourceVersions.AsNoTracking()
                on new { SourceId = source.Id, VersionNumber = source.CurrentVersionNumber }
                equals new { SourceId = version.SourceId, VersionNumber = version.VersionNumber }
            where source.TargetOrganizationId == target && version.TargetOrganizationId == target && version.IsEnabled
            select new ArtimationInfrastructureIdentity("CollectorConnection", version.ApplicationName,
                version.DirectoryTenantId, null, version.ServicePrincipalId, "Approved")).ToArrayAsync(ct);
        var runners = await (
            from binding in control.ArtimationRunnerWorkloadBindings.AsNoTracking()
            join runner in control.ArtimationRunnerRegistrations.AsNoTracking()
                on binding.RunnerRegistrationId equals runner.Id
            where runner.ScopeType == "Organization" && runner.ScopeOrganizationId == target &&
                binding.IsEnabled && binding.DisabledAtUtc == null
            select new ArtimationInfrastructureIdentity("RunnerWorkload",
                runner.RunnerType == ArtimationRunnerTypes.Web ? "Secure browser runner" : "Managed script runner",
                binding.TenantId, binding.ApplicationId, binding.ServicePrincipalObjectId,
                runner.IsEnabled ? "Active" : "Disabled")).ToArrayAsync(ct);
        var collectorPrincipals = collectors.Select(value => value.ServicePrincipalObjectId).ToHashSet();
        var hasCollision = runners.Any(value => collectorPrincipals.Contains(value.ServicePrincipalObjectId));
        var summary = hasCollision
            ? "A Microsoft collector service principal is also assigned as an Artimation runner workload. Review and separate the identities before deployment."
            : collectors.Length == 0 && runners.Length == 0
                ? "No approved collector or runner workload identities are recorded for this organization."
                : "Microsoft collector Connections and Artimation runner workloads use separate recorded identities.";
        return new(target, hasCollision, summary, collectors.Concat(runners)
            .OrderBy(value => value.Kind, StringComparer.Ordinal)
            .ThenBy(value => value.Name, StringComparer.OrdinalIgnoreCase).ToArray());
    }

    private async Task<ArtimationInfrastructureRequirement> ProductionStorageRequirementAsync(Guid target, CancellationToken ct)
    {
        var storageOptions = Options.Production.EvidenceStorage;
        if (storageOptions is null || !storageOptions.Enabled || !storageOptions.IsValid() ||
            !defender.Value.Enabled || !defender.Value.IsValid())
            return new("ARTY evidence storage", "BLOCKED", "The ARTY host must configure its approved storage adapter, backup policy and Defender for Storage result boundary.");
        if (Options.Production.CloudEnvironment != "Commercial" || defender.Value.LogAnalyticsEndpoint != "https://api.loganalytics.azure.com/")
            return new("ARTY evidence storage", "BLOCKED", "This release requires a cloud-specific Defender result adapter before evidence storage can be deployed outside the commercial Azure boundary.");

        var authorityValue = await authority.ResolveAsync(target, ct);
        var binding = await control.OrganizationStorageBindings.AsNoTracking().SingleOrDefaultAsync(value =>
            value.OrganizationId == target && value.BindingKey == authorityValue.StorageBindingKey, ct);
        if (authorityValue.HostingModel == OrganizationDataHostingModels.Hosted && authorityValue.StorageBindingKey == "default")
        {
            if (!storageOptions.HasValidHostedProfile())
                return new("ARTY evidence storage", "BLOCKED", "The ARTY-hosted storage adapter profile is not configured for this deployment.");
            var desired = DesiredHostedStorage(target, binding?.Id ?? Guid.NewGuid(), authorityValue.InstanceId, authorityValue.AuthorityEpoch);
            var ready = ProductionAdapterAllowed(desired.AdapterBaseUri) &&
                defender.Value.AllowedBlobHosts.Contains(new Uri(defender.Value.BlobContainerUri).Host, StringComparer.OrdinalIgnoreCase) &&
                (binding is null || binding.ProviderKind == ArtifactStorageProviderKinds.Disabled && binding.State == OrganizationStorageBindingStates.Validated || StorageMatches(binding, desired));
            return new("ARTY evidence storage", ready ? "READY" : "BLOCKED", ready
                ? "The hosted Azure Blob adapter, managed-identity Defender result boundary and immutable backup policy are configured for target-scoped deployment."
                : "The current hosted storage registration conflicts with the approved production adapter or its host is not deployment-allowed.");
        }

        if (binding is null || binding.State != OrganizationStorageBindingStates.Validated ||
            binding.ProviderKind != ArtifactStorageProviderKinds.RemoteAdapter ||
            binding.BindingKind is not (OrganizationStorageBindingKinds.BringYourOwn or OrganizationStorageBindingKinds.SelfHosted) ||
            string.IsNullOrWhiteSpace(binding.CredentialReference) ||
            !ProductionAdapterAllowed(binding.AdapterBaseUri))
            return new("ARTY evidence storage", "BLOCKED", "The Target Organization's current BYOS registration must be a validated, deployment-allowed remote adapter.");
        var objectHosts = ReadStorageHosts(binding.AllowedObjectHostsJson);
        if (objectHosts is null)
            return new("ARTY evidence storage", "BLOCKED", "The current BYOS object-host boundary is invalid and must be repaired by an administrator.");
        var blobHost = new Uri(defender.Value.BlobContainerUri).Host;
        var compatible = objectHosts.Contains(blobHost, StringComparer.OrdinalIgnoreCase);
        return new("ARTY evidence storage", compatible ? "READY" : "BLOCKED", compatible
            ? "The approved BYOS adapter, Defender result boundary and immutable backup policy are bound to the Target Organization."
            : "The approved Defender Blob container is outside the current BYOS object-host boundary.");
    }

    private async Task<ArtimationProductionStorageCommand> ProductionStorageCommandAsync(Guid target, CancellationToken ct)
    {
        var requirement = await ProductionStorageRequirementAsync(target, ct);
        if (requirement.State != "READY") throw Failure(409, "production_storage_unavailable");
        var authorityValue = await authority.ResolveAsync(target, ct);
        var binding = await storage.ResolveCurrentAsync(target, ct);
        if (authorityValue.HostingModel == OrganizationDataHostingModels.Hosted && authorityValue.StorageBindingKey == "default")
            return DesiredHostedStorage(target, binding.Id, authorityValue.InstanceId, authorityValue.AuthorityEpoch);
        return new(binding.Id, authorityValue.InstanceId, authorityValue.AuthorityEpoch, binding.BindingKey, binding.BindingKind, binding.ProviderKind, binding.AdapterBaseUri,
            binding.CredentialReference ?? throw Failure(409, "production_storage_unavailable"), binding.AllowedObjectHosts,
            binding.RootPrefix, defender.Value.WorkspaceId, defender.Value.StorageResourceId, defender.Value.BlobContainerUri,
            defender.Value.LogAnalyticsEndpoint, Options.Production.EvidenceStorage.BackupPolicyReference);
    }

    private ArtimationProductionStorageCommand DesiredHostedStorage(Guid target, Guid bindingId, Guid authorityInstanceId, long authorityEpoch)
    {
        var configuredStorage = Options.Production.EvidenceStorage;
        var root = Step182DeploymentRules.RequireRootPrefix($"{configuredStorage.HostedRootPrefix.TrimEnd('/')}/{target:N}");
        return new(bindingId, authorityInstanceId, authorityEpoch, "default", OrganizationStorageBindingKinds.Hosted, ArtifactStorageProviderKinds.RemoteAdapter,
            Step182DeploymentRules.RequireAdapterBaseUri(configuredStorage.HostedAdapterBaseUri),
            Step182DeploymentRules.RequireSecretReference(configuredStorage.HostedAdapterCredentialReference),
            Step182DeploymentRules.NormalizeAllowedObjectHosts(configuredStorage.HostedAllowedObjectHosts), root,
            defender.Value.WorkspaceId, defender.Value.StorageResourceId, defender.Value.BlobContainerUri,
            defender.Value.LogAnalyticsEndpoint, configuredStorage.BackupPolicyReference);
    }

    private async Task BindProductionStorageAsync(Guid target, ArtimationProductionStorageCommand desired,
        ArtimationProductionInfrastructureResult result, ActiveSecurityContext current, TenantDbContext tenantDb, CancellationToken ct)
    {
        if (result.StorageBindingSha256 != ArtimationProductionInfrastructureControlPlane.StorageSha256(desired) ||
            !result.StorageReady || !result.DefenderResultDeliveryReady || !result.BackupPolicyReady)
            throw Failure(409, "production_storage_receipt_invalid");
        var resolved = await authority.ResolveAsync(target, ct);
        if (resolved.InstanceId != desired.DataAuthorityInstanceId || resolved.AuthorityEpoch != desired.DataAuthorityEpoch || resolved.StorageBindingKey != desired.BindingKey) throw Failure(409, "storage_authority_changed");
        await using var transaction = control.Database.IsRelational() ? await control.Database.BeginTransactionAsync(ct) : null;
        if (control.Database.IsRelational())
        {
            _ = await control.OrganizationAuthorityStates.FromSqlInterpolated($"SELECT * FROM organization_authority_states WHERE \"OrganizationId\"={target} FOR SHARE").AsNoTracking().SingleAsync(ct);
            var fenced = await authority.ResolveAsync(target, ct);
            if (fenced.InstanceId != desired.DataAuthorityInstanceId || fenced.AuthorityEpoch != desired.DataAuthorityEpoch || fenced.StorageBindingKey != desired.BindingKey)
                throw Failure(409, "storage_authority_changed");
        }
        var binding = control.Database.IsRelational()
            ? await control.OrganizationStorageBindings.FromSqlInterpolated($"SELECT * FROM organization_storage_bindings WHERE \"Id\"={desired.BindingId} AND \"OrganizationId\"={target} FOR UPDATE").SingleAsync(ct)
            : await control.OrganizationStorageBindings.SingleAsync(value => value.Id == desired.BindingId && value.OrganizationId == target, ct);
        if (StorageMatches(binding, desired))
        {
            if (transaction is not null) await transaction.CommitAsync(ct);
            return;
        }
        if (resolved.HostingModel != OrganizationDataHostingModels.Hosted || desired.BindingKey != "default" ||
            binding.BindingKey != "default" || binding.ProviderKind != ArtifactStorageProviderKinds.Disabled ||
            binding.State != OrganizationStorageBindingStates.Validated ||
            await tenantDb.ArtifactStorageAdmissionReservations.AnyAsync(value => value.StorageBindingId == binding.Id, ct) ||
            await tenantDb.ArtimationReferenceImages.AnyAsync(value => value.StorageBindingId == binding.Id, ct) ||
            await tenantDb.ArtifactUploadSessions.AnyAsync(value => value.StorageBindingId == binding.Id, ct))
            throw Failure(409, "existing_storage_registration_in_use");
        await RequireAsync(target, new(false, false, true), true, ct);
        binding.BindingKind = desired.BindingKind;
        binding.ProviderKind = desired.ProviderKind;
        binding.AdapterBaseUri = desired.AdapterBaseUri;
        binding.CredentialReference = desired.CredentialReference;
        binding.AllowedObjectHostsJson = JsonSerializer.Serialize(desired.AllowedObjectHosts);
        binding.RootPrefix = desired.RootPrefix;
        binding.ConcurrencyToken = Guid.NewGuid();
        binding.ValidatedAtUtc = DateTime.UtcNow;
        control.OrganizationStorageBindingEvents.Add(new()
        {
            OrganizationStorageBindingId = binding.Id, OrganizationId = target, EventType = "HostedProductionProviderInstalled",
            BindingKey = binding.BindingKey, State = binding.State, ActorUserId = current.UserId,
            ActorOrganizationId = current.ActorOrganizationId, AccessPath = current.AccessPath.ToString(),
            Reason = $"DeploymentId={result.DeploymentId:D};StorageBindingSha256={result.StorageBindingSha256};DefenderReady=True;BackupReady=True"
        });
        await control.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    private bool ProductionAdapterAllowed(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
        uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0 &&
        runtimeProfile.IsStorageAdapterHostAllowed(uri.Host);
    private static bool StorageMatches(Arty.Api.Data.Deployment.OrganizationStorageBinding binding, ArtimationProductionStorageCommand desired)
    {
        var hosts = ReadStorageHosts(binding.AllowedObjectHostsJson);
        return binding.Id == desired.BindingId && binding.BindingKey == desired.BindingKey &&
            binding.BindingKind == desired.BindingKind && binding.ProviderKind == desired.ProviderKind &&
            binding.AdapterBaseUri == desired.AdapterBaseUri && binding.CredentialReference == desired.CredentialReference &&
            binding.RootPrefix == desired.RootPrefix && hosts is not null &&
            hosts.SequenceEqual(desired.AllowedObjectHosts, StringComparer.OrdinalIgnoreCase) &&
            binding.State == OrganizationStorageBindingStates.Validated;
    }
    private static string[]? ReadStorageHosts(string value)
    {
        try
        {
            return JsonSerializer.Deserialize<string[]>(value);
        }
        catch (JsonException)
        {
            return null;
        }
    }
    private async Task ProvisionStorageAsync(Guid target, ActiveSecurityContext current, TenantDbContext db, CancellationToken ct)
    {
        PrivateDirectory(managed.Value.RootDirectory);
        var resolved = await authority.ResolveAsync(target, ct);
        if (resolved.HostingModel != OrganizationDataHostingModels.Hosted || resolved.StorageBindingKey != "default") throw Failure(409,"storage_authority_requires_transition");
        _ = await storage.ResolveCurrentAsync(target, ct);
        await using var transaction = control.Database.IsRelational() ? await control.Database.BeginTransactionAsync(ct) : null;
        if(control.Database.IsRelational())
        {
            _=await control.OrganizationAuthorityStates.FromSqlInterpolated($"SELECT * FROM organization_authority_states WHERE \"OrganizationId\"={target} FOR SHARE").AsNoTracking().SingleAsync(ct);
            var fenced=await authority.ResolveAsync(target,ct);
            if(fenced.HostingModel!=resolved.HostingModel || fenced.StorageBindingKey!=resolved.StorageBindingKey || fenced.InstanceId!=resolved.InstanceId)throw Failure(409,"storage_authority_changed");
        }
        var binding = control.Database.IsRelational() ? await control.OrganizationStorageBindings.FromSqlInterpolated($"SELECT * FROM organization_storage_bindings WHERE \"OrganizationId\" = {target} AND \"BindingKey\" = 'default' FOR UPDATE").SingleAsync(ct) : await control.OrganizationStorageBindings.SingleAsync(value => value.OrganizationId == target && value.BindingKey == "default", ct);
        if (binding.ProviderKind == ArtifactStorageProviderKinds.ArtyManaged) return;
        if (binding.ProviderKind != ArtifactStorageProviderKinds.Disabled || binding.State != OrganizationStorageBindingStates.Validated ||
            await db.ArtifactStorageAdmissionReservations.AnyAsync(value => value.StorageBindingId == binding.Id, ct) ||
            await db.ArtimationReferenceImages.AnyAsync(value => value.StorageBindingId == binding.Id, ct) ||
            await db.ArtifactUploadSessions.AnyAsync(value => value.StorageBindingId == binding.Id, ct)) throw Failure(409,"existing_storage_registration_in_use");
        await RequireAsync(target, new(false,false,true), true, ct);
        // Initial installation only: an unused disabled provider cannot have accepted binary IO.
        // Never change an operating provider or its historical object registrations.
        binding.ProviderKind = ArtifactStorageProviderKinds.ArtyManaged;
        binding.AdapterBaseUri = managed.Value.PublicBaseUri; binding.CredentialReference = null;
        binding.AllowedObjectHostsJson = JsonSerializer.Serialize(new[] { new Uri(managed.Value.PublicBaseUri).Host });
        binding.ConcurrencyToken = Guid.NewGuid(); binding.ValidatedAtUtc = DateTime.UtcNow;
        control.OrganizationStorageBindingEvents.Add(new() { OrganizationStorageBindingId = binding.Id, OrganizationId = target,
            EventType = "HostedProviderInstalled", BindingKey = binding.BindingKey, State = binding.State,
            ActorUserId = current.UserId, ActorOrganizationId = current.ActorOrganizationId, AccessPath = current.AccessPath.ToString(),
            Reason = "Initial ARTY-managed provider installation on an unused disabled hosted registration." });
        await control.SaveChangesAsync(ct); if (transaction is not null) await transaction.CommitAsync(ct);
    }
    private async Task ProvisionRunnerAsync(Guid target, ArtimationInfrastructureRunnerSlot runnerSlot, ActiveSecurityContext current, string targetDirectory, CancellationToken ct)
    {
        var type = runnerSlot.RunnerType;
        var provider = await control.OrganizationIdentityProviders.AsNoTracking().SingleAsync(value => value.OrganizationId == target && value.IsEnabled && value.ProviderType == IdentityProviderType.MicrosoftEntra, ct);
        var directory = Path.Combine(targetDirectory, runnerSlot.DirectoryName); PrivateDirectory(directory);
        var installedRelease = ReadInstalledRelease(directory);
        var bundle = ResolveInstalledBundle(directory,type);
        if(type=="Web")
        {
            var browserInstall=new ProcessStartInfo(Options.PowerShellExecutable){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
            foreach(var argument in new[]{"-NoProfile","-File",Path.Combine(bundle,"playwright.ps1"),"install","chromium"})browserInstall.ArgumentList.Add(argument);
            using var installer=Process.Start(browserInstall)??throw Failure(503,"browser_installer_unavailable");
            using var installTimeout=CancellationTokenSource.CreateLinkedTokenSource(ct);installTimeout.CancelAfter(TimeSpan.FromMinutes(2));
            var installOutput=ReadBoundedAsync(installer.StandardOutput,installTimeout.Token);var installError=ReadBoundedAsync(installer.StandardError,installTimeout.Token);
            try{await installer.WaitForExitAsync(installTimeout.Token);await Task.WhenAll(installOutput,installError);if(installer.ExitCode!=0)throw Failure(409,"browser_install_failed");}
            catch{if(!installer.HasExited)installer.Kill(entireProcessTree:true);try{await Task.WhenAll(installOutput,installError);}catch{}throw;}
        }
        var script = Path.Combine(AppContext.BaseDirectory, "Deployment", "Deploy-ArtimationDevelopmentIdentity.ps1");
        var start = new ProcessStartInfo(Options.PowerShellExecutable) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in new[] { "-NoProfile", "-File", script, "-TargetOrganizationId", target.ToString("D"), "-DirectoryTenantId", provider.ExternalTenantId!, "-RunnerType", type, "-RunnerSlot", runnerSlot.Slot.ToString(System.Globalization.CultureInfo.InvariantCulture), "-StateDirectory", directory }) start.ArgumentList.Add(arg);
        using var process = Process.Start(start) ?? throw Failure(503,"executor_unavailable");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct); timeout.CancelAfter(TimeSpan.FromMinutes(2));
        var stdout = ReadBoundedAsync(process.StandardOutput, timeout.Token); var stderr = ReadBoundedAsync(process.StandardError, timeout.Token);
        string output;
        try { await process.WaitForExitAsync(timeout.Token); output = await stdout; _ = await stderr; }
        catch { if(!process.HasExited)process.Kill(entireProcessTree:true); try { await Task.WhenAll(stdout,stderr); } catch { } throw; }
        if (process.ExitCode != 0 || output.Length > 32768) throw Failure(409,"identity_provisioning_denied");
        var identity = JsonSerializer.Deserialize<IdentityResult>(output, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? throw Failure(409,"identity_receipt_invalid");
        if (identity.TargetOrganizationId != target || identity.DirectoryTenantId.ToString("D") != provider.ExternalTenantId || identity.RunnerType != type ||
            (identity.RunnerSlot ?? 1) != runnerSlot.Slot) throw Failure(409,"identity_receipt_invalid");
        var workloadConfiguration = new { ArtimationRunnerAuthentication = new { Enabled=true, AuthorityProfileKey="arty-development", Authority=$"https://login.microsoftonline.com/{identity.DirectoryTenantId:D}/v2.0", Audience=identity.ResourceApplicationId.ToString("D"), RequiredApplicationRole="Artimation.Runner", TrustedIssuers=new[] { provider.Issuer } } };
        var authPath = Path.Combine(Options.StateDirectory, "workload-authentication.json");
        var expectedAuth = JsonSerializer.Serialize(workloadConfiguration, Json);
        var currentAuth = configuration.GetSection(ArtimationRunnerAuthenticationOptions.SectionName).Get<ArtimationRunnerAuthenticationOptions>();
        if(currentAuth?.Enabled == true && (currentAuth.Audience != identity.ResourceApplicationId.ToString("D") || !currentAuth.AllowsIssuer(provider.Issuer,identity.DirectoryTenantId)))
            throw Failure(409,"existing_authentication_requires_review");
        if(File.Exists(authPath) && File.ReadAllText(authPath) != expectedAuth) throw Failure(409,"authentication_configuration_changed_requires_review");
        AtomicWrite(authPath, expectedAuth);
        ((IConfigurationRoot)configuration).Reload(); workloadCache.Clear(); bearerCache.TryRemove(ArtimationRunnerAuthenticationOptions.Scheme);
        var executable = Path.Combine(bundle, $"Arty.Artimation.{type}Runner.exe");
        var entry = Path.Combine(bundle, $"Arty.Artimation.{type}Runner.dll");
        var hash = Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(entry, ct)));
        var version = FileVersionInfo.GetVersionInfo(entry).ProductVersion ?? throw Failure(409,"release_invalid");
        var auth = configuration.GetSection(ArtimationRunnerAuthenticationOptions.SectionName).Get<ArtimationRunnerAuthenticationOptions>() ?? throw Failure(409,"authentication_unavailable");
        await RequireAsync(target, new(type=="Web",type=="Windows",false),true,ct);
        if(!auth.Enabled || !auth.IsValid() || auth.Audience!=identity.ResourceApplicationId.ToString("D") || !auth.AllowsIssuer(provider.Issuer,identity.DirectoryTenantId))throw Failure(409,"authentication_unavailable");
        var state = Path.Combine(directory,"runner-state"); PrivateDirectory(state);
        var certificate = new ArtimationRunnerCertificateOptions(identity.RunnerApplicationId, identity.DirectoryTenantId,"login.microsoftonline.com", "api://"+identity.ResourceApplicationId.ToString("D"), identity.CertificateThumbprint, identity.CertificateSha256, "CurrentUser");
        var host = new ArtimationRunnerHostOptions(Options.ApiBaseUri, identity.RunnerInstanceId, type, version, hash, new[] { target }, type == "Windows" ? identity.RunnerInstanceId : null,
            AllowInteractiveMicrosoftAuthentication:type==ArtimationRunnerTypes.Web && Options.EnableDevelopmentHost && Environment.UserInteractive);
        var configPath = Path.Combine(directory,"runner.json");
        var previousConfiguration = File.Exists(configPath) ? File.ReadAllText(configPath) : null;
        if(previousConfiguration is not null)
        {
            var preserved=JsonSerializer.Deserialize<ArtimationRunnerDeploymentOptions>(previousConfiguration,Json)??throw Failure(409,"existing_runner_requires_review");
            // Resuming an existing release cannot silently enable a newly introduced capability.
            host=host with{AllowInteractiveMicrosoftAuthentication=preserved.Host.AllowInteractiveMicrosoftAuthentication};
        }
        var text = JsonSerializer.Serialize(new {host,certificate,polling=DeploymentPolling(state)},Json);
        var existing = await control.ArtimationRunnerRegistrations.AsNoTracking().SingleOrDefaultAsync(value => value.RunnerInstanceId == identity.RunnerInstanceId, ct);
        Guid enrolledToken;
        if(existing is null)
        {
            var enrollment = new ArtimationRunnerEnrollmentService(control,new(control),Microsoft.Extensions.Options.Options.Create(auth));
            var registered = await enrollment.EnrollAsync(target,new(new(identity.RunnerInstanceId,type,"Organization",target,new[]{"Commercial"},version,hash,ArtimationProtocol.CurrentVersion,1),auth.AuthorityProfileKey,provider.Issuer,identity.DirectoryTenantId,identity.RunnerServicePrincipalId,identity.RunnerApplicationId),current,ct);
            enrolledToken=registered.Registration.ConcurrencyToken;
        }
        else
        {
            if(existing.RunnerType!=type || existing.ScopeType!="Organization" || existing.ScopeOrganizationId!=target || !existing.IsEnabled || existing.ProtocolVersion!=ArtimationProtocol.CurrentVersion ||
                !await control.ArtimationRunnerWorkloadBindings.AsNoTracking().AnyAsync(value=>value.RunnerRegistrationId==existing.Id && value.IsEnabled && value.AuthorityProfileKey==auth.AuthorityProfileKey && value.Issuer==provider.Issuer && value.TenantId==identity.DirectoryTenantId && value.ApplicationId==identity.RunnerApplicationId && value.ServicePrincipalObjectId==identity.RunnerServicePrincipalId,ct))throw Failure(409,"existing_runner_requires_review");
            enrolledToken=existing.ConcurrencyToken;
            if (existing.ApplicationVersion != version || existing.BuildSha256 != hash || previousConfiguration != text)
            {
                // Repair only this deployment's never-started registration. An operating runner,
                // unresolved selector or another administrator's change requires explicit review.
                var baselinePath = Path.Combine(directory,"enrollment.json");
                var baseline = File.Exists(baselinePath) ? JsonSerializer.Deserialize<EnrollmentReceipt>(File.ReadAllText(baselinePath),Json) : null;
                var previous = previousConfiguration is null ? null : JsonSerializer.Deserialize<ArtimationRunnerDeploymentOptions>(previousConfiguration,Json);
                var reason = $"RunnerInstanceId={identity.RunnerInstanceId:D};WorkloadAuthenticated=True";
                var hasAuthenticatedHeartbeat = await control.SecurityAuditEvents.AsNoTracking().AnyAsync(value => value.EventType == "artimation.runner.authenticated_heartbeat" && value.TargetOrganizationId == target && value.Reason == reason,ct);
                var hasCapacityLease = await control.ArtimationRunnerCapacityLeases.AsNoTracking().AnyAsync(value => value.RunnerInstanceId == identity.RunnerInstanceId,ct);
                if (!CanRepairUnstartedRunner(existing.ConcurrencyToken,baseline?.ConcurrencyToken,
                    hasAuthenticatedHeartbeat,hasCapacityLease,File.Exists(Path.Combine(state,"selectors.json"))) ||
                    previous?.Host.ApplicationVersion != existing.ApplicationVersion || previous.Host.BuildSha256 != existing.BuildSha256 ||
                    JsonSerializer.Serialize(previous with {Host=host},Json) != text)
                    throw Failure(409,"existing_runner_requires_review");
                var enrollment = new ArtimationRunnerEnrollmentService(control,new(control),Microsoft.Extensions.Options.Options.Create(auth));
                var repaired = await enrollment.EnrollAsync(target,new(new(identity.RunnerInstanceId,type,"Organization",target,new[]{"Commercial"},version,hash,ArtimationProtocol.CurrentVersion,1),auth.AuthorityProfileKey,provider.Issuer,identity.DirectoryTenantId,identity.RunnerServicePrincipalId,identity.RunnerApplicationId,existing.ConcurrencyToken),current,ct);
                enrolledToken=repaired.Registration.ConcurrencyToken;
                if (!File.Exists(configPath+".previous")) AtomicWrite(configPath+".previous",previousConfiguration!);
                AtomicWrite(baselinePath,JsonSerializer.Serialize(new {ConcurrencyToken=enrolledToken,StartedAtUtc=DateTime.UtcNow},Json));
            }
        }
        AtomicWrite(configPath,text);
        if (installedRelease is null)
            AtomicWrite(Path.Combine(directory,"release.json"),JsonSerializer.Serialize(
                new ReleaseReceipt(bundle,await ReleaseManifestAsync(bundle,ct)),Json));
        await RequireAsync(target,new(type=="Web",type=="Windows",false),true,ct);
        // Fixed executable/arguments from the approved server release profile. No shell or caller script.
        var enrollmentPath=Path.Combine(directory,"enrollment.json");
        if(!File.Exists(enrollmentPath))AtomicWrite(enrollmentPath,JsonSerializer.Serialize(new {ConcurrencyToken=enrolledToken, StartedAtUtc=DateTime.UtcNow},Json));
        ArtimationDevelopmentRunnerProcesses.Start(target,type,runnerSlot.Slot,executable,configPath);
    }
    public async Task<ArtimationInfrastructureDeployment> TestAsync(Guid target, Guid id, CancellationToken ct)
    {
        var current=await RequireAsync(target,new(false,false,false),true,ct);
        if (IsProductionProfile) return await TestProductionAsync(target, id, current, ct);
        var directory=Path.Combine(Options.StateDirectory,target.ToString("N")); PrivateDirectory(directory);
        await using var held=new FileStream(Path.Combine(directory,"deployment.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        await using var db=await tenants.CreateAsync(target,ct);
        var request=await db.TenantDeploymentRequests.SingleOrDefaultAsync(value=>value.Id==id && value.TargetOrganizationId==target && value.DeploymentKey.StartsWith("artimation.infrastructure."),ct)??throw Failure(404,"not_found");
        if(request.Status is not ((int)TenantDeploymentStatus.Initializing) and not ((int)TenantDeploymentStatus.Active))throw Failure(409,"deployment_not_initialized");
        var intent=JsonSerializer.Deserialize<ArtimationInfrastructureIntent>(File.ReadAllText(Path.Combine(directory,id.ToString("N")+".json")),Json)??throw Failure(409,"configuration_unavailable");
        ValidateIntent(intent); await RequireAsync(target,intent,true,ct);
        foreach(var runnerSlot in DeploymentRunnerSlots(intent, Options))
        {
            var type=runnerSlot.RunnerType;
            var runnerDirectory=Path.Combine(directory,runnerSlot.DirectoryName);PrivateDirectory(runnerDirectory);
            _=ResolveInstalledBundle(runnerDirectory,type);
            var installed=ReadPrivateJson<ArtimationRunnerDeploymentOptions>(Path.Combine(runnerDirectory,"runner.json"));
            var identity=JsonSerializer.Deserialize<IdentityResult>(File.ReadAllText(Path.Combine(runnerDirectory,"identity.json")),new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??throw Failure(409,"identity_receipt_invalid");
            var started=JsonSerializer.Deserialize<EnrollmentReceipt>(File.ReadAllText(Path.Combine(runnerDirectory,"enrollment.json")),Json)??throw Failure(409,"registration_unavailable");
            var runner=await control.ArtimationRunnerRegistrations.AsNoTracking().SingleOrDefaultAsync(value=>value.RunnerInstanceId==identity.RunnerInstanceId && value.ScopeOrganizationId==target && value.ScopeType=="Organization" && value.RunnerType==type && value.IsEnabled,ct);
            if(runner is null || runner.ApplicationVersion!=installed.Host.ApplicationVersion || runner.BuildSha256!=installed.Host.BuildSha256 || !AuthenticatedHeartbeat(runner.ConcurrencyToken,runner.LastHeartbeatAtUtc,started.ConcurrencyToken,started.StartedAtUtc,DateTime.UtcNow) ||
                (identity.RunnerSlot ?? 1)!=runnerSlot.Slot ||
                !await control.ArtimationRunnerWorkloadBindings.AsNoTracking().AnyAsync(value=>value.RunnerRegistrationId==runner.Id && value.IsEnabled && value.DisabledAtUtc==null && value.ApplicationId==identity.RunnerApplicationId && value.ServicePrincipalObjectId==identity.RunnerServicePrincipalId && value.TenantId==identity.DirectoryTenantId,ct))throw Failure(409,"authenticated_runner_heartbeat_pending");
            var reason=$"RunnerInstanceId={identity.RunnerInstanceId:D};WorkloadAuthenticated=True";
            var recent=DateTime.UtcNow.AddSeconds(-45);
            if(!await control.SecurityAuditEvents.AsNoTracking().AnyAsync(value=>value.EventType=="artimation.runner.authenticated_heartbeat" && value.Outcome=="Succeeded" && value.TargetOrganizationId==target && value.Reason==reason && value.OccurredAtUtc>started.StartedAtUtc && value.OccurredAtUtc>=recent,ct))throw Failure(409,"authenticated_runner_heartbeat_pending");
        }
        if(intent.EvidenceStorage)
        {
            var binding=await storage.ResolveCurrentAsync(target,ct);
            await VerifyStorageAsync(binding,ct);
        }
        await RequireAsync(target,intent,true,ct);
        if(request.Status==(int)TenantDeploymentStatus.Initializing)await TransitionAsync(db,request,TenantDeploymentStatus.Active,current,ct);
        control.SecurityAuditEvents.Add(new(){EventType="artimation.infrastructure.configuration_verified",Outcome="Succeeded",UserId=current.UserId.ToString(),TargetOrganizationId=target,ActorOrganizationId=current.ActorOrganizationId,AccessPath=current.AccessPath.ToString(),Permission=ArtyPermissions.Deployment.Manage,Reason=$"DeploymentId={id}"});
        await control.SaveChangesAsync(ct);
        VerifyInstalledReleases(directory,intent);
        return Map(request);
    }
    private async Task<ArtimationInfrastructureDeployment> TestProductionAsync(Guid target, Guid id, ActiveSecurityContext current, CancellationToken ct)
    {
        await using var db = await tenants.CreateAsync(target, ct);
        var request = await db.TenantDeploymentRequests.SingleOrDefaultAsync(value => value.Id == id && value.TargetOrganizationId == target && value.DeploymentKey.StartsWith("artimation.infrastructure.production."), ct)
            ?? throw Failure(404, "not_found");
        if (request.Status is not ((int)TenantDeploymentStatus.Initializing) and not ((int)TenantDeploymentStatus.Active)) throw Failure(409, "deployment_not_initialized");
        var intent = ProductionIntent(request.DeploymentKey);
        await RequireAsync(target, intent, true, ct);
        var storageCommand = intent.EvidenceStorage ? await ProductionStorageCommandAsync(target, ct) : null;
        if (request.DeploymentKey != ProductionDeploymentKey(target, intent, storageCommand)) throw Failure(409, "production_profile_changed");
        var challenge = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        var result = await productionControlPlane.VerifyAsync(await ProductionCommandAsync(target, request.Id, intent, storageCommand, challenge, ct), ct);
        await RequireAsync(target, intent, true, ct);
        if (request.Status == (int)TenantDeploymentStatus.Initializing) await TransitionAsync(db, request, TenantDeploymentStatus.Active, current, ct);
        control.SecurityAuditEvents.Add(new()
        {
            EventType = "artimation.infrastructure.configuration_verified", Outcome = "Succeeded", UserId = current.UserId.ToString(),
            TargetOrganizationId = target, ActorOrganizationId = current.ActorOrganizationId, AccessPath = current.AccessPath.ToString(),
            Permission = ArtyPermissions.Deployment.Manage,
            Reason = $"DeploymentId={id:D};RequestSha256={result.RequestSha256};ReceiptSha256={result.ReceiptSha256};ProductionControlPlane=True" +
                (result.Recovery is null ? string.Empty : $";RecoveryReceiptSha256={ArtimationProductionInfrastructureControlPlane.RecoverySha256(result.Recovery)}")
        });
        await control.SaveChangesAsync(ct);
        return Map(request);
    }
    internal static ArtimationRunnerPollingOptions DeploymentPolling(string stateDirectory) =>
        new(stateDirectory, MaximumCycles: 10000, IdleDelaySeconds: 1, MaximumClaimAttempts: 3, RunContinuously: true);
    internal static IReadOnlyList<ArtimationInfrastructureRunnerSlot> DeploymentRunnerSlots(
        ArtimationInfrastructureIntent intent, ArtimationInfrastructureOptions options)
    {
        if (!ValidRunnerCapacity(intent, options)) throw Failure(409,"runner_capacity_invalid");
        var slots = new List<ArtimationInfrastructureRunnerSlot>();
        if (intent.Browser)
            for (var slot=1; slot<=options.BrowserRunnerInstances; slot++)
                slots.Add(new(ArtimationRunnerTypes.Web,slot,RunnerDirectoryName(ArtimationRunnerTypes.Web,slot)));
        if (intent.PowerShell)
            for (var slot=1; slot<=options.PowerShellRunnerInstances; slot++)
                slots.Add(new(ArtimationRunnerTypes.Windows,slot,RunnerDirectoryName(ArtimationRunnerTypes.Windows,slot)));
        return slots;
    }
    private static bool ValidRunnerCapacity(ArtimationInfrastructureIntent intent, ArtimationInfrastructureOptions options) =>
        (!intent.Browser || options.BrowserRunnerInstances is >= 2 and <= 10) &&
        (!intent.PowerShell || options.PowerShellRunnerInstances is >= 1 and <= 10);
    internal static string RunnerDirectoryName(string type,int slot)
    {
        if (type is not (ArtimationRunnerTypes.Web or ArtimationRunnerTypes.Windows) || slot is < 1 or > 10)
            throw Failure(409,"runner_capacity_invalid");
        return slot==1 ? type : $"{type}-{slot}";
    }
    internal static bool CanRepairUnstartedRunner(Guid registrationToken,Guid? enrollmentToken,
        bool hasAuthenticatedHeartbeat,bool hasCapacityLease,bool hasSelectors) =>
        enrollmentToken.HasValue && enrollmentToken.Value != Guid.Empty && registrationToken == enrollmentToken.Value &&
        !hasAuthenticatedHeartbeat && !hasCapacityLease && !hasSelectors;
    internal static bool AuthenticatedHeartbeat(Guid token,DateTime heartbeat,Guid enrolledToken,DateTime enrolledAt,DateTime now)=>
        token!=enrolledToken && heartbeat>enrolledAt && heartbeat<=now && now-heartbeat<TimeSpan.FromSeconds(45);
    private async Task VerifyStorageAsync(ResolvedOrganizationStorageBinding binding,CancellationToken ct)
    {
        var bytes=RandomNumberGenerator.GetBytes(64); var hash=Convert.ToHexStringLower(SHA256.HashData(bytes));
        var upload=Guid.NewGuid();var key=$"deployment-check/{binding.OrganizationId:N}/{upload:N}";
        var request=new ArtifactObjectStorageSessionRequest(binding.OrganizationId,upload,key,bytes.Length,hash,1);
        var session=await managedBackend.BeginAsync(binding,request,ct);
        try
        {
            var part=await managedBackend.AuthorizePartAsync(binding,new(binding.OrganizationId,upload,session.ProviderSessionId,key,1,bytes.Length),ct);
            using var transfer = new HttpClient(new HttpClientHandler { AllowAutoRedirect=false,UseCookies=false }) { Timeout=TimeSpan.FromSeconds(15) };
            using var put = new HttpRequestMessage(HttpMethod.Put,part.UploadUri) { Content=new ByteArrayContent(bytes) };
            put.Headers.Add(ArtyManagedArtifactObjectStorageBackend.CapabilityHeader,part.RequiredHeaders[ArtyManagedArtifactObjectStorageBackend.CapabilityHeader]);
            using var uploaded = await transfer.SendAsync(put,HttpCompletionOption.ResponseHeadersRead,ct);
            if(uploaded.StatusCode!=System.Net.HttpStatusCode.NoContent || uploaded.Headers.ETag is null)
                throw Failure(409,"storage_transfer_verification_failed");
            var etag=uploaded.Headers.ETag.ToString();
            await managedBackend.CompleteAsync(binding,new(binding.OrganizationId,upload,session.ProviderSessionId,key,new[]{new ArtifactObjectStorageCompletedPart(1,bytes.Length,hash,etag)}),ct);
            var download=await managedBackend.AuthorizeDownloadAsync(binding,new(binding.OrganizationId,key,"verification.bin","application/octet-stream",bytes.Length,hash,TimeSpan.FromMinutes(1)),ct);
            using var get = new HttpRequestMessage(HttpMethod.Get,download.DownloadUri);
            get.Headers.Add(ArtyManagedArtifactObjectStorageBackend.CapabilityHeader,download.RequiredHeaders[ArtyManagedArtifactObjectStorageBackend.CapabilityHeader]);
            using var downloaded = await transfer.SendAsync(get,HttpCompletionOption.ResponseHeadersRead,ct);
            if(downloaded.StatusCode!=System.Net.HttpStatusCode.OK || downloaded.Content.Headers.ContentLength!=bytes.Length)
                throw Failure(409,"storage_transfer_verification_failed");
            await using var stream=await downloaded.Content.ReadAsStreamAsync(ct);
            var result=new byte[bytes.Length+1];var count=0;
            while(count<result.Length) {var read=await stream.ReadAsync(result.AsMemory(count),ct);if(read==0)break;count+=read;}
            if(count!=bytes.Length || !result.AsSpan(0,count).SequenceEqual(bytes))throw Failure(409,"storage_verification_failed");
        }
        finally{await managedBackend.DeleteAsync(binding,new(binding.OrganizationId,key,bytes.Length,hash),CancellationToken.None);}
    }
    private static async Task<string> ReadBoundedAsync(StreamReader reader,CancellationToken ct)
    {
        var result=new System.Text.StringBuilder();var buffer=new char[1024];int read;
        while((read=await reader.ReadAsync(buffer,ct))!=0){if(result.Length+read>32768)throw Failure(409,"executor_output_invalid");result.Append(buffer,0,read);}return result.ToString();
    }
    private sealed record EnrollmentReceipt(Guid ConcurrencyToken,DateTime StartedAtUtc);
    private async Task<ActiveSecurityContext> RequireAsync(Guid target, ArtimationInfrastructureIntent intent, bool write, CancellationToken ct)
    {
        var current = await security.GetCurrentAsync(ct);
        ArtimationRunnerEnrollmentService.RequireAdministrator(current,target);
        if (!current!.HasPermission(write ? ArtyPermissions.Deployment.Manage : ArtyPermissions.Deployment.View) || write && intent.EvidenceStorage && !current.HasPermission(ArtyPermissions.Storage.Manage)) throw Failure(403,"forbidden");
        return current;
    }
    private static void ValidateIntent(ArtimationInfrastructureIntent intent) { if (!intent.Browser && !intent.PowerShell && !intent.EvidenceStorage) throw Failure(400,"select_capability"); }
    private static async Task TransitionAsync(TenantDbContext db, TenantDeploymentRequest request,TenantDeploymentStatus next,ActiveSecurityContext current,CancellationToken ct)
    {
        if (request.Status == (int)next) return;
        if (!TenantDeploymentTransitions.CanTransition((TenantDeploymentStatus)request.Status,next)) throw Failure(409,"invalid_transition");
        db.TenantDeploymentHistory.Add(new() {Id=Guid.NewGuid(),TenantDeploymentRequestId=request.Id,PreviousStatus=request.Status,NewStatus=(int)next,ActorOrganizationId=current.ActorOrganizationId!.Value,AccessPath=current.AccessPath.ToString(),CreatedUtc=DateTime.UtcNow});
        request.Status=(int)next;request.ModifiedUtc=DateTime.UtcNow;await db.SaveChangesAsync(ct);
    }
    private ArtimationInfrastructureDeployment Map(TenantDeploymentRequest value) => new(value.TargetOrganizationId,value.Id,((TenantDeploymentStatus)value.Status).ToString(),value.FailureReason,value.ModifiedUtc,InstalledReleaseNeedsVerification(value.TargetOrganizationId));
    private static ArtimationRunnerWorkloadException Failure(int status,string code) => new(status,"artimation.deployment."+code,"The deployment could not establish the required approved infrastructure. Review its readiness requirements.");
    internal static void AtomicWrite(string path,string value)
    {
        foreach(var candidate in new[]{path,path+".pending"})if(new FileInfo(candidate).LinkTarget is not null || Directory.Exists(candidate))throw Failure(409,"file_invalid");
        var pending=path+".pending";using(var stream=new FileStream(pending,FileMode.Create,FileAccess.Write,FileShare.None)){using var writer=new StreamWriter(stream,new System.Text.UTF8Encoding(false),leaveOpen:true);writer.Write(value);writer.Flush();stream.Flush(true);}File.Move(pending,path,true);
    }
    internal static void PrivateDirectory(string path)
    {
        if(!Path.IsPathFullyQualified(path))throw Failure(409,"directory_invalid");
        for(var current=new DirectoryInfo(path);current is not null;current=current.Parent)if(current.LinkTarget is not null || current.Exists && (current.Attributes & FileAttributes.ReparsePoint)!=0)throw Failure(409,"directory_invalid");
        if(!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
            if(OperatingSystem.IsWindows())SetPrivateAcl(path);
            else File.SetUnixFileMode(path,UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute);
        }
        if(OperatingSystem.IsWindows())RequirePrivateAcl(path);
        else if((File.GetUnixFileMode(path)&(UnixFileMode.GroupRead|UnixFileMode.GroupWrite|UnixFileMode.GroupExecute|UnixFileMode.OtherRead|UnixFileMode.OtherWrite|UnixFileMode.OtherExecute))!=0)throw Failure(409,"directory_not_private");
    }
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static void RequirePrivateAcl(string path)
    {
        using var identity=WindowsIdentity.GetCurrent();var acl=new DirectoryInfo(path).GetAccessControl(AccessControlSections.Access|AccessControlSections.Owner);
        var allowed=new[]{identity.User!.Value,new SecurityIdentifier(WellKnownSidType.LocalSystemSid,null).Value,new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid,null).Value};
        if(acl.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner || !allowed.Contains(owner.Value))throw Failure(409,"directory_not_private");
        foreach(FileSystemAccessRule rule in acl.GetAccessRules(true,true,typeof(SecurityIdentifier)))if(rule.AccessControlType==AccessControlType.Allow && !allowed.Contains(rule.IdentityReference.Value))throw Failure(409,"directory_not_private");
    }
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static void SetPrivateAcl(string path)
    {
        using var identity=WindowsIdentity.GetCurrent();var security=new DirectorySecurity();security.SetOwner(identity.User!);security.SetAccessRuleProtection(true,false);
        security.AddAccessRule(new FileSystemAccessRule(identity.User!,FileSystemRights.FullControl,InheritanceFlags.ContainerInherit|InheritanceFlags.ObjectInherit,PropagationFlags.None,AccessControlType.Allow));new DirectoryInfo(path).SetAccessControl(security);
    }
    private sealed record IdentityResult(Guid TargetOrganizationId,Guid DirectoryTenantId,string RunnerType,Guid RunnerInstanceId,Guid ResourceApplicationId,Guid RunnerApplicationId,Guid RunnerServicePrincipalId,string CertificateThumbprint,string CertificateSha256,int? RunnerSlot=null);
}
internal static class ArtimationDevelopmentRunnerProcesses
{
    private static readonly Dictionary<string,Process> Processes=new();
    private sealed record ProcessReceipt(int Id,DateTime StartedAtUtc);
    internal static void Start(Guid target,string type,int slot,string executable,string configuration)
    {
        lock(Processes)
        {
            var key=target.ToString("N")+":"+type+":"+slot.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if(Processes.TryGetValue(key,out var previous)&&!previous.HasExited)return;
            var receiptPath=Path.Combine(Path.GetDirectoryName(configuration)!,"process.json");
            if(new FileInfo(receiptPath).LinkTarget is not null)throw new InvalidOperationException("Invalid process receipt.");
            if(File.Exists(receiptPath))
            {
                var receipt=JsonSerializer.Deserialize<ProcessReceipt>(File.ReadAllText(receiptPath))??throw new InvalidOperationException("Invalid process receipt.");
                Process? recovered=null;
                try{recovered=Process.GetProcessById(receipt.Id);}catch(ArgumentException){ }
                if(recovered is not null)
                {
                    if(!recovered.HasExited && recovered.StartTime.ToUniversalTime()==receipt.StartedAtUtc && Path.GetFullPath(recovered.MainModule!.FileName).Equals(Path.GetFullPath(executable),StringComparison.OrdinalIgnoreCase))
                    {Processes[key]=recovered;return;}
                    recovered.Dispose();
                }
            }
            var start=new ProcessStartInfo(executable){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(executable)!};
            start.ArgumentList.Add("--config");start.ArgumentList.Add(configuration);
            var launched=Process.Start(start)??throw new InvalidOperationException("Runner start unavailable.");Processes[key]=launched;
            ArtimationInfrastructureDeploymentService.AtomicWrite(receiptPath,JsonSerializer.Serialize(new ProcessReceipt(launched.Id,launched.StartTime.ToUniversalTime())));
        }
    }
}
