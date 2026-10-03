using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Xunit;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationBoundedExpressionTests
{
    [Fact]
    public void Scalars_and_boolean_precedence_are_supported()
    {
        Assert.True(Evaluate("true || false && false").GetBoolean());
        Assert.False(Evaluate("(true || false) && false").GetBoolean());
    }

    [Fact]
    public void Ordered_comparison_uses_decimal_numbers()
    {
        Assert.True(Evaluate("2.5 >= 2 && 2.5 < 3").GetBoolean());
    }

    [Fact]
    public void Equality_does_not_coerce_strings_to_numbers()
    {
        Assert.False(Evaluate("\"1\" == 1").GetBoolean());
        Assert.True(Evaluate("1 == 1.0").GetBoolean());
    }

    [Fact]
    public void References_are_resolved_through_the_supplied_scope_only()
    {
        var value = ArtimationBoundedExpression.Evaluate("variables.enabled && outputs.a.result == 3",
            path => JsonSerializer.SerializeToElement<object>(path == "variables.enabled" ? true : 3));
        Assert.True(value.GetBoolean());
    }

    [Fact]
    public void Boolean_short_circuit_does_not_read_an_unselected_reference()
    {
        var result = ArtimationBoundedExpression.Evaluate("false && outputs.absent",
            _ => throw new InvalidOperationException("Must not read."));
        Assert.False(result.GetBoolean());
    }

    [Fact]
    public void Exists_handles_a_missing_scoped_reference()
    {
        var result = ArtimationBoundedExpression.Evaluate("exists(outputs.a)",
            _ => throw new ArtimationValidationException("artimation.schedule.reference.missing", "Unavailable."));
        Assert.False(result.GetBoolean());
    }

    [Fact]
    public void Count_supports_bounded_collections()
    {
        var result = ArtimationBoundedExpression.Evaluate("count(variables.items) == 2",
            _ => JsonSerializer.SerializeToElement(new[] { 1, 2 }));
        Assert.True(result.GetBoolean());
    }

    [Fact]
    public void Arbitrary_calls_and_member_invocation_are_rejected()
    {
        Assert.Throws<ArtimationValidationException>(() => Evaluate("System.IO.File.ReadAllText(\"x\")"));
        Assert.Throws<ArtimationValidationException>(() => Evaluate("variables.x.GetType()"));
    }

    [Fact]
    public void Expression_length_is_bounded()
    {
        Assert.Throws<ArtimationValidationException>(() => ArtimationBoundedExpression.Validate(new string('x', 4001)));
    }

    [Fact]
    public void Expression_nesting_is_bounded()
    {
        Assert.Throws<ArtimationValidationException>(() =>
            ArtimationBoundedExpression.Validate(new string('(', 17) + "true" + new string(')', 17)));
    }

    [Fact]
    public void Conditions_do_not_accept_truthy_nonboolean_values()
    {
        Assert.Throws<ArtimationValidationException>(() => ArtimationBoundedExpression.Boolean(Evaluate("1")));
    }

    [Fact]
    public void Escaped_json_strings_are_supported_without_interpolation()
    {
        Assert.Equal("a\"b", Evaluate("\"a\\\"b\"").GetString());
        Assert.Equal(new[] { "variables.a", "outputs.b.result" },
            ArtimationBoundedExpression.References("variables.a != null && outputs.b.result == true"));
    }

    private static JsonElement Evaluate(string expression) =>
        ArtimationBoundedExpression.Evaluate(expression,
            _ => throw new ArtimationValidationException("artimation.schedule.reference.missing", "Unavailable."));
}
