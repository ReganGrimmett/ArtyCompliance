using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Tests.Artimation;
public sealed class ArtifactConfiguredRecipeTestTests
{
    private static ActiveSecurityContext Context(ArtimationRecorderTenantServiceTests.Fixture f) =>
        ArtimationRecipeTestRunTests.Context(f.Actor.UserId!.Value, f.Actor.TargetOrganizationId) with {
            Permissions = new HashSet<string>([P.Automation.View, P.Validation.Test, P.Collection.Collect, ArtyPermissions.Artifact.View]) };
    private static async Task<Artifact> Setup(ArtimationRecorderTenantServiceTests.Fixture f)
    {
        var target = f.Actor.TargetOrganizationId;
        await new ArtimationRecipeTenantService(f.Db).SaveAuthoringCheckpointAsync(target, f.Definition.Id, f.Definition.ConcurrencyToken, ArtimationRecipeTestRunTests.Draft(), f.Actor);
        var artifact = new Artifact { OwnerOrganizationId = target, OwnershipKind = "Organization", CollectionMethod = "Automatic", Name = "Configured test" };
        var config = new OrganizationArtifactConfiguration { ArtifactId = artifact.Id, TargetOrganizationId = target,
            AutomationConfigurationJson = JsonSerializer.Serialize(new { artifactAutomationUi = new { recipeId = f.Definition.Id, wizardStep = 2 } }) };
        f.Db.AddRange(artifact, config);
        await f.Db.SaveChangesAsync();
        var author = Context(f) with { Permissions = new HashSet<string>(Context(f).Permissions.Concat(
            [P.Automation.Edit, ArtyPermissions.Artifact.Upload])) };
        _ = await new ArtifactAutomationExperienceTenantService(f.Db).CreateRecipeAsync(
            target, artifact.Id, artifact.ConcurrencyToken, config.ConcurrencyToken, author);
        return artifact;
    }
    [Fact]
    public async Task One_click_test_resolves_exact_version_without_Connection_view_and_replays_original_pins()
    {
        await using var f = await ArtimationRecorderTenantServiceTests.Fixture.CreateAsync(); var artifact = await Setup(f);
        var service = new ArtimationRecipeTestRunTenantService(f.Db, ArtimationConnectionExecutionAuthorityUnavailable.Instance, clock:f.Clock);
        var request = new QueueConfiguredArtifactTestRequest(Guid.NewGuid());
        var first = await service.QueueConfiguredArtifactAsync(f.Actor.TargetOrganizationId, artifact.Id, request, Context(f));
        var snapshot = await f.Db.Set<ArtimationRecipeTestSnapshot>().SingleAsync();
        var payload = JsonSerializer.Deserialize<ArtimationRecipeTestSnapshotPayload>(snapshot.PayloadJson, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal(f.Version.Id, payload.Connection.ConnectionVersionId); Assert.Equal("Run", first.Mode);
        Assert.Null((await f.Db.OrganizationArtifactConfigurations.SingleAsync()).IntegrationConnectionId);
        f.Connection.Status = "Retired"; await f.Db.SaveChangesAsync();
        var replay=await service.QueueConfiguredArtifactAsync(f.Actor.TargetOrganizationId, artifact.Id, request, Context(f));
        Assert.Equal(first with{Progress=replay.Progress},replay);
        Assert.Equal(0,replay.Progress!.AdmittedActions);Assert.Empty(replay.Progress.ActiveSteps);
        await Assert.ThrowsAsync<ArtimationConcurrencyException>(() => service.QueueConfiguredArtifactAsync(f.Actor.TargetOrganizationId, artifact.Id, request with { TimeoutSeconds = 599 }, Context(f)));
        Assert.Single(await f.Db.Set<ArtimationRecipeTestRun>().ToArrayAsync()); Assert.Empty(await f.Db.ArtifactFiles.ToArrayAsync()); Assert.Empty(await f.Db.ArtifactVersions.ToArrayAsync());
    }
    [Theory]
    [InlineData("missing-connection")][InlineData("foreign-connection")][InlineData("foreign-artifact")][InlineData("archived")]
    [InlineData("pending")][InlineData("test-permission")][InlineData("artifact-permission")][InlineData("stale")][InlineData("ambiguous")]
    public async Task Invalid_or_ambiguous_context_never_queues(string cause)
    {
        await using var f = await ArtimationRecorderTenantServiceTests.Fixture.CreateAsync(cause == "foreign-connection" ? "connection-owner" : null); var artifact = await Setup(f); var current = Context(f);
        var request = new QueueConfiguredArtifactTestRequest(Guid.NewGuid());
        switch(cause) {
            case "missing-connection": f.Connection.Status = "Retired"; break;
            case "foreign-connection": break;
            case "foreign-artifact": artifact.OwnerOrganizationId = Guid.NewGuid(); break;
            case "archived": artifact.IsArchived = true; break;
            case "pending": artifact.PublicationState = "PendingApproval"; break;
            case "test-permission": current = current with { Permissions = current.Permissions.Where(x => x != P.Validation.Test).ToHashSet() }; break;
            case "artifact-permission": current = current with { Permissions = current.Permissions.Where(x => x != ArtyPermissions.Artifact.View).ToHashSet() }; break;
            case "stale": request = request with { ExpectedConcurrencyToken = Guid.NewGuid() }; break;
            case "ambiguous":
                var duplicate = new ArtimationConnection { TargetOrganizationId = f.Actor.TargetOrganizationId, Key = "duplicate", ServiceType = "portal", Status = "Active", CurrentPublishedVersionNumber = 1 };
                f.Db.AddRange(duplicate, new ArtimationConnectionVersion { ArtimationConnectionId = duplicate.Id, VersionNumber = 1, CloudEnvironment = "Commercial", ApprovedHostsJson = f.Version.ApprovedHostsJson }); break;
        }
        await f.Db.SaveChangesAsync();
        await Assert.ThrowsAnyAsync<Exception>(() => new ArtimationRecipeTestRunTenantService(f.Db, ArtimationConnectionExecutionAuthorityUnavailable.Instance)
            .QueueConfiguredArtifactAsync(f.Actor.TargetOrganizationId, artifact.Id, request, current));
        Assert.Empty(await f.Db.Set<ArtimationRecipeTestRun>().ToArrayAsync());
    }
    [Fact]
    public async Task Published_baseline_tests_do_not_create_or_overwrite_a_working_draft()
    {
        await using var f = await ArtimationRecorderTenantServiceTests.Fixture.CreateAsync(); var artifact = await Setup(f);
        await new ArtimationRecipeTenantService(f.Db).PublishAsync(new(f.Definition.Id, f.Definition.ConcurrencyToken, f.Actor));
        Assert.Null(f.Definition.DraftRecipeJson);
        var result = await new ArtimationRecipeTestRunTenantService(f.Db, ArtimationConnectionExecutionAuthorityUnavailable.Instance)
            .QueueConfiguredArtifactAsync(f.Actor.TargetOrganizationId, artifact.Id, new(Guid.NewGuid()), Context(f));
        Assert.Equal("Queued", result.State); Assert.Null(f.Definition.DraftRecipeJson); Assert.Single(await f.Db.ArtimationVersions.ToArrayAsync());
    }
}
