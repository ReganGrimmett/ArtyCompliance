using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationHumanReviewRulesTests
{
    private static readonly DateTime Now = new(2026, 10, 2, 16, 0, 0, DateTimeKind.Utc);
    private static ArtimationHumanReviewRequestSnapshot Request() => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        Guid.NewGuid(), "review-group", "r/n0", new string('a', 64), new string('b', 64),
        new string('c', 64), Now, Guid.NewGuid());
    private static ArtimationActorContext Actor(ArtimationHumanReviewRequestSnapshot request) =>
        new(Guid.NewGuid(), request.TargetOrganizationId, request.TargetOrganizationId,
            "DirectMember", null, null);
    private static ArtimationHumanReviewDecisionCommand Command(ArtimationHumanReviewRequestSnapshot request) =>
        new(request.ConcurrencyToken, Guid.NewGuid(), "review:decision:0001", "Continue", "Proceed without treating rejected outputs as valid.");

    [Fact]
    public void Request_seal_is_deterministic_and_bound_to_every_execution_pin()
    {
        var request = Request();
        var hash = ArtimationHumanReviewRules.RequestFingerprint(request);
        Assert.Equal(64, hash.Length);
        Assert.Equal(hash, ArtimationHumanReviewRules.RequestFingerprint(request));
        foreach (var changed in new[]
        {
            request with { Id = Guid.NewGuid() },
            request with { TargetOrganizationId = Guid.NewGuid() },
            request with { JobId = Guid.NewGuid() },
            request with { AttemptId = Guid.NewGuid() },
            request with { ExecutionId = Guid.NewGuid() },
            request with { AssessmentId = Guid.NewGuid() },
            request with { NodeId = "another" },
            request with { FramePath = "r/n1" },
            request with { ExecutablePlanFingerprint = new string('d', 64) },
            request with { RuntimeContextFingerprint = new string('d', 64) },
            request with { CauseFingerprint = new string('d', 64) },
            request with { RequestedAtUtc = Now.AddTicks(10) },
            request with { ConcurrencyToken = Guid.NewGuid() }
        })
            Assert.NotEqual(hash, ArtimationHumanReviewRules.RequestFingerprint(changed));
    }

    [Fact]
    public void Empty_identities_and_invalid_fingerprints_are_rejected()
    {
        var request = Request();
        foreach (var changed in new[]
        {
            request with { Id = Guid.Empty }, request with { TargetOrganizationId = Guid.Empty },
            request with { JobId = Guid.Empty }, request with { AttemptId = Guid.Empty },
            request with { ExecutionId = Guid.Empty }, request with { AssessmentId = Guid.Empty },
            request with { ConcurrencyToken = Guid.Empty },
            request with { ExecutablePlanFingerprint = "not-a-hash" },
            request with { RuntimeContextFingerprint = new string('g', 64) },
            request with { CauseFingerprint = "" }
        })
            Assert.Throws<ArtimationValidationException>(() => ArtimationHumanReviewRules.ValidateRequest(changed));
    }

    [Fact]
    public void Non_utc_clock_and_noncanonical_identity_are_rejected()
    {
        var request = Request();
        foreach (var changed in new[]
        {
            request with { RequestedAtUtc = DateTime.SpecifyKind(Now, DateTimeKind.Unspecified) },
            request with { NodeId = " padded " }, request with { NodeId = "" },
            request with { FramePath = " r/n0" }, request with { FramePath = "r/n0\n" }
        })
            Assert.Throws<ArtimationValidationException>(() => ArtimationHumanReviewRules.ValidateRequest(changed));
    }

    [Theory]
    [InlineData("Continue", "Continued")]
    [InlineData("Reject", "Rejected")]
    [InlineData("Cancel", "Cancelled")]
    public void Review_dispositions_are_not_job_or_evidence_success(string decision, string expected)
    {
        Assert.Equal(expected, ArtimationHumanReviewRules.StateFor(decision));
        Assert.NotEqual("Succeeded", ArtimationHumanReviewRules.StateFor(decision));
        Assert.Equal("Pending", ArtimationHumanReviewRules.StateFor(null));
    }

    [Theory]
    [InlineData("continue")]
    [InlineData("Approve")]
    [InlineData("Succeeded")]
    [InlineData(" Continue ")]
    [InlineData("")]
    [InlineData(null)]
    public void Unknown_or_noncanonical_decision_is_rejected(string? value) =>
        Assert.Throws<ArtimationValidationException>(() => ArtimationHumanReviewRules.RequireDecision(value));

    [Fact]
    public void Command_requires_both_tokens_and_an_idempotency_key()
    {
        var command = Command(Request());
        foreach (var invalid in new[]
        {
            command with { ExpectedReviewConcurrencyToken = Guid.Empty },
            command with { ExpectedJobConcurrencyToken = Guid.Empty },
            command with { IdempotencyKey = "short" },
            command with { IdempotencyKey = "not a valid key" }
        })
            Assert.Throws<ArtimationValidationException>(() => ArtimationHumanReviewRules.NormalizeCommand(invalid));
    }

    [Fact]
    public void Rationale_is_required_bounded_and_normalized_without_truncation()
    {
        Assert.Equal("Line one\nLine two", ArtimationHumanReviewRules.NormalizeReason(" Line one\r\nLine two "));
        Assert.Throws<ArtimationValidationException>(() => ArtimationHumanReviewRules.NormalizeReason(" "));
        Assert.Throws<ArtimationValidationException>(() => ArtimationHumanReviewRules.NormalizeReason(new string('x', 2001)));
        Assert.Throws<ArtimationValidationException>(() => ArtimationHumanReviewRules.NormalizeReason("text\0"));
    }

    [Fact]
    public void Decision_cannot_precede_review_or_use_wrong_review_token()
    {
        var request = Request(); var actor = Actor(request); var command = Command(request);
        Assert.Throws<ArtimationValidationException>(() => ArtimationHumanReviewRules.PrepareDecision(
            request, command, actor, Now.AddTicks(-1), Guid.NewGuid()));
        Assert.Throws<ArtimationValidationException>(() => ArtimationHumanReviewRules.PrepareDecision(
            request, command with { ExpectedReviewConcurrencyToken = Guid.NewGuid() }, actor, Now, Guid.NewGuid()));
    }

    [Fact]
    public void Exact_replay_requires_identical_intent_actor_and_original_tokens()
    {
        var request = Request(); var actor = Actor(request); var command = Command(request);
        var decision = ArtimationHumanReviewRules.PrepareDecision(request, command, actor, Now, Guid.NewGuid());
        Assert.True(ArtimationHumanReviewRules.IsExactReplay(request, decision, command, actor));
        foreach (var different in new[]
        {
            command with { Decision = "Reject" }, command with { Reason = "Changed reason" },
            command with { IdempotencyKey = "review:decision:0002" },
            command with { ExpectedJobConcurrencyToken = Guid.NewGuid() },
            command with { ExpectedReviewConcurrencyToken = Guid.NewGuid() }
        })
            Assert.False(ArtimationHumanReviewRules.IsExactReplay(request, decision, different, actor));
        Assert.False(ArtimationHumanReviewRules.IsExactReplay(request, decision, command,
            actor with { UserId = Guid.NewGuid() }));

        // STEP241D5ECVR2_REQUIRED_ACTOR_REGRESSION
        foreach (var invalidActor in new[]
        {
            actor with { UserId = null },
            actor with { UserId = Guid.Empty },
            actor with { ActorOrganizationId = Guid.Empty }
        })
        {

            Assert.Throws<ArtimationValidationException>(() =>
                ArtimationHumanReviewRules.PrepareDecision(
                    request, command, invalidActor, Now, Guid.NewGuid()));

            Assert.Throws<ArtimationValidationException>(() =>
                ArtimationHumanReviewRules.ValidateDecision(
                    decision with { Actor = invalidActor }));

            Assert.Throws<ArtimationValidationException>(() =>
                ArtimationHumanReviewRules.IsExactReplay(
                    request, decision, command, invalidActor));
        }
    }

    [Fact]
    public void Decision_seal_detects_tampered_rationale_actor_and_timestamp()
    {
        var request = Request(); var actor = Actor(request);
        var decision = ArtimationHumanReviewRules.PrepareDecision(request, Command(request), actor, Now, Guid.NewGuid());
        var hash = ArtimationHumanReviewRules.DecisionFingerprint(decision);
        Assert.NotEqual(hash, ArtimationHumanReviewRules.DecisionFingerprint(decision with { Reason = "Changed" }));
        Assert.NotEqual(hash, ArtimationHumanReviewRules.DecisionFingerprint(decision with { Actor = actor with { UserId = Guid.NewGuid() } }));
        Assert.NotEqual(hash, ArtimationHumanReviewRules.DecisionFingerprint(decision with { DecidedAtUtc = Now.AddTicks(10) }));
    }

    [Fact]
    public void Timestamp_precision_is_explicit_and_stable_after_database_roundtrip()
    {
        var time = Now.AddTicks(19);
        Assert.Equal(Now.AddTicks(10), ArtimationHumanReviewRules.NormalizeTimestamp(time));
        Assert.Throws<ArtimationValidationException>(() => ArtimationHumanReviewRules.ValidateRequest(
            Request() with { RequestedAtUtc = time }));
    }

    [Fact]
    public void Decision_contracts_have_no_execution_or_evidence_payload_fields()
    {
        var forbidden = new[] { "OutputsJson", "InputsJson", "LeaseToken", "CredentialReference", "EvidenceApproved", "InitialVariablesJson" };
        foreach (var type in new[]
        {
            typeof(ArtimationHumanReviewDecisionCommand), typeof(ArtimationHumanReviewDecisionSnapshot)
        })
            foreach (var property in forbidden)
                Assert.Null(type.GetProperty(property));
    }
}
