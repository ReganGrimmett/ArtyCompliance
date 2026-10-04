using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Arty.Api.Tests.Artimation;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Api.Services.Secrets;
using Arty.Application.Artimation;
using Arty.Application.Auditing;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class MsalComplianceMicrosoftExecutionAuthorityTests
{
    [Fact]
    public async Task Cached_token_is_denied_after_source_revocation()
    {
        await using var f = await Fixture.CreateAsync();
        var token = await f.Provider.GetAccessTokenAsync(f.Request());
        Assert.Equal(token, await f.Provider.GetAccessTokenAsync(f.Request()));
        Assert.Equal(1, f.Acquirer.Calls);
        Assert.Equal(1, f.Secret.Calls);
        var reloads = f.Source.Tenants.OpenedTargets.Count;
        await f.Source.RevokeAsync("source-token");
        var denied = await Assert.ThrowsAsync<ComplianceMicrosoftRuntimeException>(() => f.Provider.GetAccessTokenAsync(f.Request()));
        Assert.Equal("compliance.microsoft.connection.not_executable", denied.Code);
        Assert.True(f.Source.Tenants.OpenedTargets.Count > reloads);
        Assert.Equal(1, f.Acquirer.Calls);
        Assert.Equal(1, f.Secret.Calls);
        Assert.Single(f.Audit.Writes, value => value.Outcome == SecurityAuditOutcomes.Succeeded);
        Assert.Single(f.Audit.Writes, value => value.Outcome == SecurityAuditOutcomes.Failed);
        Assert.All(f.Source.Tenants.OpenedTargets, target => Assert.Equal(f.Source.Target, target));
    }

    [Fact]
    public async Task Waiter_rechecks_authority_after_gate_before_using_new_cache()
    {
        await using var f = await Fixture.CreateAsync();
        f.Acquirer.HoldFirst = true;
        var first = f.Provider.GetAccessTokenAsync(f.Request());
        Task<string>? waiter = null;
        try
        {
            await f.Acquirer.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            f.Source.Tenants.NextOpen = Signal();
            waiter = f.Provider.GetAccessTokenAsync(f.Request());
            await f.Source.Tenants.NextOpen.Task.WaitAsync(TimeSpan.FromSeconds(5));
            f.Audit.OnSuccess = () => f.Source.RevokeAsync("source-token");
            f.Acquirer.Release.TrySetResult(true);
            var firstDenied = await Assert.ThrowsAsync<ComplianceMicrosoftRuntimeException>(() => first);
            Assert.Equal(409, firstDenied.StatusCode);
            Assert.Equal("compliance.microsoft.connection.not_executable", firstDenied.Code);
            var denied = await Assert.ThrowsAsync<ComplianceMicrosoftRuntimeException>(() => waiter);
            Assert.Equal("compliance.microsoft.connection.not_executable", denied.Code);
            Assert.Equal(1, f.Acquirer.Calls);
            Assert.Equal(1, f.Secret.Calls);
        }
        finally { f.Acquirer.Release.TrySetResult(true); await ObserveAsync(first); if (waiter is not null) await ObserveAsync(waiter); }
    }

    [Fact]
    public async Task Late_success_after_revocation_is_not_returned_or_cached()
    {
        await using var f = await Fixture.CreateAsync();
        f.Acquirer.HoldFirst = true;
        var operation = f.Provider.GetAccessTokenAsync(f.Request());
        try
        {
            await f.Acquirer.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await f.Source.RevokeAsync("source-token");
            f.Acquirer.Release.TrySetResult(true);
            var denied = await Assert.ThrowsAsync<ComplianceMicrosoftRuntimeException>(() => operation);
            Assert.Equal("compliance.microsoft.connection.not_executable", denied.Code);
            Assert.DoesNotContain(f.Audit.Writes, value => value.Outcome == SecurityAuditOutcomes.Succeeded);
            await f.Source.RevokeAsync("restore-token");
            Assert.False(string.IsNullOrWhiteSpace(await f.Provider.GetAccessTokenAsync(f.Request())));
            Assert.Equal(2, f.Acquirer.Calls);
            Assert.Equal(2, f.Secret.Calls);
        }
        finally { f.Acquirer.Release.TrySetResult(true); await ObserveAsync(operation); }
    }

    [Fact]
    public async Task Revocation_during_secret_resolution_blocks_network_acquisition()
    {
        await using var f = await Fixture.CreateAsync();
        f.Secret.OnResolve = () => f.Source.RevokeAsync("source-token");
        var denied = await Assert.ThrowsAsync<ComplianceMicrosoftRuntimeException>(() => f.Provider.GetAccessTokenAsync(f.Request()));
        Assert.Equal("compliance.microsoft.connection.not_executable", denied.Code);
        Assert.Equal(1, f.Secret.Calls);
        Assert.Equal(0, f.Acquirer.Calls);
        Assert.DoesNotContain(f.Audit.Writes, value => value.Outcome == SecurityAuditOutcomes.Succeeded);
    }

    [Fact]
    public async Task Caller_policy_cannot_select_credential_cloud_client_or_directory()
    {
        await using var f = await Fixture.CreateAsync();
        var canonical = f.Connection;
        var request = f.Request() with { Connection = canonical with
        {
            ClientId = Guid.NewGuid(), DirectoryTenantId = Guid.NewGuid(), CredentialReference = "secretref:env:CALLER_POLICY",
            CloudEnvironment = "GCCHigh", GraphRoot = new Uri("https://graph.microsoft.us"),
            AuthorityRoot = new Uri("https://login.microsoftonline.us"), AuthenticationMode = ArtimationAuthenticationModes.None,
            ApprovedHosts = ["caller-policy.example.test"]
        } };
        Assert.False(string.IsNullOrWhiteSpace(await f.Provider.GetAccessTokenAsync(request)));
        Assert.Equal(JsonSerializer.Serialize(canonical), JsonSerializer.Serialize(f.Acquirer.LastConnection));
        Assert.Equal(canonical.CredentialReference, f.Secret.LastReference);
        var audit = JsonSerializer.Serialize(f.Audit.Writes);
        Assert.DoesNotContain("CALLER_POLICY", audit);
        Assert.DoesNotContain("resolved-private-value", audit);
    }

    [Fact]
    public async Task Unavailable_authority_cannot_resolve_a_caller_descriptor_secret()
    {
        await using var f = await Fixture.CreateAsync();
        var provider = new MsalComplianceMicrosoftAccessTokenProvider(f.Secret, f.Audit, tokenAcquirer: f.Acquirer);
        var denied = await Assert.ThrowsAsync<ComplianceMicrosoftRuntimeException>(() => provider.GetAccessTokenAsync(f.Request()));
        Assert.Equal(503, denied.StatusCode);
        Assert.Equal("compliance.microsoft.connection.authority_unavailable", denied.Code);
        Assert.Equal(0, f.Secret.Calls);
        Assert.Equal(0, f.Acquirer.Calls);
    }

    [Fact]
    public async Task Target_mismatch_is_denied_before_any_authority_or_credential_use()
    {
        await using var f = await Fixture.CreateAsync();
        var request = f.Request() with { Execution = f.Request().Execution with { TargetOrganizationId = Guid.NewGuid() } };
        var denied = await Assert.ThrowsAsync<ComplianceMicrosoftRuntimeException>(() => f.Provider.GetAccessTokenAsync(request));
        Assert.Equal("compliance.microsoft.execution.target_mismatch", denied.Code);
        Assert.Empty(f.Source.Tenants.OpenedTargets);
        Assert.Equal(0, f.Secret.Calls);
        Assert.Equal(0, f.Acquirer.Calls);
    }

    [Fact]
    public async Task Cancelled_acquisition_does_not_seed_a_cache_entry()
    {
        await using var f = await Fixture.CreateAsync();
        f.Acquirer.HoldFirst = true;
        using var cancellation = new CancellationTokenSource();
        var operation = f.Provider.GetAccessTokenAsync(f.Request(), cancellation.Token);
        try
        {
            await f.Acquirer.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => operation);
            Assert.DoesNotContain(f.Audit.Writes, value => value.Outcome == SecurityAuditOutcomes.Succeeded);
            Assert.False(string.IsNullOrWhiteSpace(await f.Provider.GetAccessTokenAsync(f.Request())));
            Assert.Equal(2, f.Acquirer.Calls);
            Assert.Equal(2, f.Secret.Calls);
        }
        finally { f.Acquirer.Release.TrySetResult(true); await ObserveAsync(operation); }
    }

    [Fact]
    public async Task Revocation_while_success_audit_awaits_denies_late_token_and_does_not_seed_cache()
    {
        await using var f = await Fixture.CreateAsync();
        f.Audit.HoldFirstSuccess = true;
        var operation = f.Provider.GetAccessTokenAsync(f.Request());
        try
        {
            await f.Audit.SuccessEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(operation.IsCompleted);
            Assert.Equal(1, f.Acquirer.Calls);
            Assert.Equal(1, f.Secret.Calls);
            await f.Source.RevokeAsync("idp-disabled");
            f.Audit.SuccessRelease.TrySetResult(true);
            var denied = await Assert.ThrowsAsync<ComplianceMicrosoftRuntimeException>(() => operation);
            Assert.Equal(409, denied.StatusCode);
            Assert.Equal("compliance.microsoft.connection.not_executable", denied.Code);
            Assert.Single(f.Audit.Writes, value => value.Outcome == SecurityAuditOutcomes.Failed);
            await using (var control = f.Source.OpenControl())
            {
                var identityProvider = await control.OrganizationIdentityProviders.SingleAsync(value => value.Id == f.Source.IdentityProvider);
                identityProvider.IsEnabled = true;
                await control.SaveChangesAsync();
            }
            // The same immutable Connection/version/fingerprint is eligible again. A cached late token
            // would bypass acquisition here, so two calls prove the revoked first response was discarded.
            var token = await f.Provider.GetAccessTokenAsync(f.Request());
            Assert.False(string.IsNullOrWhiteSpace(token));
            Assert.Equal(2, f.Acquirer.Calls);
            Assert.Equal(2, f.Secret.Calls);
            Assert.Equal(token, await f.Provider.GetAccessTokenAsync(f.Request()));
            Assert.Equal(2, f.Acquirer.Calls);
            Assert.Equal(2, f.Secret.Calls);
            Assert.All(f.Source.Tenants.OpenedTargets, target => Assert.Equal(f.Source.Target, target));
        }
        finally { f.Audit.SuccessRelease.TrySetResult(true); await ObserveAsync(operation); }
    }
    private static TaskCompletionSource<bool> Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static async Task ObserveAsync(Task task) { try { await task; } catch { } }

    private sealed class Fixture : IAsyncDisposable
    {
        public ArtimationApprovedSourceFixture Source { get; }
        public Secret Secret { get; } = new();
        public Audit Audit { get; } = new();
        public Acquirer Acquirer { get; } = new();
        public ComplianceMicrosoftResolvedConnection Connection { get; }
        public MsalComplianceMicrosoftAccessTokenProvider Provider { get; }
        private Fixture(ArtimationApprovedSourceFixture source, ArtimationConnectionRuntimeState state)
        {
            Source = source;
            Connection = ComplianceMicrosoftConnectionTenantService.FromRuntime(state);
            Provider = new(Secret, Audit, source.Authority, Acquirer);
        }
        public static async Task<Fixture> CreateAsync()
        {
            var source = await ArtimationApprovedSourceFixture.CreateAsync();
            try
            {
                var published = await source.PublishAsync();
                var state = await source.Authority.RequireAsync(source.Db, source.Target, source.Destination.Id,
                    published.ConnectionVersionId, published.Fingerprint);
                return new(source, state);
            }
            catch { await source.DisposeAsync(); throw; }
        }
        public ComplianceMicrosoftTokenRequest Request() => new(Connection, ["User.Read.All"],
            new(Connection.TargetOrganizationId, Guid.NewGuid(), Connection.TargetOrganizationId, "DirectMember", null, null));
        public ValueTask DisposeAsync() => Source.DisposeAsync();
    }
    private sealed class Secret : ISecretReferenceResolver
    {
        public int Calls { get; private set; }
        public string? LastReference { get; private set; }
        public Func<Task>? OnResolve { get; set; }
        public async Task<string> ResolveAsync(string secretReference, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Calls++;
            LastReference = secretReference;
            if (OnResolve is not null) await OnResolve();
            return "resolved-private-value";
        }
    }

    private sealed class Audit : ISecurityAuditWriter
    {
        public ConcurrentQueue<SecurityAuditWriteRequest> Writes { get; } = new();
        public Func<Task>? OnSuccess { get; set; }
        private int _successCalls;
        public bool HoldFirstSuccess { get; set; }
        public TaskCompletionSource<bool> SuccessEntered { get; } = Signal();
        public TaskCompletionSource<bool> SuccessRelease { get; } = Signal();
        public async Task WriteAsync(SecurityAuditWriteRequest request, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Writes.Enqueue(request);
            if (request.Outcome == SecurityAuditOutcomes.Succeeded)
            {
                var successCall = Interlocked.Increment(ref _successCalls);
                if (OnSuccess is not null) await OnSuccess();
                if (HoldFirstSuccess && successCall == 1)
                {
                    SuccessEntered.TrySetResult(true);
                    await SuccessRelease.Task.WaitAsync(cancellationToken);
                }
            }

        }
    }

    private sealed class Acquirer : IComplianceMicrosoftTokenAcquirer
    {
        private int _calls;
        public int Calls => _calls;
        public bool HoldFirst { get; set; }
        public TaskCompletionSource<bool> Entered { get; } = Signal();
        public TaskCompletionSource<bool> Release { get; } = Signal();
        public ComplianceMicrosoftResolvedConnection? LastConnection { get; private set; }
        public async Task<ComplianceMicrosoftAcquiredToken> AcquireAsync(ComplianceMicrosoftResolvedConnection connection,
            string clientSecret, CancellationToken cancellationToken = default)
        {
            Assert.Equal("resolved-private-value", clientSecret);
            var call = Interlocked.Increment(ref _calls);
            LastConnection = connection;
            Entered.TrySetResult(true);
            if (HoldFirst && call == 1) await Release.Task.WaitAsync(cancellationToken);
            var header = JsonSerializer.Serialize(new { alg = "none", typ = "JWT" });
            var payload = JsonSerializer.Serialize(new
            {
                tid = connection.DirectoryTenantId.ToString("D"), aud = connection.GraphRoot.AbsoluteUri.TrimEnd('/'),
                exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds(), roles = new[] { "User.Read.All" }
            });
            static string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
                .TrimEnd('=').Replace('+', '-').Replace('/', '_');
            return new($"{Encode(header)}.{Encode(payload)}.", DateTimeOffset.UtcNow.AddHours(1));
        }
    }
}
