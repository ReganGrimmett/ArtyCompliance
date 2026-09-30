using System.Text.RegularExpressions;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceDefenderCredentialPrincipalAuthorityContractTests
{
    [Fact]
    public void
        Onboarding_package_binds_permission_to_service_principal_resolved_from_application_oauth_client()
    {
        var source =
            Normalize(
                ReadRepositoryFile(
                    "apps",
                    "arty-api",
                    "Services",
                    "ComplianceOperations",
                    "Microsoft",
                    "ComplianceDefenderOnboardingPackageService.cs"));

        Assert.Matches(
            new Regex(
                @"\$observedClientId\s*-ne\s*\$clientId",
                RegexOptions.Singleline),
            source);

        Assert.False(
            Regex.IsMatch(
                source,
                @"\$observedServicePrincipalId\s*-ne\s*\$servicePrincipalId",
                RegexOptions.Singleline));

        Assert.Matches(
            new Regex(
                @"\$servicePrincipalId\s*=\s*\$observedServicePrincipalId",
                RegexOptions.Singleline),
            source);

        Assert.DoesNotMatch(
            new Regex(
                @"/\*\s*\*\s*The synchronization source service principal identifies",
                RegexOptions.Singleline),
            source);

        Assert.Matches(
            new Regex(
                @"#\s*The synchronization source service principal identifies",
                RegexOptions.Singleline),
            source);

        Assert.Contains(
            "service principal resolved for this ApplicationOAuth client",
            source);
    }

    [Fact]
    public void
        Callback_and_activation_preserve_source_principal_provenance_while_accepting_observed_runtime_principal()
    {
        var enrollment =
            Normalize(
                ReadRepositoryFile(
                    "apps",
                    "arty-api",
                    "Services",
                    "ComplianceOperations",
                    "Microsoft",
                    "ComplianceDefenderConnectionEnrollmentTenantService.cs"));

        var activation =
            Normalize(
                ReadRepositoryFile(
                    "apps",
                    "arty-api",
                    "Services",
                    "ComplianceOperations",
                    "Microsoft",
                    "ComplianceDefenderConnectionActivationTenantService.cs"));

        Assert.Matches(
            new Regex(
                @"command\.ServicePrincipalId\s*==\s*Guid\.Empty",
                RegexOptions.Singleline),
            enrollment);

        Assert.False(
            Regex.IsMatch(
                enrollment,
                @"command\.ServicePrincipalId\s*!=\s*enrollment\.ServicePrincipalId",
                RegexOptions.Singleline));

        Assert.Matches(
            new Regex(
                @"ObservedServicePrincipalId\s*\.Value\s*==\s*Guid\.Empty",
                RegexOptions.Singleline),
            activation);

        Assert.False(
            Regex.IsMatch(
                activation,
                @"ObservedServicePrincipalId\s*\.Value\s*!=\s*enrollment\s*\.ServicePrincipalId",
                RegexOptions.Singleline));
    }

    private static string
        Normalize(
            string value) =>
        value.Replace(
            "\r\n",
            "\n",
            StringComparison.Ordinal);

    private static string
        ReadRepositoryFile(
            params string[] segments)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (
            directory is not null &&
            !Directory.Exists(
                Path.Combine(
                    directory.FullName,
                    ".git")))
        {
            directory =
                directory.Parent;
        }

        if (directory is null)
        {
            throw new InvalidOperationException(
                "Repository root could not be located.");
        }

        var path =
            segments.Aggregate(
                directory.FullName,
                Path.Combine);

        return File.ReadAllText(
            path);
    }
}