using System.Text;
using System.Text.Json;
using Arty.Api.Services.Integrations.SharePoint;
using Arty.Api.Services.Secrets;
using Arty.Application.Artimation;
using Arty.Application.Integrations.SharePoint;
using Arty.Application.Security;
using Arty.Application.Technologies;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Step180;

public sealed class Step180SharePointRulesTests
{
    [Theory]
    [InlineData(
        TechnologyCloudEnvironments.Commercial,
        "graph.microsoft.com",
        "login.microsoftonline.com")]
    [InlineData(
        TechnologyCloudEnvironments.GCC,
        "graph.microsoft.com",
        "login.microsoftonline.com")]
    [InlineData(
        TechnologyCloudEnvironments.GCCHigh,
        "graph.microsoft.us",
        "login.microsoftonline.us")]
    public void Cloud_profile_is_sovereign_aware(
        string cloud,
        string graphHost,
        string authorityHost)
    {
        var profile =
            SharePointIntegrationRules
                .ResolveCloud(
                    cloud);

        Assert.Equal(
            graphHost,
            profile.GraphRoot.Host);

        Assert.Equal(
            authorityHost,
            profile.AuthorityRoot.Host);
    }

    [Fact]
    public void Unsupported_cloud_fails_closed()
    {
        Assert.Throws<
            SharePointIntegrationValidationException>(
                () =>
                    SharePointIntegrationRules
                        .ResolveCloud(
                            TechnologyCloudEnvironments
                                .PrivateCloud));
    }

    [Fact]
    public void Sites_selected_is_required()
    {
        var descriptor =
            Descriptor(
                scopes:
                    new[]
                    {
                        "User.Read"
                    });

        var exception =
            Assert.Throws<
                SharePointIntegrationValidationException>(
                    () =>
                        SharePointIntegrationRules
                            .ResolveConnectionProfile(
                                descriptor,
                                Metadata()));

        Assert.Equal(
            "sharepoint.connection.sites_selected_required",
            exception.Code);
    }

    [Fact]
    public void Broad_sharepoint_permission_is_rejected()
    {
        var descriptor =
            Descriptor(
                scopes:
                    new[]
                    {
                        "Sites.Selected",
                        "Sites.Read.All"
                    });

        var exception =
            Assert.Throws<
                SharePointIntegrationValidationException>(
                    () =>
                        SharePointIntegrationRules
                            .ResolveConnectionProfile(
                                descriptor,
                                Metadata()));

        Assert.Equal(
            "sharepoint.connection.permission_too_broad",
            exception.Code);
    }

    [Fact]
    public void Graph_host_must_be_explicitly_approved()
    {
        var descriptor =
            Descriptor(
                hosts:
                    new[]
                    {
                        "login.microsoftonline.com"
                    });

        Assert.Throws<
            SharePointIntegrationValidationException>(
                () =>
                    SharePointIntegrationRules
                        .ResolveConnectionProfile(
                            descriptor,
                            Metadata()));
    }

    [Fact]
    public void Authority_host_must_be_explicitly_approved()
    {
        var descriptor =
            Descriptor(
                hosts:
                    new[]
                    {
                        "graph.microsoft.com"
                    });

        Assert.Throws<
            SharePointIntegrationValidationException>(
                () =>
                    SharePointIntegrationRules
                        .ResolveConnectionProfile(
                            descriptor,
                            Metadata()));
    }

    [Fact]
    public void Application_oauth_is_required()
    {
        var descriptor =
            Descriptor(
                authenticationMode:
                    ArtimationAuthenticationModes
                        .DelegatedOAuth);

        Assert.Throws<
            SharePointIntegrationValidationException>(
                () =>
                    SharePointIntegrationRules
                        .ResolveConnectionProfile(
                            descriptor,
                            Metadata()));
    }

