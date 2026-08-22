using Arty.Application.Deployment;

namespace Arty.Api.Services.Deployment;

public sealed class DeploymentRuntimeProfile
{
    private readonly IReadOnlySet<string>
        _allowedStorageAdapterHosts;

    public DeploymentRuntimeProfile(
        IConfiguration configuration)
    {
        Mode =
            Step182DeploymentRules
                .NormalizeDeploymentMode(
                    configuration[
                        "Arty:Deployment:Mode"]);

        InstanceId =
            (
                configuration[
                    "Arty:Deployment:InstanceId"] ??
                "default"
            ).Trim();

        if (
            string.IsNullOrWhiteSpace(
                InstanceId) ||
            InstanceId.Length > 128)
        {
            throw new InvalidOperationException(
                "Arty deployment instance ID is invalid.");
        }

        var rawAllowedHosts =
            configuration[
                "Arty:Deployment:AllowedStorageAdapterHosts"];

        _allowedStorageAdapterHosts =
            new HashSet<string>(
                (
                    rawAllowedHosts ??
                    string.Empty
                )
                .Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries)
                .Select(
                    value =>
                        value.ToLowerInvariant()),
                StringComparer.OrdinalIgnoreCase);
    }

    public string Mode { get; }

    public string InstanceId { get; }

    public bool StorageAdapterAllowlistConfigured =>
        _allowedStorageAdapterHosts.Count > 0;

    public bool IsStorageAdapterHostAllowed(
        string host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        return _allowedStorageAdapterHosts.Contains(
            host.Trim());
    }

    public ArtyDeploymentProfileSummary Summary()
    {
        return new ArtyDeploymentProfileSummary(
            Mode,
            InstanceId,
            StorageAdapterAllowlistConfigured);
    }
}