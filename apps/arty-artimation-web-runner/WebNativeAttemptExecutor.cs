using System.Collections.Concurrent;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Artimation.WebRunner;

public sealed class WebNativeAttemptExecutorFactory(bool allowInteractiveMicrosoftAuthentication = false) :
    IArtimationNativeAttemptExecutorFactory, IArtimationRecipeTestExecutorFactory, IArtimationLiveRecordingExecutorFactory
{
    private readonly ConcurrentDictionary<Guid, RetainedSession> _retained = new();

    public Task<IArtimationNativeAttemptExecutor> CreateAsync(ArtimationRunnerClaimControl lease,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IArtimationNativeAttemptExecutor>(new Executor(this,
            allowInteractiveMicrosoftAuthentication));
    }

    public Task<IArtimationNativeAttemptExecutor> CreateTestAsync(ArtimationRecipeTestLease lease,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult<IArtimationNativeAttemptExecutor>(new Executor(
            new PlaywrightWorkflowSession(allowInteractiveAuthentication: allowInteractiveMicrosoftAuthentication)));
    }

    public Task<IArtimationLiveRecordingExecutor> CreateRecordingAsync(
        Arty.Application.Artimation.Recording.ArtimationRecordingContext context, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult<IArtimationLiveRecordingExecutor>(new PlaywrightLiveRecordingSession(context));
    }

    private async Task<PlaywrightWorkflowSession> AcquireAsync(WebBrowserCollectionSessionBinding binding)
    {
        if (!_retained.TryRemove(binding.SessionId, out var retained))
            return new PlaywrightWorkflowSession(allowInteractiveAuthentication: allowInteractiveMicrosoftAuthentication);
        retained.Expiry.Cancel();
        retained.Expiry.Dispose();
        if (retained.Session.CanResumeCollectionSession(binding)) return retained.Session;
        await retained.Session.DisposeAsync();
        throw new ArtimationRunnerHostException("artimation.runner.host.collection_session_mismatch");
    }

    private async Task ReturnAsync(WebBrowserCollectionSessionBinding binding, PlaywrightWorkflowSession session)
    {
        var expiry = new CancellationTokenSource();
        var retained = new RetainedSession(session, expiry);
        if (!_retained.TryAdd(binding.SessionId, retained))
        {
            expiry.Dispose();
            await session.DisposeAsync();
            throw new ArtimationRunnerHostException("artimation.runner.host.collection_session_conflict");
        }
        _ = ExpireAsync(binding.SessionId, retained, binding.ExpiresAtUtc);
    }

    private async Task ExpireAsync(Guid sessionId, RetainedSession retained, DateTime expiresAtUtc)
    {
        try
        {
            var delay = expiresAtUtc - DateTime.UtcNow;
            if (delay > TimeSpan.Zero) await Task.Delay(delay, retained.Expiry.Token);
            if (_retained.TryRemove(new KeyValuePair<Guid, RetainedSession>(sessionId, retained)))
                await retained.Session.DisposeAsync();
        }
        catch (OperationCanceledException) when (retained.Expiry.IsCancellationRequested) { }
        finally { retained.Expiry.Dispose(); }
    }

    private sealed record RetainedSession(PlaywrightWorkflowSession Session, CancellationTokenSource Expiry);
    private sealed class Executor : IArtimationNativeAttemptExecutor, IArtimationNativeAttemptSettlement
    {
        private readonly WebNativeAttemptExecutorFactory? _owner;
        private readonly bool _allowInteractive;
        private PlaywrightWorkflowSession? _session;
        private WebBrowserCollectionSessionBinding? _binding;
        private bool _failed;
        private bool _settled;

        public Executor(WebNativeAttemptExecutorFactory owner, bool allowInteractive)
        { _owner = owner; _allowInteractive = allowInteractive; }

        public Executor(PlaywrightWorkflowSession session)
        { _session = session; }

        public async Task<ArtimationNativeActionResult> ExecuteAsync(ArtimationNativeActionRequest request,
            CancellationToken cancellationToken = default)
        {
            if (_settled) throw new ObjectDisposedException(nameof(Executor));
            if (request.CollectionSession is { } binding)
            {
                WebBrowserCollectionSessionRules.Require(binding, request);
                if (_binding is not null && (_binding.SessionId != binding.SessionId ||
                    _binding.AuthorityFingerprint != binding.AuthorityFingerprint || _binding.Ordinal != binding.Ordinal))
                    throw new ArtimationRunnerHostException("artimation.runner.host.collection_session_mismatch");
                _binding ??= binding;
                _session ??= _owner is null
                    ? new PlaywrightWorkflowSession(allowInteractiveAuthentication: _allowInteractive)
                    : await _owner.AcquireAsync(binding);
            }
            else
                _session ??= new PlaywrightWorkflowSession(allowInteractiveAuthentication: _allowInteractive);
            var result = await _session.ExecuteAsync(request, cancellationToken);
            _failed |= !result.Succeeded;
            return result;
        }

        public async Task SettleAsync(bool succeeded, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_settled) return;
            _settled = true;
            if (_session is null) return;
            var retain = succeeded && !_failed && _binding is { IsFinal: false } binding &&
                _session.CanRetainCollectionSession(binding);
            if (retain)
            {
                await _owner!.ReturnAsync(_binding!, _session);
                _session = null;
                return;
            }
            await _session.DisposeAsync();
            _session = null;
        }

        public async ValueTask DisposeAsync()
        {
            if (_session is not null)
            {
                await _session.DisposeAsync();
                _session = null;
            }
            _settled = true;
        }
    }
}
