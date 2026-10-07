using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.Extensions.Options;

namespace Arty.Api.Services.Artimation;

internal sealed record ArtimationDevelopmentRunnerStart(
    Guid TargetOrganizationId, string RunnerType, int Slot, string Executable, string Configuration);

/// <summary>
/// Restores only the verified, server-owned development runner fleet after the local API is ready.
/// It never provisions identities, changes registrations, or clears durable runner selectors.
/// </summary>
internal sealed class ArtimationDevelopmentRunnerStartupService(
    IOptions<ArtimationInfrastructureOptions> configured,
    IHostEnvironment environment,
    IHostApplicationLifetime lifetime,
    ILogger<ArtimationDevelopmentRunnerStartupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!environment.IsDevelopment() || !OperatingSystem.IsWindows() || !configured.Value.EnableDevelopmentHost)
            return;

        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = lifetime.ApplicationStarted.Register(() => started.TrySetResult());
        await started.Task.WaitAsync(stoppingToken);

        try
        {
            var runners = await DiscoverAsync(configured.Value, stoppingToken);
            foreach (var runner in runners)
                ArtimationDevelopmentRunnerProcesses.Start(runner.TargetOrganizationId, runner.RunnerType,
                    runner.Slot, runner.Executable, runner.Configuration);
            logger.LogInformation("Restored {RunnerCount} verified ARTY development runners.", runners.Count);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        catch (Exception exception)
        {
            // The API remains available for an administrator to inspect or repair the deployment.
            // A rejected local state never starts any runner process.
            logger.LogError(exception, "Verified ARTY development runners could not be restored.");
        }
    }

    internal static async Task<IReadOnlyList<ArtimationDevelopmentRunnerStart>> DiscoverAsync(
        ArtimationInfrastructureOptions options, CancellationToken ct = default)
    {
        if (!options.EnableDevelopmentHost || !Path.IsPathFullyQualified(options.StateDirectory) ||
            !Directory.Exists(options.StateDirectory))
            return [];

        var starts = new List<ArtimationDevelopmentRunnerStart>();
        var allowedSlots = ArtimationInfrastructureDeploymentService.DeploymentRunnerSlots(
                new(true, true, false), options)
            .ToDictionary(value => value.DirectoryName, StringComparer.OrdinalIgnoreCase);

        foreach (var targetDirectory in Directory.EnumerateDirectories(options.StateDirectory)
                     .Order(StringComparer.OrdinalIgnoreCase))
        {
            ct.ThrowIfCancellationRequested();
            var targetName = Path.GetFileName(targetDirectory);
            if (!Guid.TryParseExact(targetName, "N", out var target) || target == Guid.Empty)
                throw InvalidState();

            foreach (var runnerDirectory in Directory.EnumerateDirectories(targetDirectory)
                         .Order(StringComparer.OrdinalIgnoreCase))
            {
                ct.ThrowIfCancellationRequested();
                var directoryName = Path.GetFileName(runnerDirectory);
                if (!allowedSlots.TryGetValue(directoryName, out var slot))
                    continue;

                var configurationPath = Path.Combine(runnerDirectory, "runner.json");
                var identityPath = Path.Combine(runnerDirectory, "identity.json");
                var releasePath = Path.Combine(runnerDirectory, "release.json");
                if (!File.Exists(configurationPath) || !File.Exists(identityPath) || !File.Exists(releasePath) ||
                    File.Exists(Path.Combine(runnerDirectory, "release-update.json")))
                    throw InvalidState();

                var deployment = ArtimationInfrastructureDeploymentService
                    .ReadPrivateJson<ArtimationRunnerDeploymentOptions>(configurationPath);
                deployment.Host.Validate();
                deployment.Certificate.Validate();
                deployment.Polling.Validate();
                var identity = ArtimationInfrastructureDeploymentService
                    .ReadPrivateJson<StartupIdentityReceipt>(identityPath);
                var release = ArtimationInfrastructureDeploymentService
                    .ReadPrivateJson<ArtimationInfrastructureDeploymentService.ReleaseReceipt>(releasePath);

                var expectedState = Path.GetFullPath(Path.Combine(runnerDirectory, "runner-state"));
                var resourceApplicationId = deployment.Certificate.ApiResourceId.StartsWith("api://", StringComparison.Ordinal)
                    ? deployment.Certificate.ApiResourceId[6..]
                    : string.Empty;
                if (!release.Verified || deployment.Host.RunnerType != slot.RunnerType ||
                    !deployment.Host.TargetOrganizationIds.SequenceEqual([target]) ||
                    !Uri.TryCreate(deployment.Host.ApiBaseUri, UriKind.Absolute, out var configuredApi) ||
                    !Uri.TryCreate(options.ApiBaseUri, UriKind.Absolute, out var expectedApi) || configuredApi != expectedApi ||
                    Path.GetFullPath(deployment.Polling.StateDirectory) != expectedState || !deployment.Polling.RunContinuously ||
                    identity.SchemaVersion != 1 || identity.TargetOrganizationId != target ||
                    identity.ResourceServicePrincipalId == Guid.Empty || identity.RunnerServicePrincipalId == Guid.Empty ||
                    identity.RoleId == Guid.Empty || identity.RunnerType != slot.RunnerType ||
                    (identity.RunnerSlot ?? 1) != slot.Slot || identity.RunnerInstanceId != deployment.Host.RunnerInstanceId ||
                    identity.RunnerApplicationId != deployment.Certificate.ClientId ||
                    identity.DirectoryTenantId != deployment.Certificate.TenantId ||
                    identity.CertificateThumbprint != deployment.Certificate.CertificateThumbprint ||
                    identity.CertificateSha256 != deployment.Certificate.CertificateSha256 ||
                    identity.ResourceApplicationId.ToString("D") != resourceApplicationId ||
                    !ArtimationInfrastructureDeploymentService.IsApprovedInstalledBundle(options,
                        release.BundleDirectory, slot.RunnerType) ||
                    await ArtimationInfrastructureDeploymentService.ReleaseManifestAsync(release.BundleDirectory, ct) !=
                        release.ManifestFingerprint)
                    throw InvalidState();

                var executable = Path.Combine(release.BundleDirectory,
                    $"Arty.Artimation.{slot.RunnerType}Runner.exe");
                var entry = Path.Combine(release.BundleDirectory,
                    $"Arty.Artimation.{slot.RunnerType}Runner.dll");
                if (!File.Exists(executable) || !File.Exists(entry)) throw InvalidState();
                await using var input = File.OpenRead(entry);
                var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(input, ct));
                var version = FileVersionInfo.GetVersionInfo(entry).ProductVersion;
                if (hash != deployment.Host.BuildSha256 || version != deployment.Host.ApplicationVersion)
                    throw InvalidState();

                starts.Add(new(target, slot.RunnerType, slot.Slot, executable, configurationPath));
            }
        }
        return starts;
    }

    private static InvalidOperationException InvalidState() =>
        new("The saved ARTY development runner state is not an approved verified deployment.");

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    private sealed record StartupIdentityReceipt(int SchemaVersion, Guid TargetOrganizationId,
        Guid DirectoryTenantId, string RunnerType, Guid RunnerInstanceId, Guid ResourceApplicationId,
        Guid ResourceServicePrincipalId, Guid RunnerApplicationId, Guid RunnerServicePrincipalId,
        string CertificateThumbprint, string CertificateSha256, Guid RoleId, int? RunnerSlot = null);
}
