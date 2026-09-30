namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed record
    ComplianceConnectionBootstrapInstanceDescriptor(
        Guid InstanceId,
        Uri PublicBaseUri);

public interface
    IComplianceConnectionBootstrapInstanceIdentity
{
    ComplianceConnectionBootstrapInstanceDescriptor
        Get();
}

public sealed class
    ConfigurationComplianceConnectionBootstrapInstanceIdentity
    : IComplianceConnectionBootstrapInstanceIdentity
{
    private readonly IConfiguration
        _configuration;

    public ConfigurationComplianceConnectionBootstrapInstanceIdentity(
        IConfiguration configuration)
    {
        _configuration =
            configuration ??
            throw new ArgumentNullException(
                nameof(configuration));
    }

    public ComplianceConnectionBootstrapInstanceDescriptor
        Get()
    {
        var rawInstanceId =
            _configuration[
                "Arty:ConnectionBootstrap:InstanceId"];

        if (
            !Guid.TryParse(
                rawInstanceId,
                out var instanceId) ||
            instanceId ==
                Guid.Empty)
        {
            throw new InvalidOperationException(
                "Arty:ConnectionBootstrap:InstanceId must contain the stable non-empty GUID for this Arty instance.");
        }

        var rawPublicBaseUrl =
            _configuration[
                "Arty:ConnectionBootstrap:PublicBaseUrl"];

        if (
            !Uri.TryCreate(
                rawPublicBaseUrl,
                UriKind.Absolute,
                out var publicBaseUri) ||
            !string.Equals(
                publicBaseUri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(
                publicBaseUri.UserInfo) ||
            !string.IsNullOrEmpty(
                publicBaseUri.Query) ||
            !string.IsNullOrEmpty(
                publicBaseUri.Fragment))
        {
            throw new InvalidOperationException(
                "Arty:ConnectionBootstrap:PublicBaseUrl must be an absolute HTTPS URI without credentials, query, or fragment.");
        }

        return new(
            instanceId,
            publicBaseUri);
    }
}