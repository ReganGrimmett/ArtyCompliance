using System.Text;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationProviderScriptRuntimeTests
{
    [Theory]
    [InlineData("script-retired")]
    [InlineData("owner-disabled")]
    public async Task Approval_revoked_during_content_unprotect_returns_no_source_or_credential(string revoke)
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync();
        var gate = new ArtimationProviderScriptRuntimeFixture.Gate(); f.Protector.Gate = gate;
        var pending = f.Binder.BindAsync(f.Db, f.Lease, f.Request);
        await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        try { await RevokeAsync(f, revoke); } finally { gate.Release.TrySetResult(true); }
        await DeniedAsync(() => pending);
        Assert.Equal(0, f.SecretResolver.Calls);
        Assert.Equal(1, f.Protector.UnprotectCalls);
        Assert.Equal(ArtimationInvocationStates.Running, (await f.Db.ArtimationActionInvocations.AsNoTracking().SingleAsync()).State);
    }

    [Theory]
    [InlineData("script-retired")]
    [InlineData("owner-disabled")]
    [InlineData("idp-disabled")]
    public async Task Approval_revoked_while_target_secret_is_resolving_cannot_deliver_a_private_envelope(string revoke)
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync();
        var gate = new ArtimationProviderScriptRuntimeFixture.Gate(); f.SecretResolver.Gate = gate;
        var pending = f.Binder.BindAsync(f.Db, f.Lease, f.Request);
        await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        try { await RevokeAsync(f, revoke); } finally { gate.Release.TrySetResult(true); }
        // Connection revocation retains the established Binder error; owner/Script changes use the sanitized source error.
        if (revoke == "idp-disabled")
        {
            var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() => pending);
            Assert.Equal(409, error.StatusCode);
            Assert.DoesNotContain(ArtimationProviderScriptRuntimeFixture.SyntheticSecret, error.Message);
        }
        else await DeniedAsync(() => pending);
        Assert.Equal(1, f.SecretResolver.Calls); Assert.Equal(1, f.Protector.UnprotectCalls);
        Assert.Single(await f.Db.ArtimationActionInvocations.AsNoTracking().ToArrayAsync());
    }

    [Fact]
    public async Task Resolver_rechecks_exact_script_after_the_final_target_connection_guard_await()
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync();
        var gate = new ArtimationProviderScriptRuntimeFixture.Gate();
        f.Authority.Calls = 0; f.Authority.GateOnCall = 2; f.Authority.Gate = gate;
        var pending = f.Resolver.ResolveAsync(f.Db, f.Target, f.Lease, f.Request);
        await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(1, f.Protector.UnprotectCalls);
        try { await f.RetireScriptAsync(); } finally { gate.Release.TrySetResult(true); }
        await DeniedAsync(() => pending);
        Assert.Equal(1, f.Protector.UnprotectCalls); Assert.Equal(0, f.SecretResolver.Calls);
        Assert.Single(await f.Db.ArtimationActionInvocations.AsNoTracking().ToArrayAsync());
    }
    [Fact]
    public async Task Cancellation_during_secret_resolution_never_returns_prepared_private_content()
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync();
        using var cancellation = new CancellationTokenSource();
        var gate = new ArtimationProviderScriptRuntimeFixture.Gate(); f.SecretResolver.Gate = gate;
        var pending = f.Binder.BindAsync(f.Db, f.Lease, f.Request, cancellation.Token);
        await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        Assert.Equal(1, f.SecretResolver.Calls);
        Assert.Equal(ArtimationInvocationStates.Running, (await f.Db.ArtimationActionInvocations.AsNoTracking().SingleAsync()).State);
    }

    [Fact]
    public async Task Final_batch_detects_first_script_retirement_during_the_second_delivery_check_without_reopening_secrets()
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync(parallel: true);
        var first = await f.Binder.BindAsync(f.Db, f.Lease, f.Request);
        var second = await f.Binder.BindAsync(f.Db, f.Lease, await f.StartPendingAsync());
        Assert.NotEqual(first.PowerShell!.ScriptDefinitionId, second.PowerShell!.ScriptDefinitionId);
        var unprotects = f.Protector.UnprotectCalls; var secrets = f.SecretResolver.Calls;
        var gate = new ArtimationProviderScriptRuntimeFixture.Gate();
        f.Authority.Calls = 0; f.Authority.GateOnCall = 4; f.Authority.Gate = gate;
        var pending = f.Resolver.RequireDeliveriesAsync(f.Db, f.Target, f.Lease, new[] { first, second });
        await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        try { await f.RetireScriptAsync(first.PowerShell.ScriptDefinitionId); } finally { gate.Release.TrySetResult(true); }
        await DeniedAsync(() => pending);
        Assert.Equal(unprotects, f.Protector.UnprotectCalls); Assert.Equal(secrets, f.SecretResolver.Calls);
        Assert.Equal(2, await f.Db.ArtimationActionInvocations.CountAsync());
        Assert.All(await f.Db.ArtimationActionInvocations.AsNoTracking().ToListAsync(), value => Assert.Equal(ArtimationInvocationStates.Running, value.State));
    }

    [Fact]
    public async Task Workflow_rechecks_script_after_the_post_binding_plan_await()
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync(pendingRequest: false);
        var gate = new ArtimationProviderScriptRuntimeFixture.Gate();
        var notifier = new DeliveryNotifier(f.Resolver, () =>
        {
            f.Authority.GateOnCall = f.Authority.Calls + 1;
            f.Authority.Gate = gate;
        });
        var binder = new ArtimationPowerShellRuntimeBinder(notifier, f.SecretResolver, f.Authority);
        var workflow = new ArtimationWorkflowExecutionTenantService(f.Journal, f.Clock, null, binder, f.Authority);
        var pending = workflow.AdmitNextAsync(f.Db, f.Target, f.Lease);
        await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        try { await f.RetireScriptAsync(); } finally { gate.Release.TrySetResult(true); }
        await DeniedAsync(() => pending);
        Assert.Equal(1, f.Protector.UnprotectCalls); Assert.Equal(1, f.SecretResolver.Calls);
        Assert.Single(await f.Db.ArtimationActionInvocations.AsNoTracking().ToArrayAsync());
    }

    [Fact]
    public async Task Delivery_denial_does_not_prevent_durable_failed_invocation_cleanup()
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync();
        await f.RetireScriptAsync();
        await DeniedAsync(() => f.Resolver.ResolveAsync(f.Db, f.Target, f.Lease, f.Request));
        var completion = await f.Workflow.CompleteAsync(f.Db, f.Target, f.Lease,
            new(f.Request.InvocationId, f.Request.InvocationConcurrencyToken, false, "{}", "source.revoked", "Governed source unavailable"));
        Assert.Equal(ArtimationScheduleStates.Failed, completion.Decision.State);
        var invocation = await f.Db.ArtimationActionInvocations.AsNoTracking().SingleAsync();
        Assert.Equal(ArtimationInvocationStates.Failed, invocation.State);
        Assert.NotNull(invocation.CompletedAtUtc);
        Assert.Equal(2, await f.Db.ArtimationInvocationEvents.CountAsync());
        Assert.Equal(0, f.SecretResolver.Calls); Assert.Equal(0, f.Protector.UnprotectCalls);
    }

    [Theory]
    [InlineData("stale-publication")]
    [InlineData("missing-validation")]
    [InlineData("missing-test")]
    public async Task A_newly_imported_unapproved_version_cannot_borrow_the_original_successful_publication_seal(string corruption)
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync();
        await using var owner = f.OpenOwner();
        var original = await owner.ArtimationScriptVersions.AsNoTracking().SingleAsync(value => value.Id == f.Script.ScriptVersionId);
        var imported = new ArtimationScriptVersion
        {
            ScriptDefinitionId = original.ScriptDefinitionId, VersionNumber = 2, Name = original.Name, Description = original.Description,
            RuntimeEngine = original.RuntimeEngine, ContentCiphertext = original.ContentCiphertext,
            ContentProtectionKeyId = original.ContentProtectionKeyId, ContentProtectionAlgorithm = original.ContentProtectionAlgorithm,
            ContentSha256 = original.ContentSha256, ParametersJson = original.ParametersJson, OutputsJson = original.OutputsJson,
            RequiredModulesJson = original.RequiredModulesJson, RequiredRunnerCapabilitiesJson = original.RequiredRunnerCapabilitiesJson,
            ContractFingerprint = original.ContractFingerprint, PublicationFingerprint = original.PublicationFingerprint,
            ValidationSnapshotId = corruption == "missing-validation" ? Guid.NewGuid() : original.ValidationSnapshotId,
            TestSnapshotId = corruption == "missing-test" ? Guid.NewGuid() : original.TestSnapshotId,
            PublishedByUserId = original.PublishedByUserId, PublishedAtUtc = original.PublishedAtUtc
        };
        owner.ArtimationScriptVersions.Add(imported);
        (await owner.ArtimationScriptDefinitions.SingleAsync(value => value.Id == f.Script.ScriptDefinitionId)).CurrentPublishedVersionNumber = 2;
        await owner.SaveChangesAsync(); owner.ChangeTracker.Clear();
        var error = await Record.ExceptionAsync(() => new ArtimationScriptTenantService(owner, f.Protector)
            .GetVerifiedPublishedExecutionSourceAsync(f.Owner, f.Script.ScriptDefinitionId, imported.Id));
        Assert.NotNull(error);
        if (corruption == "stale-publication") Assert.IsType<ArtimationPolicyException>(error);
        else Assert.IsType<ArtimationNotFoundException>(error);
        Assert.Equal(0, f.Protector.UnprotectCalls); Assert.Equal(0, f.SecretResolver.Calls);
        var originalSource = await f.Resolver.ResolveAsync(f.Db, f.Target, f.Lease, f.Request);
        Assert.Equal(f.Script.ScriptVersionId, originalSource.Version.ScriptVersionId);
        Assert.Equal(f.Script.PublicationFingerprint, originalSource.Version.PublicationFingerprint);
    }

    [Theory]
    [InlineData("input-hash")]
    [InlineData("different-node")]
    public async Task A_self_consistent_imported_invocation_cannot_bypass_the_selected_node_and_input_seal(string corruption)
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync(parallel: true);
        var original = await f.Db.ArtimationActionInvocations.AsNoTracking().SingleAsync();
        var imported = new ArtimationActionInvocation
        {
            JobId = original.JobId, AttemptId = original.AttemptId, FramePath = "root/imported-node",
            NodeId = corruption == "different-node" ? "second" : original.NodeId,
            ActionType = original.ActionType, ActionVersion = original.ActionVersion, PlanFingerprint = original.PlanFingerprint,
            InputFingerprint = corruption == "input-hash" ? ArtimationProviderScriptRuntimeFixture.Hash("wrong input") : original.InputFingerprint,
            InputsJson = original.InputsJson, State = ArtimationInvocationStates.Running, StartedAtUtc = original.StartedAtUtc
        };
        imported.InvocationKey = ArtimationInvocationRules.InvocationKey(imported.JobId, imported.PlanFingerprint, imported.FramePath);
        f.Db.ArtimationActionInvocations.Add(imported);
        f.Db.ArtimationInvocationEvents.Add(new() { InvocationId = imported.Id, AttemptId = imported.AttemptId,
            SequenceNumber = 1, State = imported.State, OccurredAtUtc = imported.StartedAtUtc });
        await f.Db.SaveChangesAsync(); f.Db.ChangeTracker.Clear();
        var request = f.Request with { InvocationId = imported.Id, InvocationConcurrencyToken = imported.ConcurrencyToken };
        await DeniedAsync(() => f.Resolver.ResolveAsync(f.Db, f.Target, f.Lease, request));
        Assert.Empty(f.Tenants.Opened); Assert.Equal(0, f.Protector.UnprotectCalls); Assert.Equal(0, f.SecretResolver.Calls);
    }

    private sealed class DeliveryNotifier(IArtimationPublishedScriptRuntimeSourceResolver inner, Action bound)
        : IArtimationPublishedScriptRuntimeSourceResolver
    {
        private bool _notified;
        public Task<ArtimationScriptPublishedSourceState> ResolveAsync(TenantDbContext db, Guid target, ArtimationInvocationLease lease,
            ArtimationNativeActionRequest request, CancellationToken cancellationToken = default) => inner.ResolveAsync(db, target, lease, request, cancellationToken);
        public async Task RequireDeliveryAsync(TenantDbContext db, Guid target, ArtimationInvocationLease lease,
            ArtimationNativeActionRequest request, CancellationToken cancellationToken = default)
        {
            await inner.RequireDeliveryAsync(db, target, lease, request, cancellationToken);
            if (!_notified) { _notified = true; bound(); }
        }
        public Task RequireDeliveriesAsync(TenantDbContext db, Guid target, ArtimationInvocationLease lease,
            IReadOnlyList<ArtimationNativeActionRequest> requests, CancellationToken cancellationToken = default) =>
            inner.RequireDeliveriesAsync(db, target, lease, requests, cancellationToken);
    }
}