    [Fact]
    public void Valid_connection_resolves_stable_ids()
    {
        var descriptor =
            Descriptor();

        var profile =
            SharePointIntegrationRules
                .ResolveConnectionProfile(
                    descriptor,
                    Metadata());

        Assert.Equal(
            descriptor.ConnectionId,
            profile.ConnectionId);

        Assert.Equal(
            descriptor.ConnectionVersionId,
            profile.ConnectionVersionId);

        Assert.Equal(
            "contoso.sharepoint.com,site-collection,web",
            profile.SiteId);

        Assert.Equal(
            "b!stable-drive-id",
            profile.DriveId);

        Assert.Equal(
            "root",
            profile.RootItemId);

        Assert.Equal(
            "Sites.Selected",
            profile.PermissionModel);
    }

    [Fact]
    public void Invalid_metadata_fails_closed()
    {
        var descriptor =
            Descriptor();

        Assert.Throws<
            SharePointIntegrationValidationException>(
                () =>
                    SharePointIntegrationRules
                        .ResolveConnectionProfile(
                            descriptor,
                            """{"clientId":"not-a-guid"}"""));
    }

    [Fact]
    public void Graph_next_link_cannot_escape_cloud_host()
    {
        var cloud =
            SharePointIntegrationRules
                .ResolveCloud(
                    TechnologyCloudEnvironments
                        .Commercial);

        Assert.Throws<
            SharePointIntegrationValidationException>(
                () =>
                    SharePointIntegrationRules
                        .ValidateGraphUri(
                            new Uri(
                                "https://evil.example/v1.0/drives/x"),
                            cloud));
    }

    [Fact]
    public void Graph_next_link_requires_https()
    {
        var cloud =
            SharePointIntegrationRules
                .ResolveCloud(
                    TechnologyCloudEnvironments
                        .Commercial);

        Assert.Throws<
            SharePointIntegrationValidationException>(
                () =>
                    SharePointIntegrationRules
                        .ValidateGraphUri(
                            new Uri(
                                "http://graph.microsoft.com/v1.0/drives/x"),
                            cloud));
    }

    [Fact]
    public void Graph_next_link_requires_v1_endpoint()
    {
        var cloud =
            SharePointIntegrationRules
                .ResolveCloud(
                    TechnologyCloudEnvironments
                        .Commercial);

        Assert.Throws<
            SharePointIntegrationValidationException>(
                () =>
                    SharePointIntegrationRules
                        .ValidateGraphUri(
                            new Uri(
                                "https://graph.microsoft.com/beta/drives/x"),
                            cloud));
    }

    [Fact]
    public async Task Environment_secret_reference_resolves()
    {
        var variable =
            "ARTY_STEP180_" +
            Guid.NewGuid()
                .ToString("N")
                .ToUpperInvariant();

        Environment.SetEnvironmentVariable(
            variable,
            "test-secret-value");

        try
        {
            var resolver =
                new EnvironmentSecretReferenceResolver();

            var value =
                await resolver.ResolveAsync(
                    $"secretref:env:{variable}");

            Assert.Equal(
                "test-secret-value",
                value);
        }
        finally
        {
            Environment.SetEnvironmentVariable(
                variable,
                null);
        }
    }

    [Fact]
    public async Task Unknown_secret_provider_fails_closed()
    {
        var resolver =
            new EnvironmentSecretReferenceResolver();

        await Assert.ThrowsAsync<
            SecretReferenceResolutionException>(
                () =>
                    resolver.ResolveAsync(
                        "secretref:keyvault:test"));
    }

    [Fact]
    public async Task Missing_environment_secret_fails_closed()
    {
        var variable =
            "ARTY_STEP180_MISSING_" +
            Guid.NewGuid()
                .ToString("N")
                .ToUpperInvariant();

        var resolver =
            new EnvironmentSecretReferenceResolver();

        await Assert.ThrowsAsync<
            SecretReferenceResolutionException>(
                () =>
                    resolver.ResolveAsync(
                        $"secretref:env:{variable}"));
    }

