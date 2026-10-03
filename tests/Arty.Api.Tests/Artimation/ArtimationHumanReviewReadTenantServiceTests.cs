using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationHumanReviewReadTenantServiceTests
{
    private static readonly DateTime Now =
        new(2026, 10, 3, 1, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task List_requires_effective_human_review_view_permission()
    {
        await using var fixture = await Fixture.CreateAsync();
        fixture.Security.Current = fixture.Context(
            new HashSet<string>(StringComparer.Ordinal)
            {
                ArtyPermissions.Artimation.Runs.View
            });

        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(
            () => fixture.Service.ListAsync(
                fixture.Db,
                fixture.Target,
                100));

        Assert.Equal(StatusCodes.Status403Forbidden, error.StatusCode);
    }

    [Fact]
    public async Task Assessment_scoped_context_lists_only_its_assessment()
    {
        await using var fixture = await Fixture.CreateAsync();
        var secondAssessment = Guid.NewGuid();
        await fixture.AddRequestAsync(secondAssessment, decided: false);
        fixture.Security.Current = fixture.Context(
            fixture.ViewPermissions(),
            fixture.Assessment);

        var result = await fixture.Service.ListAsync(
            fixture.Db,
            fixture.Target,
            100);

        var item = Assert.Single(result.Items);
        Assert.Equal(fixture.Assessment, item.Request.AssessmentId);
    }

    [Fact]
    public async Task Direct_member_list_returns_pending_and_decided_history()
    {
        await using var fixture = await Fixture.CreateAsync();
        var secondAssessment = Guid.NewGuid();
        await fixture.AddRequestAsync(secondAssessment, decided: true);
        fixture.Security.Current = fixture.Context(fixture.ViewPermissions());

        var result = await fixture.Service.ListAsync(
            fixture.Db,
            fixture.Target,
            100);

        Assert.Equal(2, result.Items.Count);
        Assert.Contains(result.Items, value => value.IsPending);
        Assert.Contains(result.Items, value => !value.IsPending && value.Decision is not null);
    }

    [Fact]
    public async Task Get_returns_exact_request_decision_and_job_state()
    {
        await using var fixture = await Fixture.CreateAsync();
        var request = await fixture.AddRequestAsync(Guid.NewGuid(), decided: true);
        fixture.Security.Current = fixture.Context(fixture.ViewPermissions());

        var result = await fixture.Service.GetAsync(
            fixture.Db,
            fixture.Target,
            request.Id);

        Assert.Equal(request.Id, result.Request.Id);
        Assert.NotNull(result.Decision);
        Assert.False(result.IsPending);
        Assert.Equal(request.JobId, result.Job.Id);
    }

    [Fact]
    public async Task Get_denies_external_grant_context_even_with_permission_strings()
    {
        await using var fixture = await Fixture.CreateAsync();
        fixture.Security.Current = fixture.Context(
            fixture.ViewPermissions(),
            fixture.Assessment,
            AccessPath.ExternalGrant);

        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(
            () => fixture.Service.GetAsync(
                fixture.Db,
                fixture.Target,
                fixture.PrimaryRequest.Id));

        Assert.Equal(StatusCodes.Status403Forbidden, error.StatusCode);
    }

    private sealed class TestSecurityContext : ICurrentSecurityContext
    {
        public ActiveSecurityContext? Current { get; set; }

        public Task<ActiveSecurityContext?> GetCurrentAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Current);
    }

    private sealed class NoopCapacity : IArtimationReviewCapacityLeaseReleaser
    {
        public Task<bool> ReleaseAsync(
            Guid runnerInstanceId,
            Guid targetOrganizationId,
            Guid jobId,
            Guid attemptId,
            Guid leaseToken,
            string reason,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public required TenantDbContext Db { get; init; }
        public required Guid Target { get; init; }
        public required Guid User { get; init; }
        public required Guid Assessment { get; init; }
        public required TestSecurityContext Security { get; init; }
        public required ArtimationHumanReviewRuntimeTenantService Service { get; init; }
        public ArtimationHumanReviewRequestSnapshot PrimaryRequest { get; set; } = null!;

        public IReadOnlySet<string> ViewPermissions() =>
            new HashSet<string>(StringComparer.Ordinal)
            {
                ArtyPermissions.Artimation.HumanReview.View,
                ArtyPermissions.Artimation.Runs.View
            };

        public ActiveSecurityContext Context(
            IReadOnlySet<string> permissions,
            Guid? assessmentId = null,
            AccessPath accessPath = AccessPath.DirectMember) =>
            new(
                User,
                Target,
                Target,
                assessmentId,
                accessPath,
                null,
                accessPath == AccessPath.ExternalGrant ? Guid.NewGuid() : null,
                permissions);

        public async Task<ArtimationHumanReviewRequestSnapshot> AddRequestAsync(
            Guid assessmentId,
            bool decided)
        {
            var job = new ArtimationJob
            {
                ExecutionBindingId = Guid.NewGuid(),
                ExecutionId = Guid.NewGuid(),
                CorrelationId = Guid.NewGuid(),
                TargetOrganizationId = Target,
                AssessmentId = assessmentId,
                IdempotencyKey = "read:" + Guid.NewGuid().ToString("N"),
                BindingFingerprint = new string('1', 64),
                RunnerType = ArtimationRunnerTypes.Windows,
                CloudEnvironment = "Commercial",
                State = decided ? ArtimationJobStates.Failed : ArtimationJobStates.ReviewPending,
                MaxAttempts = 3,
                AttemptCount = 1,
                RetryBaseDelaySeconds = 5,
                TimeoutSeconds = 600,
                CreatedAtUtc = Now,
                QueuedAtUtc = Now,
                StartedAtUtc = Now,
                CompletedAtUtc = decided ? Now.AddMinutes(2) : null,
                ExecutablePlanFingerprint = new string('a', 64),
                RuntimeContextFingerprint = new string('b', 64),
                ConcurrencyToken = Guid.NewGuid()
            };

            var request = new ArtimationHumanReviewRequestSnapshot(
                Guid.NewGuid(),
                Target,
                job.Id,
                Guid.NewGuid(),
                job.ExecutionId,
                assessmentId,
                "review-node",
                "r/review-" + Guid.NewGuid().ToString("N"),
                job.ExecutablePlanFingerprint,
                job.RuntimeContextFingerprint,
                new string('c', 64),
                Now.AddMinutes(1),
                Guid.NewGuid());

            Db.ArtimationJobs.Add(job);
            Db.ArtimationHumanReviewRequests.Add(
                ArtimationHumanReviewRecords.Create(request));

            if (decided)
            {
                var actor = new ArtimationActorContext(
                    User,
                    Target,
                    Target,
                    AccessPath.DirectMember.ToString(),
                    null,
                    null);

                var command = ArtimationHumanReviewRules.NormalizeCommand(
                    new ArtimationHumanReviewDecisionCommand(
                        request.ConcurrencyToken,
                        job.ConcurrencyToken,
                        "read-decision:" + request.Id.ToString("N"),
                        ArtimationHumanReviewDecisionKinds.Reject,
                        "Synthetic decided history for read projection validation."));

                var decision = ArtimationHumanReviewRules.PrepareDecision(
                    request,
                    command,
                    actor,
                    Now.AddMinutes(2),
                    Guid.NewGuid());

                Db.ArtimationHumanReviewDecisions.Add(
                    ArtimationHumanReviewRecords.Create(decision));
            }

            await Db.SaveChangesAsync();
            return request;
        }

        public static async Task<Fixture> CreateAsync()
        {
            var db = new TenantDbContext(
                new DbContextOptionsBuilder<TenantDbContext>()
                    .UseInMemoryDatabase(
                        "artimation-human-review-read-" + Guid.NewGuid())
                    .Options);

            var target = Guid.NewGuid();
            var user = Guid.NewGuid();
            var assessment = Guid.NewGuid();
            var security = new TestSecurityContext();
            var service = new ArtimationHumanReviewRuntimeTenantService(
                security,
                new NoopCapacity(),
                TimeProvider.System);

            var fixture = new Fixture
            {
                Db = db,
                Target = target,
                User = user,
                Assessment = assessment,
                Security = security,
                Service = service
            };

            var primary = await fixture.AddRequestAsync(
                assessment,
                decided: false);

            fixture.PrimaryRequest = primary;
            return fixture;
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}