using System.Text.RegularExpressions;
using Arty.Application.Technologies;
using Arty.Domain.Security;

namespace Arty.Application.Artimation.Orchestration;

public static class ArtimationJobStates
{
    public const string Queued = "Queued";
    public const string Dispatching = "Dispatching";
    public const string Running = "Running";
    public const string ReviewPending = "ReviewPending";
    public const string Succeeded = "Succeeded";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";
    public const string TimedOut = "TimedOut";

    public static IReadOnlySet<string> Terminal { get; } =
        new HashSet<string>(
            new[]
            {
                Succeeded,
                Failed,
                Cancelled,
                TimedOut
            },
            StringComparer.Ordinal);

    public static bool IsTerminal(
        string? state) =>
        !string.IsNullOrWhiteSpace(state) &&
        Terminal.Contains(state);
}

public static class ArtimationAttemptStates
{
    public const string Dispatching = "Dispatching";
    public const string Running = "Running";
    public const string ReviewPending = "ReviewPending";
    public const string Succeeded = "Succeeded";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";
    public const string TimedOut = "TimedOut";
    public const string LeaseLost = "LeaseLost";

    public static IReadOnlySet<string> Terminal { get; } =
        new HashSet<string>(
            new[]
            {
                Succeeded,
                Failed,
                Cancelled,
                TimedOut,
                LeaseLost,
                ReviewPending
            },
            StringComparer.Ordinal);
}

public static class ArtimationRunnerScopes
{
    public const string Hosted = "Hosted";
    public const string Organization = "Organization";
    public const string Provider = "Provider";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Hosted,
                Organization,
                Provider
            },
            StringComparer.Ordinal);
}

public static class ArtimationProtocol
{
    public const int CurrentVersion = 1;
    public const int MaximumApplicationVersionLength = 128;
}

public sealed record ArtimationJobPolicy(
    int MaxAttempts,
    int RetryBaseDelaySeconds,
    int TimeoutSeconds);

public sealed record ArtimationRunnerRegistrationDraft(
    Guid RunnerInstanceId,
    string RunnerType,
    string ScopeType,
    Guid? ScopeOrganizationId,
    IReadOnlyList<string> AllowedCloudEnvironments,
    string ApplicationVersion,
    string BuildSha256,
    int ProtocolVersion,
    int MaxConcurrentJobs);

public sealed record ArtimationRunnerDescriptor(
    Guid Id,
    Guid RunnerInstanceId,
    string RunnerType,
    string ScopeType,
    Guid? ScopeOrganizationId,
    IReadOnlyList<string> AllowedCloudEnvironments,
    string ApplicationVersion,
    string BuildSha256,
    int ProtocolVersion,
    int MaxConcurrentJobs,
    bool IsEnabled,
    DateTime LastHeartbeatAtUtc,
    Guid ConcurrencyToken);

public sealed record ArtimationDispatchLease(
    Guid JobId,
    Guid AttemptId,
    int AttemptNumber,
    Guid ExecutionBindingId,
    Guid ExecutionId,
    Guid CorrelationId,
    Guid ActorOrganizationId,
    Guid TargetOrganizationId,
    string AccessPath,
    Guid? AccessGrantId,
    Guid? AssessmentId,
    Guid? FrameworkId,
    Guid? FrameworkVersionId,
    Guid ArtifactDefinitionId,
    Guid ArtifactDefinitionVersionId,
    string ArtifactDefinitionFingerprint,
    string ArtifactMappingFingerprint,
    Guid ArtimationDefinitionId,
    Guid ArtimationVersionId,
    string RecipeFingerprint,
    string RecipeSourceType,
    Guid? RecipeOwnerOrganizationId,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string ConnectionFingerprint,
    string DestinationProfileFingerprint,
    string CloudEnvironment,
    Guid RunnerInstanceId,
    string RunnerType,
    string RunnerApplicationVersion,
    string RunnerBuildSha256,
    Guid LeaseToken,
    DateTime LeaseExpiresAtUtc,
    int TimeoutSeconds)
{
    public int? ExecutablePlanSchemaVersion
    {
        get;
        init;
    }

    public string? ExecutablePlanJson
    {
        get;
        init;
    }

    public string? ExecutablePlanFingerprint
    {
        get;
        init;
    }

    public string? WorkflowCompatibilityMode
    {
        get;
        init;
    }
}

public sealed record ArtimationDispatchControl(
    Guid JobId,
    Guid AttemptId,
    string JobState,
    string AttemptState,
    bool CancellationRequested,
    DateTime LeaseExpiresAtUtc);

