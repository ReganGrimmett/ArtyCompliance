using System.Text;
using System.Text.Json;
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
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Genuine_approved_source_delivery_preserves_target_connection_and_exact_actor_provenance(bool provider, bool delegated)
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync(provider, delegated);
        var bound = await f.Binder.BindAsync(f.Db, f.Lease, f.Request);
        var script = Assert.IsType<Arty.Application.Artimation.Windows.WindowsPowerShellExecutionBinding>(bound.PowerShell);
        Assert.Equal(f.Script.ScriptVersionId, script.ScriptVersionId);
        Assert.Equal(f.Script.PublicationFingerprint, script.ScriptPublicationFingerprint);
        Assert.Equal(f.Owner, script.ScriptOwnerOrganizationId);
        Assert.Equal(f.Target, bound.TargetOrganizationId);
        Assert.Equal(delegated ? f.Owner : f.Target, bound.ActorOrganizationId);
        Assert.Equal(f.Connection.ConnectionId, script.ConnectionId);
        Assert.Equal(f.Connection.ConnectionVersionId, script.ConnectionVersionId);
        Assert.Equal(ArtimationProviderScriptRuntimeFixture.SourceText, Encoding.UTF8.GetString(Convert.FromBase64String(script.ScriptContentBase64)));
        Assert.Equal(1, f.SecretResolver.Calls);
        Assert.Equal(1, f.Protector.UnprotectCalls);
        Assert.All(f.Tenants.Opened, value => Assert.Equal(f.Owner, value));
        Assert.NotEmpty(f.Tenants.Opened);
        Assert.Empty(bound.AllowedFileRoots); Assert.Empty(bound.AllowedRegistryRoots);
        await using var target = f.Manual.Source.Open();
        var binding = await target.ArtimationExecutionBindings.AsNoTracking().SingleAsync();
        var job = await target.ArtimationJobs.AsNoTracking().SingleAsync();
        var receipt = await target.ArtimationActionInvocations.AsNoTracking().SingleAsync();
        Assert.Equal(f.Lease.JobId, job.Id); Assert.Equal(f.Request.InvocationId, receipt.Id);
        Assert.Equal(f.Script.ScriptDefinitionId.ToString(), JsonDocument.Parse(receipt.InputsJson!).RootElement.GetProperty("scriptDefinitionId").GetString());
        Assert.Equal(f.Target, binding.TargetOrganizationId);
        Assert.Equal(bound.ActorOrganizationId, binding.ActorOrganizationId);
        Assert.Equal(delegated, binding.AccessGrantId.HasValue);
        Assert.DoesNotContain(ArtimationProviderScriptRuntimeFixture.SourceText, receipt.InputsJson!);
        Assert.DoesNotContain(ArtimationProviderScriptRuntimeFixture.SyntheticSecret, receipt.InputsJson!);
        Assert.DoesNotContain(ArtimationProviderScriptRuntimeFixture.SyntheticSecret, job.ExecutablePlanJson!);
        if (provider) Assert.Empty(await f.OwnerDb.ArtimationJobs.ToArrayAsync());
    }

    [Fact]
    public async Task Workflow_returns_private_script_only_after_real_dispatch_and_durable_execute_receipt()
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync(pendingRequest: false);
        var admitted = await f.Workflow.AdmitNextAsync(f.Db, f.Target, f.Lease);
        var action = Assert.Single(admitted.Actions);
        Assert.Equal(ArtimationInvocationDispositions.Execute, action.Receipt.Disposition);
        Assert.NotNull(action.Request.PowerShell);
        Assert.Equal(f.Lease.RunnerInstanceId, action.Request.RunnerInstanceId);
        Assert.Equal(f.Script.ScriptVersionId, action.Request.PowerShell!.ScriptVersionId);
        Assert.Equal(f.Target, action.Request.TargetOrganizationId);
        Assert.Equal(1, f.Protector.UnprotectCalls);
        Assert.Equal(1, f.SecretResolver.Calls);
        Assert.Single(await f.Db.ArtimationActionInvocations.AsNoTracking().ToArrayAsync());
        var again = await f.Workflow.AdmitNextAsync(f.Db, f.Target, f.Lease);
        Assert.Empty(again.Actions);
    }

    [Theory]
    [InlineData("target")]
    [InlineData("execution")]
    [InlineData("attempt")]
    [InlineData("runner")]
    [InlineData("actor")]
    [InlineData("invocation")]
    [InlineData("invocation-token")]
    [InlineData("recipe-definition")]
    [InlineData("recipe-version")]
    [InlineData("action-version")]
    [InlineData("inputs-script")]
    [InlineData("inputs-owner")]
    [InlineData("timeout")]
    [InlineData("deadline")]
    [InlineData("hosts")]
    public async Task Caller_changed_envelope_is_denied_before_owner_lookup_or_private_dependencies(string field)
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync();
        var request = field switch
        {
            "target" => f.Request with { TargetOrganizationId = Guid.NewGuid() },
            "execution" => f.Request with { ExecutionId = Guid.NewGuid() },
            "attempt" => f.Request with { AttemptId = Guid.NewGuid() },
            "runner" => f.Request with { RunnerInstanceId = Guid.NewGuid() },
            "actor" => f.Request with { ActorOrganizationId = Guid.NewGuid() },
            "invocation" => f.Request with { InvocationId = Guid.NewGuid() },
            "invocation-token" => f.Request with { InvocationConcurrencyToken = Guid.NewGuid() },
            "recipe-definition" => f.Request with { ArtimationDefinitionId = Guid.NewGuid() },
            "recipe-version" => f.Request with { ArtimationVersionId = Guid.NewGuid() },
            "action-version" => f.Request with { ActionVersion = 2 },
            "inputs-script" => f.Request with { InputsJson = Inputs(f, Guid.NewGuid(), f.Owner) },
            "inputs-owner" => f.Request with { InputsJson = Inputs(f, f.Script.ScriptDefinitionId, Guid.NewGuid()) },
            "timeout" => f.Request with { TimeoutSeconds = 121 },
            "deadline" => f.Request with { NotAfterUtc = f.Request.NotAfterUtc.AddHours(1) },
            "hosts" => f.Request with { AllowedHosts = ["foreign.example.test"] },
            _ => throw new ArgumentException("Unknown negative field.")
        };
        await DeniedAsync(() => f.Resolver.ResolveAsync(f.Db, f.Target, f.Lease, request));
        Assert.Empty(f.Tenants.Opened); Assert.Equal(0, f.Protector.UnprotectCalls); Assert.Equal(0, f.SecretResolver.Calls);
    }

    [Theory]
    [InlineData("job")]
    [InlineData("attempt")]
    [InlineData("runner")]
    [InlineData("token")]
    public async Task Original_authenticated_lease_cannot_be_replaced_by_another_tuple(string field)
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync();
        var lease = field switch
        {
            "job" => f.Lease with { JobId = Guid.NewGuid() },
            "attempt" => f.Lease with { AttemptId = Guid.NewGuid() },
            "runner" => f.Lease with { RunnerInstanceId = Guid.NewGuid() },
            "token" => f.Lease with { LeaseToken = Guid.NewGuid() },
            _ => throw new ArgumentException("Unknown lease field.")
        };
        await DeniedAsync(() => f.Resolver.ResolveAsync(f.Db, f.Target, lease, f.Request));
        Assert.Empty(f.Tenants.Opened); Assert.Equal(0, f.Protector.UnprotectCalls);
    }

    [Theory]
    [InlineData("script-retired")]
    [InlineData("owner-disabled")]
    [InlineData("target-disabled")]
    [InlineData("idp-disabled")]
    [InlineData("source-token")]
    public async Task Current_owner_script_and_target_source_approval_are_required(string revoke)
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync();
        await RevokeAsync(f, revoke);
        await DeniedAsync(() => f.Resolver.ResolveAsync(f.Db, f.Target, f.Lease, f.Request));
        Assert.Equal(0, f.SecretResolver.Calls);
        Assert.Equal(0, f.Protector.UnprotectCalls);
    }

    [Fact]
    public async Task A_new_draft_preserves_the_selected_historical_publication_and_approval_seal()
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync();
        var definition = await f.OwnerDb.ArtimationScriptDefinitions.AsNoTracking().SingleAsync(value => value.Id == f.Script.ScriptDefinitionId);
        await new ArtimationScriptTenantService(f.OwnerDb, f.Protector).SaveDraftAsync(new(definition.Id, definition.ConcurrencyToken,
            new("Later draft", "Still unapproved", ArtimationScriptRuntimeEngines.PowerShell7,
                ArtimationProviderScriptRuntimeFixture.SourceText, f.Script.Parameters, f.Script.Outputs, f.Script.RequiredModules,
                f.Script.RequiredRunnerCapabilities), f.Manual.RecipeActor));
        var source = await f.Resolver.ResolveAsync(f.Db, f.Target, f.Lease, f.Request);
        Assert.Equal(f.Script.ScriptVersionId, source.Version.ScriptVersionId);
        Assert.Equal(f.Script.PublicationFingerprint, source.Version.PublicationFingerprint);
        Assert.Equal(ArtimationProviderScriptRuntimeFixture.SourceText, source.Content);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("invalid")]
    [InlineData("oversized")]
    public async Task Corrupted_prepared_base64_denies_with_sanitized_conflict(string corruption)
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync();
        var bound = await f.Binder.BindAsync(f.Db, f.Lease, f.Request);
        var originalCalls = f.Protector.UnprotectCalls;
        var content = corruption switch { "null" => null!, "invalid" => "not-base64!!",
            "oversized" => new string('A', 4 * ((ArtimationScriptRules.MaximumScriptBytes + 2) / 3) + 4), _ => throw new ArgumentException() };
        var altered = bound with { PowerShell = bound.PowerShell! with { ScriptContentBase64 = content } };
        await DeniedAsync(() => f.Resolver.RequireDeliveryAsync(f.Db, f.Target, f.Lease, altered));
        Assert.Equal(originalCalls, f.Protector.UnprotectCalls);
        Assert.Equal(1, f.SecretResolver.Calls);
    }

    [Fact]
    public async Task Unavailable_canonical_owner_is_sanitized_and_never_substitutes_the_target_database()
    {
        await using var f = await ArtimationProviderScriptRuntimeFixture.CreateAsync();
        f.Tenants.Unavailable = true;
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() => f.Resolver.ResolveAsync(f.Db, f.Target, f.Lease, f.Request));
        Assert.Equal(503, error.StatusCode); Assert.Equal("artimation.script.runtime.source_authority_unavailable", error.Code);
        Assert.Equal(0, f.Protector.UnprotectCalls); Assert.Equal(0, f.SecretResolver.Calls);
    }

    private static string Inputs(ArtimationProviderScriptRuntimeFixture f, Guid definition, Guid owner) =>
        JsonSerializer.Serialize(new { scriptOwnerOrganizationId = owner, scriptDefinitionId = definition,
            scriptVersionId = f.Script.ScriptVersionId, parameters = new { TenantId = f.Target } });
    private static async Task DeniedAsync(Func<Task> action)
    {
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(action);
        Assert.Equal(409, error.StatusCode); Assert.Equal("artimation.script.runtime.source_authority_invalid", error.Code);
        Assert.DoesNotContain(ArtimationProviderScriptRuntimeFixture.SourceText, error.Message);
        Assert.DoesNotContain(ArtimationProviderScriptRuntimeFixture.SyntheticSecret, error.Message);
    }
    private static Task RevokeAsync(ArtimationProviderScriptRuntimeFixture f, string change) => change switch
    {
        "script-retired" => f.RetireScriptAsync(), "owner-disabled" => f.DisableOwnerAsync(),
        "target-disabled" => f.Manual.Source.RevokeAsync("organization-disabled"),
        _ => f.Manual.Source.RevokeAsync(change)
    };
}