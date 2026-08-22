using Arty.Application.Productivity;

namespace Arty.Api.Tests.Step180;

public sealed class Step180RulesTests
{
    [Fact]
    public void Organization_scope_key_is_stable()
    {
        Assert.Equal(
            "organization",
            Step180Rules.ScopeKey(null));
    }

    [Fact]
    public void Assessment_scope_key_contains_stable_id()
    {
        var id =
            Guid.Parse(
                "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

        Assert.Equal(
            "assessment:aaaaaaaabbbbccccddddeeeeeeeeeeee",
            Step180Rules.ScopeKey(id));
    }

    [Fact]
    public void Search_query_is_trimmed()
    {
        Assert.Equal(
            "CMMC",
            Step180Rules.NormalizeSearchQuery(
                "  CMMC  "));
    }

    [Fact]
    public void Search_query_rejects_single_character()
    {
        Assert.Throws<ArgumentException>(
            () =>
                Step180Rules.NormalizeSearchQuery(
                    "x"));
    }

    [Fact]
    public void Take_is_bounded_low()
    {
        Assert.Equal(
            1,
            Step180Rules.BoundedTake(0));
    }

    [Fact]
    public void Take_is_bounded_high()
    {
        Assert.Equal(
            100,
            Step180Rules.BoundedTake(999));
    }

    [Fact]
    public void Json_is_canonicalized_by_property_name()
    {
        Assert.Equal(
            """{"a":1,"b":2}""",
            Step180Rules.CanonicalizeJson(
                """{"b":2,"a":1}"""));
    }

    [Fact]
    public void Sha256_is_deterministic()
    {
        var bytes =
            System.Text.Encoding.UTF8
                .GetBytes("arty");

        Assert.Equal(
            Step180Rules.Sha256Hex(bytes),
            Step180Rules.Sha256Hex(bytes));
    }

    [Fact]
    public void Csv_escape_quotes_delimited_values()
    {
        Assert.Equal(
            "\"one,two\"",
            Step180Rules.CsvEscape(
                "one,two"));
    }

    [Fact]
    public void Item_type_validation_is_case_insensitive()
    {
        Assert.Equal(
            "Assessment",
            Step180Rules.NormalizeItemType(
                "assessment"));
    }
}