public sealed record ArtimationAttemptCompletion(
    bool Succeeded,
    bool Retryable,
    string? FailureCode,
    string? FailureMessage);

public static class ArtimationOrchestrationRules
{
    private static readonly Regex
        IdempotencyKeyPattern =
            new(
                "^[A-Za-z0-9][A-Za-z0-9._:-]{7,127}$",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    private static readonly Regex
        BearerPattern =
            new(
                @"(?i)\bBearer\s+[A-Za-z0-9\-._~+/]+=*",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    private static readonly Regex
        SensitiveAssignmentPattern =
            new(
                @"(?i)\b(password|client_secret|access_token|refresh_token)\s*[:=]\s*[^;\s,]+",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    public static string NormalizeIdempotencyKey(
        string value)
    {
        if (
            string.IsNullOrWhiteSpace(value) ||
            !IdempotencyKeyPattern.IsMatch(
                value.Trim()))
        {
            throw new ArgumentException(
                "Artimation idempotency key must be 8-128 characters and use only letters, digits, period, underscore, colon, or hyphen.",
                nameof(value));
        }

        return value.Trim();
    }

    public static ArtimationJobPolicy NormalizePolicy(
        string runnerType,
        int? maxAttempts,
        int? retryBaseDelaySeconds,
        int? timeoutSeconds)
    {
        if (
            !ArtimationRunnerTypes.All.Contains(
                runnerType))
        {
            throw new ArgumentException(
                $"Unsupported Artimation runner type '{runnerType}'.",
                nameof(runnerType));
        }

        var attempts =
            maxAttempts ?? 3;

        if (
            attempts < 1 ||
            attempts > 5)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxAttempts),
                "Artimation jobs support 1-5 attempts.");
        }

        var retryDelay =
            retryBaseDelaySeconds ?? 30;

        if (
            retryDelay < 5 ||
            retryDelay > 300)
        {
            throw new ArgumentOutOfRangeException(
                nameof(retryBaseDelaySeconds),
                "Retry base delay must be 5-300 seconds.");
        }

        var timeout =
            timeoutSeconds ?? (runnerType == ArtimationRunnerTypes.Web ? 600 : 120);

        if (
            timeout < 5 ||
            timeout > 600)
        {
            throw new ArgumentOutOfRangeException(
                nameof(timeoutSeconds),
                "Artimation execution timeout must be 5-600 seconds.");
        }

        return new ArtimationJobPolicy(
            attempts,
            retryDelay,
            timeout);
    }

    public static TimeSpan CalculateRetryDelay(
        int baseDelaySeconds,
        int completedAttemptNumber)
    {
        if (baseDelaySeconds < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(baseDelaySeconds));
        }

