using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artimation;

[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationRunnerLeaseOperationScriptTransportTests
{
    [Fact]
    public async Task Exact_signed_original_workload_receives_only_the_selected_approved_script_and_transient_credentials()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(script: true);
        using (var start = await f.PostAsync("start")) Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        using var response = await f.PostAsync("invocations/next");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var admitted = (await response.Content.ReadFromJsonAsync<ArtimationWorkflowAdmissionResult>())!;
        var action = Assert.Single(admitted.Actions); var privateSource = action.Request.PowerShell!;
        Assert.Equal(f.Target, action.Request.TargetOrganizationId); Assert.Equal(f.Target, privateSource.ScriptOwnerOrganizationId);
        Assert.Equal(f.Script!.ScriptDefinitionId, privateSource.ScriptDefinitionId);
        Assert.Equal(f.Script.ScriptVersionId, privateSource.ScriptVersionId);
        Assert.Equal(f.Script.PublicationFingerprint, privateSource.ScriptPublicationFingerprint);
        Assert.Equal(ArtimationRunnerLeaseOperationSignedFixture.ScriptText,
            Encoding.UTF8.GetString(Convert.FromBase64String(privateSource.ScriptContentBase64)));
        Assert.Equal(ArtimationRunnerLeaseOperationSignedFixture.SyntheticSecrets.Credential,
            Assert.Single(privateSource.EnvironmentVariables).Value);
        Assert.Equal(1, f.Secrets.CredentialCalls);
        await AssertNoPrivatePayloadPersistedAsync(f);
        // Work admission does not claim execution, evidence storage or workflow success.
        await using var db = f.OpenTenant();
        Assert.Equal(ArtimationInvocationStates.Running, (await db.ArtimationActionInvocations.AsNoTracking().SingleAsync()).State);
    }

    [Theory]
    [InlineData(ArtyPermissions.Artimation.Script.View)]
    [InlineData(ArtyPermissions.Artimation.Script.Execute)]
    public async Task Removed_original_actor_script_capability_denies_before_invocation_admission(string omitted)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(script: true);
        using (var start = await f.PostAsync("start")) Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        await using (var scope = f.App.Services.CreateAsyncScope())
        {
            var central = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
            central.RolePermissions.RemoveRange(await central.RolePermissions
                .Where(value => value.Permission.Name == omitted).ToArrayAsync());
            await central.SaveChangesAsync();
        }
        var before = await f.SnapshotAsync(); using var denied = await f.PostAsync("invocations/next");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode); Assert.True(denied.Headers.CacheControl?.NoStore);
        Assert.Equal(before, await f.SnapshotAsync()); Assert.Equal(0, f.Secrets.CredentialCalls);
        await AssertNoPrivatePayloadPersistedAsync(f);
    }

    [Fact]
    public async Task Script_retired_during_secret_resolution_never_hands_off_prepared_private_source()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(script: true);
        using (var start = await f.PostAsync("start")) Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        f.Secrets.CredentialHook = f.RetireScriptAsync;
        using var denied = await f.PostAsync("invocations/next");
        Assert.Equal(HttpStatusCode.Conflict, denied.StatusCode); Assert.True(denied.Headers.CacheControl?.NoStore);
        var body = await denied.Content.ReadAsStringAsync();
        Assert.DoesNotContain(ArtimationRunnerLeaseOperationSignedFixture.SyntheticSecrets.Credential, body, StringComparison.Ordinal);
        Assert.DoesNotContain(Convert.ToBase64String(Encoding.UTF8.GetBytes(ArtimationRunnerLeaseOperationSignedFixture.ScriptText)), body, StringComparison.Ordinal);
        Assert.Equal(1, f.Secrets.CredentialCalls); await AssertNoPrivatePayloadPersistedAsync(f);
        // The durable Running invocation is recoverable; no success or runner handoff is inferred.
        await using var db = f.OpenTenant();
        Assert.Empty(await db.ArtimationJobTransitions.Where(value => value.ReasonCode == "dispatch.workflow_succeeded").ToArrayAsync());
        Assert.Equal(ArtimationInvocationStates.Running, (await db.ArtimationActionInvocations.AsNoTracking().SingleAsync()).State);
    }

    private static async Task AssertNoPrivatePayloadPersistedAsync(ArtimationRunnerLeaseOperationSignedFixture f)
    {
        await using var db = f.OpenTenant();
        var persisted = JsonSerializer.Serialize(new
        {
            Bindings = await db.ArtimationExecutionBindings.AsNoTracking().ToArrayAsync(),
            Jobs = await db.ArtimationJobs.AsNoTracking().ToArrayAsync(),
            Attempts = await db.ArtimationJobAttempts.AsNoTracking().ToArrayAsync(),
            Invocations = await db.ArtimationActionInvocations.AsNoTracking().ToArrayAsync(),
            Events = await db.ArtimationInvocationEvents.AsNoTracking().ToArrayAsync(),
            Audits = await db.ArtimationAuditEvents.AsNoTracking().ToArrayAsync(),
            Versions = await db.ArtimationScriptVersions.AsNoTracking().ToArrayAsync()
        });
        Assert.DoesNotContain(ArtimationRunnerLeaseOperationSignedFixture.SyntheticSecrets.Credential, persisted, StringComparison.Ordinal);
        Assert.DoesNotContain(ArtimationRunnerLeaseOperationSignedFixture.ScriptText, persisted, StringComparison.Ordinal);
        Assert.DoesNotContain(Convert.ToBase64String(Encoding.UTF8.GetBytes(ArtimationRunnerLeaseOperationSignedFixture.ScriptText)), persisted, StringComparison.Ordinal);
    }
}