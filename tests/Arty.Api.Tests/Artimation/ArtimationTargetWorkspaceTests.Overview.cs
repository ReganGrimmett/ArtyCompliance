using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationTargetWorkspaceTests
{
    private static ArtimationJob OverviewJob(Guid target, string state, Guid? assessment = null, int attempts = 1)
    {
        var binding = new ArtimationExecutionBinding { TargetOrganizationId = target, ExecutionId = Guid.NewGuid(), ArtifactDefinitionId = Guid.NewGuid(), ArtifactDefinitionVersionId = Guid.NewGuid(), ArtimationVersionId = Guid.NewGuid(), ConnectionId = Guid.NewGuid(), ConnectionVersionId = Guid.NewGuid() };
        return new() { TargetOrganizationId = target, ExecutionBinding = binding, ExecutionBindingId = binding.Id, ExecutionId = binding.ExecutionId, State = state, RunnerType = "Web", IdempotencyKey = Guid.NewGuid().ToString(), AssessmentId = assessment, AttemptCount = attempts };
    }
    [Fact]
    public async Task Overview_run_health_uses_exact_target_binding_and_actual_active_retry_state()
    {
        await using var db = Db(); var target = Guid.NewGuid();
        var foreignBinding = OverviewJob(target, "Failed"); foreignBinding.ExecutionBinding.TargetOrganizationId = Guid.NewGuid();
        var wrongExecution = OverviewJob(target, "Failed"); wrongExecution.ExecutionId = Guid.NewGuid();
        db.AddRange(OverviewJob(target, "Running", attempts: 2), OverviewJob(target, "Failed"), OverviewJob(target, "TimedOut"), OverviewJob(target, "Succeeded", attempts: 3), OverviewJob(Guid.NewGuid(), "Failed"), foreignBinding, wrongExecution); await db.SaveChangesAsync();
        var current = Context(target) with { Permissions = Context(target).Permissions.Append(P.Runs.View).ToHashSet() };
        var result = await new ArtimationTargetWorkspaceService(db, new Clock()).OverviewAsync(target, current);
        Assert.Equal(4, result.RunCount); Assert.Equal(1, result.ActiveRunCount); Assert.Equal(2, result.FailedRunCount); Assert.Equal(1, result.RetryingRunCount);
    }
    [Fact]
    public async Task Overview_protected_run_health_is_null_without_run_view_permission()
    {
        await using var db = Db(); var target = Guid.NewGuid(); db.Add(OverviewJob(target, "Failed")); await db.SaveChangesAsync();
        var result = await new ArtimationTargetWorkspaceService(db).OverviewAsync(target, Context(target));
        Assert.Null(result.RunCount); Assert.Null(result.ActiveRunCount); Assert.Null(result.FailedRunCount); Assert.Null(result.RetryingRunCount);
    }
    [Fact]
    public async Task Overview_run_health_preserves_assessment_scope_and_never_counts_other_assessments()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var assessment = Guid.NewGuid();
        db.AddRange(OverviewJob(target, "Queued", assessment, 2), OverviewJob(target, "Failed", Guid.NewGuid()), OverviewJob(target, "TimedOut")); await db.SaveChangesAsync();
        var current = Context(target, assessment); current = current with { Permissions = current.Permissions.Append(P.Runs.View).ToHashSet() };
        var result = await new ArtimationTargetWorkspaceService(db).OverviewAsync(target, current);
        Assert.Equal(1, result.RunCount); Assert.Equal(1, result.ActiveRunCount); Assert.Equal(0, result.FailedRunCount); Assert.Equal(1, result.RetryingRunCount);
    }
}