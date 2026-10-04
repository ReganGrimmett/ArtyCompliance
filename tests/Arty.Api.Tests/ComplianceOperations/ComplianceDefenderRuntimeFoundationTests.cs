using Microsoft.AspNetCore.Http;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceDefenderRuntimeFoundationTests
{
    [Fact]
    public void Cloud_profiles_are_cloud_specific_and_fail_closed()
    {
        var commercial =
            ComplianceDefenderRuntimeRules
                .ResolveCloud(
                    "Commercial");

        var gcc =
            ComplianceDefenderRuntimeRules
                .ResolveCloud(
                    "GCC");

        var high =
            ComplianceDefenderRuntimeRules
                .ResolveCloud(
                    "GCCHigh");

        Assert.Equal(
            "api.security.microsoft.com",
            commercial.ApiRoot.Host);

        Assert.Equal(
            "api.securitycenter.microsoft.com",
            commercial.TokenResourceRoot.Host);

        Assert.Equal(
            "login.microsoftonline.com",
            commercial.AuthorityRoot.Host);

        Assert.Equal(
            "api-gcc.securitycenter.microsoft.us",
            gcc.ApiRoot.Host);

        Assert.Equal(
            "login.microsoftonline.com",
            gcc.AuthorityRoot.Host);

        Assert.Equal(
            "api-gov.securitycenter.microsoft.us",
            high.ApiRoot.Host);

        Assert.Equal(
            "login.microsoftonline.us",
            high.AuthorityRoot.Host);

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceDefenderRuntimeRules
                            .ResolveCloud(
                                "UnknownCloud"));

        Assert.Equal(
            "compliance.defender.cloud.unsupported",
            exception.Code);
    }

    [Fact]
    public void Api_uri_guard_rejects_cross_host_non_https_and_non_api_paths()
    {
        var connection =
            ResolvedConnection();

        ComplianceDefenderRuntimeRules
            .ValidateApiUri(
                new Uri(
                    "https://api.security.microsoft.com/api/machines"),
                connection);

        var crossHost =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceDefenderRuntimeRules
                            .ValidateApiUri(
                                new Uri(
                                    "https://example.com/api/machines"),
                                connection));

        Assert.Equal(
            "compliance.defender.api.uri_denied",
            crossHost.Code);

        var nonHttps =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceDefenderRuntimeRules
                            .ValidateApiUri(
                                new Uri(
                                    "http://api.security.microsoft.com/api/machines"),
                                connection));

        Assert.Equal(
            "compliance.defender.api.uri_denied",
            nonHttps.Code);

        var nonApi =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceDefenderRuntimeRules
                            .ValidateApiUri(
                                new Uri(
                                    "https://api.security.microsoft.com/other/machines"),
                                connection));

        Assert.Equal(
            "compliance.defender.api.uri_denied",
            nonApi.Code);
    }

    [Fact]
    public void Required_permissions_must_be_explicitly_approved()
    {
        var connection =
            ResolvedConnection();

        var accepted =
            ComplianceDefenderRuntimeRules
                .NormalizeRequiredPermissions(
                    connection,
                    [
                        "Machine.Read.All"
                    ]);

        Assert.Single(
            accepted);

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceDefenderRuntimeRules
                            .NormalizeRequiredPermissions(
                                connection,
                                [
                                    "Alert.Read.All"
                                ]));

        Assert.Equal(
            "compliance.defender.permission.not_approved",
            exception.Code);
    }

    [Fact]
    public void Token_guard_accepts_expected_tenant_resource_and_role()
    {
        var connection =
            ResolvedConnection();

        ComplianceDefenderRuntimeRules
            .ValidateAccessToken(
                Jwt(
                    connection.DirectoryTenantId,
                    connection.TokenResourceRoot
                        .AbsoluteUri
                        .TrimEnd('/'),
                    [
                        "Machine.Read.All"
                    ]),
                connection,
                [
                    "Machine.Read.All"
                ]);
    }

    [Fact]
    public void Token_guard_rejects_Graph_audience()
    {
        var connection =
            ResolvedConnection();

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceDefenderRuntimeRules
                            .ValidateAccessToken(
                                Jwt(
                                    connection.DirectoryTenantId,
                                    "https://graph.microsoft.com",
                                    [
                                        "Machine.Read.All"
                                    ]),
                                connection,
                                [
                                    "Machine.Read.All"
                                ]));

        Assert.Equal(
            "compliance.defender.token.audience_invalid",
            exception.Code);
    }

    [Fact]
    public void Token_guard_rejects_missing_required_role()
    {
        var connection =
            ResolvedConnection();

        var exception =
            Assert.Throws<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        ComplianceDefenderRuntimeRules
                            .ValidateAccessToken(
                                Jwt(
                                    connection.DirectoryTenantId,
                                    connection.TokenResourceRoot
                                        .AbsoluteUri
                                        .TrimEnd('/'),
                                    [
                                        "Alert.Read.All"
                                    ]),
                                connection,
                                [
                                    "Machine.Read.All"
                                ]));

        Assert.Equal(
            "compliance.defender.token.permission_missing",
            exception.Code);
    }

    [Fact]
    public async Task Connection_service_resolves_current_Defender_connection()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            await SeedConnectionAsync(
                db,
                target);

        var resolved =
            await new
                ComplianceDefenderConnectionTenantService()
                .ResolveAsync(
                    db,
                    target,
                    fixture.Connection.Id,
                    fixture.Version.Id);

        Assert.Equal(
            target,
            resolved.TargetOrganizationId);

        Assert.Equal(
            fixture.DirectoryTenantId,
            resolved.DirectoryTenantId);

        Assert.Equal(
            fixture.ClientId,
            resolved.ClientId);

        Assert.Equal(
            "api.security.microsoft.com",
            resolved.ApiRoot.Host);

        Assert.Equal(
            "api.securitycenter.microsoft.com",
            resolved.TokenResourceRoot.Host);

        Assert.Equal(
            fixture.Version.Id,
            resolved.ConnectionVersionId);
    }

    [Fact]
    public async Task Connection_service_rejects_non_Defender_service_type()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            await SeedConnectionAsync(
                db,
                target,
                serviceType:
                    "microsoft.graph");

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        new ComplianceDefenderConnectionTenantService()
                            .ResolveAsync(
                                db,
                                target,
                                fixture.Connection.Id,
                                fixture.Version.Id));

        Assert.Equal(
            "compliance.defender.connection.service_invalid",
            exception.Code);
    }

    [Fact]
    public async Task Connection_service_requires_api_token_and_authority_hosts()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            await SeedConnectionAsync(
                db,
                target,
                approvedHostsJson:
                    """
                    [
                      "api.security.microsoft.com",
                      "login.microsoftonline.com"
                    ]
                    """);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        new ComplianceDefenderConnectionTenantService()
                            .ResolveAsync(
                                db,
                                target,
                                fixture.Connection.Id,
                                fixture.Version.Id));

        Assert.Equal(
            "compliance.defender.connection.token_resource_host_denied",
            exception.Code);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240dg5b-" +
                    Guid.NewGuid().ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static async Task<ConnectionFixture>
        SeedConnectionAsync(
            TenantDbContext db,
            Guid target,
            string serviceType =
                ComplianceDefenderRuntimeRules.ServiceType,
            string? approvedHostsJson = null)
    {
        var userId =
            Guid.NewGuid();

        var directoryTenantId =
            Guid.NewGuid();

        var clientId =
            Guid.NewGuid();

        var connection =
            new ArtimationConnection
            {
                TargetOrganizationId =
                    target,

                Key =
                    "step240dg5b.defender",

                ServiceType =
                    serviceType,

                Status =
                    "Active",

                CurrentPublishedVersionNumber =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedByUserId =
                    userId,

                UpdatedByUserId =
                    userId,

                CreatedAtUtc =
                    DateTime.UtcNow,

                UpdatedAtUtc =
                    DateTime.UtcNow
            };

        var version =
            new ArtimationConnectionVersion
            {
                ArtimationConnectionId =
                    connection.Id,

                VersionNumber =
                    1,

                CloudEnvironment =
                    "Commercial",

                AuthenticationMode =
                    "ApplicationOAuth",

                CredentialReference =
                    "secretref:env:ARTY_TEST_DEFENDER_SECRET",

                ApprovedHostsJson =
                    approvedHostsJson ??
                    """
                    [
                      "api.security.microsoft.com",
                      "api.securitycenter.microsoft.com",
                      "login.microsoftonline.com"
                    ]
                    """,

                ApprovedScopesJson =
                    """
                    [
                      "Machine.Read.All"
                    ]
                    """,

                ApprovedFileRootsJson =
                    "[]",

                ApprovedRegistryRootsJson =
                    "[]",

                MetadataJson =
                    JsonSerializer.Serialize(
                        new
                        {
                            directoryTenantId,
                            clientId
                        }),

                PublishedByUserId =
                    userId,

                PublishedAtUtc =
                    DateTime.UtcNow
            };

        version.Fingerprint =
            ArtimationFingerprint.ComputeConnection(
                connection.ServiceType,
                ArtimationGovernanceRules.NormalizeConnectionDraft(
                    connection.ServiceType,
                    new ArtimationConnectionVersionDraft(
                        version.CloudEnvironment,
                        version.AuthenticationMode,
                        version.CredentialReference,
                        JsonSerializer.Deserialize<string[]>(
                            version.ApprovedHostsJson)!,
                        JsonSerializer.Deserialize<string[]>(
                            version.ApprovedScopesJson)!,
                        JsonSerializer.Deserialize<string[]>(
                            version.ApprovedFileRootsJson)!,
                        JsonSerializer.Deserialize<string[]>(
                            version.ApprovedRegistryRootsJson)!,
                        version.MetadataJson)));

        db.ArtimationConnections.Add(
            connection);

        db.ArtimationConnectionVersions.Add(
            version);

        await db.SaveChangesAsync();

        return new(
            connection,
            version,
            directoryTenantId,
            clientId);
    }

    private static ComplianceDefenderResolvedConnection
        ResolvedConnection()
    {
        var directoryTenantId =
            Guid.NewGuid();

        return new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            1,
            "Commercial",
            "ApplicationOAuth",
            new string(
                'a',
                64),
            new Uri(
                "https://api.security.microsoft.com"),
            new Uri(
                "https://api.securitycenter.microsoft.com"),
            new Uri(
                "https://login.microsoftonline.com"),
            directoryTenantId,
            Guid.NewGuid(),
            "secretref:test",
            [
                "api.security.microsoft.com",
                "api.securitycenter.microsoft.com",
                "login.microsoftonline.com"
            ],
            [
                "Machine.Read.All"
            ]);
    }

    private static string Jwt(
        Guid tenantId,
        string audience,
        IReadOnlyCollection<string> roles)
    {
        var header =
            JsonSerializer.Serialize(
                new
                {
                    alg =
                        "none",
                    typ =
                        "JWT"
                });

        var payload =
            JsonSerializer.Serialize(
                new
                {
                    tid =
                        tenantId.ToString("D"),

                    aud =
                        audience,

                    exp =
                        DateTimeOffset.UtcNow
                            .AddHours(1)
                            .ToUnixTimeSeconds(),

                    roles =
                        roles.ToArray()
                });

        return
            $"{Base64Url(header)}.{Base64Url(payload)}.";
    }

    private static string Base64Url(
        string value)
    {
        return Convert
            .ToBase64String(
                Encoding.UTF8.GetBytes(
                    value))
            .TrimEnd('=')
            .Replace(
                '+',
                '-')
            .Replace(
                '/',
                '_');
    }

    private sealed record ConnectionFixture(
        ArtimationConnection Connection,
        ArtimationConnectionVersion Version,
        Guid DirectoryTenantId,
        Guid ClientId);
}