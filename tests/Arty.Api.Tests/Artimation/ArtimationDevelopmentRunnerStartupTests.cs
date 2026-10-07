using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Arty.Api.Services.Artimation;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationDevelopmentRunnerStartupTests : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly string _root = Path.Combine(Path.GetTempPath(), "arty-runner-startup-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task Startup_discovers_only_verified_server_owned_runner_configuration_without_changing_selectors()
    {
        var fixture = await CreateAsync("Web", 1);
        var selectorPath = Path.Combine(fixture.RunnerDirectory, "runner-state", "selectors.json");
        Directory.CreateDirectory(Path.GetDirectoryName(selectorPath)!);
        const string selector = "{\"durable\":\"unchanged\"}";
        await File.WriteAllTextAsync(selectorPath, selector);

        var result = await ArtimationDevelopmentRunnerStartupService.DiscoverAsync(fixture.Options);

        var start = Assert.Single(result);
        Assert.Equal(fixture.Target, start.TargetOrganizationId);
        Assert.Equal("Web", start.RunnerType);
        Assert.Equal(1, start.Slot);
        Assert.Equal(Path.Combine(fixture.BundleDirectory, "Arty.Artimation.WebRunner.exe"), start.Executable);
        Assert.Equal(Path.Combine(fixture.RunnerDirectory, "runner.json"), start.Configuration);
        Assert.Equal(selector, await File.ReadAllTextAsync(selectorPath));
    }

    [Theory]
    [InlineData("unverified")]
    [InlineData("target")]
    [InlineData("slot")]
    [InlineData("api")]
    [InlineData("binary")]
    [InlineData("recovery")]
    public async Task Startup_rejects_unverified_or_changed_runner_authority(string change)
    {
        var fixture = await CreateAsync("Web", 1, change == "unverified" ? false : true,
            change == "target" ? Guid.NewGuid() : null,
            change == "slot" ? 2 : 1,
            change == "api" ? "https://localhost:7999/" : null);
        if (change == "binary") await File.AppendAllTextAsync(
            Path.Combine(fixture.BundleDirectory, "Arty.Artimation.WebRunner.dll"), "changed");
        if (change == "recovery") await File.WriteAllTextAsync(
            Path.Combine(fixture.RunnerDirectory, "release-update.json"), "{}");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ArtimationDevelopmentRunnerStartupService.DiscoverAsync(fixture.Options));
    }

    [Fact]
    public async Task Startup_without_saved_deployment_has_no_side_effects()
    {
        var state = Path.Combine(_root, "missing");
        var options = new ArtimationInfrastructureOptions
        {
            EnableDevelopmentHost = true,
            StateDirectory = state,
            ApiBaseUri = "https://localhost:7058/",
            BrowserRunnerInstances = 2,
            PowerShellRunnerInstances = 1
        };

        Assert.Empty(await ArtimationDevelopmentRunnerStartupService.DiscoverAsync(options));
        Assert.False(Directory.Exists(state));
    }

    private async Task<Fixture> CreateAsync(string type, int directorySlot, bool verified = true,
        Guid? configuredTarget = null, int identitySlot = 1, string? api = null)
    {
        var target = Guid.NewGuid();
        var state = Path.Combine(_root, "state");
        var releaseRoot = Path.Combine(_root, "release");
        var bundle = Path.Combine(releaseRoot, type);
        var runnerDirectory = Path.Combine(state, target.ToString("N"), directorySlot == 1 ? type : $"{type}-{directorySlot}");
        Directory.CreateDirectory(bundle);
        Directory.CreateDirectory(Path.Combine(runnerDirectory, "runner-state"));

        var entry = Path.Combine(bundle, $"Arty.Artimation.{type}Runner.dll");
        File.Copy(typeof(ArtimationRunnerHostOptions).Assembly.Location, entry);
        await File.WriteAllBytesAsync(Path.Combine(bundle, $"Arty.Artimation.{type}Runner.exe"), [0x4d, 0x5a]);
        await using var input = File.OpenRead(entry);
        var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(input));
        var version = FileVersionInfo.GetVersionInfo(entry).ProductVersion!;

        var runnerId = Guid.NewGuid();
        var directoryTenant = Guid.NewGuid();
        var resourceApplication = Guid.NewGuid();
        var runnerApplication = Guid.NewGuid();
        const string thumbprint = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
        const string certificateSha = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        var host = new ArtimationRunnerHostOptions(api ?? "https://localhost:7058/", runnerId, type,
            version, hash, [configuredTarget ?? target], type == "Windows" ? runnerId : null,
            AllowInteractiveMicrosoftAuthentication: type == "Web");
        var certificate = new ArtimationRunnerCertificateOptions(runnerApplication, directoryTenant,
            "login.microsoftonline.com", "api://" + resourceApplication.ToString("D"), thumbprint,
            certificateSha, "CurrentUser");
        var polling = new ArtimationRunnerPollingOptions(Path.Combine(runnerDirectory, "runner-state"),
            MaximumCycles: 10000, IdleDelaySeconds: 1, MaximumClaimAttempts: 3, RunContinuously: true);
        await File.WriteAllTextAsync(Path.Combine(runnerDirectory, "runner.json"),
            JsonSerializer.Serialize(new ArtimationRunnerDeploymentOptions(host, certificate, polling), Json));
        await File.WriteAllTextAsync(Path.Combine(runnerDirectory, "identity.json"), JsonSerializer.Serialize(new
        {
            SchemaVersion = 1,
            TargetOrganizationId = target,
            DirectoryTenantId = directoryTenant,
            RunnerType = type,
            RunnerInstanceId = runnerId,
            ResourceApplicationId = resourceApplication,
            ResourceServicePrincipalId = Guid.NewGuid(),
            RunnerApplicationId = runnerApplication,
            RunnerServicePrincipalId = Guid.NewGuid(),
            CertificateThumbprint = thumbprint,
            CertificateSha256 = certificateSha,
            RoleId = Guid.NewGuid(),
            RunnerSlot = identitySlot
        }, Json));
        var manifest = await ArtimationInfrastructureDeploymentService.ReleaseManifestAsync(bundle, default);
        await File.WriteAllTextAsync(Path.Combine(runnerDirectory, "release.json"),
            JsonSerializer.Serialize(new ArtimationInfrastructureDeploymentService.ReleaseReceipt(bundle, manifest, verified), Json));

        return new(new ArtimationInfrastructureOptions
        {
            EnableDevelopmentHost = true,
            StateDirectory = state,
            ReleaseBundleDirectory = releaseRoot,
            ApiBaseUri = "https://localhost:7058/",
            BrowserRunnerInstances = 2,
            PowerShellRunnerInstances = 1
        }, target, runnerDirectory, bundle);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    private sealed record Fixture(ArtimationInfrastructureOptions Options, Guid Target,
        string RunnerDirectory, string BundleDirectory);
}
