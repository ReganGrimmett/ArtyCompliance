using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record AdmitManualArtimationRunCommand(
    Guid ArtifactDefinitionId, Guid ArtifactDefinitionVersionId,
    Guid ConnectionId, Guid ConnectionVersionId, Guid? AssessmentId,
    string IdempotencyKey, int? MaxAttempts = null, int? RetryBaseDelaySeconds = null,
    int? TimeoutSeconds = null, string InitialVariablesJson = "{}",
    ArtimationSchedulingLimits? SchedulingLimits = null)
{
    internal Guid? SelectionArtifactId { get; init; }
    internal Guid? SelectionConfigurationToken { get; init; }
    internal Guid? SelectionCollectionSessionId { get; init; }
}

public sealed record RetryArtimationRunCommand(Guid ParentJobId, Guid ExpectedConcurrencyToken, string IdempotencyKey);
public sealed record RerunArtimationRunCommand(Guid ParentJobId, Guid ExpectedConcurrencyToken, string IdempotencyKey);

public sealed record ArtimationRunAdmissionResult(Guid AdmissionId, ArtimationJobState Job, bool WasReplay);

public sealed class ArtimationRunAdmissionException(int statusCode, string code, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}

/// <summary>Server-only source proof, read under lifecycle fences; never return the Artifact entity or Recipe descriptor over HTTP.</summary>
public sealed record ArtimationPublishedRecipeAdmissionState(
    ArtifactDefinitionVersion Artifact, PublishedArtimationRecipeDescriptor Recipe);

public interface IArtimationPublishedRecipeAdmissionResolver
{
    Task<ArtimationPublishedRecipeAdmissionLease> AcquireAsync(TenantDbContext targetDb,
        Guid targetOrganizationId, Guid artifactDefinitionId, Guid artifactDefinitionVersionId,
        ArtimationConnectionAuthorityLease connectionAuthority,
        CancellationToken cancellationToken = default);
}

public sealed partial class ArtimationPublishedRecipeAdmissionLease : IAsyncDisposable
{
    private readonly IReadOnlyList<IAsyncDisposable> _resources;
    private bool _disposed;
    public ArtimationPublishedRecipeAdmissionState State { get; }
    internal ArtimationPublishedRecipeAdmissionLease(ArtimationPublishedRecipeAdmissionState state,
        IReadOnlyList<IAsyncDisposable> resources)
    {
        State = state;
        _resources = resources;
    }
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        Exception? failure = null;
        foreach (var resource in _resources.Reverse())
        {
            try { await resource.DisposeAsync(); }
            catch (Exception exception) { failure ??= exception; }
        }
        if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }
}