        if (completedAttemptNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(completedAttemptNumber));
        }

        var exponent =
            Math.Min(
                completedAttemptNumber - 1,
                6);

        var seconds =
            Math.Min(
                3600,
                checked(
                    baseDelaySeconds *
                    (1 << exponent)));

        return TimeSpan.FromSeconds(
            seconds);
    }

    public static string? SanitizeFailureMessage(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var sanitized =
            BearerPattern.Replace(
                value,
                "Bearer [REDACTED]");

        sanitized =
            SensitiveAssignmentPattern.Replace(
                sanitized,
                match =>
                    $"{match.Groups[1].Value}=[REDACTED]");

        sanitized =
            sanitized.Trim();

        if (sanitized.Length > 2000)
        {
            sanitized =
                sanitized[..2000];
        }

        return sanitized;
    }

    public static ArtimationRunnerRegistrationDraft
        NormalizeRunnerRegistration(
            ArtimationRunnerRegistrationDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        if (draft.RunnerInstanceId == Guid.Empty)
        {
            throw new ArgumentException(
                "RunnerInstanceId is required.",
                nameof(draft));
        }

        var runnerType =
            ArtimationRunnerTypes.All
                .FirstOrDefault(
                    value =>
                        string.Equals(
                            value,
                            draft.RunnerType,
                            StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException(
                $"Unsupported runner type '{draft.RunnerType}'.",
                nameof(draft));

        var scopeType =
            ArtimationRunnerScopes.All
                .FirstOrDefault(
                    value =>
                        string.Equals(
                            value,
                            draft.ScopeType,
                            StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException(
                $"Unsupported runner scope '{draft.ScopeType}'.",
                nameof(draft));

        if (
            string.Equals(
                scopeType,
                ArtimationRunnerScopes.Hosted,
                StringComparison.Ordinal) &&
            draft.ScopeOrganizationId.HasValue)
        {
            throw new ArgumentException(
                "Hosted runners cannot be bound to one organization.",
                nameof(draft));
        }

        if (
            !string.Equals(
                scopeType,
                ArtimationRunnerScopes.Hosted,
                StringComparison.Ordinal) &&
            (
                !draft.ScopeOrganizationId.HasValue ||
                draft.ScopeOrganizationId.Value ==
                    Guid.Empty
            ))
        {
            throw new ArgumentException(
                "Organization and Provider runners require ScopeOrganizationId.",
                nameof(draft));
        }

        if (
            string.IsNullOrWhiteSpace(
                draft.ApplicationVersion) ||
            draft.ApplicationVersion.Length > ArtimationProtocol.MaximumApplicationVersionLength)
        {
            throw new ArgumentException(
                "Runner application version is required and cannot exceed 128 characters.",
                nameof(draft));
        }

        if (
            !ArtimationGovernanceRules.IsSha256(
                draft.BuildSha256))
        {
            throw new ArgumentException(
                "Runner build SHA-256 is invalid.",
                nameof(draft));
        }

        if (
            draft.ProtocolVersion < 1 ||
            draft.ProtocolVersion > 20)
        {
            throw new ArgumentOutOfRangeException(
                nameof(draft),
                "Runner protocol version must be between 1 and 20.");
        }

        if (
            draft.MaxConcurrentJobs < 1 ||
            draft.MaxConcurrentJobs > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(draft),
                "Runner concurrency must be between 1 and 100 jobs.");
        }

        var environments =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (
            var requestedEnvironment
            in draft.AllowedCloudEnvironments ??
               Array.Empty<string>())
        {
            var environment =
                TechnologyCloudEnvironments.All
                    .FirstOrDefault(
                        value =>
                            string.Equals(
                                value,
                                requestedEnvironment,
                                StringComparison.OrdinalIgnoreCase));

            if (environment is null)
            {
                throw new ArgumentException(
                    $"Unsupported cloud environment '{requestedEnvironment}'.",
                    nameof(draft));
            }

            environments.Add(
                environment);
        }

        if (environments.Count == 0)
        {
            throw new ArgumentException(
                "Runner must support at least one cloud environment.",
                nameof(draft));
        }

        return draft with
        {
            RunnerType =
                runnerType,
            ScopeType =
                scopeType,
            AllowedCloudEnvironments =
                environments
                    .OrderBy(
                        value => value,
                        StringComparer.Ordinal)
                    .ToArray(),
            ApplicationVersion =
                draft.ApplicationVersion.Trim(),
            BuildSha256 =
                draft.BuildSha256.Trim()
                    .ToLowerInvariant()
        };
    }

    public static bool IsRunnerEligible(
        ArtimationRunnerDescriptor runner,
        Guid actorOrganizationId,
        Guid targetOrganizationId,
        string accessPath,
        string runnerType,
        string cloudEnvironment,
        DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(runner);

        if (
            !runner.IsEnabled ||
            runner.ProtocolVersion !=
                ArtimationProtocol.CurrentVersion ||
            runner.LastHeartbeatAtUtc <
                nowUtc.AddMinutes(-2) ||
            !string.Equals(
                runner.RunnerType,
                runnerType,
                StringComparison.Ordinal) ||
            !runner.AllowedCloudEnvironments.Contains(
                cloudEnvironment,
                StringComparer.Ordinal))
        {
            return false;
        }

        if (
            string.Equals(
                runner.ScopeType,
                ArtimationRunnerScopes.Hosted,
                StringComparison.Ordinal))
        {
            return
                !runner.ScopeOrganizationId.HasValue;
        }

        if (
            string.Equals(
                runner.ScopeType,
                ArtimationRunnerScopes.Organization,
                StringComparison.Ordinal))
        {
            return
                runner.ScopeOrganizationId ==
                    targetOrganizationId;
        }

        if (
            string.Equals(
                runner.ScopeType,
                ArtimationRunnerScopes.Provider,
                StringComparison.Ordinal))
        {
            return
                string.Equals(
                    accessPath,
                    AccessPath.ProviderDelegated
                        .ToString(),
                    StringComparison.Ordinal) &&
                runner.ScopeOrganizationId ==
                    actorOrganizationId;
        }

        return false;
    }
}
