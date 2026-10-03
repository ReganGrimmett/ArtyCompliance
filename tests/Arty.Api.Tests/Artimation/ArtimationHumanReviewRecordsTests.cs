using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationHumanReviewRecordsTests
{
    private static ArtimationHumanReviewRequestSnapshot Request() => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        null, "group", "r/n0", new string('a', 64), new string('b', 64), new string('c', 64),
        new DateTime(2026, 10, 2, 16, 0, 0, DateTimeKind.Utc), Guid.NewGuid());

    [Fact]
    public void Request_roundtrip_preserves_all_immutable_pins()
    {
        var request = Request();
        var entity = ArtimationHumanReviewRecords.Create(request);
        ArtimationHumanReviewRecords.Validate(entity);
        Assert.Equal(request, ArtimationHumanReviewRecords.Snapshot(entity));
    }

    [Fact]
    public void Request_target_and_frame_tampering_are_detected()
    {
        var entity = ArtimationHumanReviewRecords.Create(Request());
        entity.TargetOrganizationId = Guid.NewGuid();
        Assert.Throws<InvalidOperationException>(() => ArtimationHumanReviewRecords.Validate(entity));
        entity = ArtimationHumanReviewRecords.Create(Request());
        entity.FramePath = "r/n1";
        Assert.Throws<InvalidOperationException>(() => ArtimationHumanReviewRecords.Validate(entity));
    }

    [Fact]
    public void Decision_roundtrip_preserves_actor_and_exact_intent()
    {
        var request = Request();
        var actor = new ArtimationActorContext(Guid.NewGuid(), request.TargetOrganizationId,
            request.TargetOrganizationId, "DirectMember", null, null);
        var command = new ArtimationHumanReviewDecisionCommand(request.ConcurrencyToken,
            Guid.NewGuid(), "human-review:0001", "Reject", "The output contract remains unmet.");
        var decision = ArtimationHumanReviewRules.PrepareDecision(request, command, actor,
            request.RequestedAtUtc.AddMinutes(1), Guid.NewGuid());
        var entity = ArtimationHumanReviewRecords.Create(decision);
        ArtimationHumanReviewRecords.Validate(entity);
        Assert.Equal(decision, ArtimationHumanReviewRecords.Snapshot(entity));

        // STEP241D5ECVR2_REQUIRED_ACTOR_MAPPING_REGRESSION
        foreach (var invalidActor in new[]
        {
            actor with { UserId = null },
            actor with { UserId = Guid.Empty },
            actor with { ActorOrganizationId = Guid.Empty }
        })
        {
            var invalidDecision = decision with
            {
                Actor = invalidActor
            };

            Assert.Throws<ArtimationValidationException>(() =>
                ArtimationHumanReviewRecords.Create(invalidDecision));
        }
    }

    [Fact]
    public void Decision_rationale_and_actor_tampering_are_detected()
    {
        var request = Request();
        var actor = new ArtimationActorContext(Guid.NewGuid(), request.TargetOrganizationId,
            request.TargetOrganizationId, "DirectMember", null, null);
        var decision = ArtimationHumanReviewRules.PrepareDecision(request,
            new(request.ConcurrencyToken, Guid.NewGuid(), "human-review:0001", "Continue", "Proceed with warning."),
            actor, request.RequestedAtUtc, Guid.NewGuid());
        var entity = ArtimationHumanReviewRecords.Create(decision);
        entity.Reason = "Tampered";
        Assert.Throws<InvalidOperationException>(() => ArtimationHumanReviewRecords.Validate(entity));
        entity = ArtimationHumanReviewRecords.Create(decision);
        entity.UserId = Guid.NewGuid();
        Assert.Throws<InvalidOperationException>(() => ArtimationHumanReviewRecords.Validate(entity));
    }
}
