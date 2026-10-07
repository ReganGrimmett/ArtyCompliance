using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Arty.Application.Artimation;

namespace Arty.Infrastructure.Artimation.Runner;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationRunnerPollingOptions(string StateDirectory, int MaximumCycles = 100,
    int IdleDelaySeconds = 5, int MaximumClaimAttempts = 3, bool RunContinuously = false)
{
    public ArtimationRunnerPollingOptions Validate()
    {
        if (string.IsNullOrWhiteSpace(StateDirectory) || StateDirectory.Length > 4096 || !Path.IsPathFullyQualified(StateDirectory) ||
            MaximumCycles is < 1 or > 10000 || IdleDelaySeconds is < 1 or > 60 || MaximumClaimAttempts is < 1 or > 3)
            throw Error("state_configuration_invalid");
        return this;
    }
    internal static ArtimationRunnerHostException Error(string suffix) => new("artimation.runner.host." + suffix);
}

// Selector IDs are operational metadata only. Raw lease/bearer tokens and all action/result/source/credential payloads are absent.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationRunnerTargetSelector(Guid TargetOrganizationId, string Phase, Guid? RequestId = null,
    Guid? JobId = null, Guid? AttemptId = null, Guid? ExecutionId = null, string? LeaseFingerprint = null,
    [property: JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] string? NativePurpose=null,
    [property: JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] Guid? TestRunId=null,
    [property: JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] Guid? SnapshotId=null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationRunnerSelectorSnapshot(int SchemaVersion, long Revision, string ConfigurationFingerprint,
    ArtimationRunnerTargetSelector[] Targets);

public static class ArtimationRunnerSelectorRules
{
    public const string Idle = "Idle", PendingClaim = "PendingClaim", NativeMayHaveBegun = "NativeMayHaveBegun";
    public static string ConfigurationFingerprint(ArtimationRunnerHostOptions host, ArtimationRunnerCertificateOptions certificate)
    {
        host.Validate(); certificate.Validate();
        // Whole explicit local authority/build binding. Changes cannot clear or migrate unresolved work.
        return Hash(JsonSerializer.Serialize(new { host, certificate }));
    }
    public static string LeaseFingerprint(ArtimationRunnerClaimControl lease) =>
        Arty.Application.Artimation.Orchestration.ArtimationRunnerClaimLeaseFingerprint.Compute(lease.RequestId,
            lease.TargetOrganizationId, lease.JobId, lease.AttemptId, lease.ExecutionId, lease.RunnerInstanceId,
            lease.AttemptNumber, lease.LeaseToken, lease.ProtocolVersion, lease.ApplicationVersion, lease.BuildSha256, lease.TimeoutSeconds);
    public static void Require(ArtimationRunnerSelectorSnapshot state, string configuration, Guid[] targets)
    {
        if (state is null || state.SchemaVersion != 1 || state.Revision < 0 || state.Revision == long.MaxValue ||
            state.ConfigurationFingerprint != configuration || state.Targets is null || state.Targets.Length != targets.Length || state.Targets.Any(value => value is null) ||
            !state.Targets.Select(value => value.TargetOrganizationId).SequenceEqual(targets)) throw Error();
        foreach (var target in state.Targets)
        {
            if(target.NativePurpose is not null and not "RecipeAuthoringTest")throw Error();
            if (target.Phase == Idle)
            {
                if (target.RequestId.HasValue || target.JobId.HasValue || target.AttemptId.HasValue || target.ExecutionId.HasValue ||
                    target.LeaseFingerprint is not null || target.NativePurpose is not null || target.TestRunId.HasValue || target.SnapshotId.HasValue) throw Error();
            }
            else if (target.Phase == PendingClaim)
            {
                if (!NonEmpty(target.RequestId) || target.JobId.HasValue || target.AttemptId.HasValue || target.ExecutionId.HasValue ||
                    target.LeaseFingerprint is not null || target.TestRunId.HasValue || target.SnapshotId.HasValue) throw Error();
            }
            else if (target.Phase == NativeMayHaveBegun)
            {
                if (!NonEmpty(target.RequestId) || !NonEmpty(target.AttemptId) ||
                    !NonEmpty(target.ExecutionId) || target.LeaseFingerprint is null || target.LeaseFingerprint.Length != 64 ||
                    !target.LeaseFingerprint.All(Uri.IsHexDigit) || target.LeaseFingerprint != target.LeaseFingerprint.ToLowerInvariant()) throw Error();
                if(target.NativePurpose=="RecipeAuthoringTest") {
                    if(target.JobId.HasValue||!NonEmpty(target.TestRunId)||!NonEmpty(target.SnapshotId))throw Error();
                } else if(!NonEmpty(target.JobId)||target.TestRunId.HasValue||target.SnapshotId.HasValue)throw Error();
            }
            else throw Error();
        }
        if (state.Targets.Where(value => value.RequestId.HasValue).Select(value => value.RequestId).Distinct().Count() !=
            state.Targets.Count(value => value.RequestId.HasValue)) throw Error();
    }
    private static bool NonEmpty(Guid? value) => value.HasValue && value != Guid.Empty;
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    private static ArtimationRunnerHostException Error() => ArtimationRunnerPollingOptions.Error("state_invalid");
}

