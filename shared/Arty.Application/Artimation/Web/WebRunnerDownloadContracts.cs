namespace Arty.Application.Artimation.Web;

public sealed record WebRunnerDownloadDeclaration(
    string Selector, string FileName, string ContentType, int MaximumBytes);

public sealed record WebRunnerDownloadType(string ContentType, IReadOnlyList<string> Extensions);

public sealed record WebRunnerDownloadPolicy(
    int MaximumFileBytes, IReadOnlyList<WebRunnerDownloadType> AllowedTypes, string Fingerprint);

/// <summary>
/// Created by server admission from the pinned target Connection. Fingerprints
/// verify envelope integrity; authenticated runner transport establishes trust.
/// </summary>
public sealed record WebRunnerDownloadExecutionBinding(
    string Capability,
    DateTime AdmittedAtUtc, DateTime NotAfterUtc, int TimeoutSeconds,
    Guid InvocationId, Guid InvocationConcurrencyToken,
    Guid ExecutionId, Guid AttemptId, Guid RunnerInstanceId,
    Guid ActorOrganizationId, Guid TargetOrganizationId, Guid? AssessmentId,
    Guid ArtimationDefinitionId, Guid ArtimationVersionId,
    Guid ArtifactDefinitionId, Guid ArtifactDefinitionVersionId,
    Guid ConnectionId, Guid ConnectionVersionId, string ConnectionFingerprint,
    string PolicyFingerprint, string InputsFingerprint,
    WebRunnerDownloadDeclaration Declaration,
    IReadOnlyList<string> AllowedHosts,
    string BindingFingerprint,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] Arty.Application.Artimation.Workflow.ArtimationRecipeAuthoringTestBinding? AuthoringTest = null);

/// <summary>Verified bytes remain separate from durable workflow JSON and confer no storage authority.</summary>
public sealed record WebRunnerDownloadCapture(
    WebRunnerDownloadExecutionBinding Binding, DateTime ObservedAtUtc, WebRunnerCapturedFile File);