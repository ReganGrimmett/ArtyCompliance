namespace Arty.Application.Artimation.Workflow;

public static class ArtimationWorkflowNodeTypes
{
    public const string Action = "action";
    public const string Sequence = "sequence";
    public const string Condition = "condition";
    public const string Switch = "switch";
    public const string Validation = "validation";
    public const string Retry = "retry";
    public const string AttemptGroup = "attempt-group";
    public const string Fallback = "fallback";
    public const string ForEach = "for-each";
    public const string RepeatUntil = "repeat-until";
    public const string Parallel = "parallel";
    public const string Join = "join";
    public const string Legacy = "legacy";

    public static IReadOnlySet<string> Authored { get; } =
        new HashSet<string>(
            new[]
            {
                Action,
                Sequence,
                Condition,
                Switch,
                Validation,
                Retry,
                AttemptGroup,
                Fallback,
                ForEach,
                RepeatUntil,
                Parallel,
                Join
            },
            StringComparer.Ordinal);

    public static IReadOnlySet<string> Executable { get; } =
        new HashSet<string>(
            Authored.Append(
                Legacy),
            StringComparer.Ordinal);
}

public static class ArtimationWorkflowFailureBehaviors
{
    public const string Stop = "Stop";
    public const string Continue = "Continue";
    public const string Fallback = "Fallback";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Stop,
                Continue,
                Fallback
            },
            StringComparer.Ordinal);
}

public static class ArtimationWorkflowValueTypes
{
    public const string String = "string";
    public const string Number = "number";
    public const string Boolean = "boolean";
    public const string Json = "json";
    public const string File = "file";
    public const string Screenshot = "screenshot";
    public const string Table = "table";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                String,
                Number,
                Boolean,
                Json,
                File,
                Screenshot,
                Table
            },
            StringComparer.Ordinal);
}

public static class ArtimationWorkflowLimits
{
    public const int MaxNodes = 500;
    public const int MaxVariables = 100;
    public const int MaxOutputs = 100;
    public const int MaxGraphDepth = 64;

    public const int MaxRetryAttempts = 5;
    public const int MaxRetryBaseDelaySeconds = 300;

    public const int MaxAttemptsPerGroup = 10;
    public const int MaxFallbacks = 10;

    public const int MaxForEachItems = 1000;
    public const int MaxRepeatIterations = 50;

    public const int MaxParallelBranches = 32;
    public const int MaxDegreeOfParallelism = 8;

    public const int MaxSwitchCases = 50;
    public const int MaxSequenceChildren = 100;
}