/// <summary>Exclusive local process lock plus atomic replace. An invalid/unwritable state is never reset or rotated.</summary>
public sealed partial class ArtimationRunnerAtomicSelectorStore : IAsyncDisposable
{
    private const int MaximumStateBytes = 131072;
    private static readonly byte[] InitializationMarker = Encoding.ASCII.GetBytes("ARTY_NATIVE_RUNNER_STATE_V1\n");
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { MaxDepth = 16 };
    private readonly FileStream _processLock;
    private readonly string _directory, _path;
    private string _configuration;
    private readonly Guid[] _targets;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private ArtimationRunnerSelectorSnapshot _state;
    private readonly Func<string, string, CancellationToken, Task> _replace;
    private bool _disposed, _faulted;
    private ArtimationRunnerAtomicSelectorStore(string directory, string configuration, Guid[] targets, FileStream processLock,
        ArtimationRunnerSelectorSnapshot state, Func<string, string, CancellationToken, Task>? replace)
    {
        _directory = directory; _path = Path.Combine(directory, "selectors.json"); _configuration = configuration;
        _targets = targets.ToArray(); _processLock = processLock; _state = state;
        _replace = replace ?? ((temporary, destination, ct) => { ct.ThrowIfCancellationRequested(); File.Move(temporary, destination, overwrite: true); return Task.CompletedTask; });
    }
    public static Task<ArtimationRunnerAtomicSelectorStore> OpenAsync(ArtimationRunnerPollingOptions polling,
        ArtimationRunnerHostOptions host, ArtimationRunnerCertificateOptions certificate, CancellationToken ct = default) =>
        OpenCoreAsync(polling, host, certificate, null, ct);
    internal static async Task<ArtimationRunnerAtomicSelectorStore> OpenCoreAsync(ArtimationRunnerPollingOptions polling,
        ArtimationRunnerHostOptions host, ArtimationRunnerCertificateOptions certificate,
        Func<string, string, CancellationToken, Task>? replace, CancellationToken ct = default)
    {
        polling.Validate(); host.Validate(); certificate.Validate();
        var directory = Path.GetFullPath(polling.StateDirectory);
        FileStream? ownedLock = null;
        try
        {
            RequirePrivateDirectory(directory);
            var lockPath = Path.Combine(directory, "runner.lock"); RequireOrdinaryFile(lockPath);
            var initializedBefore = File.Exists(lockPath);
            ownedLock = new FileStream(lockPath, initializedBefore ? FileMode.Open : FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(lockPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            if (initializedBefore)
            {
                if (ownedLock.Length != InitializationMarker.Length) throw ArtimationRunnerPollingOptions.Error("state_unavailable");
                var marker = new byte[InitializationMarker.Length];
                await ownedLock.ReadExactlyAsync(marker, ct);
                if (!marker.AsSpan().SequenceEqual(InitializationMarker)) throw ArtimationRunnerPollingOptions.Error("state_unavailable");
            }
            else
            {
                // Persist initialization before selector creation. Failure leaves a marker, never a fresh-state reset.
                await ownedLock.WriteAsync(InitializationMarker, ct); await ownedLock.FlushAsync(ct); ownedLock.Flush(flushToDisk: true);
            }
            var path = Path.Combine(directory, "selectors.json"); RequireOrdinaryFile(path);
            var configuration = ArtimationRunnerSelectorRules.ConfigurationFingerprint(host, certificate);
            ArtimationRunnerSelectorSnapshot state;
            if (File.Exists(path))
            {
                await using var input = File.OpenRead(path);
                using var body = new StreamContent(input);
                var bytes = await ArtimationRunnerHttpTransport.ReadBoundedAsync(body, MaximumStateBytes, ct);
                using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 16 });
                RequireNoDuplicates(document.RootElement);
                state = JsonSerializer.Deserialize<ArtimationRunnerSelectorSnapshot>(bytes, Json) ?? throw ArtimationRunnerPollingOptions.Error("state_invalid");
            }
            else
            {
                if (initializedBefore) throw ArtimationRunnerPollingOptions.Error("state_unavailable");
                state = new(1, 0, configuration, host.TargetOrganizationIds.Select(id => new ArtimationRunnerTargetSelector(id, ArtimationRunnerSelectorRules.Idle)).ToArray());
            }
            ArtimationRunnerSelectorRules.Require(state, configuration, host.TargetOrganizationIds);
            var store = new ArtimationRunnerAtomicSelectorStore(directory, configuration, host.TargetOrganizationIds, ownedLock, state, replace);
            if (!File.Exists(path)) await store.InitializeAsync(ct);
            return store;
        }
        catch (OperationCanceledException) { ownedLock?.Dispose(); throw; }
        catch (ArtimationRunnerHostException) { ownedLock?.Dispose(); throw; }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException or System.Security.SecurityException or NotSupportedException)
        { ownedLock?.Dispose(); throw ArtimationRunnerPollingOptions.Error("state_unavailable"); }
    }
    private async Task InitializeAsync(CancellationToken ct)
    {
        string? temporary = null;
        try
        {
            RequirePrivateDirectory(_directory); RequireOrdinaryFile(_path);
            var bytes = JsonSerializer.SerializeToUtf8Bytes(_state, Json);
            temporary = Path.Combine(_directory, "selectors-" + Guid.NewGuid().ToString("N") + ".tmp");
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            { await output.WriteAsync(bytes, ct); await output.FlushAsync(ct); output.Flush(flushToDisk: true); }
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(temporary, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            await _replace(temporary, _path, ct); temporary = null;
        }
        catch (OperationCanceledException) { _faulted = true; throw; }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or
            System.Security.SecurityException or NotSupportedException or ArtimationRunnerHostException)
        { _faulted = true; throw ArtimationRunnerPollingOptions.Error("state_unavailable"); }
        finally
        {
            if (temporary is not null) { try { File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }
    }
    public ArtimationRunnerSelectorSnapshot Snapshot => _state with { Targets = _state.Targets.ToArray() };
    internal Task PersistPendingAsync(Guid targetId, Guid requestId, CancellationToken ct) => ChangeAsync(targetId, current =>
    {
        if (current.Phase != ArtimationRunnerSelectorRules.Idle || requestId == Guid.Empty) throw ArtimationRunnerPollingOptions.Error("state_transition_invalid");
        return new(targetId, ArtimationRunnerSelectorRules.PendingClaim, requestId);
    }, ct);
    internal Task PersistNativeMayHaveBegunAsync(ArtimationRunnerClaimControl lease, CancellationToken ct) => ChangeAsync(lease.TargetOrganizationId, current =>
    {
        if (current.NativePurpose is not null || current.Phase != ArtimationRunnerSelectorRules.PendingClaim || current.RequestId != lease.RequestId)
            throw ArtimationRunnerPollingOptions.Error("state_transition_invalid");
        return new(lease.TargetOrganizationId, ArtimationRunnerSelectorRules.NativeMayHaveBegun, lease.RequestId,
            lease.JobId, lease.AttemptId, lease.ExecutionId, ArtimationRunnerSelectorRules.LeaseFingerprint(lease));
    }, ct);
    // These entry points are internal; only the poller can supply an actual 204 or successful lifecycle receipt.
    internal Task AcknowledgeNoWorkAsync(Guid targetId, Guid requestId, CancellationToken ct) => ChangeAsync(targetId, current =>
    {
        if (current.Phase != ArtimationRunnerSelectorRules.PendingClaim || current.RequestId != requestId)
            throw ArtimationRunnerPollingOptions.Error("state_transition_invalid");
        return new(targetId, ArtimationRunnerSelectorRules.Idle);
    }, ct);
    internal Task AcknowledgeTerminalAsync(ArtimationRunnerClaimControl lease, ArtimationRunnerAttemptExit receipt, CancellationToken ct) => ChangeAsync(lease.TargetOrganizationId, current =>
    {
        if (!receipt.TerminalAcknowledged || receipt.ReasonCode is not ("artimation.runner.host.succeeded" or "artimation.runner.host.cancelled" or "artimation.runner.host.failed") ||
            current.Phase != ArtimationRunnerSelectorRules.NativeMayHaveBegun || current.RequestId != lease.RequestId ||
            current.JobId != lease.JobId || current.AttemptId != lease.AttemptId || current.ExecutionId != lease.ExecutionId ||
            current.LeaseFingerprint != ArtimationRunnerSelectorRules.LeaseFingerprint(lease)) throw ArtimationRunnerPollingOptions.Error("state_transition_invalid");
        return new(lease.TargetOrganizationId, ArtimationRunnerSelectorRules.Idle);
    }, ct);
    internal Task AcknowledgeSettlementAsync(ArtimationRunnerTargetSelector original,
        ArtimationRunnerRequestSettlement receipt, Guid runner, CancellationToken ct) => ChangeAsync(original.TargetOrganizationId, current =>
    {
        ArtimationRunnerRequestSettlementRules.Require(original, receipt, runner, DateTime.UtcNow);
        if (current != original) throw ArtimationRunnerPollingOptions.Error("state_transition_invalid");
        return new(current.TargetOrganizationId, ArtimationRunnerSelectorRules.Idle);
    }, ct);
    private async Task ChangeAsync(Guid targetId, Func<ArtimationRunnerTargetSelector, ArtimationRunnerTargetSelector> update, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        string? temporary = null;
        try
        {
            if (_disposed || _faulted) throw ArtimationRunnerPollingOptions.Error("state_unavailable");
            RequirePrivateDirectory(_directory); RequireOrdinaryFile(_path);
            var targets = _state.Targets.ToArray(); var index = Array.FindIndex(targets, value => value.TargetOrganizationId == targetId);
            if (index < 0) throw ArtimationRunnerPollingOptions.Error("state_transition_invalid");
            targets[index] = update(targets[index]);
            var proposed = _state with { Revision = checked(_state.Revision + 1), Targets = targets };
            ArtimationRunnerSelectorRules.Require(proposed, _configuration, _targets);
            var bytes = JsonSerializer.SerializeToUtf8Bytes(proposed, Json);
            if (bytes.Length > MaximumStateBytes) throw ArtimationRunnerPollingOptions.Error("state_invalid");
            temporary = Path.Combine(_directory, "selectors-" + Guid.NewGuid().ToString("N") + ".tmp");
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            { await output.WriteAsync(bytes, ct); await output.FlushAsync(ct); output.Flush(flushToDisk: true); }
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(temporary, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            await _replace(temporary, _path, ct);
            _state = proposed; temporary = null;
        }
        catch (OperationCanceledException) { if (temporary is not null) _faulted = true; throw; }
        catch (ArtimationRunnerHostException) { throw; }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or System.Security.SecurityException or NotSupportedException)
        { _faulted = true; throw ArtimationRunnerPollingOptions.Error("state_unavailable"); }
        finally
        {
            if (temporary is not null) { try { File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
            _gate.Release();
        }
    }
    private static void RequireOrdinaryFile(string path)
    {
        var info = new FileInfo(path);
        if (info.LinkTarget is not null || Directory.Exists(path)) throw ArtimationRunnerPollingOptions.Error("state_unavailable");
        if (File.Exists(path))
        {
            if ((info.Attributes & FileAttributes.ReparsePoint) != 0) throw ArtimationRunnerPollingOptions.Error("state_unavailable");
            if (OperatingSystem.IsWindows()) RequirePrivateAcl(info.GetAccessControl(AccessControlSections.Access | AccessControlSections.Owner));
            else RequirePrivateUnixMode(path);
        }
    }
    private static void RequirePrivateDirectory(string path)
    {
        if (!Directory.Exists(path)) throw ArtimationRunnerPollingOptions.Error("state_unavailable");
        for (var node = new DirectoryInfo(path); node is not null; node = node.Parent)
            if ((node.Attributes & FileAttributes.ReparsePoint) != 0) throw ArtimationRunnerPollingOptions.Error("state_unavailable");
        if (OperatingSystem.IsWindows())
        {
            var security = new DirectoryInfo(path).GetAccessControl(AccessControlSections.Access | AccessControlSections.Owner);
            RequirePrivateAcl(security);
        }
        else RequirePrivateUnixMode(path);
    }
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static void RequirePrivateAcl(FileSystemSecurity security)
    {
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User ?? throw ArtimationRunnerPollingOptions.Error("state_unavailable");
        var allowed = new[] { user.Value, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null).Value,
            new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null).Value };
        if (security.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner || !allowed.Contains(owner.Value))
            throw ArtimationRunnerPollingOptions.Error("state_unavailable");
        foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
            if (rule.AccessControlType == AccessControlType.Allow && !allowed.Contains(rule.IdentityReference.Value))
                throw ArtimationRunnerPollingOptions.Error("state_unavailable");
    }
    [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
    private static void RequirePrivateUnixMode(string path)
    {
        var mode = File.GetUnixFileMode(path);
        if ((mode & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute |
            UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute)) != 0)
            throw ArtimationRunnerPollingOptions.Error("state_unavailable");
    }
    private static void RequireNoDuplicates(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in element.EnumerateObject())
            { if (!names.Add(property.Name)) throw ArtimationRunnerPollingOptions.Error("state_invalid"); RequireNoDuplicates(property.Value); }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var value in element.EnumerateArray()) RequireNoDuplicates(value);
    }
    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync();
        try { _disposed = true; await _processLock.DisposeAsync(); }
        finally { _gate.Release(); }
    }
}