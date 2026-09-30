using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Arty.Api.Data;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Endpoints;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceDefenderConnectionEnrollmentTests
{
    [Fact]
    public void
        Model_enforces_token_and_current_enrollment_invariants()
    {
        using var db =
            CreateTenantDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ComplianceDefenderConnectionEnrollment));

        Assert.NotNull(
            entity);

        var indexes =
            entity!.GetIndexes()
                .ToArray();

        Assert.Contains(
            indexes,
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(
                        value =>
                            value.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                ComplianceDefenderConnectionEnrollment
                                    .EnrollmentTokenSha256)
                        }));

        var current =
            Assert.Single(
                indexes.Where(
                    index =>
                        index.IsUnique &&
                        index.Properties
                            .Select(
                                value =>
                                    value.Name)
                            .SequenceEqual(
                                new[]
                                {
                                    nameof(
                                        ComplianceDefenderConnectionEnrollment
                                            .TargetOrganizationId),
                                    nameof(
                                        ComplianceDefenderConnectionEnrollment
                                            .ConnectorType)
                                })));

        Assert.Contains(
            "IsCurrent",
            current.GetFilter(),
            StringComparison.Ordinal);

        var connectionVersionForeignKey =
            Assert.Single(
                entity.GetForeignKeys()
                    .Where(
                        value =>
                            value.PrincipalEntityType.ClrType ==
                                typeof(
                                    ArtimationConnectionVersion)));

        Assert.Equal(
            new[]
            {
                nameof(
                    ComplianceDefenderConnectionEnrollment
                        .SourceConnectionVersionId),
                nameof(
                    ComplianceDefenderConnectionEnrollment
                        .SourceConnectionId)
            },
            connectionVersionForeignKey
                .Properties
                .Select(
                    value =>
                        value.Name)
                .ToArray());
    }

    [Fact]
    public void
        Public_enrollment_contracts_do_not_expose_microsoft_credentials()
    {
        var contractTypes =
            new[]
            {
                typeof(
                    ComplianceDefenderConnectionEnrollmentState),
                typeof(
                    ComplianceDefenderConnectionEnrollmentIssue),
                typeof(
                    CompleteComplianceDefenderConnectionEnrollmentRequest)
            };

        foreach (
            var contractType in contractTypes)
        {
            var propertyNames =
                contractType.GetProperties()
                    .Select(
                        value =>
                            value.Name)
                    .ToArray();

            Assert.DoesNotContain(
                propertyNames,
                value =>
                    value.Contains(
                        "ClientSecret",
                        StringComparison.OrdinalIgnoreCase) ||
                    value.Contains(
                        "CredentialReference",
                        StringComparison.OrdinalIgnoreCase) ||
                    value.Contains(
                        "Password",
                        StringComparison.OrdinalIgnoreCase) ||
                    value.Contains(
                        "PrivateKey",
                        StringComparison.OrdinalIgnoreCase));
        }

        var persisted =
            typeof(
                ComplianceDefenderConnectionEnrollment)
                .GetProperties()
                .Select(
                    value =>
                        value.Name)
                .ToArray();

        Assert.Contains(
            nameof(
                ComplianceDefenderConnectionEnrollment
                    .EnrollmentTokenSha256),
            persisted);

        Assert.DoesNotContain(
            "EnrollmentToken",
            persisted);
    }

    [Fact]
    public void
        Instance_identity_requires_stable_https_configuration()
    {
        var instanceId =
            Guid.NewGuid();

        var valid =
            Configuration(
                instanceId.ToString("D"),
                "https://arty.example.test");

        var resolved =
            new
                ConfigurationComplianceConnectionBootstrapInstanceIdentity(
                    valid)
                .Get();

        Assert.Equal(
            instanceId,
            resolved.InstanceId);

        Assert.Equal(
            Uri.UriSchemeHttps,
            resolved.PublicBaseUri.Scheme);

        var invalidId =
            Configuration(
                Guid.Empty.ToString("D"),
                "https://arty.example.test");

        Assert.Throws<
            InvalidOperationException>(
            () =>
                new
                    ConfigurationComplianceConnectionBootstrapInstanceIdentity(
                        invalidId)
                    .Get());

        var insecureUri =
            Configuration(
                instanceId.ToString("D"),
                "http://arty.example.test");

        Assert.Throws<
            InvalidOperationException>(
            () =>
                new
                    ConfigurationComplianceConnectionBootstrapInstanceIdentity(
                        insecureUri)
                    .Get());
    }

    [Fact]
    public async Task
        Issue_binds_to_existing_organization_enterprise_application()
    {
        await using var scenario =
            await Scenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        Assert.Equal(
            scenario.TargetOrganizationId,
            issue.Enrollment.TargetOrganizationId);

        Assert.Equal(
            scenario.InstanceId,
            issue.Enrollment.ArtyInstanceId);

        Assert.Equal(
            scenario.IdentityProviderId,
            issue.Enrollment.IdentityProviderId);

        Assert.Equal(
            scenario.EnterpriseApplicationId,
            issue.Enrollment.EnterpriseApplicationId);

        Assert.Equal(
            scenario.DirectoryTenantId,
            issue.Enrollment.DirectoryTenantId);

        Assert.Equal(
            scenario.ClientId,
            issue.Enrollment.ClientId);

        Assert.Equal(
            scenario.ServicePrincipalId,
            issue.Enrollment.ServicePrincipalId);

        Assert.Equal(
            scenario.SourceConnectionId,
            issue.Enrollment.SourceConnectionId);

        Assert.Equal(
            scenario.SourceConnectionVersionId,
            issue.Enrollment.SourceConnectionVersionId);

        Assert.Contains(
            ComplianceDefenderConnectionEnrollmentRules
                .RequiredMachinePermission,
            issue.Enrollment.RequiredPermissions);

        Assert.False(
            string.IsNullOrWhiteSpace(
                issue.EnrollmentToken));

        Assert.False(
            string.IsNullOrWhiteSpace(
                issue.PackageSignature));

        Assert.Equal(
            64,
            issue.PackageSignature.Length);

        var persisted =
            await scenario.TenantDb
                .Set<
                    ComplianceDefenderConnectionEnrollment>()
                .SingleAsync();

        Assert.NotEqual(
            issue.EnrollmentToken,
            persisted.EnrollmentTokenSha256);

        Assert.Equal(
            Sha256(
                issue.EnrollmentToken),
            persisted.EnrollmentTokenSha256);

        Assert.Equal(
            64,
            persisted.PackageFingerprint.Length);

        Assert.Contains(
            scenario.TargetOrganizationId
                .ToString("D"),
            issue.CompletionUri,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            issue.Enrollment.EnrollmentId
                .ToString("D"),
            issue.CompletionUri,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task
        Second_current_enrollment_is_rejected()
    {
        await using var scenario =
            await Scenario.CreateAsync();

        _ =
            await scenario.IssueAsync();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceDefenderConnectionEnrollmentException>(
                () =>
                    scenario.IssueAsync());

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "compliance.defender.enrollment.active",
            exception.Code);
    }

    [Fact]
    public async Task
        Completion_for_another_target_organization_fails_closed()
    {
        await using var scenario =
            await Scenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        var command =
            scenario.Completion(
                issue)
            with
            {
                TargetOrganizationId =
                    Guid.NewGuid()
            };

        var exception =
            await Assert.ThrowsAsync<
                ComplianceDefenderConnectionEnrollmentException>(
                () =>
                    scenario.Service
                        .CompleteAsync(
                            scenario.TenantDb,
                            command));

        Assert.Equal(
            StatusCodes.Status404NotFound,
            exception.StatusCode);

        Assert.Equal(
            "compliance.defender.enrollment.not_found",
            exception.Code);
    }

    [Fact]
    public async Task
        Wrong_arty_instance_is_rejected_and_counted()
    {
        await using var scenario =
            await Scenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        var command =
            scenario.Completion(
                issue)
            with
            {
                ArtyInstanceId =
                    Guid.NewGuid()
            };

        var exception =
            await Assert.ThrowsAsync<
                ComplianceDefenderConnectionEnrollmentException>(
                () =>
                    scenario.Service
                        .CompleteAsync(
                            scenario.TenantDb,
                            command));

        Assert.Equal(
            "compliance.defender.enrollment.instance_mismatch",
            exception.Code);

        scenario.TenantDb.ChangeTracker.Clear();

        var persisted =
            await scenario.TenantDb
                .Set<
                    ComplianceDefenderConnectionEnrollment>()
                .SingleAsync();

        Assert.Equal(
            1,
            persisted.FailedCompletionAttempts);
    }

    [Fact]
    public async Task
        Wrong_microsoft_directory_tenant_is_rejected()
    {
        await using var scenario =
            await Scenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceDefenderConnectionEnrollmentException>(
                () =>
                    scenario.Service
                        .CompleteAsync(
                            scenario.TenantDb,
                            scenario.Completion(
                                issue)
                            with
                            {
                                DirectoryTenantId =
                                    Guid.NewGuid()
                            }));

        Assert.Equal(
            "compliance.defender.enrollment.microsoft_identity_mismatch",
            exception.Code);
    }

    [Fact]
    public async Task
        Wrong_client_id_is_rejected()
    {
        await using var scenario =
            await Scenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceDefenderConnectionEnrollmentException>(
                () =>
                    scenario.Service
                        .CompleteAsync(
                            scenario.TenantDb,
                            scenario.Completion(
                                issue)
                            with
                            {
                                ClientId =
                                    Guid.NewGuid()
                            }));

        Assert.Equal(
            "compliance.defender.enrollment.microsoft_identity_mismatch",
            exception.Code);
    }

    [Fact]
    public async Task
        Wrong_enterprise_application_is_rejected()
    {
        await using var scenario =
            await Scenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceDefenderConnectionEnrollmentException>(
                () =>
                    scenario.Service
                        .CompleteAsync(
                            scenario.TenantDb,
                            scenario.Completion(
                                issue)
                            with
                            {
                                EnterpriseApplicationId =
                                    Guid.NewGuid()
                            }));

        Assert.Equal(
            "compliance.defender.enrollment.microsoft_identity_mismatch",
            exception.Code);
    }

    [Fact]
    public async Task
        Empty_observed_runtime_service_principal_is_rejected()
    {
        await using var scenario =
            await Scenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceDefenderConnectionEnrollmentException>(
                () =>
                    scenario.Service
                        .CompleteAsync(
                            scenario.TenantDb,
                            scenario.Completion(
                                issue)
                            with
                            {
                                ServicePrincipalId =
                                    Guid.Empty
                            }));

        Assert.Equal(
            "compliance.defender.enrollment.microsoft_identity_mismatch",
            exception.Code);
    }

    [Fact]
    public async Task
        Missing_defender_permission_is_rejected()
    {
        await using var scenario =
            await Scenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceDefenderConnectionEnrollmentException>(
                () =>
                    scenario.Service
                        .CompleteAsync(
                            scenario.TenantDb,
                            scenario.Completion(
                                issue)
                            with
                            {
                                GrantedPermissions =
                                    Array.Empty<string>()
                            }));

        Assert.Equal(
            "compliance.defender.enrollment.microsoft_identity_mismatch",
            exception.Code);
    }

    [Fact]
    public async Task
        Three_validated_identity_failures_auto_revoke_enrollment()
    {
        await using var scenario =
            await Scenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        for (
            var attempt = 0;
            attempt <
                ComplianceDefenderConnectionEnrollmentRules
                    .MaximumValidatedCompletionFailures;
            attempt++)
        {
            var exception =
                await Assert.ThrowsAsync<
                    ComplianceDefenderConnectionEnrollmentException>(
                    () =>
                        scenario.Service
                            .CompleteAsync(
                                scenario.TenantDb,
                                scenario.Completion(
                                    issue)
                                with
                                {
                                    DirectoryTenantId =
                                        Guid.NewGuid()
                                }));

            Assert.Equal(
                "compliance.defender.enrollment.microsoft_identity_mismatch",
                exception.Code);
        }

        scenario.TenantDb.ChangeTracker.Clear();

        var persisted =
            await scenario.TenantDb
                .Set<
                    ComplianceDefenderConnectionEnrollment>()
                .SingleAsync();

        Assert.Equal(
            ComplianceDefenderConnectionEnrollmentRules
                .MaximumValidatedCompletionFailures,
            persisted.FailedCompletionAttempts);

        Assert.Equal(
            ComplianceDefenderConnectionEnrollmentStatuses
                .Revoked,
            persisted.Status);

        Assert.False(
            persisted.IsCurrent);

        Assert.NotNull(
            persisted.RevokedAtUtc);
    }

    [Fact]
    public async Task
        Successful_completion_consumes_token_and_replay_is_rejected()
    {
        await using var scenario =
            await Scenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        var completed =
            await scenario.Service
                .CompleteAsync(
                    scenario.TenantDb,
                    scenario.Completion(
                        issue));

        Assert.Equal(
            ComplianceDefenderConnectionEnrollmentStatuses
                .Submitted,
            completed.Status);

        Assert.NotNull(
            completed.ConsumedAtUtc);

        var replay =
            await Assert.ThrowsAsync<
                ComplianceDefenderConnectionEnrollmentException>(
                () =>
                    scenario.Service
                        .CompleteAsync(
                            scenario.TenantDb,
                            scenario.Completion(
                                issue)));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            replay.StatusCode);

        Assert.Equal(
            "compliance.defender.enrollment.already_consumed",
            replay.Code);
    }

    [Fact]
    public async Task
        Completion_accepts_sub_microsecond_persistence_round_trip()
    {
        await using var scenario =
            await Scenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        Assert.Equal(
            0,
            issue.Enrollment
                .ExpiresAtUtc
                .Ticks % 10);

        var persisted =
            await scenario.TenantDb
                .Set<
                    ComplianceDefenderConnectionEnrollment>()
                .SingleAsync();

        persisted.ExpiresAtUtc =
            persisted.ExpiresAtUtc
                .AddTicks(
                    -9);

        await scenario.TenantDb
            .SaveChangesAsync();

        scenario.TenantDb
            .ChangeTracker
            .Clear();

        var completed =
            await scenario.Service
                .CompleteAsync(
                    scenario.TenantDb,
                    scenario.Completion(
                        issue));

        Assert.Equal(
            ComplianceDefenderConnectionEnrollmentStatuses
                .Submitted,
            completed.Status);
    }

    [Fact]
    public async Task
        Completion_rejects_timestamp_drift_at_or_above_one_microsecond()
    {
        await using var scenario =
            await Scenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        var persisted =
            await scenario.TenantDb
                .Set<
                    ComplianceDefenderConnectionEnrollment>()
                .SingleAsync();

        persisted.ExpiresAtUtc =
            persisted.ExpiresAtUtc
                .AddTicks(
                    -10);

        await scenario.TenantDb
            .SaveChangesAsync();

        scenario.TenantDb
            .ChangeTracker
            .Clear();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceDefenderConnectionEnrollmentException>(
                () =>
                    scenario.Service
                        .CompleteAsync(
                            scenario.TenantDb,
                            scenario.Completion(
                                issue)));

        Assert.Equal(
            "compliance.defender.enrollment.package_mismatch",
            exception.Code);
    }

    [Fact]
    public async Task
        Expired_enrollment_is_terminal_and_cannot_complete()
    {
        await using var scenario =
            await Scenario.CreateAsync();

        var issue =
            await scenario.IssueAsync();

        var persisted =
            await scenario.TenantDb
                .Set<
                    ComplianceDefenderConnectionEnrollment>()
                .SingleAsync();

        persisted.ExpiresAtUtc =
            DateTime.UtcNow.AddMinutes(
                -1);

        await scenario.TenantDb
            .SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceDefenderConnectionEnrollmentException>(
                () =>
                    scenario.Service
                        .CompleteAsync(
                            scenario.TenantDb,
                            scenario.Completion(
                                issue)));

        Assert.Equal(
            StatusCodes.Status410Gone,
            exception.StatusCode);

        Assert.Equal(
            "compliance.defender.enrollment.expired",
            exception.Code);

        scenario.TenantDb.ChangeTracker.Clear();

        persisted =
            await scenario.TenantDb
                .Set<
                    ComplianceDefenderConnectionEnrollment>()
                .SingleAsync();

        Assert.Equal(
            ComplianceDefenderConnectionEnrollmentStatuses
                .Expired,
            persisted.Status);

        Assert.False(
            persisted.IsCurrent);
    }

    [Fact]
    public void
        Endpoint_contract_uses_configure_authority_not_sync_authority()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceDefenderConnectionEnrollmentEndpoints.cs");

        Assert.True(
            Regex.IsMatch(
                source,
                @"ArtyPermissions\s*\.\s*ComplianceOperations\s*\.\s*Sources\s*\.\s*Configure"));

        Assert.False(
            Regex.IsMatch(
                source,
                @"ArtyPermissions\s*\.\s*ComplianceOperations\s*\.\s*Sources\s*\.\s*Sync"));

        Assert.Contains(
            "AccessPath.ExternalGrant",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "!current.ActorOrganizationId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Equal(
            1,
            Regex.Matches(
                source,
                @"\.AllowAnonymous\(\)")
                .Count);

        Assert.Contains(
            "ValidatePackageSignatureAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            source,
            StringComparison.Ordinal);

        var packageValidation =
            source.IndexOf(
                "ValidatePackageSignatureAsync",
                StringComparison.Ordinal);

        var trustedTenantResolution =
            source.IndexOf(
                "CreateForTrustedMaintenanceAsync",
                StringComparison.Ordinal);

        Assert.True(
            packageValidation >=
                0);

        Assert.True(
            trustedTenantResolution >
                packageValidation);

        Assert.DoesNotContain(
            "await resolver.CreateAsync(",
            source[
                source.IndexOf(
                    "private static async Task<IResult> CompleteAsync",
                    StringComparison.Ordinal)..],
            StringComparison.Ordinal);

        Assert.Contains(
            "CompleteAsync",
            source,
            StringComparison.Ordinal);
    }

    private static TenantDbContext
        CreateTenantDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240p-defender-tenant-" +
                    Guid.NewGuid().ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static ArtyDbContext
        CreateControlDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    ArtyDbContext>()
                .UseInMemoryDatabase(
                    "step240p-defender-control-" +
                    Guid.NewGuid().ToString("N"))
                .Options;

        return new ArtyDbContext(
            options);
    }

    private static IConfiguration Configuration(
        string instanceId,
        string publicBaseUrl)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    [
                        "Arty:ConnectionBootstrap:InstanceId"
                    ] =
                        instanceId,

                    [
                        "Arty:ConnectionBootstrap:PublicBaseUrl"
                    ] =
                        publicBaseUrl
                })
            .Build();
    }

    private static string Sha256(
        string value)
    {
        return Convert
            .ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        value)))
            .ToLowerInvariant();
    }

    private static string ReadRepositoryFile(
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

    private sealed class FixedInstanceIdentity
        : IComplianceConnectionBootstrapInstanceIdentity
    {
        private readonly
            ComplianceConnectionBootstrapInstanceDescriptor
            _descriptor;

        public FixedInstanceIdentity(
            Guid instanceId)
        {
            _descriptor =
                new(
                    instanceId,
                    new Uri(
                        "https://arty-instance.example.test"));
        }

        public
            ComplianceConnectionBootstrapInstanceDescriptor
            Get() =>
                _descriptor;
    }

    private sealed class FixedEnrollmentSecurity
        : IComplianceDefenderConnectionEnrollmentSecurity
    {
        public Task<string> CreatePackageSignatureAsync(
            Guid artyInstanceId,
            Guid targetOrganizationId,
            Guid enrollmentId,
            string packageFingerprint,
            DateTime expiresAtUtc,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(
                new string(
                    'c',
                    64));
        }

        public Task<bool> ValidatePackageSignatureAsync(
            Guid artyInstanceId,
            Guid targetOrganizationId,
            Guid enrollmentId,
            string packageFingerprint,
            DateTime expiresAtUtc,
            string? suppliedSignature,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(
                string.Equals(
                    suppliedSignature,
                    new string(
                        'c',
                        64),
                    StringComparison.Ordinal));
        }
    }

    private sealed class Scenario
        : IAsyncDisposable
    {
        private Scenario(
            ArtyDbContext controlDb,
            TenantDbContext tenantDb,
            Guid targetOrganizationId,
            Guid instanceId,
            Guid identityProviderId,
            Guid enterpriseApplicationId,
            Guid directoryTenantId,
            Guid clientId,
            Guid servicePrincipalId,
            Guid sourceId,
            Guid sourceConnectionId,
            Guid sourceConnectionVersionId)
        {
            ControlDb =
                controlDb;

            TenantDb =
                tenantDb;

            TargetOrganizationId =
                targetOrganizationId;

            InstanceId =
                instanceId;

            IdentityProviderId =
                identityProviderId;

            EnterpriseApplicationId =
                enterpriseApplicationId;

            DirectoryTenantId =
                directoryTenantId;

            ClientId =
                clientId;

            ServicePrincipalId =
                servicePrincipalId;

            SourceId =
                sourceId;

            SourceConnectionId =
                sourceConnectionId;

            SourceConnectionVersionId =
                sourceConnectionVersionId;

            EnrollmentSecurity =
                new FixedEnrollmentSecurity();

            Service =
                new(
                    controlDb,
                    new FixedInstanceIdentity(
                        instanceId),
                    EnrollmentSecurity);
        }

        public ArtyDbContext ControlDb { get; }

        public TenantDbContext TenantDb { get; }

        public Guid TargetOrganizationId { get; }

        public Guid InstanceId { get; }

        public Guid IdentityProviderId { get; }

        public Guid EnterpriseApplicationId { get; }

        public Guid DirectoryTenantId { get; }

        public Guid ClientId { get; }

        public Guid ServicePrincipalId { get; }

        public Guid SourceId { get; }

        public Guid SourceConnectionId { get; }

        public Guid SourceConnectionVersionId { get; }

        public FixedEnrollmentSecurity
            EnrollmentSecurity { get; }

        public
            ComplianceDefenderConnectionEnrollmentTenantService
            Service { get; }

        public static async Task<Scenario>
            CreateAsync()
        {
            var controlDb =
                CreateControlDb();

            var tenantDb =
                CreateTenantDb();

            var target =
                Guid.NewGuid();

            var instanceId =
                Guid.NewGuid();

            var identityProviderId =
                Guid.NewGuid();

            var enterpriseApplicationId =
                Guid.NewGuid();

            var directoryTenantId =
                Guid.NewGuid();

            var clientId =
                Guid.NewGuid();

            var servicePrincipalId =
                Guid.NewGuid();

            var sourceId =
                Guid.NewGuid();

            var connection =
                new ArtimationConnection
                {
                    Id =
                        Guid.NewGuid(),

                    TargetOrganizationId =
                        target,

                    Key =
                        "step240p.graph",

                    ServiceType =
                        "microsoft.graph",

                    Status =
                        "Active",

                    CurrentPublishedVersionNumber =
                        1,

                    ConcurrencyToken =
                        Guid.NewGuid(),

                    CreatedAtUtc =
                        DateTime.UtcNow
                };

            var connectionVersion =
                new ArtimationConnectionVersion
                {
                    Id =
                        Guid.NewGuid(),

                    ArtimationConnectionId =
                        connection.Id,

                    VersionNumber =
                        1,

                    CloudEnvironment =
                        "Commercial",

                    AuthenticationMode =
                        "ApplicationOAuth",

                    CredentialReference =
                        "secretref:env:ARTY_STEP240P_TEST_SECRET",

                    ApprovedHostsJson =
                        "[]",

                    ApprovedScopesJson =
                        "[]",

                    ApprovedFileRootsJson =
                        "[]",

                    ApprovedRegistryRootsJson =
                        "[]",

                    MetadataJson =
                        $$"""
                        {
                          "directoryTenantId": "{{directoryTenantId:D}}",
                          "clientId": "{{clientId:D}}"
                        }
                        """,

                    Fingerprint =
                        new string(
                            'd',
                            64),

                    PublishedAtUtc =
                        DateTime.UtcNow,

                    Connection =
                        connection
                };

            connection.Versions.Add(
                connectionVersion);

            tenantDb.AddRange(
                connection,
                connectionVersion);

            await tenantDb.SaveChangesAsync();

            var source =
                new ApplicationUserSyncSource
                {
                    Id =
                        sourceId,

                    TargetOrganizationId =
                        target,

                    IdentityProviderId =
                        identityProviderId,

                    EnterpriseApplicationId =
                        enterpriseApplicationId,

                    CurrentVersionNumber =
                        1,

                    ConcurrencyToken =
                        Guid.NewGuid(),

                    CreatedAtUtc =
                        DateTime.UtcNow,

                    UpdatedAtUtc =
                        DateTime.UtcNow
                };

            var sourceVersion =
                new ApplicationUserSyncSourceVersion
                {
                    Id =
                        Guid.NewGuid(),

                    SourceId =
                        source.Id,

                    TargetOrganizationId =
                        target,

                    VersionNumber =
                        1,

                    IdempotencyKey =
                        Guid.NewGuid(),

                    RequestFingerprint =
                        new string(
                            'a',
                            64),

                    IsEnabled =
                        true,

                    ConnectionId =
                        connection.Id,

                    ConnectionVersionId =
                        connectionVersion.Id,

                    ConnectionFingerprint =
                        connectionVersion.Fingerprint,

                    DirectoryTenantId =
                        directoryTenantId,

                    AuthorityIssuer =
                        $"https://login.microsoftonline.com/{directoryTenantId:D}/v2.0",

                    ServicePrincipalId =
                        servicePrincipalId,

                    ApplicationName =
                        "Arty Compliance",

                    AssignmentRequired =
                        false,

                    InitialRoleId =
                        Guid.NewGuid(),

                    InitialRoleName =
                        "Administrator",

                    RolePermissionsFingerprint =
                        new string(
                            'b',
                            64),

                    AssignmentPreviewCompletedAtUtc =
                        DateTime.UtcNow,

                    ApprovedByUserId =
                        Guid.NewGuid(),

                    ActorOrganizationId =
                        target,

                    AccessPath =
                        "DirectMember",

                    Reason =
                        "Step 240P test source.",

                    CreatedAtUtc =
                        DateTime.UtcNow
                };

            controlDb.Set<
                    ApplicationUserSyncSource>()
                .Add(
                    source);

            controlDb.Set<
                    ApplicationUserSyncSourceVersion>()
                .Add(
                    sourceVersion);

            await controlDb.SaveChangesAsync();

            return new Scenario(
                controlDb,
                tenantDb,
                target,
                instanceId,
                identityProviderId,
                enterpriseApplicationId,
                directoryTenantId,
                clientId,
                servicePrincipalId,
                sourceId,
                connection.Id,
                connectionVersion.Id);
        }

        public Task<
            ComplianceDefenderConnectionEnrollmentIssue>
            IssueAsync()
        {
            return Service.IssueAsync(
                TenantDb,
                new
                    IssueComplianceDefenderConnectionEnrollmentCommand(
                        TargetOrganizationId,
                        SourceId,
                        Guid.NewGuid(),
                        TargetOrganizationId,
                        "DirectMember",
                        null,
                        null));
        }

        public
            CompleteComplianceDefenderConnectionEnrollmentCommand
            Completion(
                ComplianceDefenderConnectionEnrollmentIssue
                    issue)
        {
            return new(
                TargetOrganizationId,
                issue.Enrollment.EnrollmentId,
                issue.EnrollmentToken,
                InstanceId,
                DirectoryTenantId,
                ClientId,
                EnterpriseApplicationId,
                ServicePrincipalId,
                issue.Enrollment.CloudEnvironment,
                issue.Enrollment.PackageFingerprint,
                issue.Enrollment.ExpiresAtUtc,
                new[]
                {
                    ComplianceDefenderConnectionEnrollmentRules
                        .RequiredMachinePermission
                });
        }

        public async ValueTask DisposeAsync()
        {
            await TenantDb.DisposeAsync();

            await ControlDb.DisposeAsync();
        }
    }
}