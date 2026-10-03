using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationWebDownloadRuntimeBinderTests
{
    private const string Policy = """{"webDownloads":{"enabled":true,"maximumFileBytes":8192,"allowedTypes":[{"contentType":"text/csv","extensions":[".csv"]}]}}""";
    private const string Inputs = """{"selector":"#export","fileName":"users.csv","contentType":"text/csv","maxBytes":4096}""";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_pinned_target_connection_grants_download_authority(bool provider)
    {
        await using var fixture = await Fixture.CreateAsync(provider);
        var result = await new ArtimationWebDownloadRuntimeBinder().BindAsync(fixture.Db, fixture.Request);
        var binding = Assert.IsType<WebRunnerDownloadExecutionBinding>(result.WebDownload);
        Assert.Equal(fixture.Execution.ConnectionId, binding.ConnectionId);
        Assert.Equal(fixture.Execution.ConnectionVersionId, binding.ConnectionVersionId);
        Assert.Equal(fixture.Execution.ArtifactDefinitionId, binding.ArtifactDefinitionId);
        Assert.Equal(fixture.Execution.ArtifactDefinitionVersionId, binding.ArtifactDefinitionVersionId);
        Assert.Equal(fixture.Request.TargetOrganizationId, binding.TargetOrganizationId);
        Assert.Equal(fixture.Request.ActorOrganizationId, binding.ActorOrganizationId);
        Assert.Equal(fixture.Request.AssessmentId, binding.AssessmentId);
        Assert.Equal(provider, binding.ActorOrganizationId != binding.TargetOrganizationId);
        Assert.Equal("users.csv", binding.Declaration.FileName);
        WebRunnerDownloadRules.ValidateBinding(binding, result);
        Assert.Null(result.PowerShell);
    }

    [Theory]
    [InlineData("connection-target")]
    [InlineData("connection-retired")]
    [InlineData("connection-version")]
    [InlineData("connection-fingerprint")]
    [InlineData("connection-metadata")]
    [InlineData("connection-hosts")]
    [InlineData("connection-policy-disabled")]
    [InlineData("connection-policy-missing")]
    [InlineData("execution-connection")]
    [InlineData("execution-version")]
    [InlineData("execution-target")]
    [InlineData("execution-actor")]
    [InlineData("execution-assessment")]
    [InlineData("execution-recipe")]
    [InlineData("execution-recipe-version")]
    [InlineData("execution-runner")]
    [InlineData("execution-cloud")]
    public async Task Cross_target_stale_or_tampered_authority_fails_closed(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync(true, mutation);
        await Assert.ThrowsAsync<ArtimationValidationException>(() =>
            new ArtimationWebDownloadRuntimeBinder().BindAsync(fixture.Db, fixture.Request));
    }

    [Theory]
    [InlineData("target")]
    [InlineData("actor")]
    [InlineData("assessment")]
    [InlineData("recipe")]
    [InlineData("recipe-version")]
    [InlineData("execution")]
    [InlineData("hosts")]
    [InlineData("file-roots")]
    [InlineData("registry-roots")]
    [InlineData("file-type")]
    [InlineData("file-extension")]
    [InlineData("file-size")]
    public async Task Invocation_cannot_choose_target_or_expand_pinned_contract(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync(true);
        var request = fixture.Request;
        request = mutation switch
        {
            "target" => request with { TargetOrganizationId = Guid.NewGuid() },
            "actor" => request with { ActorOrganizationId = Guid.NewGuid() },
            "assessment" => request with { AssessmentId = Guid.NewGuid() },
            "recipe" => request with { ArtimationDefinitionId = Guid.NewGuid() },
            "recipe-version" => request with { ArtimationVersionId = Guid.NewGuid() },
            "execution" => request with { ExecutionId = Guid.NewGuid() },
            "hosts" => request with { AllowedHosts = ["other.example.test"] },
            "file-roots" => request with { AllowedFileRoots = ["C:\\untrusted"] },
            "registry-roots" => request with { AllowedRegistryRoots = ["HKLM\\untrusted"] },
            "file-type" => request with { InputsJson = Inputs.Replace("text/csv", "application/json") },
            "file-extension" => request with { InputsJson = Inputs.Replace("users.csv", "users.exe") },
            "file-size" => request with { InputsJson = Inputs.Replace("4096", "8193") },
            _ => throw new InvalidOperationException()
        };
        await Assert.ThrowsAsync<ArtimationValidationException>(() =>
            new ArtimationWebDownloadRuntimeBinder().BindAsync(fixture.Db, request));
    }

    [Theory]
    [InlineData("invocation")]
    [InlineData("concurrency")]
    [InlineData("attempt")]
    [InlineData("runner")]
    [InlineData("target")]
    [InlineData("actor")]
    [InlineData("assessment")]
    [InlineData("recipe")]
    [InlineData("recipe-version")]
    [InlineData("execution")]
    [InlineData("inputs")]
    [InlineData("hosts")]
    [InlineData("deadline")]
    [InlineData("timeout")]
    public async Task Bound_envelope_rejects_replay_or_changed_authority(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync(true);
        var request = await new ArtimationWebDownloadRuntimeBinder().BindAsync(fixture.Db, fixture.Request);
        var changed = mutation switch
        {
            "invocation" => request with { InvocationId = Guid.NewGuid() },
            "concurrency" => request with { InvocationConcurrencyToken = Guid.NewGuid() },
            "attempt" => request with { AttemptId = Guid.NewGuid() },
            "runner" => request with { RunnerInstanceId = Guid.NewGuid() },
            "target" => request with { TargetOrganizationId = Guid.NewGuid() },
            "actor" => request with { ActorOrganizationId = Guid.NewGuid() },
            "assessment" => request with { AssessmentId = Guid.NewGuid() },
            "recipe" => request with { ArtimationDefinitionId = Guid.NewGuid() },
            "recipe-version" => request with { ArtimationVersionId = Guid.NewGuid() },
            "execution" => request with { ExecutionId = Guid.NewGuid() },
            "inputs" => request with { InputsJson = Inputs.Replace("#export", "#other") },
            "hosts" => request with { AllowedHosts = ["other.example.test"] },
            "deadline" => request with { NotAfterUtc = request.NotAfterUtc.AddSeconds(1) },
            "timeout" => request with { TimeoutSeconds = request.TimeoutSeconds + 1 },
            _ => throw new InvalidOperationException()
        };
        Assert.Throws<ArtimationValidationException>(() =>
            WebRunnerDownloadRules.ValidateBinding(request.WebDownload!, changed));
    }

    [Theory]
    [InlineData("artifact")]
    [InlineData("artifact-version")]
    [InlineData("connection")]
    [InlineData("connection-version")]
    [InlineData("connection-hash")]
    [InlineData("policy-hash")]
    [InlineData("file-name")]
    [InlineData("capability")]
    public async Task Binding_integrity_rejects_changed_server_owned_fields(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync(true);
        var request = await new ArtimationWebDownloadRuntimeBinder().BindAsync(fixture.Db, fixture.Request);
        var original = request.WebDownload!;
        var changed = mutation switch
        {
            "artifact" => original with { ArtifactDefinitionId = Guid.NewGuid() },
            "artifact-version" => original with { ArtifactDefinitionVersionId = Guid.NewGuid() },
            "connection" => original with { ConnectionId = Guid.NewGuid() },
            "connection-version" => original with { ConnectionVersionId = Guid.NewGuid() },
            "connection-hash" => original with { ConnectionFingerprint = new('a', 64) },
            "policy-hash" => original with { PolicyFingerprint = new('b', 64) },
            "file-name" => original with { Declaration = original.Declaration with { FileName = "other.csv" } },
            "capability" => original with { Capability = "web.all" },
            _ => throw new InvalidOperationException()
        };
        Assert.Throws<ArtimationValidationException>(() => WebRunnerDownloadRules.ValidateBinding(changed, request));
    }

    [Fact]
    public async Task Server_admission_rejects_author_supplied_binding()
    {
        await using var fixture = await Fixture.CreateAsync(true);
        var bound = await new ArtimationWebDownloadRuntimeBinder().BindAsync(fixture.Db, fixture.Request);
        await Assert.ThrowsAsync<ArtimationValidationException>(() =>
            new ArtimationWebDownloadRuntimeBinder().BindAsync(fixture.Db, bound));
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public required TenantDbContext Db { get; init; }
        public required ArtimationExecutionBinding Execution { get; init; }
        public required ArtimationNativeActionRequest Request { get; init; }

        public static async Task<Fixture> CreateAsync(bool provider, string? mutation = null)
        {
            var db = new TenantDbContext(new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options);
            var target = Guid.NewGuid();
            var actor = provider ? Guid.NewGuid() : target;
            var draft = ArtimationGovernanceRules.NormalizeConnectionDraft("entra", new(
                "Commercial", ArtimationAuthenticationModes.None, null,
                ["download.example.test"], [], [], [], Policy));
            var connection = new ArtimationConnection
            {
                TargetOrganizationId = target, Key = "governed-export",
                ServiceType = "entra", Status = ArtimationConnectionStatuses.Active,
                CurrentPublishedVersionNumber = 1
            };
            var version = new ArtimationConnectionVersion
            {
                ArtimationConnectionId = connection.Id, Connection = connection, VersionNumber = 1,
                CloudEnvironment = draft.CloudEnvironment, AuthenticationMode = draft.AuthenticationMode,
                ApprovedHostsJson = JsonSerializer.Serialize(draft.ApprovedHosts),
                MetadataJson = draft.MetadataJson, Fingerprint = ArtimationFingerprint.ComputeConnection("entra", draft)
            };
            var execution = new ArtimationExecutionBinding
            {
                ExecutionId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(),
                ActorOrganizationId = actor, TargetOrganizationId = target,
                AssessmentId = Guid.NewGuid(), AccessPath = provider ? "ProviderDelegated" : "DirectMember",
                ArtimationDefinitionId = Guid.NewGuid(), ArtimationVersionId = Guid.NewGuid(),
                RecipeSourceType = provider ? ArtimationRecipeSourceTypes.Provider : ArtimationRecipeSourceTypes.Organization,
                RecipeOwnerOrganizationId = actor, RecipeFingerprint = new('c', 64),
                RunnerType = ArtimationRunnerTypes.Web, ServiceType = "entra",
                ConnectionId = connection.Id, ConnectionVersionId = version.Id,
                ConnectionFingerprint = version.Fingerprint, CloudEnvironment = draft.CloudEnvironment,
                ArtifactDefinitionId = Guid.NewGuid(), ArtifactDefinitionVersionId = Guid.NewGuid(),
                DestinationProfileFingerprint = new('d', 64), BindingFingerprint = new('e', 64)
            };
            var request = new ArtimationNativeActionRequest(
                Guid.NewGuid(), Guid.NewGuid(), execution.ExecutionId, Guid.NewGuid(), Guid.NewGuid(),
                actor, target, execution.AssessmentId, execution.ArtimationDefinitionId, execution.ArtimationVersionId,
                "browser.download", 1, Inputs, 30, DateTime.UtcNow.AddMinutes(1), draft.ApprovedHosts, [], []);
            switch (mutation)
            {
                case "connection-target": connection.TargetOrganizationId = Guid.NewGuid(); break;
                case "connection-retired": connection.Status = ArtimationConnectionStatuses.Retired; break;
                case "connection-version": connection.CurrentPublishedVersionNumber = 2; break;
                case "connection-fingerprint": execution.ConnectionFingerprint = new('f', 64); break;
                case "connection-metadata": version.MetadataJson = version.MetadataJson.Replace("8192", "16384"); break;
                case "connection-hosts": version.ApprovedHostsJson = """["other.example.test"]"""; break;
                case "connection-policy-disabled":
                case "connection-policy-missing":
                    var metadata = mutation == "connection-policy-disabled" ? Policy.Replace("true", "false") : "{}";
                    var denied = ArtimationGovernanceRules.NormalizeConnectionDraft("entra", draft with { MetadataJson = metadata });
                    version.MetadataJson = denied.MetadataJson;
                    version.Fingerprint = ArtimationFingerprint.ComputeConnection("entra", denied);
                    execution.ConnectionFingerprint = version.Fingerprint;
                    break;
                case "execution-connection": execution.ConnectionId = Guid.NewGuid(); break;
                case "execution-version": execution.ConnectionVersionId = Guid.NewGuid(); break;
                case "execution-target": execution.TargetOrganizationId = Guid.NewGuid(); break;
                case "execution-actor": execution.ActorOrganizationId = Guid.NewGuid(); break;
                case "execution-assessment": execution.AssessmentId = Guid.NewGuid(); break;
                case "execution-recipe": execution.ArtimationDefinitionId = Guid.NewGuid(); break;
                case "execution-recipe-version": execution.ArtimationVersionId = Guid.NewGuid(); break;
                case "execution-runner": execution.RunnerType = ArtimationRunnerTypes.Windows; break;
                case "execution-cloud": execution.CloudEnvironment = "GCCHigh"; break;
            }
            db.AddRange(connection, version, execution);
            await db.SaveChangesAsync();
            return new() { Db = db, Execution = execution, Request = request };
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}