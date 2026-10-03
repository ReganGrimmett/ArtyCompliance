using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Arty.Application.Artimation.Workflow;

/// <summary>
/// Finite expression grammar: JSON scalar literals, scoped references,
/// comparisons, boolean operators, parentheses, exists(ref), count(value).
/// No reflection, invocation of user code, interpolation, or JavaScript.
/// </summary>
public static class ArtimationBoundedExpression
{
    public static JsonElement Evaluate(
        string expression, Func<string, JsonElement> resolveReference)
    {
        ArgumentNullException.ThrowIfNull(resolveReference);
        return Parse(expression).Evaluate(resolveReference);
    }

    public static IReadOnlyList<string> References(string expression) =>
        Parse(expression).References().Distinct(StringComparer.Ordinal).ToArray();

    public static void Validate(string expression) => _ = Parse(expression);

    public static bool Boolean(JsonElement value)
    {
        if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw ArtimationSchedulingErrors.Invalid("expression.boolean",
                "A condition must evaluate to a boolean, without coercion.");
        return value.GetBoolean();
    }

    private static Node Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 4000)
            throw Error("Expression is missing or exceeds 4000 characters.");
        return new Parser(text).Parse();
    }

    private static ArtimationValidationException Error(string message) =>
        ArtimationSchedulingErrors.Invalid("expression.invalid", message);

    private abstract record Node
    {
        internal abstract JsonElement Evaluate(Func<string, JsonElement> resolve);
        internal abstract IEnumerable<string> References();
    }

    private sealed record Literal(JsonElement Value) : Node
    {
        internal override JsonElement Evaluate(Func<string, JsonElement> resolve) => Value.Clone();
        internal override IEnumerable<string> References() => Array.Empty<string>();
    }

    private sealed record Reference(string Path) : Node
    {
        internal override JsonElement Evaluate(Func<string, JsonElement> resolve) => resolve(Path).Clone();
        internal override IEnumerable<string> References() => new[] { Path };
    }

    private sealed record Unary(string Operator, Node Operand) : Node
    {
        internal override JsonElement Evaluate(Func<string, JsonElement> resolve)
        {
            if (Operator == "exists")
            {
                try { return JsonSerializer.SerializeToElement(
                    Operand.Evaluate(resolve).ValueKind != JsonValueKind.Null); }
                catch (ArtimationValidationException ex)
                    when (ex.Code == "artimation.schedule.reference.missing")
                { return JsonSerializer.SerializeToElement(false); }
            }
            var value = Operand.Evaluate(resolve);
            if (Operator == "!") return JsonSerializer.SerializeToElement(!Boolean(value));
            if (Operator == "count")
            {
                var count = value.ValueKind switch
                {
                    JsonValueKind.Array => value.GetArrayLength(),
                    JsonValueKind.Object => value.EnumerateObject().Count(),
                    JsonValueKind.String => value.GetString()!.Length,
                    _ => throw Error("count requires an array, object, or string.")
                };
                return JsonSerializer.SerializeToElement(count);
            }
            throw Error("Unsupported unary operator.");
        }
        internal override IEnumerable<string> References() => Operand.References();
    }

    private sealed record Binary(string Operator, Node Left, Node Right) : Node
    {
        internal override JsonElement Evaluate(Func<string, JsonElement> resolve)
        {
            var left = Left.Evaluate(resolve);
            if (Operator == "&&")
                return JsonSerializer.SerializeToElement(Boolean(left) && Boolean(Right.Evaluate(resolve)));
            if (Operator == "||")
                return JsonSerializer.SerializeToElement(Boolean(left) || Boolean(Right.Evaluate(resolve)));
            var right = Right.Evaluate(resolve);
            bool result;
            if (Operator is "==" or "!=")
            {
                result = Equal(left, right);
                if (Operator == "!=") result = !result;
            }
            else
            {
                if (left.ValueKind != JsonValueKind.Number || right.ValueKind != JsonValueKind.Number ||
                    !left.TryGetDecimal(out var l) || !right.TryGetDecimal(out var r))
                    throw Error("Ordered comparison requires bounded decimal numbers.");
                result = Operator switch
                {
                    ">" => l > r, ">=" => l >= r, "<" => l < r, "<=" => l <= r,
                    _ => throw Error("Unsupported comparison.")
                };
            }
            return JsonSerializer.SerializeToElement(result);
        }
        internal override IEnumerable<string> References() => Left.References().Concat(Right.References());
    }

    internal static bool Equal(JsonElement left, JsonElement right)
    {
        if (left.ValueKind == JsonValueKind.Number && right.ValueKind == JsonValueKind.Number)
        {
            if (!left.TryGetDecimal(out var l) || !right.TryGetDecimal(out var r))
                throw Error("Numeric literal is outside the decimal range.");
            return l == r;
        }
        if (left.ValueKind != right.ValueKind) return false;
        return left.ValueKind switch
        {
            JsonValueKind.String => string.Equals(left.GetString(), right.GetString(), StringComparison.Ordinal),
            JsonValueKind.Null => true,
            JsonValueKind.True or JsonValueKind.False => left.GetBoolean() == right.GetBoolean(),
            _ => throw Error("Equality comparison requires scalar values.")
        };
    }

    private sealed class Parser
    {
        private static readonly Regex Tokens = new(
            """\G\s*(?:(?<string>"(?:[^"\\\x00-\x1F]|\\["\\/bfnrt]|\\u[0-9A-Fa-f]{4})*")|(?<number>-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?)|(?<word>[A-Za-z_][A-Za-z0-9_.-]*)|(?<operator>==|!=|>=|<=|&&|\|\||[()!<>]))""",
            RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
        private readonly List<(string Kind, string Text)> _tokens = new();
        private int _position;
        private int _depth;
        internal Parser(string text)
        {
            var offset = 0;
            while (offset < text.Length)
            {
                if (string.IsNullOrWhiteSpace(text[offset..])) break;
                var match = Tokens.Match(text, offset);
                if (!match.Success || match.Index != offset || _tokens.Count >= 256)
                    throw Error("Expression contains unsupported syntax or too many tokens.");
                var kind = new[] { "string", "number", "word", "operator" }
                    .Single(value => match.Groups[value].Success);
                _tokens.Add((kind, match.Groups[kind].Value));
                offset += match.Length;
            }
            _tokens.Add(("end", string.Empty));
        }
        internal Node Parse()
        {
            var result = Or();
            if (_tokens[_position].Kind != "end")
                throw Error("Unexpected trailing expression syntax.");
            return result;
        }
        private string Current => _tokens[_position].Text;
        private bool Take(string value)
        {
            if (Current != value) return false;
            _position++; return true;
        }
        private Node Or()
        {
            var node = And();
            while (Take("||")) node = new Binary("||", node, And());
            return node;
        }
        private Node And()
        {
            var node = Compare();
            while (Take("&&")) node = new Binary("&&", node, Compare());
            return node;
        }
        private Node Compare()
        {
            var node = Atom();
            if (Current is "==" or "!=" or ">" or ">=" or "<" or "<=")
            {
                var op = Current; _position++;
                node = new Binary(op, node, Atom());
            }
            return node;
        }
        private Node Atom()
        {
            if (++_depth > 16) throw Error("Expression nesting exceeds 16.");
            try
            {
                if (Take("!")) return new Unary("!", Atom());
                if (Take("("))
                {
                    var inner = Or();
                    if (!Take(")")) throw Error("Missing closing parenthesis.");
                    return inner;
                }
                var token = _tokens[_position++];
                if (token.Kind is "string" or "number" ||
                    (token.Kind == "word" && token.Text is "true" or "false" or "null"))
                {
                    try
                    {
                        using var document = JsonDocument.Parse(token.Text);
                        var value = document.RootElement.Clone();
                        if (value.ValueKind == JsonValueKind.Number && !value.TryGetDecimal(out _))
                            throw Error("Numeric literal is outside the decimal range.");
                        return new Literal(value);
                    }
                    catch (JsonException) { throw Error("Invalid JSON scalar literal."); }
                }
                if (token.Kind == "word" && token.Text is "exists" or "count")
                {
                    if (!Take("(")) throw Error("Bounded function requires parentheses.");
                    var argument = Or();
                    if (!Take(")")) throw Error("Missing function closing parenthesis.");
                    if (token.Text == "exists" && argument is not Reference)
                        throw Error("exists accepts exactly one scoped reference.");
                    return new Unary(token.Text, argument);
                }
                if (token.Kind == "word" &&
                    (token.Text.StartsWith("variables.", StringComparison.Ordinal) ||
                     token.Text.StartsWith("outputs.", StringComparison.Ordinal) ||
                     token.Text.StartsWith("locals.", StringComparison.Ordinal)) &&
                    !token.Text.EndsWith(".", StringComparison.Ordinal) &&
                    !token.Text.Contains("..", StringComparison.Ordinal))
                    return new Reference(token.Text);
                throw Error("Only literals, scoped references, and bounded operators are allowed.");
            }
            finally { _depth--; }
        }
    }
}