    [Fact]
    public void External_grants_cannot_gain_integration_permissions()
    {
        var rolePermissions =
            new[]
            {
                ArtyPermissions.Organization.View,
                ArtyPermissions.Integration.View,
                ArtyPermissions.Integration.Import
            };

        var designations =
            new[]
            {
                AccessDesignation.Assessor,
                AccessDesignation.Consultant,
                AccessDesignation.Reviewer,
                AccessDesignation.Other
            };

        foreach (
            var designation
            in designations)
        {
            var effective =
                AccessPermissionPolicy.Apply(
                    AccessPath.ExternalGrant,
                    designation,
                    rolePermissions);

            Assert.DoesNotContain(
                ArtyPermissions.Integration.View,
                effective);

            Assert.DoesNotContain(
                ArtyPermissions.Integration.Import,
                effective);
        }
    }

    [Fact]
    public void Provider_delegation_preserves_explicit_integration_permission()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ProviderDelegated,
                designation: null,
                new[]
                {
                    ArtyPermissions.Integration.View
                });

        Assert.Contains(
            ArtyPermissions.Integration.View,
            effective);
    }

    [Fact]
    public void Token_tenant_and_sites_selected_are_enforced()
    {
        var tenantId =
            Guid.NewGuid();

        var token =
            Token(
                tenantId,
                "Sites.Selected");

        SharePointAccessTokenGuard.Validate(
            token,
            tenantId);
    }

    [Fact]
    public void Token_wrong_tenant_is_rejected()
    {
        var token =
            Token(
                Guid.NewGuid(),
                "Sites.Selected");

        Assert.Throws<
            SharePointIntegrationRuntimeException>(
                () =>
                    SharePointAccessTokenGuard
                        .Validate(
                            token,
                            Guid.NewGuid()));
    }

    [Fact]
    public void Token_broad_sharepoint_role_is_rejected()
    {
        var tenantId =
            Guid.NewGuid();

        var token =
            Token(
                tenantId,
                "Sites.Selected",
                "Sites.Read.All");

        Assert.Throws<
            SharePointIntegrationRuntimeException>(
                () =>
                    SharePointAccessTokenGuard
                        .Validate(
                            token,
                            tenantId));
    }

    private static ArtimationConnectionVersionDescriptor
        Descriptor(
            string cloud =
                TechnologyCloudEnvironments.Commercial,
            string authenticationMode =
                ArtimationAuthenticationModes.ApplicationOAuth,
            IReadOnlyList<string>? hosts =
                null,
            IReadOnlyList<string>? scopes =
                null)
    {
        return new ArtimationConnectionVersionDescriptor(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            1,
            SharePointIntegrationRules.ServiceType,
            cloud,
            authenticationMode,
            new string('a', 64),
            hosts ??
                new[]
                {
                    "graph.microsoft.com",
                    "login.microsoftonline.com"
                },
            scopes ??
                new[]
                {
                    "Sites.Selected"
                },
            Array.Empty<string>(),
            Array.Empty<string>());
    }

    private static string Metadata()
    {
        return JsonSerializer.Serialize(
            new
            {
                directoryTenantId =
                    Guid.NewGuid(),
                clientId =
                    Guid.NewGuid(),
                sharePointSiteId =
                    "contoso.sharepoint.com,site-collection,web",
                sharePointDriveId =
                    "b!stable-drive-id",
                sharePointRootItemId =
                    "root"
            });
    }

    private static string Token(
        Guid tenantId,
        params string[] roles)
    {
        var header =
            Base64Url(
                """{"alg":"none","typ":"JWT"}""");

        var payload =
            Base64Url(
                JsonSerializer.Serialize(
                    new
                    {
                        tid =
                            tenantId.ToString(
                                "D"),
                        roles
                    }));

        return
            $"{header}.{payload}.test";
    }

    private static string Base64Url(
        string value)
    {
        return Convert
            .ToBase64String(
                Encoding.UTF8.GetBytes(
                    value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}