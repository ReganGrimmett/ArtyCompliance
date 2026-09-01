using Arty.Application.Evidence;
using Arty.Application.Evidence.Authorization;
using Arty.Application.Evidence.Contracts;
using Xunit;

namespace Arty.Application.Tests.Evidence;

public sealed class EvidenceWorkspaceReadServiceTests
{
    [Fact]
    public async Task Returns_projection_for_target_organization()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var reader =
            new StubProjectionReader(
                new EvidenceWorkspaceReadModel
                {
                    OrganizationId =
                        targetOrganizationId,

                    TotalEvidenceItems =
                        10,

                    ApprovedEvidenceItems =
                        6,

                    PendingReviewItems =
                        3,

                    MissingEvidenceItems =
                        1,

                    EvidenceHealthPercent =
                        60,

                    GeneratedAtUtc =
                        DateTime.UtcNow
                });

        var service =
            CreateService(
                reader);

        var result =
            await service.GetAsync(
                new GetEvidenceWorkspaceRequest
                {
                    ActorOrganizationId =
                        Guid.NewGuid(),

                    TargetOrganizationId =
                        targetOrganizationId,

                    IsProviderAccess =
                        true
                },
                CancellationToken.None);

        Assert.Equal(
            targetOrganizationId,
            result.OrganizationId);

        Assert.Equal(
            10,
            result.TotalEvidenceItems);

        Assert.Equal(
            6,
            result.ApprovedEvidenceItems);

        Assert.Equal(
            3,
            result.PendingReviewItems);

        Assert.Equal(
            1,
            result.MissingEvidenceItems);

        Assert.Equal(
            60,
            result.EvidenceHealthPercent);

        Assert.Equal(
            targetOrganizationId,
            reader.LastTargetOrganizationId);
    }

    [Fact]
    public async Task Rejects_missing_actor_context_before_projection()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var reader =
            new StubProjectionReader(
                EmptyProjection(
                    targetOrganizationId));

        var service =
            CreateService(
                reader);

        await Assert.ThrowsAsync<
            UnauthorizedAccessException>(
            async () =>
                await service.GetAsync(
                    new GetEvidenceWorkspaceRequest
                    {
                        ActorOrganizationId =
                            Guid.Empty,

                        TargetOrganizationId =
                            targetOrganizationId,

                        IsProviderAccess =
                            false
                    },
                    CancellationToken.None));

        Assert.False(
            reader.WasCalled);
    }

    [Fact]
    public async Task Provider_access_does_not_change_target_scope()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var reader =
            new StubProjectionReader(
                EmptyProjection(
                    targetOrganizationId));

        var service =
            CreateService(
                reader);

        var result =
            await service.GetAsync(
                new GetEvidenceWorkspaceRequest
                {
                    ActorOrganizationId =
                        Guid.NewGuid(),

                    TargetOrganizationId =
                        targetOrganizationId,

                    IsProviderAccess =
                        true
                },
                CancellationToken.None);

        Assert.Equal(
            targetOrganizationId,
            result.OrganizationId);

        Assert.Equal(
            targetOrganizationId,
            reader.LastTargetOrganizationId);
    }

    [Fact]
    public async Task Rejects_projection_that_escapes_target_scope()
    {
        var requestedOrganizationId =
            Guid.NewGuid();

        var reader =
            new StubProjectionReader(
                EmptyProjection(
                    Guid.NewGuid()));

        var service =
            CreateService(
                reader);

        await Assert.ThrowsAsync<
            InvalidOperationException>(
            async () =>
                await service.GetAsync(
                    new GetEvidenceWorkspaceRequest
                    {
                        ActorOrganizationId =
                            Guid.NewGuid(),

                        TargetOrganizationId =
                            requestedOrganizationId,

                        IsProviderAccess =
                            true
                    },
                    CancellationToken.None));
    }

    private static EvidenceWorkspaceReadService
        CreateService(
            IEvidenceWorkspaceProjectionReader reader)
    {
        return new EvidenceWorkspaceReadService(
            new EvidenceAccessGuard(),
            reader);
    }

    private static EvidenceWorkspaceReadModel
        EmptyProjection(
            Guid organizationId)
    {
        return new EvidenceWorkspaceReadModel
        {
            OrganizationId =
                organizationId,

            TotalEvidenceItems =
                0,

            ApprovedEvidenceItems =
                0,

            PendingReviewItems =
                0,

            MissingEvidenceItems =
                0,

            EvidenceHealthPercent =
                0,

            GeneratedAtUtc =
                DateTime.UtcNow
        };
    }

    private sealed class StubProjectionReader :
        IEvidenceWorkspaceProjectionReader
    {
        private readonly EvidenceWorkspaceReadModel
            _result;

        public StubProjectionReader(
            EvidenceWorkspaceReadModel result)
        {
            _result =
                result;
        }

        public bool WasCalled { get; private set; }

        public Guid? LastTargetOrganizationId
        {
            get;
            private set;
        }

        public Task<EvidenceWorkspaceReadModel>
            ReadAsync(
                Guid targetOrganizationId,
                CancellationToken cancellationToken)
        {
            WasCalled =
                true;

            LastTargetOrganizationId =
                targetOrganizationId;

            return Task.FromResult(
                _result);
        }
    }
}