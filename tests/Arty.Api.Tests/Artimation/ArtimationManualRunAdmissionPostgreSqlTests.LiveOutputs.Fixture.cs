using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private sealed partial class Fixture
    {
        internal ArtimationScriptPublishedVersionState? LiveScript { get; private set; }
        internal ArtimationProviderScriptRuntimeFixture.ContentProtector OutputProtector { get; } = new();
        internal ArtimationPublishedScriptRuntimeSourceResolver OutputPolicies() => new(ControlPlanes, RuntimeTenants, OutputProtector, Authority, TimeProvider.System);
        internal async Task PublishLiveOutputRecipeAsync(CancellationToken ct, bool multiple=false)
        {
            await using var db = OpenTenant();
            var actor = new ArtimationActorContext(UserId, Target, Target, "DirectMember", null, null);
            var scripts = new ArtimationScriptTenantService(db, OutputProtector);
            var definition = await scripts.CreateAsync(new("live-output-script", ArtimationRecipeSourceTypes.Organization, Target, actor), ct);
            ArtimationScriptOutputDefinition[] declarations=multiple ? [new("users",ArtimationScriptOutputKinds.File,true,"Users.csv","text/csv"),new("roles",ArtimationScriptOutputKinds.File,false,"Roles.csv","text/csv")] : [new("users",ArtimationScriptOutputKinds.File,true,"Users.csv","text/csv")];
            var draft = new ArtimationScriptDraft("Live governed output", null, ArtimationScriptRuntimeEngines.PowerShell7,
                "'Synthetic approved output'", [], declarations, [], ["powershell.core"]);
            var saved = await scripts.SaveDraftAsync(new(definition.Id, definition.ConcurrencyToken, draft, actor), ct);
            var validation = await scripts.ValidateDraftAsync(new(saved.Id, saved.ConcurrencyToken, actor), ct);
            Assert.True(validation.Succeeded);
            var manifest = JsonSerializer.Serialize(new { outputs = declarations.Select(value=>new { key=value.Key, kind=value.Kind, fileName=value.FileName, contentType=value.ContentType, bytes=10, sha256=new string('a',64) }).ToArray() });
            var test = await scripts.RecordTestSnapshotAsync(new(saved.Id, saved.ConcurrencyToken, validation.Id, Guid.NewGuid(), Target,
                RuntimeId, RuntimeVersionId, RuntimeFingerprint, Guid.NewGuid(), ArtimationRunnerTypes.Windows,
                "1.0.0", new string('a',64), ArtimationScriptRuntimeEngines.PowerShell7, true, manifest, null, actor), ct);
            LiveScript = await scripts.PublishAsync(new(saved.Id, saved.ConcurrencyToken, validation.Id, test.Id, actor), ct);
            var graph = JsonSerializer.Serialize(new { graphVersion=2, entryNodeId="root", nodes=new[] { new { id="root", type="action", actionType="script.powershell", actionVersion=1,
                scriptOwnerOrganizationId=Target, scriptDefinitionId=LiveScript.ScriptDefinitionId, scriptVersionId=LiveScript.ScriptVersionId,
                parameters=new { }, timeoutSeconds=120 } } });
            await SeedManualArtifactAsync(db, ct, graph);
        }
    }
    private sealed class LiveOutputSyntheticSecrets : Arty.Api.Services.Secrets.ISecretReferenceResolver
    {
        public Task<string> ResolveAsync(string reference, CancellationToken ct=default)
        { Assert.Equal("secretref:keyvault:synthetic-approval",reference); ct.ThrowIfCancellationRequested(); return Task.FromResult("synthetic-live-output-credential"); }
    }
    private static async Task RunLiveOutputAsync(Func<StorageQuotaSetup, ArtimationAdmittedAction, ArtimationInvocationOutputService, CancellationToken, Task> test, Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor? gate=null, bool multiple=false, bool assessment=false, int operationTimeoutSeconds=90, bool byos=false, long tenantQuotaBytes=100, bool browserCapture=false, string browserAction="browser.screenshot", bool artifactOrigin=false)
    {
        if (!Required) return;
        using var setupDeadline = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        await using var source = await Fixture.CreateAsync(setupDeadline.Token);
        if(browserCapture) await source.PublishLiveBrowserRecipeAsync(setupDeadline.Token,browserAction);
        else await source.PublishLiveOutputRecipeAsync(setupDeadline.Token,multiple);
        if (artifactOrigin) await source.PublishOutputOriginAsync(setupDeadline.Token);
        if (assessment) await SeedCaptureAssessmentAsync(source, setupDeadline.Token);
        await using var setup = await StorageQuotaSetup.CreateAsync(source, setupDeadline.Token, byos ? Arty.Application.Deployment.OrganizationStorageBindingKinds.BringYourOwn : Arty.Application.Deployment.OrganizationStorageBindingKinds.Hosted, tenantQuotaBytes);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(operationTimeoutSeconds));
        var ct = deadline.Token;
        await setup.Runner.Service.StartAsync(setup.Runner.Request, source.Target, setup.Runner.Lease.JobId, setup.Runner.Lease.AttemptId, setup.Runner.Envelope, ct);
        var next = await setup.Runner.Service.AdmitNextAsync(setup.Runner.Request, source.Target, setup.Runner.Lease.JobId, setup.Runner.Lease.AttemptId, setup.Runner.Envelope, ct);
        var action = Assert.Single(next.Actions);
        Assert.Equal(browserCapture ? browserAction : "script.powershell", action.Request.ActionType);
        await using var providerContext = setup.Open();
        await using var central = await source.ControlPlanes.OpenAsync(ct);
        var authority = new ArtimationRunnerLeaseOperationAuthority(new(central.Db,new(central.Db)),source.ControlPlanes,gate is null ? setup.Runner.RuntimeScopes : new RunnerOperationTenants(source,gate));
        var service = new ArtimationInvocationOutputService(authority, setup.Scopes(), setup.Quota(), setup.Bindings(providerContext),
            source.Authority, source.OutputPolicies(), setup.Limits);
        await test(setup, action, service, ct);
    }
}