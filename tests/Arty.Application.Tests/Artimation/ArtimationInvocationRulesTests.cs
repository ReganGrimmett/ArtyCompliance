using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationInvocationRulesTests
{
    [Fact]
    public void Frame_path_is_preserved_without_silent_normalization() =>
        Assert.Equal("root/branch[2]/retry[1]", ArtimationInvocationRules.NormalizeFramePath("root/branch[2]/retry[1]"));

    [Fact]
    public void Traversal_frame_is_rejected() =>
        Assert.Equal("artimation.invocation.frame.invalid",
            Assert.Throws<ArtimationValidationException>(() =>
                ArtimationInvocationRules.NormalizeFramePath("root/../other")).Code);

    [Fact]
    public void Whitespace_frame_is_rejected() =>
        Assert.Throws<ArtimationValidationException>(() => ArtimationInvocationRules.NormalizeFramePath(" root"));

    [Fact]
    public void Oversized_frame_is_rejected() =>
        Assert.Throws<ArtimationValidationException>(() => ArtimationInvocationRules.NormalizeFramePath(new string('a', 513)));

    [Fact]
    public void Invocation_identity_is_deterministic_and_target_job_scoped()
    {
        var job = Guid.NewGuid();
        var key = ArtimationInvocationRules.InvocationKey(job, new string('a', 64), "root");
        Assert.Equal(key, ArtimationInvocationRules.InvocationKey(job, new string('a', 64), "root"));
        Assert.NotEqual(key, ArtimationInvocationRules.InvocationKey(Guid.NewGuid(), new string('a', 64), "root"));
        Assert.NotEqual(key, ArtimationInvocationRules.InvocationKey(job, new string('b', 64), "root"));
    }

    [Fact]
    public void Payload_order_is_canonicalized() =>
        Assert.Equal("""{"a":1,"b":2}""",
            ArtimationInvocationRules.CanonicalObject("""{"b":2,"a":1}""", 65536));

    [Fact]
    public void Duplicate_json_properties_are_rejected() =>
        Assert.Equal("artimation.invocation.payload.duplicate_property",
            Assert.Throws<ArtimationValidationException>(() =>
                ArtimationInvocationRules.CanonicalObject("""{"a":1,"a":2}""", 65536)).Code);

    [Fact]
    public void Nested_lease_or_credential_material_is_rejected() =>
        Assert.Equal("artimation.invocation.payload.sensitive",
            Assert.Throws<ArtimationValidationException>(() =>
                ArtimationInvocationRules.CanonicalObject(
                    """{"rows":[{"access_token":"not-for-the-journal"}]}""", 65536)).Code);

    [Fact]
    public void Non_secret_legacy_property_name_is_not_misclassified() =>
        Assert.Equal("""{"tokenBehavior":"opaque"}""",
            ArtimationInvocationRules.CanonicalObject("""{"tokenBehavior":"opaque"}""", 65536));

    [Fact]
    public void Byte_limit_is_checked_before_parsing()
    {
        var payload = JsonSerializer.Serialize(new { value = new string('x', 600) });
        Assert.Equal("artimation.invocation.payload.limit",
            Assert.Throws<ArtimationValidationException>(() =>
                ArtimationInvocationRules.CanonicalObject(payload, 256)).Code);
    }

    [Fact]
    public void Failure_codes_are_not_free_form_log_payloads() =>
        Assert.Throws<ArtimationValidationException>(() =>
            ArtimationInvocationRules.NormalizeFailureCode("Bearer do-not-store-this"));

    [Fact]
    public void Outcome_hash_includes_success_and_normalized_failure_identity()
    {
        var a = ArtimationInvocationRules.OutcomeFingerprint(true, "{}", null, null);
        var b = ArtimationInvocationRules.OutcomeFingerprint(false, "{}", "failure", null);
        Assert.NotEqual(a, b);
        Assert.Equal(b, ArtimationInvocationRules.OutcomeFingerprint(false, "{}", "failure", null));
    }
}
