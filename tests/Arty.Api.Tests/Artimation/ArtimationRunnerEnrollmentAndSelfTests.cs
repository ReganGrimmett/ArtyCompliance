using System.Security.Claims;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;
using Arty.Application.Technologies;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunnerEnrollmentAndSelfTests
{
    [Theory]
    [InlineData(ArtimationRunnerScopes.Organization)]
    [InlineData(ArtimationRunnerScopes.Provider)]
    public async Task Scoped_enrollment_persists_registration_public_principal_and_exact_actor_audit(string scope)
    {
        await using var fixture = await Fixture.CreateAsync();
        var command = fixture.Command with { Registration = fixture.Command.Registration with { ScopeType = scope } };
        var result = await fixture.Enrollment.EnrollAsync(fixture.Target, command, fixture.Current);
        Assert.Equal(fixture.Target, result.Registration.ScopeOrganizationId);
        Assert.Equal(scope, result.Registration.ScopeType);
        Assert.True(result.WorkloadEnabled);
        Assert.NotEqual(Guid.Empty, result.WorkloadConcurrencyToken);
        fixture.Db.ChangeTracker.Clear();
        var binding = Assert.Single(await fixture.Db.ArtimationRunnerWorkloadBindings.AsNoTracking().ToArrayAsync());
        Assert.Equal(result.WorkloadBindingId, binding.Id);
        Assert.Equal(result.Registration.Id, binding.RunnerRegistrationId);
        Assert.Equal(fixture.Provider.Id, binding.OrganizationIdentityProviderId);
        Assert.Equal(fixture.Principal.ServicePrincipalObjectId, binding.ServicePrincipalObjectId);
        Assert.Equal(fixture.Principal.ApplicationId, binding.ApplicationId);
        var audit = Assert.Single(await fixture.Db.SecurityAuditEvents.AsNoTracking().ToArrayAsync());
        Assert.Equal("artimation.runner.workload_enrolled", audit.EventType);
        Assert.Equal(fixture.Current.UserId.ToString(), audit.UserId);
        Assert.Equal(fixture.Target, audit.TargetOrganizationId);
        Assert.Equal(fixture.Target, audit.ActorOrganizationId);
        Assert.Equal(ArtyPermissions.Artimation.Runner.Admin, audit.Permission);
        Assert.Empty(await fixture.Db.RolePermissions.ToArrayAsync());
        Assert.Empty(await fixture.Db.Permissions.ToArrayAsync());
        var identity = await fixture.Identity.RequireAsync(fixture.Principal);
        Assert.Equal(result.Registration.RunnerInstanceId, identity.Registration.RunnerInstanceId);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("permission")]
    [InlineData("wildcard")]
    [InlineData("case")]
    [InlineData("case_insensitive_set")]
    [InlineData("target")]
    [InlineData("actor")]
    [InlineData("assessment")]
    [InlineData("grant")]
    [InlineData("provider_delegated")]
    [InlineData("external")]
    [InlineData("empty_user")]
    public async Task Enrollment_denies_authority_without_creating_rows(string change)
    {
        await using var fixture = await Fixture.CreateAsync();
        ActiveSecurityContext? current = change switch
        {
            "missing" => null,
            "permission" => fixture.Current with { Permissions = new HashSet<string>() },
            "wildcard" => fixture.Current with { Permissions = new HashSet<string> { "artimation.*" } },
            "case" => fixture.Current with { Permissions = new HashSet<string> { ArtyPermissions.Artimation.Runner.Admin.ToUpperInvariant() } },
            "case_insensitive_set" => fixture.Current with { Permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ArtyPermissions.Artimation.Runner.Admin.ToUpperInvariant() } },
            "target" => fixture.Current with { TargetOrganizationId = Guid.NewGuid() },
            "actor" => fixture.Current with { ActorOrganizationId = Guid.NewGuid() },
            "assessment" => fixture.Current with { AssessmentId = Guid.NewGuid() },
            "grant" => fixture.Current with { AccessGrantId = Guid.NewGuid() },
            "provider_delegated" => fixture.Current with { AccessPath = AccessPath.ProviderDelegated, AccessGrantId = Guid.NewGuid() },
            "external" => fixture.Current with { AccessPath = AccessPath.ExternalGrant },
            _ => fixture.Current with { UserId = Guid.Empty }
        };
        var exception = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() =>
            fixture.Enrollment.EnrollAsync(fixture.Target, fixture.Command, current));
        Assert.Equal(403, exception.StatusCode);
        await fixture.AssertEmptyAsync();
    }

    [Theory]
    [InlineData("hosted")]
    [InlineData("foreign_scope")]
    [InlineData("protocol")]
    [InlineData("profile")]
    [InlineData("issuer")]
    [InlineData("tenant")]
    [InlineData("subject")]
    [InlineData("application")]
    public async Task Enrollment_rejects_unapproved_scope_or_principal_policy(string change)
    {
        await using var fixture = await Fixture.CreateAsync();
        var command = change switch
        {
            "hosted" => fixture.Command with { Registration = fixture.Command.Registration with { ScopeType = ArtimationRunnerScopes.Hosted, ScopeOrganizationId = null } },
            "foreign_scope" => fixture.Command with { Registration = fixture.Command.Registration with { ScopeOrganizationId = Guid.NewGuid() } },
            "protocol" => fixture.Command with { Registration = fixture.Command.Registration with { ProtocolVersion = 2 } },
            "profile" => fixture.Command with { AuthorityProfileKey = "other-profile" },
            "issuer" => fixture.Command with { Issuer = "https://untrusted.example.test/issuer/v2.0" },
            "tenant" => fixture.Command with { TenantId = Guid.NewGuid() },
            "subject" => fixture.Command with { ServicePrincipalObjectId = Guid.Empty },
            _ => fixture.Command with { ApplicationId = Guid.Empty }
        };
        var exception = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() =>
            fixture.Enrollment.EnrollAsync(fixture.Target, command, fixture.Current));
        Assert.Contains(exception.StatusCode, new[] { 400, 403 });
        await fixture.AssertEmptyAsync();
    }

    [Theory]
    [InlineData("organization")]
    [InlineData("provider")]
    [InlineData("unconfigured")]
    public async Task Enrollment_requires_enabled_exact_organization_identity_authority(string change)
    {
        await using var fixture = await Fixture.CreateAsync();
        if (change == "organization") fixture.Organization.IsActive = false;
        if (change == "provider") fixture.Provider.IsEnabled = false;
        if (change == "unconfigured") fixture.Authentication.Enabled = false;
        await fixture.Db.SaveChangesAsync();
        var exception = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() =>
            fixture.Enrollment.EnrollAsync(fixture.Target, fixture.Command, fixture.Current));
        Assert.Equal(change == "unconfigured" ? 503 : 403, exception.StatusCode);
        await fixture.AssertEmptyAsync();
    }

    [Fact]
    public async Task Dirty_unit_of_work_is_rejected_without_losing_caller_changes()
    {
        await using var fixture = await Fixture.CreateAsync();
        fixture.Organization.Name = "Caller pending change";
        var exception = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() =>
            fixture.Enrollment.EnrollAsync(fixture.Target, fixture.Command, fixture.Current));
        Assert.Equal("artimation.runner.unit_of_work_dirty", exception.Code);
        Assert.Equal("Caller pending change", fixture.Organization.Name);
        Assert.True(fixture.Db.ChangeTracker.HasChanges());
        Assert.Empty(await fixture.Db.ArtimationRunnerRegistrations.AsNoTracking().ToArrayAsync());
    }

    [Fact]
    public async Task Updating_approved_runner_policy_keeps_exact_workload_identity_and_requires_registry_token()
    {
        await using var fixture = await Fixture.CreateAsync();
        var first = await fixture.Enrollment.EnrollAsync(fixture.Target, fixture.Command, fixture.Current);
        var changed = fixture.Command with
        {
            Registration = fixture.Command.Registration with { ApplicationVersion = "1.0.1", BuildSha256 = new string('b', 64), MaxConcurrentJobs = 2 },
            ExpectedRegistrationToken = first.Registration.ConcurrencyToken
        };
        var result = await fixture.Enrollment.EnrollAsync(fixture.Target, changed, fixture.Current);
        Assert.Equal(first.WorkloadBindingId, result.WorkloadBindingId);
        Assert.Equal(first.WorkloadConcurrencyToken, result.WorkloadConcurrencyToken);
        Assert.Equal("1.0.1", result.Registration.ApplicationVersion);
        Assert.Equal(2, result.Registration.MaxConcurrentJobs);
        Assert.NotEqual(first.Registration.ConcurrencyToken, result.Registration.ConcurrencyToken);
        await Assert.ThrowsAsync<Arty.Api.Data.Tenant.Artimation.ArtimationRunnerRegistryException>(() =>
            fixture.Enrollment.EnrollAsync(fixture.Target, changed, fixture.Current));
        Assert.Single(await fixture.Db.ArtimationRunnerWorkloadBindings.AsNoTracking().ToArrayAsync());
        Assert.Equal(2, await fixture.Db.SecurityAuditEvents.CountAsync());
    }

    [Fact]
    public async Task A_principal_cannot_enroll_a_second_runner_or_replace_an_active_principal()
    {
        await using var fixture = await Fixture.CreateAsync();
        var first = await fixture.Enrollment.EnrollAsync(fixture.Target, fixture.Command, fixture.Current);
        var duplicate = fixture.Command with { Registration = fixture.Command.Registration with { RunnerInstanceId = Guid.NewGuid() } };
        var duplicateError = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() =>
            fixture.Enrollment.EnrollAsync(fixture.Target, duplicate, fixture.Current));
        Assert.Equal("artimation.runner.workload.identity_conflict", duplicateError.Code);
        var replacement = fixture.Command with { ServicePrincipalObjectId = Guid.NewGuid(), ExpectedRegistrationToken = first.Registration.ConcurrencyToken };
        var replacementError = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() =>
            fixture.Enrollment.EnrollAsync(fixture.Target, replacement, fixture.Current));
        Assert.Equal("artimation.runner.workload.identity_conflict", replacementError.Code);
        Assert.Single(await fixture.Db.ArtimationRunnerRegistrations.AsNoTracking().ToArrayAsync());
        Assert.Single(await fixture.Db.ArtimationRunnerWorkloadBindings.AsNoTracking().ToArrayAsync());
        Assert.Single(await fixture.Db.SecurityAuditEvents.AsNoTracking().ToArrayAsync());
    }

    [Fact]
    public async Task Disable_retains_history_and_reenrollment_creates_a_fresh_identity_without_rewriting_old_row()
    {
        await using var fixture = await Fixture.CreateAsync();
        var first = await fixture.Enrollment.EnrollAsync(fixture.Target, fixture.Command, fixture.Current);
        var disabled = await fixture.Enrollment.DisableAsync(fixture.Target, first.Registration.RunnerInstanceId,
            first.WorkloadConcurrencyToken, fixture.Current);
        Assert.False(disabled.WorkloadEnabled);
        fixture.Db.ChangeTracker.Clear();
        var historical = await fixture.Db.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync();
        var snapshot = JsonSerializer.Serialize(historical);
        var denied = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => fixture.Identity.RequireAsync(fixture.Principal));
        Assert.Equal(403, denied.StatusCode);
        var freshPrincipal = Guid.NewGuid();
        var next = await fixture.Enrollment.EnrollAsync(fixture.Target, fixture.Command with
        {
            ServicePrincipalObjectId = freshPrincipal, ExpectedRegistrationToken = first.Registration.ConcurrencyToken
        }, fixture.Current);
        Assert.NotEqual(first.WorkloadBindingId, next.WorkloadBindingId);
        Assert.Equal(first.Registration.Id, next.Registration.Id);
        fixture.Db.ChangeTracker.Clear();
        Assert.Equal(snapshot, JsonSerializer.Serialize(await fixture.Db.ArtimationRunnerWorkloadBindings.AsNoTracking()
            .SingleAsync(value => value.Id == first.WorkloadBindingId)));
        var newIdentity = await fixture.Identity.RequireAsync(fixture.Principal with { ServicePrincipalObjectId = freshPrincipal });
        Assert.Equal(next.WorkloadBindingId, newIdentity.WorkloadBindingId);
        Assert.Equal(2, await fixture.Db.ArtimationRunnerWorkloadBindings.CountAsync());
        Assert.Equal(3, await fixture.Db.SecurityAuditEvents.CountAsync());
    }

    [Theory]
    [InlineData("foreign_target")]
    [InlineData("token")]
    public async Task Disable_denies_wrong_scope_or_stale_token_without_changing_workload(string change)
    {
        await using var fixture = await Fixture.CreateAsync();
        var enrolled = await fixture.Enrollment.EnrollAsync(fixture.Target, fixture.Command, fixture.Current);
        var error = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => fixture.Enrollment.DisableAsync(
            change == "foreign_target" ? Guid.NewGuid() : fixture.Target, enrolled.Registration.RunnerInstanceId,
            change == "token" ? Guid.NewGuid() : enrolled.WorkloadConcurrencyToken, fixture.Current));
        Assert.Equal(change == "token" ? 409 : 403, error.StatusCode);
        var row = await fixture.Db.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync();
        Assert.True(row.IsEnabled);
        Assert.Null(row.DisabledAtUtc);
        Assert.Equal(enrolled.WorkloadConcurrencyToken, row.ConcurrencyToken);
        Assert.Single(await fixture.Db.SecurityAuditEvents.AsNoTracking().ToArrayAsync());
    }

    [Theory]
    [InlineData("issuer")]
    [InlineData("tenant")]
    [InlineData("subject")]
    [InlineData("application")]
    [InlineData("profile")]
    public async Task Public_principal_tuple_mismatch_cannot_select_another_registration(string change)
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.Enrollment.EnrollAsync(fixture.Target, fixture.Command, fixture.Current);
        var changed = change switch
        {
            "issuer" => fixture.Principal with { Issuer = fixture.Principal.Issuer + "/" },
            "tenant" => fixture.Principal with { TenantId = Guid.NewGuid() },
            "subject" => fixture.Principal with { ServicePrincipalObjectId = Guid.NewGuid() },
            "application" => fixture.Principal with { ApplicationId = Guid.NewGuid() },
            _ => fixture.Principal with { AuthorityProfileKey = "other" }
        };
        var exception = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => fixture.Identity.RequireAsync(changed));
        Assert.Equal(403, exception.StatusCode);
    }

    [Theory]
    [InlineData("registration")]
    [InlineData("provider")]
    [InlineData("organization")]
    [InlineData("protocol")]
    [InlineData("scope")]
    public async Task Fresh_identity_resolution_denies_revoked_or_invalid_registration_authority(string change)
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.Enrollment.EnrollAsync(fixture.Target, fixture.Command, fixture.Current);
        var registration = await fixture.Db.ArtimationRunnerRegistrations.SingleAsync();
        if (change == "registration") registration.IsEnabled = false;
        if (change == "provider") fixture.Provider.IsEnabled = false;
        if (change == "organization") fixture.Organization.IsActive = false;
        if (change == "protocol") registration.ProtocolVersion = 2;
        if (change == "scope") registration.ScopeType = "unknown";
        await fixture.Db.SaveChangesAsync();
        var exception = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => fixture.Identity.RequireAsync(fixture.Principal));
        Assert.Equal(403, exception.StatusCode);
    }

    [Fact]
    public async Task Heartbeat_uses_request_bound_runner_and_does_not_create_human_or_tenant_authority()
    {
        await using var fixture = await Fixture.CreateAsync();
        var enrolled = await fixture.Enrollment.EnrollAsync(fixture.Target, fixture.Command, fixture.Current);
        var context = new DefaultHttpContext();
        ArtimationRunnerPrincipalValidator.BindRequest(context, fixture.Principal);
        var before = await fixture.Self.GetAsync(context);
        var after = await fixture.Self.HeartbeatAsync(context, new(before.ConcurrencyToken, before.ProtocolVersion,
            before.ApplicationVersion, before.BuildSha256));
        Assert.Equal(enrolled.Registration.RunnerInstanceId, after.RunnerInstanceId);
        Assert.NotEqual(before.ConcurrencyToken, after.ConcurrencyToken);
        var heartbeatAudit=Assert.Single(await fixture.Db.SecurityAuditEvents.AsNoTracking().Where(value=>value.EventType=="artimation.runner.authenticated_heartbeat").ToArrayAsync());
        Assert.Equal(fixture.Target,heartbeatAudit.TargetOrganizationId);Assert.Null(heartbeatAudit.UserId);
        Assert.Equal($"RunnerInstanceId={after.RunnerInstanceId:D};WorkloadAuthenticated=True",heartbeatAudit.Reason);
        Assert.Equal(before.ScopeOrganizationId, after.ScopeOrganizationId);
        Assert.Equal(before.ScopeType, after.ScopeType);
        Assert.Equal(before.AllowedCloudEnvironments, after.AllowedCloudEnvironments);
        Assert.Equal(before.MaxConcurrentJobs, after.MaxConcurrentJobs);
        Assert.Equal(before.ApplicationVersion, after.ApplicationVersion);
        Assert.Equal(before.BuildSha256, after.BuildSha256);
        Assert.Single(await fixture.Db.ArtimationRunnerWorkloadBindings.AsNoTracking().ToArrayAsync());
        Assert.Empty(await fixture.Db.Users.ToArrayAsync());
        Assert.Empty(await fixture.Db.OrganizationMemberships.ToArrayAsync());
        await Assert.ThrowsAsync<Arty.Api.Data.Tenant.Artimation.ArtimationRunnerRegistryException>(() =>
            fixture.Self.HeartbeatAsync(context, new(before.ConcurrencyToken, before.ProtocolVersion, before.ApplicationVersion, before.BuildSha256)));
    }

    [Theory]
    [InlineData("protocol")]
    [InlineData("application")]
    [InlineData("build")]
    [InlineData("empty_token")]
    public async Task Heartbeat_cannot_change_approved_build_or_protocol_or_use_missing_token(string change)
    {
        await using var fixture = await Fixture.CreateAsync();
        var enrolled = await fixture.Enrollment.EnrollAsync(fixture.Target, fixture.Command, fixture.Current);
        var context = new DefaultHttpContext();
        ArtimationRunnerPrincipalValidator.BindRequest(context, fixture.Principal);
        var runner = enrolled.Registration;
        var command = new ArtimationRunnerHeartbeatCommand(change == "empty_token" ? Guid.Empty : runner.ConcurrencyToken,
            change == "protocol" ? 2 : runner.ProtocolVersion, change == "application" ? "unapproved" : runner.ApplicationVersion,
            change == "build" ? new string('b', 64) : runner.BuildSha256);
        var error = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => fixture.Self.HeartbeatAsync(context, command));
        Assert.Equal(409, error.StatusCode);
        Assert.Equal(runner.ConcurrencyToken, (await fixture.Registry.GetAsync(runner.RunnerInstanceId))!.ConcurrencyToken);
    }

    [Fact]
    public async Task Fabricated_user_claims_cannot_replace_the_validated_workload_request_marker()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.Enrollment.EnrollAsync(fixture.Target, fixture.Command, fixture.Current);
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("RunnerInstanceId", fixture.Command.Registration.RunnerInstanceId.ToString()),
                new Claim("artimation_runner_validated", "true"), new Claim("targetOrganizationId", fixture.Target.ToString())
            }, "fabricated"))
        };
        var error = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => fixture.Self.GetAsync(context));
        Assert.Equal(403, error.StatusCode);
    }

    [Theory]
    [InlineData("Issuer")]
    [InlineData("AuthorityProfileKey")]
    [InlineData("TenantId")]
    [InlineData("ServicePrincipalObjectId")]
    [InlineData("ApplicationId")]
    [InlineData("RunnerRegistrationId")]
    [InlineData("OrganizationIdentityProviderId")]
    [InlineData("EnrolledAtUtc")]
    [InlineData("delete")]
    [InlineData("reactivate")]
    public async Task Workload_history_guard_blocks_identity_rewrite_deletion_and_reactivation(string change)
    {
        await using var fixture = await Fixture.CreateAsync();
        var enrolled = await fixture.Enrollment.EnrollAsync(fixture.Target, fixture.Command, fixture.Current);
        if (change == "reactivate")
            await fixture.Enrollment.DisableAsync(fixture.Target, enrolled.Registration.RunnerInstanceId,
                enrolled.WorkloadConcurrencyToken, fixture.Current);
        var binding = await fixture.Db.ArtimationRunnerWorkloadBindings.SingleAsync();
        if (change == "delete") fixture.Db.ArtimationRunnerWorkloadBindings.Remove(binding);
        else if (change == "reactivate") { binding.IsEnabled = true; binding.DisabledAtUtc = null; }
        else if (change == "Issuer") binding.Issuer += "/changed";
        else if (change == "AuthorityProfileKey") binding.AuthorityProfileKey = "other";
        else if (change == "TenantId") binding.TenantId = Guid.NewGuid();
        else if (change == "ServicePrincipalObjectId") binding.ServicePrincipalObjectId = Guid.NewGuid();
        else if (change == "ApplicationId") binding.ApplicationId = Guid.NewGuid();
        else if (change == "RunnerRegistrationId") binding.RunnerRegistrationId = Guid.NewGuid();
        else if (change == "OrganizationIdentityProviderId") binding.OrganizationIdentityProviderId = Guid.NewGuid();
        else binding.EnrolledAtUtc = binding.EnrolledAtUtc.AddSeconds(1);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Db.SaveChangesAsync());
        fixture.Db.ChangeTracker.Clear();
        var persisted = await fixture.Db.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync();
        Assert.Equal(enrolled.WorkloadBindingId, persisted.Id);
        Assert.Equal(fixture.Principal.Issuer, persisted.Issuer);
        Assert.Equal(fixture.Principal.ServicePrincipalObjectId, persisted.ServicePrincipalObjectId);
        Assert.Equal(change != "reactivate", persisted.IsEnabled);
    }

    [Theory]
    [InlineData("RunnerInstanceId")]
    [InlineData("TargetOrganizationId")]
    [InlineData("ActorOrganizationId")]
    [InlineData("ScopeType")]
    [InlineData("ScopeOrganizationId")]
    [InlineData("MaxConcurrentJobs")]
    [InlineData("AllowedCloudEnvironments")]
    [InlineData("LeaseToken")]
    [InlineData("SecretReference")]
    public void Heartbeat_dto_rejects_untrusted_authority_fields(string field)
    {
        var request = new ArtimationRunnerOperationEndpoints.RunnerHeartbeatRequest(Guid.NewGuid(), 1, "1.0.0", new string('a', 64));
        var json = JsonSerializer.Serialize(request);
        json = json[..^1] + ",\"" + field + "\":\"untrusted\"}";
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ArtimationRunnerOperationEndpoints.RunnerHeartbeatRequest>(json));
    }

    [Theory]
    [InlineData("ActorOrganizationId")]
    [InlineData("TargetOrganizationId")]
    [InlineData("ScopeOrganizationId")]
    [InlineData("Credential")]
    [InlineData("Certificate")]
    [InlineData("ClientSecret")]
    public void Enrollment_dto_rejects_caller_actor_scope_and_credential_fields(string field)
    {
        var request = new ArtimationRunnerEnrollmentEndpoints.EnrollRunnerWorkloadRequest(Guid.NewGuid(), "Web", "Organization",
            [TechnologyCloudEnvironments.Commercial], "1.0.0", new string('a', 64), 1, 1,
            "synthetic", "https://login.example.test/tenant/v2.0", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var json = JsonSerializer.Serialize(request);
        json = json[..^1] + ",\"" + field + "\":\"untrusted\"}";
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ArtimationRunnerEnrollmentEndpoints.EnrollRunnerWorkloadRequest>(json));
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public ArtyDbContext Db { get; }
        public Organization Organization { get; } = new() { Name = "Synthetic Runner Organization", Slug = "synthetic-runner" };
        public Guid Target => Organization.Id;
        public Guid Tenant { get; } = Guid.NewGuid();
        public OrganizationIdentityProvider Provider { get; }
        public ArtimationRunnerAuthenticationOptions Authentication { get; }
        public ActiveSecurityContext Current { get; }
        public ArtimationRunnerWorkloadPrincipal Principal { get; }
        public EnrollArtimationRunnerWorkloadCommand Command { get; }
        public ArtimationRunnerRegistryService Registry { get; }
        public ArtimationRunnerEnrollmentService Enrollment { get; }
        public ArtimationRunnerWorkloadIdentityResolver Identity { get; }
        public ArtimationRunnerSelfService Self { get; }

        private Fixture()
        {
            Db = new(new DbContextOptionsBuilder<ArtyDbContext>().UseInMemoryDatabase("runner-enrollment-" + Guid.NewGuid()).Options);
            var issuer = $"https://login.example.test/{Tenant:D}/v2.0";
            Provider = new() { Organization = Organization, OrganizationId = Target,
                ProviderType = IdentityProviderType.MicrosoftEntra, ExternalTenantId = Tenant.ToString("D"), Issuer = issuer };
            Authentication = new() { Enabled = true, AuthorityProfileKey = "synthetic", Authority = "https://login.example.test/organizations/v2.0",
                Audience = "api://arty-synthetic-runner", TrustedIssuers = [issuer] };
            Principal = new(Authentication.AuthorityProfileKey, issuer, Tenant, Guid.NewGuid(), Guid.NewGuid());
            Current = new(Guid.NewGuid(), Target, Target, null, AccessPath.DirectMember, null, null,
                new HashSet<string> { ArtyPermissions.Artimation.Runner.Admin });
            Command = new(new(Guid.NewGuid(), ArtimationRunnerTypes.Web, ArtimationRunnerScopes.Organization, Target,
                [TechnologyCloudEnvironments.Commercial], "1.0.0", new string('a', 64), 1, 1),
                Authentication.AuthorityProfileKey, issuer, Tenant, Principal.ServicePrincipalObjectId, Principal.ApplicationId);
            Registry = new(Db);
            Enrollment = new(Db, Registry, Options.Create(Authentication));
            Identity = new(Db, Registry);
            Self = new(Identity, Registry);
        }

        public static async Task<Fixture> CreateAsync()
        {
            var fixture = new Fixture();
            fixture.Db.AddRange(fixture.Organization, fixture.Provider);
            await fixture.Db.SaveChangesAsync();
            return fixture;
        }

        public async Task AssertEmptyAsync()
        {
            Assert.Empty(await Db.ArtimationRunnerRegistrations.AsNoTracking().ToArrayAsync());
            Assert.Empty(await Db.ArtimationRunnerWorkloadBindings.AsNoTracking().ToArrayAsync());
            Assert.Empty(await Db.SecurityAuditEvents.AsNoTracking().ToArrayAsync());
        }
        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}